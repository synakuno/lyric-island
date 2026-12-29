using System.Diagnostics;
using System.Runtime.InteropServices;

namespace LyricIsland;

/// <summary>
/// Ventana superpuesta: siempre encima, no reserva espacio y no roba el foco.
/// Deja pasar los clics hasta que el ratón se detiene sobre ella; entonces se abre con los controles.
/// Vive en su propio hilo para no frenar la interfaz de BetterLyrics.
/// </summary>
public sealed unsafe class IslandWindow(HostBridge host, UpdateCheck updates, Options options, Action<string, object> save, Action<string, Exception?> error)
{
    private volatile Options _options = options;
    private volatile bool _stop;
    private Thread? _thread;
    private WndProc? _proc;
    private nint _hwnd, _dc, _dib, _oldBitmap;
    private void* _bits;
    private int _capW, _capH;

    public Options Options { set => _options = value; }

    public void Start()
    {
        _thread = new Thread(Run) { IsBackground = true, Name = "LyricIsland" };
        _thread.Start();
        updates.Enabled = _options.CheckUpdates;
        updates.Start();
    }

    public void Stop()
    {
        _stop = true;
        updates.Dispose();
        _thread?.Join(3000);
    }

    private void Run()
    {
        try { Loop(); }
        catch (Exception e) { error("The island stopped because of an error.", e); }
        finally { FreeSurface(); }
    }

    private void Loop()
    {
        SetThreadDpiAwarenessContext(-4); // por monitor, v2
        var module = GetModuleHandleW(null);
        var name = "LyricIsland_" + Guid.NewGuid().ToString("N");
        _proc = Handle;
        fixed (char* pName = name)
        {
            var wc = new WndClassEx { Size = sizeof(WndClassEx), Proc = Marshal.GetFunctionPointerForDelegate(_proc), Instance = module, ClassName = pName };
            if (RegisterClassExW(&wc) == 0) throw new InvalidOperationException("RegisterClassEx: " + Marshal.GetLastWin32Error());
        }
        // LAYERED | TRANSPARENT | TOPMOST | TOOLWINDOW | NOACTIVATE; estilo POPUP
        _hwnd = CreateWindowExW(0x80000 | 0x20 | 0x8 | 0x80 | 0x8000000, name, "Lyric Island", 0x80000000, 0, 0, 1, 1, 0, 0, module, 0);
        if (_hwnd == 0) throw new InvalidOperationException("CreateWindowEx: " + Marshal.GetLastWin32Error());

        _renderer = new IslandRenderer();
        _last = Now();
        try
        {
            while (!_stop)
            {
                Msg msg;
                while (PeekMessageW(&msg, 0, 0, 0, 1)) { TranslateMessage(&msg); DispatchMessageW(&msg); }
                var started = Now();
                switch (Frame())
                {
                    case Pace.Smooth: NextFrame(started); break;
                    case Pace.Slow: Wait(40); break;
                    default: Wait(100); break;
                }
            }
        }
        finally
        {
            DestroyWindow(_hwnd);
            UnregisterClassW(name, module);
            _renderer.Dispose();
        }
    }

    private enum Pace { Hidden, Slow, Smooth }

    private IslandRenderer _renderer = null!;
    private byte[]? _cover;
    private bool _shown, _fullscreen, _passThrough = true;
    private double _visibility, _last, _nextCheck, _wantedUntil;
    private Screen _screen;
    private string _app = "";
    private bool _noticed;
    private double _noticeUntil;
    private string _notice = "", _announced = "";
    private Point _origin;

