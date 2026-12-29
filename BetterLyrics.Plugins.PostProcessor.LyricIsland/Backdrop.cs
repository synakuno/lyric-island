using static LyricIsland.Gdip;

namespace LyricIsland;

/// <summary>Fondo con los colores de la carátula, desenfocados y oscurecidos para que la letra blanca siempre se lea.</summary>
internal sealed unsafe class Backdrop
{
    public const int Size = 32;
    private const float MaxLight = 78;

    private float[] _shown = new float[Size * Size * 3];
    private readonly float[] _target = new float[Size * Size * 3];
    private uint[] _map = [];
    private int _width, _height;
    private bool _dirty = true, _moving;

    /// <summary>Lee la miniatura de la carátula (y la libera), o vuelve al negro si no hay.</summary>
    public void Set(nint small)
    {
        _moving = true;
        Array.Clear(_target);
        if (small == 0) return;
        for (var y = 0; y < Size; y++)
            for (var x = 0; x < Size; x++)
            {
                if (GdipBitmapGetPixel(small, x, y, out var c) != 0) continue;
                var at = (y * Size + x) * 3;
                (_target[at], _target[at + 1], _target[at + 2]) = (c >> 16 & 255, c >> 8 & 255, c & 255);
            }
        GdipDisposeImage(small);
        for (var pass = 0; pass < 3; pass++) { Blur(3, Size * 3); Blur(Size * 3, 3); }
        for (var i = 0; i < _target.Length; i += 3)
        {
            float r = _target[i], g = _target[i + 1], b = _target[i + 2], light = 0.299f * r + 0.587f * g + 0.114f * b;
            // Un poco más de color, y nunca tan claro que se coma la letra.
            var k = Math.Min(0.72f, MaxLight / Math.Max(1, light));
            float Tone(float v) => Math.Clamp((light + (v - light) * 1.25f) * k, 0, 150);
            (_target[i], _target[i + 1], _target[i + 2]) = (Tone(r), Tone(g), Tone(b));
        }
    }

    private void Blur(int step, int next)
    {
        const int radius = 2;
        var row = new float[Size * 3];
        for (var line = 0; line < Size; line++)
        {
            for (var i = 0; i < Size; i++) for (var c = 0; c < 3; c++) row[i * 3 + c] = _target[line * next + i * step + c];
            for (var i = 0; i < Size; i++)
                for (var c = 0; c < 3; c++)
                {
                    float sum = 0;
                    for (var k = -radius; k <= radius; k++) sum += row[Math.Clamp(i + k, 0, Size - 1) * 3 + c];
                    _target[line * next + i * step + c] = sum / (radius * 2 + 1);
                }
        }
    }

    /// <summary>Al cambiar de canción los colores se funden con los nuevos.</summary>
    public void Advance(double dt)
    {
        if (!_moving) return;
        var k = (float)(1 - Math.Exp(-dt * 5));
        float left = 0;
        for (var i = 0; i < _shown.Length; i++)
        {
            _shown[i] += (_target[i] - _shown[i]) * k;
            left = Math.Max(left, Math.Abs(_target[i] - _shown[i]));
        }
        _moving = left > 0.4f;
        _dirty = true;
    }

    /// <summary>Tiñe lo ya dibujado respetando su transparencia.</summary>
    public void Paint(byte* bits, int stride, int width, int height)
    {
        if (_dirty || width != _width || height != _height) Build(width, height);
        fixed (uint* map = _map)
            for (var y = 0; y < height; y++)
            {
                var p = (uint*)(bits + y * stride);
                var m = map + y * width;
                for (var x = 0; x < width; x++)
                {
                    var a = p[x] >> 24;
                    if (a == 0) continue;
                    p[x] = a == 255 ? 0xFF000000 | m[x]
                        : a << 24 | (m[x] >> 16 & 255) * a / 255 << 16 | (m[x] >> 8 & 255) * a / 255 << 8 | (m[x] & 255) * a / 255;
                }
            }
    }

    private void Build(int width, int height)
    {
        (_width, _height, _dirty) = (width, height, false);
        if (_map.Length < width * height) _map = new uint[width * height];
        var line = stackalloc float[Size * 3];
        for (var y = 0; y < height; y++)
        {
            float fy = (y + 0.5f) / height * (Size - 1);
            var y0 = Math.Min((int)fy, Size - 2);
            fy -= y0;
            // Arriba algo más oscuro, para que se funda con el borde de la pantalla.
            var shade = 0.78f + 0.3f * y / height;
            for (var i = 0; i < Size * 3; i++) line[i] = (_shown[y0 * Size * 3 + i] * (1 - fy) + _shown[(y0 + 1) * Size * 3 + i] * fy) * shade;
            for (var x = 0; x < width; x++)
            {
                float fx = (x + 0.5f) / width * (Size - 1);
                var x0 = Math.Min((int)fx, Size - 2);
                fx -= x0;
                // Un ruido mínimo evita que se vean escalones en el degradado.
                var noise = ((x * 7 + y * 13 & 15) * 11 & 15) / 16f;
                uint Part(int c) => (uint)Math.Min(255, line[x0 * 3 + c] * (1 - fx) + line[x0 * 3 + 3 + c] * fx + noise);
                _map[y * width + x] = Part(0) << 16 | Part(1) << 8 | Part(2);
            }
        }
    }
}
