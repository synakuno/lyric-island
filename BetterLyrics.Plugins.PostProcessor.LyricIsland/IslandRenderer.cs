using System.Globalization;
using static LyricIsland.Gdip;

namespace LyricIsland;

/// <summary>Lo que hay que mostrar en un instante.</summary>
public sealed record Content(string Main, string Above, string Below, string Below2, Line? Line, bool Japanese, Voice? Voice, string VoiceName)
{
    /// <summary>Segunda voz que suena a la vez: va debajo, más pequeña.</summary>
    public Content? Behind { get; init; }
    /// <summary>Romaji repartido entre las sílabas, para dibujarlo sobre ellas (o debajo).</summary>
    public List<RomajiPiece>? Reading { get; init; }
    public bool ReadingAbove { get; init; }
}

public enum Hit 
{
    None, Body, Previous, Play, Next, Bar, More,
    Romaji, Translation, Lift, Glow, Notch, Pill, HidePaused, SizeDown, SizeUp, SyncDown, SyncUp, Done, Voices, HideUnsung, Search,
    Mini, Backdrop, Silence, Fold, App, ScopeSong, ScopeAll, ApplyOffset, Update
}

/// <summary>Estado de la isla abierta.</summary>
public readonly record struct Panel(bool Open, bool Settings, string Title, string Artist, double Position, double Duration, Hit Hover, bool Pressed)
{
    /// <summary>Recogida en una pestaña junto al borde.</summary>
    public bool Folded { get; init; }
    /// <summary>Aplicación que está delante, y si está en la lista. Vacío si la lista no se usa.</summary>
    public string App { get; init; } = "";
    public bool AppListed { get; init; }
    /// <summary>El desfase que se cambia es el de la canción, no el general.</summary>
    public bool SongScope { get; init; }
    public double SongOffset { get; init; }
    /// <summary>Se está corrigiendo el desfase de serie de Apple Music.</summary>
    public bool AutoOffset { get; init; }
    /// <summary>Versión nueva que se puede descargar, o vacío.</summary>
    public string Update { get; init; } = "";
}

/// <summary>Dibuja la isla en un búfer BGRA premultiplicado. No depende de ninguna ventana.</summary>
public sealed unsafe class IslandRenderer : IDisposable
{
    private const float BehindGap = 5, BehindZoom = 0.72f;
    private static readonly (float Main, float Sub, float MainRow, float SubRow) Front = (MainSize, SubSize, MainRow, SubRow), Back = (16.5f, 12, 23, 17);
    private const float MainSize = 23, SubSize = 14, MainRow = 32, SubRow = 20, PadX = 22, PadY = 11, Gap = 18, Bars = 20;
    // Isla abierta
    private const float OpenWidth = 430, OpenCover = 68, OpenTop = 16, OpenHeader = 150, OpenPad = 24, SettingsRow = 36;
    private static float SettingsHeader(Panel p) => OpenTop + OpenCover + 8 + SettingsRow * (7 + (p.AutoOffset ? 1 : 0) + (HasUpdate(p) ? 1 : 0));
    private static bool HasUpdate(Panel p) => !string.IsNullOrEmpty(p.Update);
    // Recogida
    private const float FoldWidth = 92, FoldHeight = 13;
    private static readonly string[] JapaneseFonts = ["Hiragino Sans", "Yu Gothic UI", "Yu Gothic", "Meiryo UI", "Meiryo", "Noto Sans CJK JP", "MS UI Gothic"];
    private static readonly string[] ChineseFonts = ["Microsoft YaHei UI", "Microsoft YaHei", "Noto Sans CJK SC"];
    private static readonly string[] KoreanFonts = ["Malgun Gothic", "Noto Sans CJK KR"];
    private static readonly string[] LatinFonts = ["SF Pro Display", "SF Pro Text", "Segoe UI", "Inter", "Arial"];

    private readonly nint _token, _format, _measureBitmap, _measure;
    private readonly Dictionary<string, nint> _families = [];
    private readonly Dictionary<(nint, int, int), Face> _fonts = [];
    private nint _cover, _scaledCover;
    private int _scaledSize;
    private uint _accent = 0xFFE8E8E8;

    private Block? _current, _previous;
    private Content? _content;
    // La segunda voz entra y sale por su cuenta, sin volver a animar la principal.
    private Block? _behind, _behindPrevious;
    private Content? _behindContent;
    private double _behindChangedAt;
    private float _behindHeight, _behindSpeed;
    private Options? _options;
    private float _dpi;
    private double _changedAt, _lastFrame;
    private float _width, _height, _widthSpeed, _heightSpeed, _open, _openSpeed, _page, _fold, _foldSpeed;
    private Panel _panel;
    private readonly List<(Hit Hit, RectF Area)> _targets = [];
    private readonly Backdrop _backdrop = new();
    private readonly float[] _barColor = [232, 232, 232];
    private readonly float[] _glow = new float[Enum.GetValues<Hit>().Length];

    /// <summary>Tamaño que necesita el siguiente fotograma, en píxeles.</summary>
    public int Width { get; private set; }
    public int Height { get; private set; }

    public IslandRenderer()
    {
        var input = new StartupInput { Version = 1 };
        Check(GdiplusStartup(out _token, &input, 0));
        Check(GdipStringFormatGetGenericTypographic(out var generic));
        Check(GdipCloneStringFormat(generic, out _format));
        GdipSetStringFormatFlags(_format, 0x800 | 0x1000 | 0x4000); // medir espacios finales, sin salto de línea, sin recorte
        Check(GdipCreateBitmapFromScan0(8, 8, 0, 0xE200B, null, out _measureBitmap));
        Check(GdipGetImageGraphicsContext(_measureBitmap, out _measure));
        Prepare(_measure);
    }

    private static void Check(int status)
    {
        if (status != 0) throw new InvalidOperationException($"GDI+ returned code {status}.");
    }

    private static void Prepare(nint g)
    {
        GdipSetSmoothingMode(g, 4);
        GdipSetPixelOffsetMode(g, 4);
        GdipSetInterpolationMode(g, 7);
        GdipSetTextRenderingHint(g, 4);
    }