    private Pace Frame()
    {
        var o = _options;
        var now = Now();
        if (now >= _nextCheck)
        {
            _nextCheck = now + 0.3;
            _fullscreen = SHQueryUserNotificationState(out var state) == 0 && state is (2 or 3);
            _screen = FindScreen(o.Monitor);
            if (_shown) SetWindowPos(_hwnd, -1, 0, 0, 0, 0, 0x1 | 0x2 | 0x10 | 0x200);
            _app = AppList.Current();
        }

        host.AutoOffset = o.AutoOffset;
        updates.Enabled = o.CheckUpdates;
        var update = updates.Available;
        var ready = host.Update();
        var song = ready ? host.Song : null;
        var t = host.Position + o.OffsetMs;
        var content = song == null ? null : Pick(song, t, o, _open);
        var blocked = o.HideFullscreen && _fullscreen || !_open && !AppList.Allows(o.AppMode, o.Apps, _app);
        // Medio segundo de margen: al cambiar de canción hay una pausa breve.
        if (content != null && !blocked && (host.Playing || !o.HidePaused)) _wantedUntil = Math.Max(_wantedUntil, now + 0.5);
        // Si se pausa desde la isla, da tiempo a volver a darle al play.
        if (_open) _wantedUntil = now + 4;
        var target = content != null && !blocked && now < _wantedUntil ? 1.0 : 0.0;
        var dt = Math.Min(0.1, now - _last);
        _last = now;
        _visibility = target > _visibility ? Math.Min(target, _visibility + dt / 0.25) : Math.Max(target, _visibility - dt / 0.25);

        if (_visibility <= 0)
        {
            if (_shown) { ShowWindow(_hwnd, 0); _shown = false; }
            Close();
            return Pace.Hidden;
        }

        TrackMouse(o, now);
        // Una sola vez, y solo a quien le cambia algo: BetterLyrics tenía el desfase de serie de Apple Music.
        if (!_noticed && !o.OffsetNoticeShown && host.AutoApplied && host.Playing && _visibility >= 1)
        {
            _noticed = true;
            (_notice, _noticeUntil) = ("notice", now + 8);
            save("OffsetNoticeShown", true);
        }
        // De cada versión nueva se avisa una vez; después queda el botón en los ajustes rápidos.
        else if (update != "" && update != _announced && now >= _noticeUntil && host.Playing && _visibility >= 1 && !_open && !_folded)
        {
            _announced = update;
            if (o.UpdateNoticeShown != update)
            {
                (_notice, _noticeUntil) = ("update", now + 8);
                save("UpdateNoticeShown", update);
            }
        }
        if (now < _noticeUntil && !_open && !_folded && content != null)
            content = new Content(string.Format(Lang.T(_notice), update), "", Lang.T(_notice + "."), "", null, false, null, "");
        if (!ReferenceEquals(host.Cover, _cover))
        {
            _cover = host.Cover;
            _renderer.SetCover(Decode(_cover));
        }
        if (content != null)
        {
            var position = _dragging ? _renderer.BarFraction(_mouseX) * host.Duration : host.RawPosition;
            _renderer.Update(content, new Panel(_open, _settings, song!.Title, song.Artist, position, host.Duration, _hover, _down != Hit.None)
            {
                Folded = _folded, App = o.AppMode == 0 ? "" : _app, AppListed = AppList.Split(o.Apps).Contains(_app),
                SongScope = _songScope, SongOffset = host.SongOffset, AutoOffset = host.AutoApplied, Update = update
            }, o, _screen.Dpi, now);
        }
        if (_renderer.Width > 0) Present(_renderer, o, _screen, t, _visibility, now);
        if (!_shown) { ShowWindow(_hwnd, 4); _shown = true; }
        return host.Playing || _visibility < 1 || _open || now < _animateUntil ? Pace.Smooth : Pace.Slow;
    }

    // ---- Interacción ----

    private const double Dwell = 0.18, Leave = 0.35;
    private bool _open, _dragging, _settings, _folded, _songScope = true;
    private int _grabY = int.MinValue;
    private Hit _hover, _down;
    private float _mouseX, _mouseY;
    private double _enteredAt = double.NaN, _leftAt = double.NaN, _animateUntil;

    private void Close()
    {
        if (_open) _animateUntil = Now() + 1;
        (_open, _dragging, _settings, _hover, _down) = (false, false, false, Hit.None, Hit.None);
        _enteredAt = _leftAt = double.NaN;
    }

    /// <summary>La deja en una pestaña junto al borde hasta que se haga clic en ella.</summary>
    private void Fold()
    {
        Close();
        _folded = true;
        _animateUntil = Now() + 1;
    }

    private void Open()
    {
        _open = true;
        _animateUntil = Now() + 1;
    }

