using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace EchoCancel.App;

internal static class Theme
{
    public static readonly Color Bg = Color.FromArgb(0, 0, 0);
    public static readonly Color Card = Color.FromArgb(26, 26, 28);
    public static readonly Color Track = Color.FromArgb(26, 26, 31);
    public static readonly Color Hover = Color.FromArgb(53, 53, 56);
    public static readonly Color Border = Color.FromArgb(56, 56, 64);
    public static readonly Color Text = Color.FromArgb(236, 236, 241);
    public static readonly Color Sub = Color.FromArgb(165, 165, 171);
    public static readonly Color Dim = Color.FromArgb(96, 96, 108);
    public static readonly Color Accent = Color.FromArgb(255, 154, 42);
    public static readonly Color Green = Color.FromArgb(38, 201, 99);
    public static readonly Color Orange = Color.FromArgb(245, 135, 20);
    public static readonly Color Amber = Color.FromArgb(245, 166, 35);
    public static readonly Color Red = Color.FromArgb(240, 82, 82);

    public static readonly Font Base = new("Segoe UI", 9f);
    public static readonly Font Small = new("Segoe UI", 8f);
    public static readonly Font Bold = new("Segoe UI Semibold", 9f);
    public static readonly Font Title = new("Segoe UI Semibold", 12.5f);
    public static readonly Font Section = new("Segoe UI Semibold", 7.5f);

    public static GraphicsPath Round(RectangleF r, float radius)
    {
        var p = new GraphicsPath();
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        if (d <= 0.5f) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static void Fill(Graphics g, RectangleF r, float radius, Color c)
    {
        using var p = Round(r, radius);
        using var b = new SolidBrush(c);
        g.FillPath(b, p);
    }

    public static Color Mix(Color a, Color b, float t) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    /// <summary>Windows 10/11 koyu başlık çubuğu ve Windows 11 yuvarlak köşeler.</summary>
    public static void DarkWindow(Form f)
    {
        try
        {
            int on = 1; DwmSetWindowAttribute(f.Handle, 20, ref on, 4);   // DWMWA_USE_IMMERSIVE_DARK_MODE
            int round = 2; DwmSetWindowAttribute(f.Handle, 33, ref round, 4); // DWMWA_WINDOW_CORNER_PREFERENCE
            int caption = ColorTranslator.ToWin32(Bg); DwmSetWindowAttribute(f.Handle, 35, ref caption, 4); // DWMWA_CAPTION_COLOR (Win11)
        }
        catch { }
    }

    public static ContextMenuStrip Menu()
    {
        var m = new ContextMenuStrip { Renderer = new DarkRenderer(), ShowImageMargin = false, ShowCheckMargin = true, Font = Base, BackColor = Card, ForeColor = Text };
        m.HandleCreated += (_, _) => { try { int round = 2; DwmSetWindowAttribute(m.Handle, 33, ref round, 4); } catch { } };
        return m;
    }

    private sealed class DarkRenderer : ToolStripProfessionalRenderer
    {
        public DarkRenderer() : base(new Colors()) { RoundedEdges = false; }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Text : Dim;
            base.OnRenderItemText(e);
        }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = e.ImageRectangle; float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f;
            using var pen = new Pen(Accent, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLines(pen, new[] { new PointF(cx - 4, cy), new PointF(cx - 1, cy + 3), new PointF(cx + 4, cy - 3) });
        }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) { e.ArrowColor = Sub; base.OnRenderArrow(e); }
        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using var pen = new Pen(Border);
            e.Graphics.DrawLine(pen, 8, y, e.Item.Width - 8, y);
        }
    }

    private sealed class Colors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Card;
        public override Color MenuBorder => Border;
        public override Color MenuItemBorder => Hover;
        public override Color MenuItemSelected => Hover;
        public override Color MenuItemSelectedGradientBegin => Hover;
        public override Color MenuItemSelectedGradientEnd => Hover;
        public override Color MenuItemPressedGradientBegin => Hover;
        public override Color MenuItemPressedGradientEnd => Hover;
        public override Color ImageMarginGradientBegin => Card;
        public override Color ImageMarginGradientMiddle => Card;
        public override Color ImageMarginGradientEnd => Card;
        public override Color CheckBackground => Card;
        public override Color CheckSelectedBackground => Hover;
        public override Color CheckPressedBackground => Hover;
        public override Color SeparatorDark => Border;
        public override Color SeparatorLight => Border;
    }
}

/// <summary>Titremeden çizilen, şeffaf arka planlı temel denetim.</summary>
internal class Smooth : Control
{
    public Smooth()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        SetStyle(ControlStyles.Selectable, false);
        ForeColor = Theme.Text;
        Font = Theme.Base;
    }

    protected static void Prep(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
    }

    protected static void DrawText(Graphics g, string text, Font font, Rectangle r, Color c, TextFormatFlags flags) =>
        TextRenderer.DrawText(g, text, font, r, c, flags | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
}

/// <summary>Düz, yuvarlak köşeli düğme.</summary>
internal sealed class FlatButton : Smooth
{
    private bool _hover, _down;
    public bool Primary { get; set; }
    public bool Danger { get; set; }
    public event Action? Pressed;
    public FlatButton() { Cursor = Cursors.Hand; Height = 30; BackColor = Theme.Bg; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; Prep(g); g.Clear(BackColor);
        Color c = Primary ? Color.White : Danger ? Color.FromArgb(70, 34, 38) : Theme.Card;
        if (_hover) c = Primary ? Theme.Mix(c, Color.Black, 0.08f) : Theme.Mix(c, Color.White, 0.08f);
        if (_down) c = Theme.Mix(c, Color.Black, 0.15f);
        if (!Enabled) c = Theme.Track;
        Theme.Fill(g, new RectangleF(0, 0, Width - 1, Height - 1), (Height - 1) / 2f, c);
        DrawText(g, Text, Theme.Base, ClientRectangle, !Enabled ? Theme.Dim : Primary ? Color.Black : Danger ? Color.FromArgb(255, 150, 150) : Theme.Text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        bool click = _down && ClientRectangle.Contains(e.Location) && Enabled;
        _down = false; Invalidate();
        if (click) Pressed?.Invoke();
    }
    protected override void OnEnabledChanged(EventArgs e) { Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); base.OnEnabledChanged(e); }
}

/// <summary>Kartın içinde küçük, açık gri yazı (açıklama satırı ya da satır etiketi).</summary>
internal sealed class HintLabel : Smooth
{
    public Color Color { get; set; } = Theme.Sub;
    public bool Center { get; set; }
    public HintLabel() { BackColor = Theme.Card; Height = 18; Font = Theme.Small; }
    public void Set(string t) { if (Text != t) { Text = t; Invalidate(); } }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(BackColor);
        DrawText(g, Text, Font, ClientRectangle, Color, Center ? TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter : TextFormatFlags.WordBreak);
    }
}