    /// <summary>Qué hay bajo el puntero, en coordenadas de la ventana.</summary>
    public Hit HitTest(float x, float y)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height) return Hit.None;
        if (_open > 0.6f)
            foreach (var (hit, a) in _targets)
                if (x >= a.X && x < a.X + a.W && y >= a.Y && y < a.Y + a.H) return hit;
        return Hit.Body;
    }

    /// <summary>Fracción de la barra de progreso correspondiente a <paramref name="x"/>.</summary>
    public double BarFraction(float x)
    {
        foreach (var (hit, a) in _targets) if (hit == Hit.Bar) return Math.Clamp((x - a.X) / a.W, 0, 1);
        return 0;
    }

    public void SetCover(nint bitmap)
    {
        if (bitmap != 0)
        {
            // Copia mediana: la carátula cambia de tamaño en cada fotograma mientras la isla se abre.
            var original = bitmap;
            bitmap = Scale(original, 256);
            GdipDisposeImage(original);
        }
        if (_cover != 0) GdipDisposeImage(_cover);
        if (_scaledCover != 0) GdipDisposeImage(_scaledCover);
        (_cover, _scaledCover, _scaledSize) = (bitmap, 0, 0);
        _accent = 0xFFE8E8E8;
        if (bitmap != 0) _accent = Accent(Scale(_cover, 24));
        _backdrop.Set(bitmap == 0 ? 0 : Scale(_cover, Backdrop.Size));
    }

    // Color más vivo de la carátula, aclarado para que se lea sobre negro.
    private static uint Accent(nint small)
    {
        double best = -1; uint pick = 0xFFE8E8E8;
        for (var y = 1; y < 24; y += 2)
            for (var x = 1; x < 24; x += 2)
            {
                if (GdipBitmapGetPixel(small, x, y, out var c) != 0) continue;
                int r = (int)(c >> 16 & 255), g = (int)(c >> 8 & 255), b = (int)(c & 255), max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
                var score = (max - min) * (0.4 + max / 255.0);
                if (score <= best) continue;
                best = score; pick = c;
            }
        GdipDisposeImage(small);
        if (best < 40) return 0xFFE8E8E8;
        double R = pick >> 16 & 255, G = pick >> 8 & 255, B = pick & 255, k = 255 / Math.Max(R, Math.Max(G, B));
        uint Mix(double v) => (uint)Math.Min(255, v * k * 0.82 + 46);
        return 0xFF000000 | Mix(R) << 16 | Mix(G) << 8 | Mix(B);
    }

    private static nint Scale(nint image, int size)
    {
        GdipGetImageWidth(image, out var w); GdipGetImageHeight(image, out var h);
        var side = Math.Min(w, h);
        GdipCreateBitmapFromScan0(size, size, 0, 0xE200B, null, out var result);
        GdipGetImageGraphicsContext(result, out var g);
        Prepare(g);
        // Un píxel de más por lado evita el borde semitransparente del reescalado.
        GdipDrawImageRectRect(g, image, -1, -1, size + 2, size + 2, (w - side) / 2f, (h - side) / 2f, side, side, 2, 0, 0, 0);
        GdipDeleteGraphics(g);
        return result;
    }

    // ---- Texto ----

    private readonly record struct Face(nint Font, nint Family, int Style, float Size);

    /// <summary>Trozo que se mueve en bloque: un carácter japonés o una sílaba latina.</summary>
    private sealed class Glyph { public nint Path; public float X, Width; public double Start, End; public int Syllable; }

    /// <summary>Resplandor ya desenfocado de una sílaba larga.</summary>
    private sealed class Halo { public byte[] Mask = []; public int W, H, Pad; public float X; public double Start, End; }

    private sealed class Row { public string Text = ""; public nint Font; public float Width, Height, TextHeight; public bool IsMain; public List<Glyph>? Reading; public string Name = ""; public nint NameFont; public float NameWidth, NameHeight; }
    private sealed class Block { public List<Row> Rows = []; public float Width, Height; public Line? Line; public Voice? Voice; public float[] Edges = []; public List<Glyph> Glyphs = []; public List<Halo> Halos = [];
        public void Free() { foreach (var g in Glyphs) GdipDeletePath(g.Path); foreach (var r in Rows) if (r.Reading != null) foreach (var g in r.Reading) GdipDeletePath(g.Path); Glyphs = []; Rows = []; } }

    private nint Family(params string[][] lists)
    {
        foreach (var name in lists.SelectMany(l => l))
        {
            if (name == "") continue;
            if (!_families.TryGetValue(name, out var f))
            {
                if (GdipCreateFontFamilyFromName(name, 0, out f) != 0) f = 0;
                _families[name] = f;
            }
            if (f != 0) return f;
        }
        return 0;
    }

    private Face Font(string text, float size, Options o, bool japanese, bool main)
    {
        var hangul = text.Any(c => c is >= '\uac00' and <= '\ud7a3');
        var kana = text.Any(c => c is >= '\u3040' and <= '\u30ff');
        var han = text.Any(c => c is >= '\u2e80' and <= '\u9fff' or >= '\uf900' and <= '\ufaff' or >= '\uff00' and <= '\uffef');
        var family = hangul ? Family(KoreanFonts, LatinFonts)
            : kana || han && japanese ? Family([o.JapaneseFont], main && o.Bold ? [] : ["Yu Gothic UI Semibold"], JapaneseFonts, LatinFonts)
            : han ? Family(ChineseFonts, JapaneseFonts, LatinFonts)
            : Family([o.LatinFont], main && o.Bold ? [] : ["Segoe UI Semibold", "Inter SemiBold"], LatinFonts);
        var style = main && o.Bold ? 1 : 0;
        var key = (family, (int)MathF.Round(size * 4), style);
        if (_fonts.TryGetValue(key, out var face)) return face;
        // Hay familias a las que les falta la normal o la negrita: se prueba la otra.
        if (GdipCreateFont(family, key.Item2 / 4f, style, 2, out var font) != 0)
        {
            style = 1 - style;
            if (GdipCreateFont(family, key.Item2 / 4f, style, 2, out font) != 0) font = 0;
        }
        return _fonts[key] = new Face(font, family, style, key.Item2 / 4f);
    }

    private (float W, float H) Measure(string text, nint font)
    {
        var layout = new RectF { W = 100000, H = 1000 };
        GdipMeasureString(_measure, text, text.Length, font, &layout, _format, out var box, out _, out _);
        return (box.W, box.H);
    }

    private Block Layout(Content c, Options o, float px, (float Main, float Sub, float MainRow, float SubRow) size)
    {
        var block = new Block { Line = c.Line, Voice = c.Voice };
        var name = c.VoiceName;
        var available = o.MaxWidth * px - Chrome(o, px, 3);
        void Add(string text, bool main)
        {
            if (text == "") return;
            var (points, row) = main ? (size.Main, size.MainRow) : (size.Sub, size.SubRow);
            if (main && c is { Line: not null, Reading.Count: > 0 })
            {
                AddWithReading(text);
                return;
            }
            var face = Font(text, points * px, o, c.Japanese, main);
            var (w, h) = Measure(text, face.Font);
            if (w > available)
            {
                face = Font(text, points * px * Math.Max(0.75f, available / w * 0.99f), o, c.Japanese, main);
                (w, h) = Measure(text, face.Font);
            }
            var line = new Row { Text = text, Font = face.Font, Width = w, TextHeight = h, Height = row * px, IsMain = main };
            block.Rows.Add(line);
            // El nombre va delante de la primera línea pequeña: no hace falta que la isla crezca.
            if (!main && name != "")
            {
                var tag = Font(name, points * px, o, c.Japanese, false);
                var (nw, nh) = Measure(name, tag.Font);
                if (w + nw + 10 * px <= available)
                {
                    (line.Name, line.NameFont, line.NameWidth, line.NameHeight) = (name, tag.Font, nw + 10 * px, nh);
                    line.Width += line.NameWidth;
                }
                name = "";
            }
            if (main && c.Line != null)
            {
                var edges = new float[c.Line.Syllables.Count + 1];
                var prefix = "";
                for (var i = 0; i < c.Line.Syllables.Count; i++)
                {
                    prefix += c.Line.Syllables[i].Text;
                    edges[i + 1] = i == c.Line.Syllables.Count - 1 ? w : Math.Min(w, Measure(prefix, face.Font).W);
                }
                block.Edges = edges;
                BuildGlyphs(block, c.Line, face, h, o, px, at => at >= text.Length ? w : Math.Min(w, Measure(text[..at], face.Font).W), []);
            }
        }

        // La línea con su romaji: donde una lectura es más ancha que sus caracteres, se abre hueco después de ellos.
        void AddWithReading(string text)
        {
            var pieces = c.Reading!;
            Face face = default, small = default;
            float w = 0, h = 0, smallHeight = 0, total = 0;
            var lefts = new float[pieces.Count];
            var widths = new float[pieces.Count];
            var gaps = new List<(int At, float Room)>();
            foreach (var zoom in (float[])[1, 0.92f, 0.84f, 0.76f])
            {
                face = Font(text, size.Main * px * zoom, o, c.Japanese, true);
                small = Font("a", size.Sub * px * zoom, o, false, false);
                (w, h) = Measure(text, face.Font);
                gaps.Clear();
                // Cada lectura va centrada sobre sus caracteres; el hueco solo se abre por lo que falte después de arrimarla.
                float room = 0, free = 0, drift = 0.3f * size.Sub * px * zoom;
                for (var i = 0; i < pieces.Count; i++)
                {
                    var p = pieces[i];
                    var from = p.From == 0 ? 0 : Measure(text[..Math.Min(p.From, text.Length)], face.Font).W;
                    var wide = Measure(text[..Math.Min(p.To, text.Length)].TrimEnd(), face.Font).W - from;
                    (widths[i], smallHeight) = Measure(p.Text, small.Font);
                    var ideal = from + (wide - widths[i]) / 2;
                    var missing = i == 0 ? 0 : free - (ideal + room + drift);
                    if (missing > 0.5f)
                    {
                        gaps.Add((p.From, missing));
                        room += missing;
                    }
                    lefts[i] = Math.Max(ideal + room, free);
                    free = lefts[i] + widths[i] + (p.Joined ? 0 : 0.3f * size.Sub * px * zoom);
                }
                total = Math.Max(w + room, lefts[^1] + widths[^1]);
                if (total <= available) break;
            }
            float At(int place) => Math.Min(w, place == 0 ? 0 : Measure(text[..Math.Min(place, text.Length)], face.Font).W) + gaps.Where(g => g.At <= place).Sum(g => g.Room);

            var main = new Row { Text = text, Font = face.Font, Width = total, TextHeight = h, Height = size.MainRow * px, IsMain = true };
            var reading = new Row { Width = total, TextHeight = smallHeight, Height = size.SubRow * px, Reading = [] };
            for (var i = 0; i < pieces.Count; i++)
            {
                GdipCreatePath(1, out var path);
                var layout = new RectF { W = 100000, H = smallHeight * 2 };
                GdipAddPathString(path, pieces[i].Text, pieces[i].Text.Length, small.Family, small.Style, small.Size, &layout, _format);
                reading.Reading.Add(new Glyph { Path = path, X = lefts[i], Width = widths[i], Start = pieces[i].Start, End = pieces[i].End });
            }
            block.Rows.AddRange(c.ReadingAbove ? [reading, main] : [main, reading]);

            var edges = new float[c.Line!.Syllables.Count + 1];
            var done = 0;
            for (var i = 0; i < c.Line.Syllables.Count; i++) edges[i + 1] = At(done += c.Line.Syllables[i].Text.Length);
            block.Edges = edges;
            BuildGlyphs(block, c.Line, face, h, o, px, At, gaps.Select(g => g.At).ToList());
        }
        Add(c.Above, false);
        Add(c.Main, true);
        Add(c.Below, false);
        Add(c.Below2, false);
        if (name != "" && c.Reading != null)
        {
            // No hay traducción a la que acompañar: el nombre lleva su propia fila.
            var tag = Font(name, size.Sub * px, o, c.Japanese, false);
            var (nw, nh) = Measure(name, tag.Font);
            block.Rows.Add(new Row { Name = name, NameFont = tag.Font, NameWidth = nw, NameHeight = nh, Width = nw, Font = tag.Font, TextHeight = nh, Height = size.SubRow * px });
        }
        block.Width = Math.Min(available, block.Rows.Count == 0 ? 0 : block.Rows.Max(r => r.Width));
        if (c.Voice != null) block.Width = Math.Max(block.Width, Math.Min(available, 250 * px)); // sitio para que se note el lado
        block.Height = block.Rows.Sum(r => r.Height);
        return block;
    }

    private static bool IsWide(char c) => c is >= '\u2e80' and <= '\u9fff' or >= '\uac00' and <= '\ud7a3' or >= '\uf900' and <= '\ufaff' or >= '\uff00' and <= '\uffef';

    /// <param name="at">Posición horizontal de cada carácter de la línea.</param>
    /// <param name="gaps">Caracteres delante de los que hay un hueco para el romaji.</param>
    private void BuildGlyphs(Block block, Line line, Face face, float height, Options o, float px, Func<int, float> at, List<int> gaps)
    {
        var begin = 0;
        for (var i = 0; i < line.Syllables.Count; i++)
        {
            var s = line.Syllables[i];
            float x = block.Edges[i], width = block.Edges[i + 1] - x;
            var first = block.Glyphs.Count;
            // El japonés se mueve carácter a carácter; el alfabeto latino, por sílabas para no romper el espaciado.
            if (s.Text.Any(IsWide))
            {
                var parts = StringInfo.GetTextElementEnumerator(s.Text);
                while (parts.MoveNext())
                {
                    var part = parts.GetTextElement();
                    Add(part, begin + parts.ElementIndex);
                }
            }
            else
            {
                var from = 0;
                foreach (var cut in gaps.Where(g => g > begin && g < begin + s.Text.Length).Append(begin + s.Text.Length).ToList())
                {
                    Add(s.Text[from..(cut - begin)], begin + from);
                    from = cut - begin;
                }
            }
            begin += s.Text.Length;

            void Add(string part, int place)
            {
                var from = at(place);
                AddGlyph(part, from, Math.Max(0, at(place + part.Length) - from), s.Start + (s.End - s.Start) * Math.Clamp((from - x) / Math.Max(1, width), 0, 1));
            }

            if (o.Glow && s.End - s.Start >= o.GlowMs && s.Text.Trim() != "")
                block.Halos.Add(BuildHalo(block.Glyphs[first..], x, width, height, s, px));

            void AddGlyph(string text, float gx, float gw, double start)
            {
                GdipCreatePath(1, out var path);
                var layout = new RectF { W = 100000, H = height * 2 };
                GdipAddPathString(path, text, text.Length, face.Family, face.Style, face.Size, &layout, _format);
                block.Glyphs.Add(new Glyph { Path = path, X = gx, Width = gw, Start = start, End = s.End, Syllable = i });
            }
        }
    }

    private static Halo BuildHalo(List<Glyph> glyphs, float x, float width, float height, Syllable s, float px)
    {
        int radius = Math.Max(1, (int)MathF.Round(2.6f * px)), pad = radius * 3 + 2;
        int w = (int)MathF.Ceiling(width) + pad * 2, h = (int)MathF.Ceiling(height) + pad * 2;
        var pixels = new uint[w * h];
        fixed (uint* p = pixels)
        {
            GdipCreateBitmapFromScan0(w, h, w * 4, 0xE200B, p, out var bitmap);
            GdipGetImageGraphicsContext(bitmap, out var g);
            Prepare(g);
            GdipCreateSolidFill(0xFFFFFFFF, out var white);
            foreach (var glyph in glyphs)
            {
                GdipResetWorldTransform(g);
                GdipTranslateWorldTransform(g, pad + glyph.X - x, pad, 0);
                GdipFillPath(g, white, glyph.Path);
            }
            GdipFlush(g, 1);
            GdipDeleteBrush(white);
            GdipDeleteGraphics(g);
            GdipDisposeImage(bitmap);
        }
        var mask = new byte[w * h];
        for (var i = 0; i < mask.Length; i++) mask[i] = (byte)(pixels[i] >> 24);
        // Tres desenfoques de caja seguidos equivalen casi a uno gaussiano.
        var temp = new byte[w * h];
        for (var pass = 0; pass < 3; pass++)
        {
            Box(mask, temp, w, h, 1, w, radius);
            Box(temp, mask, h, w, w, 1, radius);
        }
        return new Halo { Mask = mask, W = w, H = h, Pad = pad, X = x, Start = s.Start, End = s.End };
    }

    private static void Box(byte[] from, byte[] to, int length, int count, int step, int next, int r)
    {
        for (var j = 0; j < count; j++)
        {
            int start = j * next, sum = 0;
            for (var i = 0; i < Math.Min(r, length); i++) sum += from[start + i * step];
            for (var i = 0; i < length; i++)
            {
                if (i + r < length) sum += from[start + (i + r) * step];
                if (i - r - 1 >= 0) sum -= from[start + (i - r - 1) * step];
                to[start + i * step] = (byte)(sum / (2 * r + 1));
            }
        }
    }

    private static float Smooth(double v)
    {
        v = Math.Clamp(v, 0, 1);
        return (float)(v * v * (3 - 2 * v));
    }

    /// <summary>Intensidad de una nota larga: crece mientras se sostiene y se apaga después.</summary>
    private static float Hold(double t, double start, double end) =>
        t < end ? Smooth((t - start) / ((end - start) * 0.6)) : 1 - Smooth((t - end) / 600);

    private static float CoverSize(int rows, Options o) => o.Mini ? 26 : rows >= 3 ? 52 : rows == 2 ? 42 : 34;
    private static float PadTop(Options o) => o.Mini ? 5 : PadY;
    private float Chrome(Options o, float px, int rows) =>
        (PadX * 2 + Bars + Gap + (o.CoverHidden || _cover == 0 ? 0 : CoverSize(rows, o) + Gap)) * px;

    private static float Progress(Block b, double t)
    {
        var line = b.Line!;
        float x = 0;
        for (var i = 0; i < line.Syllables.Count; i++)
        {
            var s = line.Syllables[i];
            if (t < s.Start) break;
            var f = s.End <= s.Start ? 1 : Math.Clamp((t - s.Start) / (s.End - s.Start), 0, 1);
            x = b.Edges[i] + (b.Edges[i + 1] - b.Edges[i]) * (float)f;
        }
        return x;
    }

    // ---- Fotograma ----

    /// <summary>Avanza las animaciones y calcula el tamaño. Llamar antes de <see cref="Draw"/>.</summary>
    public void Update(Content content, Panel panel, Options o, float dpi, double now)
    {
        var px = dpi * o.Scale;
        var behind = content.Behind;
        content = content with { Behind = null };
        var changed = _options != null && (o != _options || dpi != _dpi);
        if (behind != _behindContent || !ReferenceEquals(behind?.Line, _behindContent?.Line) || changed)
        {
            _behindPrevious?.Free();
            if (changed) _behind?.Free();
            _behindPrevious = changed ? null : _behind;
            _behind = behind == null ? null : Layout(behind, o, px, Back);
            _behindContent = behind;
            if (!changed) _behindChangedAt = now;
        }
        if (content != _content || !ReferenceEquals(content.Line, _content?.Line) || o != _options || dpi != _dpi)
        {
            var restyle = _options != null && (o != _options || dpi != _dpi);
            _previous?.Free();
            if (restyle) _current?.Free();
            _previous = restyle ? null : _current;
            _current = Layout(content, o, px, Front);
            (_content, _options, _dpi) = (content, o, dpi);
            if (!restyle) _changedAt = now;
        }
        var rows = _current!.Rows.Count;
        var extra = _behind == null ? 0 : _behind.Height + BehindGap * px;
        var lyricWidth = Math.Max(_current.Width, _behind?.Width ?? 0);
        var width = Math.Max(lyricWidth, 90 * px) + Chrome(o, px, rows);
        var height = Math.Max(_current.Height + extra + PadTop(o) * 2 * px, (CoverSize(rows, o) + PadTop(o) * 1.6f) * px);
        _panel = panel;
        if (panel.Open)
        {
            var lyric = content.Line != null;
            width = Math.Max(OpenWidth * px, lyric ? lyricWidth + OpenPad * 2 * px : 0);
            height = ((panel.Settings ? SettingsHeader(panel) : OpenHeader) + (lyric ? 0 : 8)) * px + (lyric ? _current.Height + extra + 24 * px : 0);
        }
        if (panel.Folded) (width, height) = (FoldWidth * px, (FoldHeight + (panel.Hover == Hit.None ? 0 : 4)) * px);
        var dt = Math.Clamp(now - _lastFrame, 0, 0.1);
        _lastFrame = now;
        Spring(ref _fold, ref _foldSpeed, panel.Folded ? 1 : 0, dt, 0.002f);
        _backdrop.Advance(dt);
        Spring(ref _open, ref _openSpeed, panel.Open ? 1 : 0, dt, 0.002f);
        _page += ((panel.Settings ? 1 : 0) - _page) * (float)(1 - Math.Exp(-dt * 16));
        for (var i = 0; i < _glow.Length; i++)
            _glow[i] += ((panel.Open && (int)panel.Hover == i ? panel.Pressed ? 1.7f : 1 : 0) - _glow[i]) * (float)(1 - Math.Exp(-dt * 18));
        var bars = content.Voice != null ? VoiceColor(content.Voice) : _accent;
        for (var i = 0; i < 3; i++) _barColor[i] += ((bars >> 16 - i * 8 & 255) - _barColor[i]) * (float)(1 - Math.Exp(-dt * 10));
        if (_width == 0) (_width, _height) = (width, height);
        Spring(ref _width, ref _widthSpeed, width, dt);
        Spring(ref _height, ref _heightSpeed, height, dt);
        Spring(ref _behindHeight, ref _behindSpeed, extra, dt);
        // Siempre par para que el centro no baile medio píxel.
        Width = ((int)MathF.Ceiling(_width) + (o.Notch ? (int)(28 * px) : 0) + 1) & ~1;
        Height = (int)MathF.Ceiling(_height);
    }

    private static void Spring(ref float value, ref float speed, float target, double dt, float rest = 0.3f)
    {
        for (var left = dt; left > 0; left -= 0.004)
        {
            var step = (float)Math.Min(left, 0.004);
            speed += ((target - value) * 210 - speed * 25) * step;
            value += speed * step;
        }
        if (Math.Abs(target - value) < rest && Math.Abs(speed) < rest * 7) (value, speed) = (target, 0);
    }

    public void Draw(void* bits, int stride, double position, bool playing, double now)
    {
        var o = _options!;
        var px = _dpi * o.Scale;
        Check(GdipCreateBitmapFromScan0(Width, Height, stride, 0xE200B, bits, out var bitmap));
        Check(GdipGetImageGraphicsContext(bitmap, out var g));
        try
        {
            Prepare(g);
            GdipGraphicsClear(g, 0);
            float w = Width, h = Height, flare = o.Notch ? Math.Min(14 * px, h * 0.6f) : 0;
            GdipCreatePath(0, out var path);
            Shape(path, w, h, flare, Math.Min(h / 2, 40 * px));
            Fill(g, path, (uint)o.BackgroundAlpha << 24);
            GdipDeletePath(path);
            if (o.CoverBackdrop)
            {
                GdipFlush(g, 1);
                _backdrop.Paint((byte*)bits, stride, Width, Height);
            }
            var seen = 1 - Smooth(_fold * 1.5f);
            if (_fold > 0.02f)
            {
                float gw = 34 * px, gh = 3.6f * px;
                GdipCreatePath(1, out var grip);
                RoundRect(grip, (w - gw) / 2, h - gh - 4.5f * px, gw, gh, gh / 2 - 0.01f);
                Fill(g, grip, (uint)(255 * Smooth(_fold * 1.6f - 0.6f) * 0.9f) << 24 | BarColor());
                GdipDeletePath(grip);
            }

            var rows = _current!.Rows.Count;
            var open = Math.Clamp(_open, 0, 1);
            float left = flare + PadX * px, right = w - flare - PadX * px, cover = CoverSize(rows, o) * px;
            var hasCover = _cover != 0 && !o.CoverHidden;
            var barsLeft = !(hasCover && o.CoverLeft);

            // Todo se transforma entre las dos posiciones, en vez de cambiar de golpe.
            float inner = flare + OpenPad * px, outer = w - flare - OpenPad * px;
            var size = Mix(cover, OpenCover * px, open);
            var coverY = Mix((h - cover) / 2, OpenTop * px, open);
            var coverX = o.CoverLeft ? Mix(left, inner, open) : Mix(right - cover, outer - OpenCover * px, open);
            var barsX = barsLeft ? Mix(left, inner, open) : Mix(right - Bars * px, outer - Bars * px, open);
            if (seen > 0.01f) DrawBars(g, barsX, Mix(h / 2, (OpenTop + OpenCover / 2) * px, open), px, playing, now, seen);
            if (barsLeft) left += (Bars + Gap) * px; else right -= (Bars + Gap) * px;
            if (hasCover)
            {
                // Al recogerla, la carátula encoge hasta desaparecer.
                var shrunk = size * seen;
                if (shrunk > 4) DrawCover(g, coverX + (size - shrunk) / 2, coverY + (size - shrunk) / 2, shrunk, px * Mix(1, 1.25f, open) * seen);
                if (o.CoverLeft) left += cover + Gap * px; else right -= cover + Gap * px;
            }

            _targets.Clear();
            var detail = Smooth((open - 0.45) / 0.55);
            if (detail > 0)
            {
                var textLeft = inner + (barsLeft ? Bars + 14 : hasCover ? OpenCover + 16 : 0) * px;
                var textRight = outer - (barsLeft ? hasCover ? OpenCover + 14 : 0 : Bars + 14) * px;
                DrawPanel(g, inner, outer, textLeft, textRight, h, detail, px, playing);
            }

            // Al abrirse, la letra baja de la franja central a la parte inferior.
            left = Mix(left, inner, open); right = Mix(right, outer, open);
            var lyricArea = _current.Height;
            var total = _current.Height + _behindHeight;
            var lyricTop = Mix((h - total) / 2, h - total - 20 * px, open);
            var p = (float)Math.Clamp((now - _changedAt) / 0.36, 0, 1);
            var ease = 1 - MathF.Pow(1 - p, 3);
            float Shown(Block b) => seen * (b.Line == null ? 1 - Smooth(open * 2.2) : 1); // el título ya sale arriba
            GdipSetClipRect(g, left - 2 * px, 0, right - left + 4 * px, h, 0);
            if (_previous != null && p < 1) DrawBlock(g, (byte*)bits, stride, _previous, left, right, lyricTop, lyricArea, position,
                (1 - Math.Min(1, p * 2)) * Shown(_previous), -9 * px * ease, px);
            DrawBlock(g, (byte*)bits, stride, _current, left, right, lyricTop, lyricArea, position,
                (_previous == null ? 1 : Math.Clamp(p * 1.6f - 0.3f, 0, 1)) * Shown(_current), _previous == null ? 0 : 9 * px * (1 - ease), px);
            var q = (float)Math.Clamp((now - _behindChangedAt) / 0.3, 0, 1);
            var behindTop = lyricTop + _current.Height + BehindGap * px;
            if (_behindPrevious != null && q < 1)
                DrawBlock(g, (byte*)bits, stride, _behindPrevious, left, right, behindTop, _behindPrevious.Height, position, (1 - Math.Min(1, q * 2)) * 0.82f * seen, 0, px * BehindZoom);
            if (_behind != null)
                DrawBlock(g, (byte*)bits, stride, _behind, left, right, behindTop, _behind.Height, position, Math.Clamp(q * 1.6f - 0.3f, 0, 1) * 0.82f * seen, 6 * px * (1 - Smooth(q)), px * BehindZoom);
            GdipResetClip(g);
        }
        finally
        {
            GdipDeleteGraphics(g);
            GdipDisposeImage(bitmap);
        }
    }

    private static uint Blend(uint a, uint b, float k)
    {
        uint Part(int shift) => (uint)((a >> shift & 255) * (1 - k) + (b >> shift & 255) * k) << shift;
        return Part(16) | Part(8) | Part(0);
    }

    // Colores con los que se reconoce a los Vocaloid clásicos.
    private static readonly (string Name, uint Color)[] KnownVoices =
    [
        ("初音ミク", 0xFF4FD8CE), ("鏡音リン", 0xFFFFB03B), ("鏡音レン", 0xFFFFE65C), ("巡音ルカ", 0xFFFF9EB8), ("KAITO", 0xFF6C9DFF), ("MEIKO", 0xFFFF6B6B)
    ];

    private uint VoiceColor(Voice voice)
    {
        if (voice.Index < 0) return 0xFFF2F2F2;
        // Solo si el nombre es exactamente ese: "鏡音リン (Diálogo)" tiene que distinguirse de "鏡音リン".
        foreach (var (name, color) in KnownVoices) if (voice.Name == name) return color;
        if (voice.Index == 0 && _accent != 0xFFE8E8E8) return _accent;
        // Los demás giran el tono a partir del color de la carátula, para que combinen y no se confundan.
        double r = _accent >> 16 & 255, g = _accent >> 8 & 255, b = _accent & 255, max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
        var hue = d < 12 ? 200 : max == r ? 60 * ((g - b) / d) : max == g ? 60 * ((b - r) / d) + 120 : 60 * ((r - g) / d) + 240;
        hue = ((hue + voice.Index * 137.5) % 360 + 360) % 360;
        uint Channel(double offset)
        {
            var k = (offset + hue / 30) % 12;
            return (uint)(255 * (0.74 - 0.26 * Math.Max(-1, Math.Min(Math.Min(k - 3, 9 - k), 1))));
        }
        return 0xFF000000 | Channel(0) << 16 | Channel(8) << 8 | Channel(4);
    }

    private static float Mix(float a, float b, float k) => a + (b - a) * k;

    private void DrawPanel(nint g, float left, float right, float textLeft, float textRight, float h, float alpha, float px, bool playing)
    {
        var o = _options!;
        var japanese = _content!.Japanese;
        Text(_panel.Title, textLeft, textRight, (OpenTop + 10) * px, 17 * px, true, 255);
        Text(_panel.Artist, textLeft, textRight, (OpenTop + 34) * px, 13.5f * px, false, 165);
        if (!_panel.Settings && _content.Voice is { Name: not "" } singer)
        {
            var from = textLeft + Measure(_panel.Artist, Font(_panel.Artist, 13.5f * px, o, japanese, false).Font).W + 10 * px;
            if (singer.Name != _panel.Artist) Text(singer.Name, from, textRight, (OpenTop + 34) * px, 13.5f * px, false, 255, VoiceColor(singer) & 0xFFFFFF);
        }

        var full = alpha;
        alpha = full * Smooth(_page * 2 - 1);
        if (alpha > 0.01f) Settings();
        alpha = full * Smooth(1 - _page * 2);
        if (alpha <= 0.01f) return;

        // Progreso
        float barY = (OpenTop + OpenCover + 16) * px, clock = 40 * px, barLeft = left + clock, barRight = right - clock;
        var fraction = _panel.Duration <= 0 ? 0 : (float)Math.Clamp(_panel.Position / _panel.Duration, 0, 1);
        var thick = (4 + 3 * Math.Min(1, _glow[(int)Hit.Bar])) * px;
        Pill(barLeft, barY - thick / 2, barRight - barLeft, thick, 0xFFFFFF, 0.24f);
        if (fraction > 0) Pill(barLeft, barY - thick / 2, Math.Max(thick, (barRight - barLeft) * fraction), thick, 0xFFFFFF, 0.95f);
        Text(Clock(_panel.Position), left, barLeft, barY - 9 * px, 11.5f * px, false, 150);
        var remaining = "-" + Clock(Math.Max(0, _panel.Duration - _panel.Position));
        var face = Font(remaining, 11.5f * px, o, false, false);
        Text(remaining, right - Measure(remaining, face.Font).W, right + 4 * px, barY - 9 * px, 11.5f * px, false, 150);
        Target(Hit.Bar, new RectF { X = barLeft, Y = barY - 10 * px, W = barRight - barLeft, H = 20 * px });

        // Mandos
        float cy = (OpenTop + OpenCover + 48) * px, cx = (left + right) / 2;
        Button(Hit.Previous, cx - 62 * px, 17);
        Button(Hit.Play, cx, 20);
        Button(Hit.Next, cx + 62 * px, 17);
        Button(Hit.More, right - 14 * px, 14);
        Button(Hit.Fold, left + 14 * px, 14);

        void Target(Hit hit, RectF area)
        {
            if (alpha > 0.5f) _targets.Add((hit, area));
        }

        void Settings()
        {
            float row = (OpenTop + OpenCover + 14) * px, step = SettingsRow * px, gap = 8 * px;
            var x = left;
            void Chip(Hit hit, string text, bool on, float w)
            {
                float ch = 28 * px, glow = _glow[(int)hit];
                Pill(x, row, w, ch, 0xFFFFFF, on ? 0.92f - 0.1f * glow : 0.13f + 0.08f * glow);
                Center(text, x, w, row, ch, on ? 0x000000u : 0xFFFFFFu);
                Target(hit, new RectF { X = x, Y = row, W = w, H = ch });
                x += w + gap;
            }
            void Center(string text, float at, float w, float y, float h, uint color)
            {
                var (f, m) = Fit(text, w - 12 * px);
                var layout = new RectF { X = at + (w - m.W) / 2, Y = y + (h - m.H) / 2, W = 100000, H = 100 * px };
                GdipCreateSolidFill((uint)(alpha * 255) << 24 | color, out var brush);
                GdipDrawString(g, text, text.Length, f.Font, &layout, _format, brush);
                GdipDeleteBrush(brush);
            }
            // Hay idiomas con palabras largas: el texto encoge hasta que cabe.
            (Face, (float W, float H)) Fit(string text, float room)
            {
                var f = Font(text, 13 * px, o, Lang.Code == "ja", false);
                var m = Measure(text, f.Font);
                if (m.W <= room) return (f, m);
                f = Font(text, 13 * px * Math.Max(0.6f, room / m.W * 0.98f), o, Lang.Code == "ja", false);
                return (f, Measure(text, f.Font));
            }
            float four = (right - left - gap * 3) / 4, half = four * 2 + gap;
            void Stepper(string label, string value, Hit down, Hit up)
            {
                var (small, box) = Fit(label, 62 * px);
                Text(label, left, right, row + (28 * px - box.H) / 2, small.Size, false, 180);
                x = left + 66 * px;
                Chip(down, "−", false, 28 * px);
                Center(value, x - gap, 66 * px, row, 28 * px, 0xFFFFFF);
                x += 66 * px - gap;
                Chip(up, "+", false, 28 * px);
            }

            if (HasUpdate(_panel))
            {
                Chip(Hit.Update, string.Format(Lang.T("update"), _panel.Update) + " ›", true, right - left);
                row += step; x = left;
            }
            Chip(Hit.Romaji, Lang.T("romaji"), o.Romaji, four);
            Chip(Hit.Translation, Lang.T("translation"), o.Translation, four);
            Chip(Hit.Lift, Lang.T("lift"), o.Lift, four);
            Chip(Hit.Glow, Lang.T("glow"), o.Glow, four);
            row += step; x = left;
            Chip(Hit.HideUnsung, Lang.T("unsung"), o.HideUnsung, half);
            Chip(Hit.Voices, Lang.T("voices"), o.Voices, four);
            Chip(Hit.Mini, Lang.T("mini"), o.Mini, four);
            row += step; x = left;
            Chip(Hit.Backdrop, Lang.T("backdrop"), o.CoverBackdrop, half);
            Chip(Hit.Silence, Lang.T("silence"), o.HideInSilence, half);
            row += step; x = left;
            Chip(Hit.HidePaused, Lang.T("paused"), o.HidePaused, half);
            Chip(Hit.Search, Lang.T("search") + " ›", false, half);
            row += step; x = left;
            Chip(Hit.Notch, Lang.Choice("Notch"), o.Notch, _panel.App == "" ? half : four);
            Chip(Hit.Pill, Lang.Choice("Píldora"), !o.Notch, _panel.App == "" ? half : four);
            if (_panel.App != "") Chip(Hit.App, (_panel.AppListed ? "✓ " : "+ ") + _panel.App, _panel.AppListed, half);
            row += step;
            Stepper(Lang.T("size"), $"{MathF.Round(o.Scale * 100)} %", Hit.SizeDown, Hit.SizeUp);
            x = right - four;
            Chip(Hit.Done, Lang.T("done"), true, four);
            row += step;
            Stepper(Lang.T("offset"), $"{(_panel.SongScope ? _panel.SongOffset : o.OffsetMs):+0;-0;0} ms", Hit.SyncDown, Hit.SyncUp);
            x = left + half + gap;
            Chip(Hit.ScopeSong, Lang.T("scope.song"), _panel.SongScope, four);
            Chip(Hit.ScopeAll, Lang.T("scope.all"), !_panel.SongScope, four);
            if (!_panel.AutoOffset) return;
            row += step;
            var (tiny, line) = Fit(Lang.T("auto"), half);
            Text(Lang.T("auto"), left, left + half + 2 * px, row + (28 * px - line.H) / 2, tiny.Size, false, 180);
            x = left + half + gap;
            Chip(Hit.ApplyOffset, Lang.T("apply"), false, half);
        }

        void Button(Hit hit, float x, float radius)
        {
            radius *= px;
            var glow = _glow[(int)hit];
            if (glow > 0.01f) Pill(x - radius, cy - radius, radius * 2, radius * 2, 0xFFFFFF, 0.13f * glow);
            var k = (hit == Hit.Play ? 1.25f : 1) * (1 - 0.08f * Math.Max(0, glow - 1)) * px;
            GdipCreatePath(1, out var path);
            switch (hit)
            {
                case Hit.Play when playing:
                    RoundRect(path, x - 6.5f * k, cy - 8 * k, 4.6f * k, 16 * k, 1.3f * k);
                    RoundRect(path, x + 1.9f * k, cy - 8 * k, 4.6f * k, 16 * k, 1.3f * k);
                    break;
                case Hit.Play: Triangle(path, x - 5.5f * k, x + 8.5f * k, 8.5f * k); break;
                case Hit.Next: Triangle(path, x - 10 * k, x, 6.5f * k); Triangle(path, x, x + 10 * k, 6.5f * k); break;
                case Hit.Previous: Triangle(path, x + 10 * k, x, 6.5f * k); Triangle(path, x, x - 10 * k, 6.5f * k); break;
                case Hit.Fold:
                    // Flecha hacia arriba: la isla se recoge hacia el borde.
                    float[] shape = [-7, 2.6f, 0, -4.4f, 7, 2.6f, 5.4f, 4.2f, 0, -1.2f, -5.4f, 4.2f];
                    for (var i = 0; i < 10; i += 2) GdipAddPathLine(path, x + shape[i] * k, cy + shape[i + 1] * k, x + shape[i + 2] * k, cy + shape[i + 3] * k);
                    GdipClosePathFigure(path);
                    break;
                case Hit.More: for (var i = -1; i <= 1; i++) RoundRect(path, x + i * 6 * k - 1.7f * k, cy - 1.7f * k, 3.4f * k, 3.4f * k, 1.69f * k); break;
            }
            Fill(g, path, (uint)(alpha * 245) << 24 | 0xFFFFFF);
            GdipDeletePath(path);
            // Un punto en los tres puntos: hay algo nuevo en los ajustes rápidos.
            if (hit == Hit.More && HasUpdate(_panel)) Pill(x + 7 * px, cy - 9 * px, 5.5f * px, 5.5f * px, _accent & 0xFFFFFF, 1);
            Target(hit, new RectF { X = x - radius - 5 * px, Y = cy - radius, W = radius * 2 + 10 * px, H = radius * 2 });
        }

        void Triangle(nint path, float from, float to, float half)
        {
            GdipAddPathLine(path, from, cy - half, to, cy);
            GdipAddPathLine(path, to, cy, from, cy + half);
            GdipClosePathFigure(path);
        }

        void Pill(float x, float y, float pw, float ph, uint color, float strength)
        {
            GdipCreatePath(1, out var path);
            RoundRect(path, x, y, pw, ph, Math.Min(pw, ph) / 2 - 0.01f);
            Fill(g, path, (uint)(Math.Min(1, strength) * alpha * 255) << 24 | color);
            GdipDeletePath(path);
        }

        void Text(string text, float x, float limit, float y, float size, bool bold, int strength, uint color = 0xFFFFFF)
        {
            if (text == "" || limit <= x) return;
            var f = Font(text, size, o, japanese, bold);
            if (Measure(text, f.Font).W > limit - x)
            {
                while (text.Length > 1 && Measure(text + "…", f.Font).W > limit - x) text = text[..^1];
                text = text.TrimEnd() + "…";
            }
            var layout = new RectF { X = x, Y = y, W = 100000, H = size * 3 };
            GdipCreateSolidFill((uint)(alpha * strength) << 24 | color, out var brush);
            GdipDrawString(g, text, text.Length, f.Font, &layout, _format, brush);
            GdipDeleteBrush(brush);
        }
    }

    private static string Clock(double ms)
    {
        var s = (int)(Math.Max(0, ms) / 1000);
        return $"{s / 60}:{s % 60:00}";
    }

    private static void Shape(nint path, float w, float h, float flare, float r)
    {
        var d = r * 2;
        if (flare == 0)
        {
            GdipAddPathArc(path, 0, 0, d, d, 180, 90);
            GdipAddPathArc(path, w - d, 0, d, d, 270, 90);
            GdipAddPathArc(path, w - d, h - d, d, d, 0, 90);
            GdipAddPathArc(path, 0, h - d, d, d, 90, 90);
        }
        else
        {
            // Notch: esquinas superiores cóncavas que se funden con el borde de la pantalla.
            var f = flare * 2;
            GdipAddPathLine(path, 0, 0, w, 0);
            GdipAddPathArc(path, w - flare, 0, f, f, 270, -90);
            GdipAddPathArc(path, w - flare - d, h - d, d, d, 0, 90);
            GdipAddPathArc(path, flare, h - d, d, d, 90, 90);
            GdipAddPathArc(path, -flare, 0, f, f, 0, -90);
        }
        GdipClosePathFigure(path);
    }

    private static void Fill(nint g, nint path, uint color)
    {
        GdipCreateSolidFill(color, out var brush);
        GdipFillPath(g, brush, path);
        GdipDeleteBrush(brush);
    }

    private static void RoundRect(nint path, float x, float y, float w, float h, float r)
    {
        var d = r * 2;
        GdipAddPathArc(path, x, y, d, d, 180, 90);
        GdipAddPathArc(path, x + w - d, y, d, d, 270, 90);
        GdipAddPathArc(path, x + w - d, y + h - d, d, d, 0, 90);
        GdipAddPathArc(path, x, y + h - d, d, d, 90, 90);
        GdipClosePathFigure(path);
    }

    private void DrawCover(nint g, float x, float y, float size, float px)
    {
        var s = (int)MathF.Round(size);
        if (_scaledSize != s)
        {
            if (_scaledCover != 0) GdipDisposeImage(_scaledCover);
            (_scaledCover, _scaledSize) = (Scale(_cover, s), s);
        }
        x = MathF.Round(x); y = MathF.Round(y);
        if (GdipCreateTexture(_scaledCover, 3, out var brush) != 0) return;
        GdipTranslateTextureTransform(brush, x, y, 0);
        GdipCreatePath(0, out var path);
        RoundRect(path, x, y, s, s, 9 * px);
        GdipFillPath(g, brush, path);
        GdipDeletePath(path);
        GdipDeleteBrush(brush);
    }

    private uint BarColor() => (uint)_barColor[0] << 16 | (uint)_barColor[1] << 8 | (uint)_barColor[2];

    private void DrawBars(nint g, float x, float cy, float px, bool playing, double now, float alpha)
    {
        GdipCreatePath(1, out var path);
        for (var i = 0; i < 4; i++)
        {
            var level = playing ? 0.25 + 0.75 * Math.Abs(Math.Sin(now * (2.3 + i * 0.7) + i * 1.9) * Math.Cos(now * 1.1 + i)) : 0.2;
            var h = (float)(level * 20) * px;
            RoundRect(path, x + i * 5.4f * px, cy - h / 2, 3 * px, h, 1.5f * px);
        }
        Fill(g, path, (uint)(alpha * 255) << 24 | BarColor());
        GdipDeletePath(path);
    }

    private void DrawBlock(nint g, byte* bits, int stride, Block b, float left, float right, float top, float h, double t, float alpha, float dy, float px)
    {
        if (alpha <= 0) return;
        var y = top + (h - b.Height) / 2 + dy;
        var area = right - left;
        var progress = b.Line == null || b.Edges.Length == 0 ? 0 : Progress(b, t);
        var fraction = b.Line == null ? 0 : (float)Math.Clamp((t - b.Line.Start) / Math.Max(1, b.Line.End - b.Line.Start), 0, 1);
        var colors = stackalloc uint[4];
        var positions = stackalloc float[4];
        foreach (var row in b.Rows)
        {
            var side = b.Voice?.Side ?? 0;
            // Cada voz entra desde su lado.
            var x = left + (area - row.Width) * (side + 1) / 2 + Math.Abs(dy) * 1.6f * side * (dy > 0 ? 1 : 0);
            // Si ni encogida cabe, la línea se desplaza siguiendo la voz.
            if (row.Width > area + 1)
                x = left - Math.Clamp((row.IsMain || row.Reading != null ? progress : fraction * row.Width) - area / 2, 0, row.Width - area);
            var layout = new RectF { X = x, Y = y + (row.Height - row.TextHeight) / 2, W = row.Width + 50 * px, H = row.TextHeight * 1.5f };
            if (row.Name != "")
            {
                var tag = new RectF { X = x, Y = y + (row.Height - row.NameHeight) / 2, W = 100000, H = row.NameHeight * 1.5f };
                GdipCreateSolidFill(VoiceColor(b.Voice!) & 0xFFFFFF | (uint)(alpha * 255) << 24, out var ink);
                GdipDrawString(g, row.Name, row.Name.Length, row.NameFont, &tag, _format, ink);
                GdipDeleteBrush(ink);
                layout.X += row.NameWidth;
            }
            if (row.Reading != null) DrawReading(g, row.Reading, b, x, layout.Y, t, alpha, px, colors, positions);
            else if (row.IsMain && b.Line != null)
                DrawKaraoke(g, bits, stride, b, x, layout.Y, left, right, progress, t, alpha, px, colors, positions);
            else
            {
                GdipCreateSolidFill((uint)(alpha * (row.IsMain ? 255 : 178)) << 24 | 0xFFFFFF, out var brush);
                GdipDrawString(g, row.Text, row.Text.Length, row.Font, &layout, _format, brush);
                GdipDeleteBrush(brush);
            }
            y += row.Height;
        }
    }

    private void DrawKaraoke(nint g, byte* bits, int stride, Block b, float x, float y, float left, float right, float progress,
        double t, float alpha, float px, uint* colors, float* positions)
    {
        var o = _options!;
        var width = Math.Max(1, b.Edges[^1]);
        var ink = b.Voice != null && o.VoiceTint ? Blend(0xFFFFFF, VoiceColor(b.Voice), 0.7f) : 0xFFFFFF;
        uint lit = (uint)(alpha * 255) << 24 | ink, dim = Unsung(o, ink, alpha);
        colors[0] = colors[1] = lit;
        colors[2] = colors[3] = dim;
        // El borde suave entra y sale del todo al principio y al final de la línea.
        var soft = (o.HideUnsung ? 13 : 9) * px;
        var center = -soft + progress * (width + 2 * soft) / width;

        if (b.Halos.Count > 0) GdipFlush(g, 1);
        foreach (var halo in b.Halos)
        {
            var strength = Hold(t, halo.Start, halo.End) * alpha * 0.95f;
            if (strength > 0.01f) AddHalo(bits, stride, halo, x, y - (o.Lift ? 1.2f * px : 0), x + center, soft, left, right, strength);
        }

        foreach (var glyph in b.Glyphs)
        {
            var s = b.Line!.Syllables[glyph.Syllable];
            // Sube al empezar a cantarse y se queda arriba hasta que se va la línea.
            var lift = o.Lift ? Smooth((t - glyph.Start) / Math.Clamp(s.End - glyph.Start, 380, 900)) : 0;
            var rise = o.HideUnsung ? 4 : 1.1f; // al aparecer sube desde más abajo
            var dy = (o.Lift ? rise - (rise + 1.2f) * lift : 0) * px;
            var scale = o.Glow && s.End - s.Start >= o.GlowMs ? 1 + 0.06f * Hold(t, s.Start, s.End) : 1;
            float origin = x + glyph.X, middle = x + (b.Edges[glyph.Syllable] + b.Edges[glyph.Syllable + 1]) / 2, bottom = y + 24 * px;
            GdipResetWorldTransform(g);
            if (scale > 1)
            {
                GdipTranslateWorldTransform(g, middle, bottom, 0);
                GdipScaleWorldTransform(g, scale, scale, 0);
                GdipTranslateWorldTransform(g, -middle, -bottom, 0);
            }
            GdipTranslateWorldTransform(g, origin, y + dy, 0);

            // Los trozos totalmente cantados o pendientes no necesitan degradado.
            float local = center - glyph.X, extra = 4 * px;
            nint brush;
            if (local - soft >= glyph.Width + extra) GdipCreateSolidFill(lit, out brush);
            else if (local + soft <= -extra) GdipCreateSolidFill(dim, out brush);
            else
            {
                float start = Math.Min(-extra, local - soft) - 1, end = Math.Max(glyph.Width + extra, local + soft) + 1, length = end - start;
                var from = new PointF { X = start };
                var to = new PointF { X = end };
                GdipCreateLineBrush(&from, &to, lit, dim, 0, out brush);
                positions[0] = 0;
                positions[1] = (local - soft - start) / length;
                positions[2] = (local + soft - start) / length;
                positions[3] = 1;
                GdipSetLinePresetBlend(brush, colors, positions, 4);
            }
            GdipFillPath(g, brush, glyph.Path);
            GdipDeleteBrush(brush);
        }
        GdipResetWorldTransform(g);
    }

    /// <summary>Color de lo que aún no se ha cantado: invisible si aparece al cantar; si no, gris.</summary>
    private static uint Unsung(Options o, uint ink, float alpha) =>
        o.HideUnsung ? ink : o.CoverBackdrop ? (uint)(alpha * 105) << 24 | 0xFFFFFF : (uint)(alpha * 255) << 24 | 0x5E5E5E;

    // El romaji se ilumina y sube a la vez que las sílabas que lee.
    private void DrawReading(nint g, List<Glyph> pieces, Block b, float x, float y, double t, float alpha, float px, uint* colors, float* positions)
    {
        var o = _options!;
        var ink = b.Voice != null && o.VoiceTint ? Blend(0xFFFFFF, VoiceColor(b.Voice), 0.7f) : 0xFFFFFF;
        uint lit = (uint)(alpha * 214) << 24 | ink, dim = Unsung(o, ink, alpha * 0.8f);
        colors[0] = colors[1] = lit;
        colors[2] = colors[3] = dim;
        var soft = (o.HideUnsung ? 8 : 6) * px;
        foreach (var piece in pieces)
        {
            var sung = (float)Math.Clamp((t - piece.Start) / Math.Max(1, piece.End - piece.Start), 0, 1);
            var lift = o.Lift ? Smooth((t - piece.Start) / Math.Clamp(piece.End - piece.Start, 380, 900)) : 0;
            var rise = o.HideUnsung ? 2.6f : 0.8f;
            GdipResetWorldTransform(g);
            GdipTranslateWorldTransform(g, x + piece.X, y + (o.Lift ? rise - (rise + 0.8f) * lift : 0) * px, 0);
            var edge = -soft + sung * (piece.Width + 2 * soft);
            nint brush;
            if (sung >= 1) GdipCreateSolidFill(lit, out brush);
            else if (sung <= 0) GdipCreateSolidFill(dim, out brush);
            else
            {
                float start = Math.Min(-3 * px, edge - soft) - 1, end = Math.Max(piece.Width + 3 * px, edge + soft) + 1, length = end - start;
                PointF from = new() { X = start }, to = new() { X = end };
                GdipCreateLineBrush(&from, &to, lit, dim, 0, out brush);
                positions[0] = 0;
                positions[1] = (edge - soft - start) / length;
                positions[2] = (edge + soft - start) / length;
                positions[3] = 1;
                GdipSetLinePresetBlend(brush, colors, positions, 4);
            }
            GdipFillPath(g, brush, piece.Path);
            GdipDeleteBrush(brush);
        }
        GdipResetWorldTransform(g);
    }

    // Suma luz blanca directamente sobre los píxeles, solo en la parte ya cantada.
    private void AddHalo(byte* bits, int stride, Halo halo, float x, float y, float edge, float soft, float left, float right, float strength)
    {
        int ox = (int)MathF.Round(x + halo.X) - halo.Pad, oy = (int)MathF.Round(y) - halo.Pad;
        int minX = Math.Max(0, (int)left - halo.Pad), maxX = Math.Min(Width, (int)right + halo.Pad);
        for (var i = 0; i < halo.W; i++)
        {
            var px = ox + i;
            if (px < minX || px >= maxX) continue;
            var k = strength * Smooth((edge + soft * 2 - px) / (soft * 3));
            if (k <= 0) continue;
            for (var j = 0; j < halo.H; j++)
            {
                var py = oy + j;
                if (py < 0 || py >= Height) continue;
                var p = bits + py * stride + px * 4;
                if (p[3] == 0) continue;
                // En premultiplicado el color no puede pasar del alfa: así la luz nunca se sale de la isla.
                var add = (int)(halo.Mask[j * halo.W + i] * k * p[3] / 255);
                p[0] = (byte)Math.Min(p[3], p[0] + add);
                p[1] = (byte)Math.Min(p[3], p[1] + add);
                p[2] = (byte)Math.Min(p[3], p[2] + add);
            }
        }
    }

    public void Dispose()
    {
        SetCover(0);
        _current?.Free();
        _previous?.Free();
        _behind?.Free();
        _behindPrevious?.Free();
        foreach (var f in _fonts.Values) if (f.Font != 0) GdipDeleteFont(f.Font);
        foreach (var f in _families.Values) if (f != 0) GdipDeleteFontFamily(f);
        GdipDeleteStringFormat(_format);
        GdipDeleteGraphics(_measure);
        GdipDisposeImage(_measureBitmap);
        GdiplusShutdown(_token);
    }
}