    private void TrackMouse(Options o, double now)
    {
        Point mouse;
        GetCursorPos(&mouse);
        (_mouseX, _mouseY) = (mouse.X - _origin.X, mouse.Y - _origin.Y);
        if (o.Inert) _folded = false;
        // Arrastrarla hacia arriba la recoge.
        if (_grabY != int.MinValue && _grabY - mouse.Y > 26 * _screen.Dpi)
        {
            (_grabY, _down) = (int.MinValue, Hit.None);
            ReleaseCapture();
            Fold();
        }
        _hover = o.Inert || !_shown ? Hit.None : _renderer.HitTest(_mouseX, _mouseY);
        var inside = _hover != Hit.None;

        // Con un botón pulsado se está arrastrando otra cosa por encima: no hay que estorbar.
        var busy = !_open && ((GetAsyncKeyState(1) | GetAsyncKeyState(2)) & 0x8000) != 0;
        if (inside && !busy)
        {
            _leftAt = double.NaN;
            if (double.IsNaN(_enteredAt)) _enteredAt = now;
            if (!_open && !_folded && !o.ClickToOpen && now - _enteredAt > Dwell) Open();
        }
        else
        {
            _enteredAt = double.NaN;
            if (_open && !_dragging && _grabY == int.MinValue)
            {
                if (double.IsNaN(_leftAt)) _leftAt = now;
                if (now - _leftAt > Leave) Close();
            }
        }

        var pass = o.Inert || !_open && !_folded && !o.ClickToOpen;
        if (pass != _passThrough)
        {
            _passThrough = pass;
            var style = GetWindowLongPtrW(_hwnd, -20);
            SetWindowLongPtrW(_hwnd, -20, pass ? style | 0x20 : style & ~(nint)0x20);
        }
    }

    private nint Handle(nint hwnd, uint msg, nint w, nint l)
    {
        try
        {
            switch (msg)
            {
                case 0x21: return 3; // WM_MOUSEACTIVATE: no quitar el foco a la ventana activa
                case 0x20: // WM_SETCURSOR
                    SetCursor(LoadCursorW(0, _hover is Hit.None || _hover == Hit.Body && !_folded ? 32512 : 32649));
                    return 1;
                case 0x201: // botón izquierdo
                    TrackMouse(_options, Now());
                    _down = _hover;
                    if (_hover == Hit.Bar && host.Duration > 0) { _dragging = true; SetCapture(hwnd); }
                    else if (_hover == Hit.Body && _open)
                    {
                        Point at;
                        GetCursorPos(&at);
                        _grabY = at.Y;
                        SetCapture(hwnd);
                    }
                    return 0;
                case 0x202:
                    TrackMouse(_options, Now());
                    if (_grabY != int.MinValue)
                    {
                        _grabY = int.MinValue;
                        ReleaseCapture();
                    }
                    var (pressed, dragged) = (_down, _dragging);
                    (_down, _dragging) = (Hit.None, false);
                    if (dragged)
                    {
                        ReleaseCapture();
                        host.Seek(_renderer.BarFraction(_mouseX) * host.Duration);
                    }
                    else if (pressed == _hover) Click(pressed);
                    return 0;
                case 0x205: // botón derecho: ajustes rápidos
                    _folded = false;
                    if (!_open) Open();
                    _settings = !_settings;
                    return 0;
                case 0x215: (_dragging, _grabY) = (false, int.MinValue); return 0; // captura perdida
                case 0x20A when _open && _options.Wheel: // rueda
                    var key = (short)((long)w >> 16) > 0 ? (byte)0xAF : (byte)0xAE;
                    keybd_event(key, 0, 1, 0);
                    keybd_event(key, 0, 3, 0);
                    return 0;
            }
        }
        catch (Exception e) { error("Error while handling the mouse.", e); }
        return DefWindowProcW(hwnd, msg, w, l);
    }

