using System.Runtime.InteropServices;

namespace LyricIsland;

/// <summary>API plana de GDI+ (gdiplus.dll, incluida en Windows). Evita añadir dependencias al plugin.</summary>
internal static unsafe partial class Gdip
{
    private const string Dll = "gdiplus";

    [StructLayout(LayoutKind.Sequential)] public struct RectF { public float X, Y, W, H; }
    [StructLayout(LayoutKind.Sequential)] public struct PointF { public float X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct StartupInput { public uint Version; public nint Callback; public int NoThread, NoCodecs; }

    [DllImport(Dll)] public static extern int GdiplusStartup(out nint token, StartupInput* input, nint output);
    [DllImport(Dll)] public static extern void GdiplusShutdown(nint token);
    [DllImport(Dll)] public static extern int GdipCreateBitmapFromScan0(int w, int h, int stride, int format, void* scan0, out nint bitmap);
    [DllImport(Dll, CharSet = CharSet.Unicode)] public static extern int GdipCreateBitmapFromFile([MarshalAs(UnmanagedType.LPWStr)] string file, out nint bitmap);
    [DllImport(Dll)] public static extern int GdipCreateBitmapFromStream(nint stream, out nint bitmap);
    [DllImport(Dll)] public static extern int GdipBitmapGetPixel(nint bitmap, int x, int y, out uint argb);
    [DllImport(Dll)] public static extern int GdipGetImageWidth(nint image, out uint w);
    [DllImport(Dll)] public static extern int GdipGetImageHeight(nint image, out uint h);
    [DllImport(Dll)] public static extern int GdipDisposeImage(nint image);
    [DllImport(Dll)] public static extern int GdipGetImageGraphicsContext(nint image, out nint graphics);
    [DllImport(Dll)] public static extern int GdipDeleteGraphics(nint graphics);
    [DllImport(Dll)] public static extern int GdipGraphicsClear(nint graphics, uint argb);
    [DllImport(Dll)] public static extern int GdipSetSmoothingMode(nint graphics, int mode);
    [DllImport(Dll)] public static extern int GdipSetPixelOffsetMode(nint graphics, int mode);
    [DllImport(Dll)] public static extern int GdipSetInterpolationMode(nint graphics, int mode);
    [DllImport(Dll)] public static extern int GdipSetTextRenderingHint(nint graphics, int hint);
    [DllImport(Dll)] public static extern int GdipSetClipRect(nint graphics, float x, float y, float w, float h, int mode);
    [DllImport(Dll)] public static extern int GdipResetClip(nint graphics);
    [DllImport(Dll)] public static extern int GdipDrawImageRectRect(nint g, nint image, float dx, float dy, float dw, float dh,
        float sx, float sy, float sw, float sh, int unit, nint attributes, nint callback, nint data);
    [DllImport(Dll)] public static extern int GdipCreatePath(int fill, out nint path);
    [DllImport(Dll)] public static extern int GdipDeletePath(nint path);
    [DllImport(Dll)] public static extern int GdipAddPathArc(nint path, float x, float y, float w, float h, float start, float sweep);
    [DllImport(Dll)] public static extern int GdipAddPathLine(nint path, float x1, float y1, float x2, float y2);
    [DllImport(Dll)] public static extern int GdipAddPathString(nint path, [MarshalAs(UnmanagedType.LPWStr)] string s, int length, nint family,
        int style, float size, RectF* layout, nint format);
    [DllImport(Dll)] public static extern int GdipTranslateWorldTransform(nint g, float x, float y, int order);
    [DllImport(Dll)] public static extern int GdipScaleWorldTransform(nint g, float x, float y, int order);
    [DllImport(Dll)] public static extern int GdipResetWorldTransform(nint g);
    [DllImport(Dll)] public static extern int GdipFlush(nint g, int intention);
    [DllImport(Dll)] public static extern int GdipClosePathFigure(nint path);
    [DllImport(Dll)] public static extern int GdipFillPath(nint g, nint brush, nint path);
    [DllImport(Dll)] public static extern int GdipCreateSolidFill(uint argb, out nint brush);
    [DllImport(Dll)] public static extern int GdipCreateTexture(nint image, int wrap, out nint brush);
    [DllImport(Dll)] public static extern int GdipTranslateTextureTransform(nint brush, float x, float y, int order);
    [DllImport(Dll)] public static extern int GdipCreateLineBrush(PointF* a, PointF* b, uint c1, uint c2, int wrap, out nint brush);
    [DllImport(Dll)] public static extern int GdipSetLinePresetBlend(nint brush, uint* colors, float* positions, int count);
    [DllImport(Dll)] public static extern int GdipDeleteBrush(nint brush);
    [DllImport(Dll, CharSet = CharSet.Unicode)] public static extern int GdipCreateFontFamilyFromName([MarshalAs(UnmanagedType.LPWStr)] string name, nint collection, out nint family);
    [DllImport(Dll)] public static extern int GdipDeleteFontFamily(nint family);
    [DllImport(Dll)] public static extern int GdipCreateFont(nint family, float size, int style, int unit, out nint font);
    [DllImport(Dll)] public static extern int GdipDeleteFont(nint font);
    [DllImport(Dll)] public static extern int GdipStringFormatGetGenericTypographic(out nint format);
    [DllImport(Dll)] public static extern int GdipCloneStringFormat(nint format, out nint clone);
    [DllImport(Dll)] public static extern int GdipSetStringFormatFlags(nint format, int flags);
    [DllImport(Dll)] public static extern int GdipDeleteStringFormat(nint format);
    [DllImport(Dll)] public static extern int GdipMeasureString(nint g, [MarshalAs(UnmanagedType.LPWStr)] string s, int length, nint font,
        RectF* layout, nint format, out RectF box, out int chars, out int lines);
    [DllImport(Dll)] public static extern int GdipDrawString(nint g, [MarshalAs(UnmanagedType.LPWStr)] string s, int length, nint font,
        RectF* layout, nint format, nint brush);
}
