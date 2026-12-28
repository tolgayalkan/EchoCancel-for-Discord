using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace EchoCancel.App;

/// <summary>UpdateLayeredWindow için tek bir 32 bit yüzey; boyut değişmedikçe yeniden kullanılır.</summary>
internal sealed class LayeredSurface : IDisposable
{
    private IntPtr _dc, _dib, _old, _bits;
    private Bitmap? _bmp;
    private int _w, _h;

    public unsafe void Draw(IntPtr hwnd, int w, int h, float corner, Action<Graphics> paint)
    {
        if (_bmp == null || w != _w || h != _h)
        {
            Dispose();
            var bi = new BITMAPINFOHEADER { biSize = 40, biWidth = w, biHeight = -h, biPlanes = 1, biBitCount = 32 };
            _dc = CreateCompatibleDC(IntPtr.Zero);
            _dib = CreateDIBSection(_dc, ref bi, 0, out _bits, IntPtr.Zero, 0);
            if (_dib == IntPtr.Zero) throw new InvalidOperationException("CreateDIBSection");
            _old = SelectObject(_dc, _dib);
            _bmp = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, _bits);
            _w = w; _h = h;
        }
        using (var g = Graphics.FromImage(_bmp!)) { paint(g); g.Flush(System.Drawing.Drawing2D.FlushIntention.Sync); }
        RoundCorners((byte*)_bits, w, h, w * 4, corner);
        var size = new SIZE { cx = w, cy = h }; var src = new POINT(); var bl = new BLENDFUNCTION { SourceConstantAlpha = 255, AlphaFormat = 1 };
        if (!UpdateLayeredWindow(hwnd, IntPtr.Zero, IntPtr.Zero, ref size, _dc, ref src, 0, ref bl, 2)) throw new System.ComponentModel.Win32Exception();
    }

    /// <summary>Yüzeyin yalnızca bir bölümünü çizer ve yalnızca onu ekrana gönderir.</summary>
    public unsafe void DrawPart(IntPtr hwnd, Rectangle part, Action<Graphics> paint)
    {
        if (_bmp == null) return;
        using (var g = Graphics.FromImage(_bmp)) { paint(g); g.Flush(System.Drawing.Drawing2D.FlushIntention.Sync); }
        var size = new SIZE { cx = _w, cy = _h }; var src = new POINT(); var bl = new BLENDFUNCTION { SourceConstantAlpha = 255, AlphaFormat = 1 };
        var dirty = new RECT { l = part.Left, t = part.Top, r = part.Right, b = part.Bottom };
        var info = new UPDATELAYEREDWINDOWINFO { cbSize = sizeof(UPDATELAYEREDWINDOWINFO), psize = &size, hdcSrc = _dc, pptSrc = &src, pblend = &bl, dwFlags = 2, prcDirty = &dirty };
        UpdateLayeredWindowIndirect(hwnd, ref info);
    }

    /// <summary>Köşelerin dışını yumuşak kenarla saydam yapar (ön çarpımlı pikseller).</summary>
    public static unsafe void RoundCorners(byte* bits, int w, int h, int stride, float r)
    {
        int n = (int)MathF.Ceiling(r);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = r - x - 0.5f, dy = r - y - 0.5f, a = Math.Clamp(r - MathF.Sqrt(dx * dx + dy * dy) + 0.5f, 0, 1);
                if (a >= 1) continue;
                foreach (var (px, py) in stackalloc[] { (x, y), (w - 1 - x, y), (x, h - 1 - y), (w - 1 - x, h - 1 - y) })
                {
                    byte* p = bits + py * stride + px * 4;
                    for (int i = 0; i < 4; i++) p[i] = (byte)(p[i] * a);
                }
            }
    }

    public void Dispose()
    {
        _bmp?.Dispose(); _bmp = null;
        if (_dc != IntPtr.Zero) { SelectObject(_dc, _old); DeleteObject(_dib); DeleteDC(_dc); _dc = _dib = IntPtr.Zero; }
    }

    [StructLayout(LayoutKind.Sequential)] private struct BITMAPINFOHEADER { public int biSize, biWidth, biHeight; public short biPlanes, biBitCount; public int biCompression, biSizeImage, biXPels, biYPels, biClrUsed, biClrImportant; private int _pad; }
    [StructLayout(LayoutKind.Sequential)] private struct SIZE { public int cx, cy; }
    [StructLayout(LayoutKind.Sequential)] private struct POINT { public int x, y; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] private struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
    [StructLayout(LayoutKind.Sequential)] private struct RECT { public int l, t, r, b; }
    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct UPDATELAYEREDWINDOWINFO { public int cbSize; public IntPtr hdcDst; public POINT* pptDst; public SIZE* psize; public IntPtr hdcSrc; public POINT* pptSrc; public int crKey; public BLENDFUNCTION* pblend; public int dwFlags; public RECT* prcDirty; }
    [DllImport("user32.dll", SetLastError = true)] private static extern bool UpdateLayeredWindowIndirect(IntPtr hwnd, ref UPDATELAYEREDWINDOWINFO info);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFOHEADER bi, uint usage, out IntPtr bits, IntPtr section, uint offset);
    [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr dst, IntPtr pos, ref SIZE size, IntPtr src, ref POINT srcPos, int key, ref BLENDFUNCTION blend, int flags);
}