    private void Click(Hit hit)
    {
        var o = _options;
        switch (hit)
        {
            case Hit.Play: host.Command(host.Playing ? "PauseAsync" : "PlayAsync"); break;
            case Hit.Next: host.Command("NextAsync"); break;
            case Hit.Previous: host.Command("PreviousAsync"); break;
            case Hit.More: _settings = true; break;
            case Hit.Done: _settings = false; break;
            case Hit.Search: Close(); host.OpenLyricsSearch(); break;
            case Hit.Romaji: save("ShowRomaji", !o.Romaji); break;
            case Hit.Translation: save("ShowTranslation", !o.Translation); break;
            case Hit.Lift: save("Lift", !o.Lift); break;
            case Hit.Glow: save("Glow", !o.Glow); break;
            case Hit.Voices: save("Voices", !o.Voices); break;
            case Hit.Notch: save("Shape", "Notch"); break;
            case Hit.Pill: save("Shape", "Píldora"); break;
            case Hit.HideUnsung: save("HideUnsung", !o.HideUnsung); break;
            case Hit.HidePaused: save("HideWhenPaused", !o.HidePaused); break;
            case Hit.SizeDown: save("Scale", Math.Max(50.0, Math.Round(o.Scale * 100) - 10)); break;
            case Hit.SizeUp: save("Scale", Math.Min(250.0, Math.Round(o.Scale * 100) + 10)); break;
            case Hit.SyncDown or Hit.SyncUp:
                var step = hit == Hit.SyncUp ? 50 : -50;
                if (_songScope) host.ChangeSongOffset(step);
                else save("OffsetMs", Math.Clamp(o.OffsetMs + step, -5000.0, 5000.0));
                break;
            case Hit.ScopeSong: _songScope = true; break;
            case Hit.ScopeAll: _songScope = false; break;
            case Hit.Update: Close(); updates.OpenPage(); break;
            case Hit.ApplyOffset: host.ApplyOffsetToHost(); break;
            case Hit.Mini: save("Mini", !o.Mini); break;
            case Hit.Backdrop: save("Backdrop", o.CoverBackdrop ? "Negro" : "Carátula"); break;
            case Hit.Silence: save("HideInSilence", !o.HideInSilence); break;
            case Hit.Fold: Fold(); break;
            case Hit.App:
                var apps = AppList.Split(o.Apps);
                if (!apps.Remove(_app)) apps.Add(_app);
                save("Apps", string.Join(", ", apps));
                break;
            case Hit.Body when _folded:
                _folded = false;
                _animateUntil = Now() + 1;
                break;
            case Hit.Body when !_open: Open(); break;
            case Hit.Body when o.ClickToOpen && !_settings: Close(); break;
        }
    }

    private const double Intro = 4500, Anticipation = 700;

    /// <param name="keep">No esconderla en los silencios: el usuario la está usando.</param>
    public static Content? Pick(Song song, double t, Options o, bool keep = false)
    {
        if (song.Lines.Count == 0 && !o.TitleFallback) return null;
        var (line, behind) = o.SecondVoice ? song.Pair(t) : (song.At(t), null);
        if (line == null && o.HideInSilence && !keep && song.Lines.Count > 0 && t > Intro)
        {
            // Vuelve un momento antes de que canten.
            line = song.Next(t);
            if (line == null || line.Start - t > Anticipation) return null;
        }
        if (line == null) return new Content(song.Title, "", o.Mini ? "" : song.Artist, "", null, song.Japanese, null, "");
        if (o.Mini) behind = null;
        return Describe(song, line, o) with { Behind = behind == null ? null : Describe(song, behind, o) };
    }

    private static Content Describe(Song song, Line line, Options o)
    {
        var romaji = o.Romaji && !o.Mini ? line.Romaji : "";
        var translation = o.Translation && !o.Mini ? line.Translation : "";
        if (o.HideChinese && !Lang.Code.StartsWith("zh") && Song.IsChinese(translation)) translation = "";
        var voice = o.Voices ? line.Voice : null;
        var name = voice != null && o.VoiceNames && line.VoiceStarts ? voice.Name : "";
        if (romaji != "" && o.RomajiBySyllable && line.Pieces.Count > 0)
            return new(line.Text, "", translation, "", line, song.Japanese, voice, name) { Reading = line.Pieces, ReadingAbove = o.RomajiAbove };
        return o.RomajiAbove ? new(line.Text, romaji, translation, "", line, song.Japanese, voice, name)
            : new(line.Text, "", romaji, translation, line, song.Japanese, voice, name);
    }

    private void Present(IslandRenderer r, Options o, Screen s, double t, double visibility, double now)
    {
        if (r.Width > _capW || r.Height > _capH) Allocate(Math.Max(_capW, r.Width + 200), Math.Max(_capH, r.Height + 60));
        r.Draw(_bits, _capW * 4, t, host.Playing, now);
        var ease = 1 - Math.Pow(1 - visibility, 3);
        var top = o.Notch ? s.Top : s.WorkTop + (int)(o.MarginTop * s.Dpi);
        var pos = new Point { X = (s.Left + s.Right - r.Width) / 2 + (int)(o.OffsetX * s.Dpi), Y = top - (int)((1 - ease) * (o.Notch ? r.Height : 24 * s.Dpi)) };
        _origin = pos;
        var size = new Point { X = r.Width, Y = r.Height };
        var origin = new Point();
        var blend = new Blend { Alpha = (byte)(255 * ease), Format = 1 };
        UpdateLayeredWindow(_hwnd, 0, &pos, &size, _dc, &origin, 0, &blend, 2);
    }

    private void Allocate(int w, int h)
    {
        FreeSurface();
        var info = new BitmapInfo { Size = 40, Width = w, Height = -h, Planes = 1, Bits = 32 };
        _dc = CreateCompatibleDC(0);
        void* bits;
        _dib = CreateDIBSection(_dc, &info, 0, &bits, 0, 0);
        if (_dib == 0) throw new InvalidOperationException("CreateDIBSection failed.");
        _oldBitmap = SelectObject(_dc, _dib);
        _bits = bits;
        (_capW, _capH) = (w, h);
    }

    private void FreeSurface()
    {
        if (_dc == 0) return;
        SelectObject(_dc, _oldBitmap);
        DeleteObject(_dib);
        DeleteDC(_dc);
        (_dc, _dib, _capW, _capH) = (0, 0, 0, 0);
    }

    private static nint Decode(byte[]? data)
    {
        if (data is not { Length: > 0 }) return 0;
        nint stream;
        fixed (byte* p = data) stream = SHCreateMemStream(p, (uint)data.Length);
        if (stream == 0) return 0;
        // GDI+ conserva su propia referencia al flujo mientras viva la imagen.
        var status = Gdip.GdipCreateBitmapFromStream(stream, out var bitmap);
        Marshal.Release(stream);
        return status == 0 ? bitmap : 0;
    }

    // Va al ritmo de la pantalla para que el movimiento sea fluido, sin pasar de unos 80 fotogramas por segundo.
    private static void NextFrame(double started)
    {
        for (var i = 0; i < 4; i++)
        {
            if (DwmFlush() != 0) break;
            if (Now() - started > 0.0115) return;
        }
        Wait(12);
    }

    private static double Now() => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
    private static void Wait(uint ms) => MsgWaitForMultipleObjects(0, null, false, ms, 0x4FF);

    // ---- Monitores ----

    private struct Screen { public int Left, Top, Right, WorkTop; public float Dpi; }

    private static Screen FindScreen(int index)
    {
        nint chosen = 0;
        var i = 0;
        if (index > 0)
        {
            MonitorEnum callback = (monitor, _, _, _) => { if (++i == index) chosen = monitor; return true; };
            EnumDisplayMonitors(0, 0, callback, 0);
            GC.KeepAlive(callback);
        }
        if (chosen == 0) chosen = MonitorFromPoint(default, 1);
        var info = new MonitorInfo { Size = sizeof(MonitorInfo) };
        GetMonitorInfoW(chosen, &info);
        var dpi = GetDpiForMonitor(chosen, 0, out var x, out _) == 0 ? x / 96f : 1;
        return new Screen { Left = info.Left, Top = info.Top, Right = info.Right, WorkTop = info.WorkTop, Dpi = dpi };
    }

    // ---- Win32 ----

    private delegate nint WndProc(nint hwnd, uint msg, nint w, nint l);
    private delegate bool MonitorEnum(nint monitor, nint dc, nint rect, nint data);

    private struct WndClassEx { public int Size, Style; public nint Proc; public int ClassExtra, WindowExtra; public nint Instance, Icon, Cursor, Background; public char* MenuName, ClassName; public nint SmallIcon; }
    private struct Point { public int X, Y; }
    private struct Msg { public nint Hwnd; public uint Message; public nint W, L; public uint Time; public Point Point; public uint Private; }
    private struct Blend { public byte Op, Flags, Alpha, Format; }
    private struct BitmapInfo { public int Size, Width, Height; public short Planes, Bits; public int Compression, ImageSize, X, Y, Used, Important, Color; }
    private struct MonitorInfo { public int Size, Left, Top, Right, Bottom, WorkLeft, WorkTop, WorkRight, WorkBottom, Flags; }

    [DllImport("kernel32", CharSet = CharSet.Unicode)] private static extern nint GetModuleHandleW(string? name);
    [DllImport("user32", SetLastError = true)] private static extern ushort RegisterClassExW(WndClassEx* wc);
    [DllImport("user32", CharSet = CharSet.Unicode)] private static extern bool UnregisterClassW(string name, nint instance);
    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)] private static extern nint CreateWindowExW(uint ex, string cls, string title, uint style, int x, int y, int w, int h, nint parent, nint menu, nint instance, nint param);
    [DllImport("user32")] private static extern nint DefWindowProcW(nint hwnd, uint msg, nint w, nint l);
    [DllImport("user32")] private static extern bool DestroyWindow(nint hwnd);
    [DllImport("user32")] private static extern bool ShowWindow(nint hwnd, int cmd);
    [DllImport("user32")] private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int w, int h, uint flags);
    [DllImport("user32")] private static extern bool PeekMessageW(Msg* msg, nint hwnd, uint min, uint max, uint remove);
    [DllImport("user32")] private static extern bool TranslateMessage(Msg* msg);
    [DllImport("user32")] private static extern nint DispatchMessageW(Msg* msg);
    [DllImport("user32")] private static extern uint MsgWaitForMultipleObjects(uint count, nint* handles, bool all, uint ms, uint mask);
    [DllImport("user32")] private static extern bool UpdateLayeredWindow(nint hwnd, nint dst, Point* pos, Point* size, nint src, Point* origin, uint key, Blend* blend, uint flags);
    [DllImport("user32")] private static extern nint SetThreadDpiAwarenessContext(nint context);
    [DllImport("user32")] private static extern nint MonitorFromPoint(Point point, uint flags);
    [DllImport("user32")] private static extern bool GetMonitorInfoW(nint monitor, MonitorInfo* info);
    [DllImport("user32")] private static extern bool EnumDisplayMonitors(nint dc, nint clip, MonitorEnum callback, nint data);
    [DllImport("user32")] private static extern bool GetCursorPos(Point* point);
    [DllImport("user32")] private static extern short GetAsyncKeyState(int key);
    [DllImport("user32")] private static extern nint GetWindowLongPtrW(nint hwnd, int index);
    [DllImport("user32")] private static extern nint SetWindowLongPtrW(nint hwnd, int index, nint value);
    [DllImport("user32")] private static extern nint LoadCursorW(nint instance, nint name);
    [DllImport("user32")] private static extern nint SetCursor(nint cursor);
    [DllImport("user32")] private static extern nint SetCapture(nint hwnd);
    [DllImport("user32")] private static extern bool ReleaseCapture();
    [DllImport("user32")] private static extern void keybd_event(byte key, byte scan, uint flags, nint extra);
    [DllImport("dwmapi")] private static extern int DwmFlush();
    [DllImport("shcore")] private static extern int GetDpiForMonitor(nint monitor, int type, out uint x, out uint y);
    [DllImport("shell32")] private static extern int SHQueryUserNotificationState(out int state);
    [DllImport("shlwapi")] private static extern nint SHCreateMemStream(byte* data, uint size);
    [DllImport("gdi32")] private static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32")] private static extern nint CreateDIBSection(nint dc, BitmapInfo* info, uint usage, void** bits, nint section, uint offset);
    [DllImport("gdi32")] private static extern nint SelectObject(nint dc, nint obj);
    [DllImport("gdi32")] private static extern bool DeleteObject(nint obj);
    [DllImport("gdi32")] private static extern bool DeleteDC(nint dc);
}
