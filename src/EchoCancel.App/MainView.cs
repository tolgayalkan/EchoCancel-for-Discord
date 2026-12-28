using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using EchoCancel.Core;

namespace EchoCancel.App;

/// <summary>Uygulamaya gömülü yazı tipleri (Figtree ve Outfit'in Latin alt kümeleri, OFL). Açılamazsa Segoe UI.</summary>
internal static class Fonts
{
    public const string Sans = "EchoSans", Medium = "EchoSansMedium", Semi = "EchoSansSemi", Display = "EchoDisplay";
    private static readonly PrivateFontCollection Col = new();
    private static readonly Dictionary<string, FontFamily> Fam = new();
    private static readonly Dictionary<(string, float), Font> Cache = new();

    static Fonts()
    {
        foreach (string n in new[] { Sans, Medium, Semi, Display })
            try
            {
                using var s = typeof(Fonts).Assembly.GetManifestResourceStream(n + ".ttf")!;
                byte[] b = new byte[s.Length]; s.ReadExactly(b);
                IntPtr p = Marshal.AllocCoTaskMem(b.Length); // GDI+ belleği uygulama boyunca kullanır
                Marshal.Copy(b, 0, p, b.Length);
                Col.AddMemoryFont(p, b.Length);
            }
            catch (Exception ex) { Log.Write($"Font {n}: {ex.Message}"); }
        foreach (var f in Col.Families) Fam[f.Name] = f;
    }

    public static Font Get(string name, float px)
    {
        if (Cache.TryGetValue((name, px), out var f)) return f;
        try { f = Fam.TryGetValue(name, out var fam) ? new Font(fam, px, FontStyle.Regular, GraphicsUnit.Pixel) : null; } catch { f = null; }
        f ??= new Font(name is Sans ? "Segoe UI" : "Segoe UI Semibold", px, FontStyle.Regular, GraphicsUnit.Pixel);
        return Cache[(name, px)] = f;
    }
}

/// <summary>Pencerenin göstereceği değerler. MainForm motor ve ayarlardan doldurur.</summary>
internal sealed record UiModel
{
    public string Key = "off", Title = "", Sub = "";
    public bool SubClickable;
    public string Mic = "", Speaker = "", Output = "";
    public float MicDb = -100, SpeakerDb = -100, OutDb = -100;
    public string Cpu = "", Ram = "", Latency = "";
    public string ExclusiveHint = "";
    public bool Autostart, CanUninstall, HasUpdate, UpdateBusy, CheckBusy;
    public string UpdateText = "", CheckText = "", CheckNote = "";
}

/// <summary>
/// Bütün pencereyi tek yüzeye çizer (400 mantıksal piksel genişlik, içeriğe göre yükseklik) ve tıklama alanlarını tutar.
/// Motoru bilmez; her işlem <see cref="Act"/> ile (ad, değer) olarak dışarı bildirilir.
/// </summary>
internal sealed class MainView
{
    public const int W = 400, Corner = 40, MaxH = 572 + 34 + 72 + 50;
    /// <summary>Mantıksal ölçüler ekrana bu oranla küçültülür.</summary>
    public const float Compact = 0.86f;
    private const float ViewTop = 104;
    /// <summary>Ek satırlar (performans, seviyeler, güncelleme) yalnızca açıkken yer kaplar.</summary>
    public int H => 572 + (S.ShowPerformance ? 34 : 0) + (S.ShowLevels ? 72 : 0) + (M.HasUpdate && !Settings ? 50 : 0);

    public UiModel M = new();
    public readonly AppSettings S;
    public Action<string, int>? Act;
    public bool Settings;
    public float K = 1;
    /// <summary>Bir geçiş sürüyor; pencere birazdan yeniden çizilmeli.</summary>
    public bool Animating { get; private set; }

    private sealed record Hit(string Id, RectangleF R, Action Click, bool Scrolled);
    private List<Hit> _hits = [];
    private string? _hover, _down, _focus;
    private bool _inScroll, _again;
    private float _scroll, _scrollTo, _contentH;
    private readonly Dictionary<string, float> _anim = new(), _heights = new();
    private string _ringKey = "off", _ringPrev = "off"; private float _fade = 1;
    private readonly Dictionary<(string, int), Bitmap> _rings = new();
    private Bitmap? _warm;
    private readonly float[] _lv = [-100, -100, -100];
    private Graphics G = null!;

    private const float RingSize = 214;
    private static readonly double[] GuardValues = [16, 12, 8];
    private static readonly int[] LookValues = [10, 20, 30, 50];

    private static readonly Color Sub = C(0xA5A5AB), Pill = C(0x1A1A1C), Bar = C(0x141416), Lit = C(0x353538);
    private static Color C(int rgb, int a = 255) => Color.FromArgb(a, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);

    public MainView(AppSettings s) => S = s;

    public static double Guard(int i) => GuardValues[i];
    public static int Look(int i) => LookValues[i];

    // ================================================================= çizim
    public void Paint(Graphics g)
    {
        Animating = false;
        for (int pass = 0; pass < 2; pass++)
        {
            _again = false; _hits = [];
            g.ResetTransform(); g.ResetClip();
            g.Clear(Color.Transparent);
            g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.TextRenderingHint = TextRenderingHint.AntiAlias;
            g.ScaleTransform(K, K);
            G = g;
            if (Settings) PaintSettings(); else PaintHome();
            TitleBar();
            using (var p = Theme.Round(new RectangleF(0.5f, 0.5f, W - 1, H - 1), Corner - 0.5f))
            using (var pen = new Pen(Color.FromArgb(38, 255, 255, 255), 1)) g.DrawPath(pen, p);
            if (_focus != null && _hits.Find(h => h.Id == _focus) is { } f)
                using (var p = Theme.Round(RectangleF.Inflate(f.R, 2, 2), Math.Min(f.R.Height / 2 + 2, 28)))
                using (var pen = new Pen(C(0xFFD9A0), 2)) g.DrawPath(pen, p);
            if (!_again) break;
        }
    }

    private void TitleBar()
    {
        Text("EchoCancel", Fonts.Sans, 14, Sub, R(28, 6, 200, 40));
        IconButton("min", R(304, 6, 40, 40), () => Act?.Invoke("minimize", 0), r => Lines(1.2f, C(0xC9C9CE), (16, 20), (26, 20)));
        IconButton("close", R(344, 6, 40, 40), () => Act?.Invoke("close", 0), r => { Lines(1.2f, C(0xC9C9CE), (15, 15), (25, 25)); Lines(1.2f, C(0xC9C9CE), (25, 15), (15, 25)); });
    }

    private void PaintHome()
    {
        Fill(R(0, 0, W, H), 0, Color.Black);
        if (M.Key != _ringKey) { _ringPrev = _ringKey; _ringKey = M.Key; _fade = 0; }
        if (_fade < 1) { _fade = SystemInformation.UIEffectsEnabled ? Math.Min(1, _fade + 0.12f) : 1; Animating |= _fade < 1; }

        Text(M.Title, Fonts.Display, 32, Color.White, R(16, 48, W - 32, 40), 1);
        bool warn = M.SubClickable;
        var subR = R(24, 88, W - 48, 40);
        Text(M.Sub, Fonts.Sans, 15, warn ? C(_hover == "warn" ? 0xFFE9A8 : 0xFFD166) : Sub, subR, 1, 0, wrap: true);
        if (warn) Tap("warn", subR, () => Act?.Invoke("setup", 0));

        float d = RingSize, top = 134, x0 = (W - d) / 2;
        Ring(_ringPrev, x0, top, d, 1 - _fade); Ring(_ringKey, x0, top, d, _fade);
        float fox = d * 0.37f, cy = top + d / 2 - d * 0.06f;
        G.DrawImage(Icons.Image(M.Key, 256), R((W - fox) / 2, cy - fox / 2, fox, fox));
        bool on = S.Enabled;
        Text(on ? L.T("Kapat", "Turn off") : L.T("Aç", "Turn on"), Fonts.Medium, 15, C(_hover == "power" ? 0xFFFFFF : 0xE6E6EA), R(100, cy + fox / 2 + 4, 200, 26), 1);
        Tap("power", R(x0 + 28, top + 28, d - 56, d - 56), () => Act?.Invoke("power", on ? 0 : 1));

        float y = top + d + 18;
        if (S.ShowLevels)
        {
            _levelsY = y;
            Levels();
            y += 72;
        }
        Device("mic", R(16, y, 157, 42), M.Mic, true);
        Device("spk", R(181, y, 203, 42), M.Speaker, false);
        y += 55;
        int gi = Nearest(GuardValues, S.EchoGuardDb);
        Text(L.T("Koruma", "Protection"), Fonts.Medium, 14, Color.White, R(24, y, 120, 18));
        Text(new[] { L.T("Sesin daha az kesilir", "Your voice is cut less"), L.T("Dengeli, önerilen", "Balanced, recommended"), L.T("Hoparlör hiç sızmaz", "No speaker leaks") }[gi],
            Fonts.Sans, 14, Sub, R(140, y, 236, 18), 2);
        Segments("guard", R(16, y + 25, W - 32, 46), [L.T("Hafif", "Light"), "Normal", L.T("Sıkı", "Strict")], gi, Bar);
        y += 71;
        if (S.ShowPerformance)
        {
            float w = (W - 40) / 3f;
            Stat(R(20, y, w, 42), L.T("İşlemci", "CPU"), M.Cpu, 0);
            Stat(R(20 + w, y, w, 42), "RAM", M.Ram, 1);
            Stat(R(20 + 2 * w, y, w, 42), L.T("Gecikme", "Delay"), M.Latency, 2);
            y += 34;
        }
        y += 12;
        if (M.HasUpdate) { WhiteButton("update", R(16, y, W - 32, 44), M.UpdateText, !M.UpdateBusy); y += 50; }

        Fill(R(16, y, W - 32, 52), 26, C(0x2A2A2D)); Fill(R(17, y + 1, W - 34, 50), 25, Bar);
        Fill(R(20, y + 4, 180, 44), 22, Lit);
        Text(L.T("Genel", "General"), Fonts.Medium, 15, Color.White, R(20, y + 4, 180, 44), 1);
        Text(L.T("Ayarlar", "Settings"), Fonts.Medium, 15, C(_hover == "nav" ? 0xFFFFFF : 0xC9C9CE), R(200, y + 4, 180, 44), 1);
        Tap("nav", R(200, y + 4, 180, 44), () => { Settings = true; _scroll = _scrollTo = 0; Act?.Invoke("settings", 0); });
    }

    private float _levelsY;
    /// <summary>Çubuklardan en az biri kımıldıyor (hepsi sessizse yeniden çizmeye gerek yok).</summary>
    public bool LevelsMoving => _lv.Any(v => v > -99) || M.MicDb > -99 || M.SpeakerDb > -99 || M.OutDb > -99;
    public Rectangle LevelsPixels => Rectangle.FromLTRB((int)(24 * K), (int)(_levelsY * K), (int)Math.Ceiling(376 * K), (int)Math.Ceiling((_levelsY + 66) * K));

    /// <summary>Tüm pencereyi değil, yalnızca seviye çubuklarını yeniden çizer.</summary>
    public void PaintLevels(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.TextRenderingHint = TextRenderingHint.AntiAlias;
        g.SetClip(LevelsPixels); g.Clear(Color.Black);
        g.ScaleTransform(K, K);
        G = g; Levels();
    }

    private void Levels()
    {
        Level(0, L.T("Mikrofon", "Microphone"), M.MicDb, KeyColor(M.Key), _levelsY);
        Level(1, L.T("Hoparlör", "Speakers"), M.SpeakerDb, C(0x7F93FF), _levelsY + 23);
        Level(2, L.T("Discord'a", "To Discord"), M.OutDb, Color.White, _levelsY + 46);
    }

    private void Stat(RectangleF r, string label, string value, int align)
    {
        // etiket gri, değer beyaz; ikisi birlikte sütuna hizalanır
        float lw = Measure(label + " ", 14, Fonts.Sans) + 3, vw = Measure(value, 14, Fonts.Medium), x = align == 0 ? r.X + 4 : align == 1 ? r.X + (r.Width - lw - vw) / 2 : r.Right - lw - vw - 4;
        Text(label, Fonts.Sans, 14, Sub, R(x, r.Y, lw + 4, r.Height));
        Text(value, Fonts.Medium, 14, Color.White, R(x + lw, r.Y, vw + 6, r.Height));
    }

    private void Level(int i, string name, float db, Color c, float y)
    {
        if (float.IsNaN(db)) db = -100;
        _lv[i] = db > _lv[i] ? db : Math.Max(db, _lv[i] - 2.5f); // hızlı yüksel, yavaş in
        Text(name, Fonts.Sans, 14, Color.White, R(24, y, 90, 20));
        Fill(R(114, y + 6, 196, 8), 4, C(0x2A2A2D));
        float f = Math.Clamp((_lv[i] + 66) / 66, 0, 1);
        if (f > 0.01f) Fill(R(114, y + 6, Math.Max(8, 196 * f), 8), 4, c);
        Text(_lv[i] <= -89 ? L.T("sessiz", "silent") : $"−{Math.Abs(_lv[i]):0} dB", Fonts.Sans, 14, Sub, R(312, y, 64, 20), 2);
    }

    private void Device(string id, RectangleF r, string name, bool mic)
    {
        Fill(r, 22, _hover == id ? C(0x2A2A2D) : Pill);
        float tw = Math.Min(Measure(name, 14, Fonts.Medium), r.Width - 28 - 24), x = r.X + (r.Width - tw - 24) / 2, y = r.Y + 13;
        using (var p = new Pen(Color.White, 1.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            if (mic)
            {
                using var b = Theme.Round(R(x + 5.5f, y + 1.5f, 5, 8), 2.5f); G.DrawPath(p, b);
                G.DrawArc(p, x + 3, y + 2.5f, 10, 10, 0, 180); G.DrawLine(p, x + 8, y + 12.5f, x + 8, y + 14.5f);
            }
            else
            {
                G.DrawPolygon(p, new PointF[] { new(x + 2, y + 6), new(x + 2, y + 10), new(x + 4.5f, y + 10), new(x + 8, y + 13), new(x + 8, y + 3), new(x + 4.5f, y + 6) });
                G.DrawArc(p, x + 7, y + 5, 5, 6, -50, 100); G.DrawArc(p, x + 5, y + 2, 10, 12, -50, 100);
            }
        Text(name, Fonts.Medium, 14, Color.White, R(x + 24, r.Y, tw + 4, r.Height));
        Tap(id, r, () => Act?.Invoke(id, 0));
    }

    // ----------------------------------------------------------------- ayarlar
    private void PaintSettings()
    {
        Warm();
        float max = Math.Max(0, _contentH - (H - ViewTop));
        _scrollTo = Math.Clamp(_scrollTo, 0, max);
        if (Math.Abs(_scroll - _scrollTo) > 0.5f && SystemInformation.UIEffectsEnabled) { _scroll += (_scrollTo - _scroll) * 0.35f; Animating = true; } else _scroll = _scrollTo;

        G.SetClip(R(0, ViewTop, W, H - ViewTop));
        _inScroll = true;
        float y = ViewTop + 4 - _scroll;

        y = Card("app", L.T("Uygulama", "App") + " · v" + Application.ProductVersion.Split('+')[0], y, yy =>
        {
            UpdateStatus(yy - 47);
            yy = Choice("lang", L.T("Dil", "Language"), ["Türkçe", "English"], L.En ? 1 : 0, null, yy);
            yy = Toggle("autostart", L.T("Windows ile başlat", "Start with Windows"), L.T("Oturum açınca tepside sessizce başlar", "Starts quietly in the tray when you sign in"), M.Autostart, yy);
            yy = Toggle("autoupdate", L.T("Güncellemeleri denetle", "Check for updates"), L.T("Ayarlar'ı her açtığında yeni sürüme bakar", "Checks when you open Settings"), S.AutoUpdateCheck, yy);
            return Toggle("exclusive", L.T("Ekran paylaşımı koruması", "Screen-share protection"), M.ExclusiveHint, S.ExclusiveOutput, yy);
        });
        int gate = !S.GateEnabled ? 0 : S.GateSensitivity switch { GateSensitivity.Low => 1, GateSensitivity.High => 3, _ => 2 };
        int look = Nearest(LookValues.Select(v => (double)v).ToArray(), S.LookaheadMs);
        int ns = S.NoiseSuppression switch { NoiseSuppression.Off => 0, NoiseSuppression.Low => 1, NoiseSuppression.Moderate => 2, NoiseSuppression.High => 3, _ => 4 };
        y = Card("proc", L.T("Ses işleme", "Processing"), y, yy =>
        {
            yy = Choice("gate", L.T("Ses kapısı", "Voice gate"), [L.T("Kapalı", "Off"), L.T("Düşük", "Low"), L.T("Orta", "Medium"), L.T("Yüksek", "High")], gate, new[] {
                L.T("Kapı yok: sustuğunda da oda sesi gider", "No gate: room sound is sent while you're silent"), L.T("Yalnızca net konuşma geçer", "Only clear speech passes"),
                L.T("Dengeli, önerilen", "Balanced, recommended"), L.T("Kısık sesin de geçer; klavye sesi açabilir", "Quiet speech passes too; typing may open it") }[gate], yy);
            yy = Choice("noise", L.T("Gürültü azaltma", "Noise reduction"), [L.T("Kapalı", "Off"), L.T("Düşük", "Low"), L.T("Orta", "Mid"), L.T("Yüksek", "High"), L.T("Maks", "Max")], ns, null, yy);
            yy = Choice("look", L.T("Kelime başı", "Word onset"), ["10 ms", "20 ms", "30 ms", "50 ms"], look, L.T($"İlk hece kesilmez; sesine {LookValues[look]} ms gecikme ekler", $"Keeps the first syllable; adds {LookValues[look]} ms of delay"), yy);
            yy = Toggle("agc", L.T("Otomatik kazanç", "Auto gain"), L.T("Mikrofonun kısık geliyorsa aç", "Turn on if your mic is too quiet"), S.AutoGain, yy);
            return Toggle("warmup", L.T("Açılışta yankıyı öğren", "Learn echo on start"), L.T("İlk 2–3 saniye sessiz kalır", "Silent for the first 2–3 seconds"), S.WarmupMute, yy);
        });
        y = Card("adv", L.T("Gelişmiş", "Advanced"), y, yy =>
        {
            yy = Toggle("showperf", L.T("Performans bilgisi", "Performance info"), L.T("İşlemci, RAM ve gecikmeyi gösterir", "Shows CPU, RAM and delay"), S.ShowPerformance, yy);
            yy = Toggle("showlevels", L.T("Ses seviyeleri", "Audio levels"), L.T("Mikrofon, hoparlör ve Discord çubukları", "Mic, speaker and Discord meters"), S.ShowLevels, yy);
            Text(L.T("Discord'a giden kablo", "Cable to Discord"), Fonts.Medium, 15, Color.White, R(36, yy, 320, 20));
            var r = R(36, yy + 30, 328, 44);
            Fill(r, 22, Color.FromArgb(_hover == "out" ? 110 : 77, 0, 0, 0));
            Text(M.Output, Fonts.Medium, 14, C(0xE2DAD1), R(54, r.Y, 268, 44));
            Lines(1.6f, C(0xE2DAD1), (338, r.Y + 20), (343, r.Y + 25), (348, r.Y + 20));
            Tap("out", r, () => Act?.Invoke("out", 0));
            return yy + 94;
        });
        y += 6;
        SoftButton("setup", R(16, y, 180, 52), L.T("Kurulum kontrolü", "Setup check")); SoftButton("log", R(204, y, 180, 52), L.T("Günlük klasörü", "Log folder"));
        y += 62;
        if (M.HasUpdate) WhiteButton("update", R(16, y, 368, 56), M.UpdateText, !M.UpdateBusy);
        else WhiteButton("check", R(16, y, 368, 56), M.CheckText, !M.CheckBusy);
        y += 62;
        float half = M.CanUninstall ? 180 : 368;
        LinkButton("exit", R(16, y, half, 44), L.T("Çıkış", "Quit"), C(0xE2DAD1));
        if (M.CanUninstall) LinkButton("uninstall", R(204, y, 180, 44), L.T("Kaldır", "Uninstall"), C(0xFF9D8F));
        y += 44 + 20;
        float total = y + _scroll - ViewTop;
        if (Math.Abs(total - _contentH) > 0.5f) { _contentH = total; _again = true; }
        _inScroll = false;
        G.ResetClip();

        // üst başlık ve ince kaydırma çubuğu
        IconButton("back", R(16, 50, 44, 44), () => Settings = false, r => { Lines(1.6f, Color.White, (29, 22), (15, 22)); Lines(1.6f, Color.White, (21, 16), (15, 22), (21, 28)); }, Color.FromArgb(26, 255, 255, 255));
        Text(L.T("Ayarlar", "Settings"), Fonts.Display, 26, Color.White, R(70, 50, 260, 44), 1);
        if (max > 1)
        {
            float vh = H - ViewTop - 60, th = Math.Max(40, vh * (H - ViewTop) / _contentH);
            Fill(R(W - 8, ViewTop + 10 + (vh - th) * (_scroll / max), 3, th), 1.5f, Color.FromArgb(70, 255, 255, 255));
        }
    }

    /// <summary>İlk kartın başlık satırının sağı: güncelleme durumu ya da "Güncelle" düğmesi. Yer kaplamadığı için sonuç gelince altındakiler kaymaz.</summary>
    private void UpdateStatus(float y)
    {
        if (!M.HasUpdate) { Text(M.CheckNote, Fonts.Sans, 14, C(0xC9BFB4), R(190, y, 174, 32), 2); return; }
        float w = Math.Min(Measure(M.UpdateText, 14, Fonts.Semi) + 28, 190);
        var r = R(364 - w, y, w, 32);
        Fill(r, 16, M.UpdateBusy ? C(0x675D53) : _hover == "update-top" ? C(0xFFC25C) : C(0xFFB02E));
        Text(M.UpdateText, Fonts.Semi, 14, M.UpdateBusy ? Color.White : C(0x2A1700), R(r.X + 8, r.Y, w - 16, 32), 1);
        if (!M.UpdateBusy) Tap("update-top", R(r.X, r.Y - 6, w, 44), () => Act?.Invoke("update", 0));
    }

    private float Card(string id, string title, float y, Func<float, float> body)
    {
        float h = _heights.GetValueOrDefault(id, 300);
        Fill(R(16, y, 368, h), 32, Color.FromArgb(20, 255, 255, 255));
        Text(title, Fonts.Medium, 16, C(0xFFD166), R(36, y + 20, 320, 22));
        float end = body(y + 62) + 2, nh = end - y;
        if (Math.Abs(nh - h) > 0.5f) { _heights[id] = nh; _again = true; }
        return end + 10;
    }

    private float Choice(string id, string label, string[] items, int sel, string? hint, float y)
    {
        Text(label, Fonts.Medium, 15, Color.White, R(36, y, 320, 20));
        Segments(id, R(36, y + 30, 328, 48), items, sel, Color.FromArgb(77, 0, 0, 0));
        if (hint == null) return y + 98;
        float h = WrapH(hint, 14, 320);
        Text(hint, Fonts.Sans, 14, C(0xC9BFB4), R(38, y + 86, 324, h + 4), 0, 0, wrap: true);
        return y + 86 + h + 18;
    }

    private float Toggle(string id, string label, string hint, bool on, float y)
    {
        float hh = WrapH(hint, 14, 268), h = 24 + hh;
        Text(label, Fonts.Medium, 15, Color.White, R(36, y, 264, 20));
        Text(hint, Fonts.Sans, 14, C(0xC9BFB4), R(36, y + 22, 272, hh + 4), 0, 0, wrap: true);
        float a = Anim(id, on ? 1 : 0), ty = y + (h - 30) / 2;
        Fill(R(312, ty, 52, 30), 15, Theme.Mix(C(_hover == id ? 0x7A7067 : 0x675D53), C(0xFFB02E), a));
        Fill(R(315 + 22 * a, ty + 3, 24, 24), 12, Theme.Mix(Color.White, C(0x2A1700), a));
        Tap(id, R(30, y - 6, 340, h + 12), () => Act?.Invoke(id, on ? 0 : 1));
        return y + h + 20;
    }

    // ----------------------------------------------------------------- parçalar
    private void Segments(string id, RectangleF r, string[] items, int sel, Color bg)
    {
        Fill(r, r.Height / 2, bg);
        float w = (r.Width - 8) / items.Length, h = r.Height - 8, a = Anim("seg-" + id, sel);
        Fill(R(r.X + 4 + w * a, r.Y + 4, w, h), h / 2, Color.White);
        for (int i = 0; i < items.Length; i++)
        {
            int k = i; string hid = id + i;
            float near = Math.Clamp(1 - Math.Abs(a - i), 0, 1);
            Color c = Theme.Mix(C(_hover == hid ? 0xFFFFFF : 0xD0CCC8), Color.Black, near);
            var s = R(r.X + 4 + w * i, r.Y + 4, w, h);
            Text(items[i], Fonts.Medium, items.Length > 3 ? 14 : 15, c, s, 1);
            Tap(hid, s, () => { if (k != sel) Act?.Invoke(id, k); });
        }
    }

    private void WhiteButton(string id, RectangleF r, string text, bool enabled)
    {
        Fill(r, r.Height / 2, !enabled ? C(0x8A8A8E) : _down == id ? C(0xD0D0D4) : _hover == id ? C(0xEDEDF0) : Color.White);
        Text(text, Fonts.Semi, 16, Color.Black, R(r.X + 16, r.Y, r.Width - 32, r.Height), 1);
        if (enabled) Tap(id, r, () => Act?.Invoke(id, 0));
    }

    private void SoftButton(string id, RectangleF r, string text)
    {
        Fill(r, r.Height / 2, Color.FromArgb(_hover == id ? 48 : 31, 255, 255, 255));
        Text(text, Fonts.Medium, 15, Color.White, r, 1);
        Tap(id, r, () => Act?.Invoke(id, 0));
    }

    private void LinkButton(string id, RectangleF r, string text, Color c)
    {
        if (_hover == id) Fill(r, 22, Color.FromArgb(20, 255, 255, 255));
        Text(text, Fonts.Medium, 15, c, r, 1);
        Tap(id, r, () => Act?.Invoke(id, 0));
    }

    private void IconButton(string id, RectangleF r, Action click, Action<RectangleF> draw, Color? bg = null)
    {
        if (bg is { } b) Fill(r, r.Width / 2, b);
        if (_hover == id) Fill(r, r.Width / 2, Color.FromArgb(28, 255, 255, 255));
        var st = G.Save(); G.TranslateTransform(r.X, r.Y); draw(r); G.Restore(st);
        Tap(id, r, click);
    }

    private void Lines(float w, Color c, params (float x, float y)[] p)
    {
        using var pen = new Pen(c, w) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        G.DrawLines(pen, p.Select(q => new PointF(q.x, q.y)).ToArray());
    }

    private static RectangleF R(float x, float y, float w, float h) => new(x, y, w, h);
    private void Fill(RectangleF r, float rad, Color c) => Theme.Fill(G, r, rad, c);

    private static StringFormat Format(int h, int v, bool wrap) => new(StringFormat.GenericTypographic)
    {
        Alignment = (StringAlignment)h, LineAlignment = (StringAlignment)v, Trimming = StringTrimming.EllipsisCharacter,
        FormatFlags = wrap ? 0 : StringFormatFlags.NoWrap,
    };

    /// <param name="h">0 sol, 1 orta, 2 sağ</param>
    private void Text(string s, string font, float px, Color c, RectangleF r, int h = 0, int v = 1, bool wrap = false)
    {
        using var f = Format(h == 2 ? 2 : h, v, wrap); using var b = new SolidBrush(c);
        G.DrawString(s, Fonts.Get(font, px), b, r, f);
    }

    private float Measure(string s, float px, string font) { using var f = Format(0, 0, false); f.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces; return G.MeasureString(s, Fonts.Get(font, px), 2000, f).Width; }
    private float WrapH(string s, float px, float w) { using var f = Format(0, 0, true); return G.MeasureString(s, Fonts.Get(Fonts.Sans, px), new SizeF(w, 200), f).Height; }

    private float Anim(string id, float target)
    {
        if (!_anim.TryGetValue(id, out float v) || !SystemInformation.UIEffectsEnabled || Math.Abs(v - target) < 0.012f * Math.Max(1, Math.Abs(target) / 20)) return _anim[id] = target;
        Animating = true;
        return _anim[id] = v + (target - v) * 0.3f;
    }

    /// <summary>Bütün geçişleri bitmiş sayar (ekran görüntüsü için).</summary>
    public void Settle() { _anim.Clear(); _fade = 1; _ringKey = _ringPrev = M.Key; _scroll = _scrollTo; }

    private static int Nearest(double[] values, double v)
    {
        int best = 0;
        for (int i = 1; i < values.Length; i++) if (Math.Abs(values[i] - v) < Math.Abs(values[best] - v)) best = i;
        return best;
    }

    // ----------------------------------------------------------------- halka ve ayar zemini (piksel piksel, bir kez üretilir)
    private static readonly Dictionary<string, (float t, int rgb)[]> Stops = new()
    {
        ["idle"] = [(0, 0x1C0F02), (50 / 360f, 0x7A3503), (120 / 360f, 0xF0700C), (210 / 360f, 0xFF9A2A), (290 / 360f, 0xFFC866), (1, 0xFFF0D2)],
        ["talk"] = [(0, 0x03170B), (50 / 360f, 0x0B5A2C), (120 / 360f, 0x1FB45C), (210 / 360f, 0x46D982), (290 / 360f, 0x93F0B4), (1, 0xE2FFE9)],
        ["wait"] = [(0, 0x1A1403), (50 / 360f, 0x66500A), (120 / 360f, 0xD9A916), (210 / 360f, 0xF5C936), (290 / 360f, 0xFFE07A), (1, 0xFFF6D6)],
        ["off"] = [(0, 0x101012), (1, 0x55555B)],
    };

    private static Color KeyColor(string k) => k switch { "talk" => C(0x8DF0AE), "idle" => C(0xFFBE5C), "wait" => C(0xFFE07A), _ => C(0x85858C) };

    private void Ring(string key, float x, float y, float d, float alpha)
    {
        if (alpha <= 0.01f) return;
        int n = (int)MathF.Round(RingSize * K);
        if (!_rings.TryGetValue((key, n), out var bmp))
        {
            foreach (var old in _rings.Where(p => p.Key.Item2 != n).ToList()) { old.Value.Dispose(); _rings.Remove(old.Key); }
            _rings[(key, n)] = bmp = MakeRing(Stops[key], n, 21 * K);
        }
        if (alpha >= 0.99f) { G.DrawImage(bmp, R(x, y, d, d)); return; }
        using var ia = new ImageAttributes(); ia.SetColorMatrix(new ColorMatrix { Matrix33 = alpha });
        G.DrawImage(bmp, new PointF[] { new(x, y), new(x + d, y), new(x, y + d) }, new RectangleF(0, 0, n, n), GraphicsUnit.Pixel, ia);
    }

    private static (float r, float g, float b) Mix3((float t, int rgb)[] st, float t)
    {
        int i = 1; while (i < st.Length - 1 && t > st[i].t) i++;
        float f = Math.Clamp((t - st[i - 1].t) / (st[i].t - st[i - 1].t), 0, 1); int a = st[i - 1].rgb, b = st[i].rgb;
        float M1(int s) => ((a >> s) & 255) + (((b >> s) & 255) - ((a >> s) & 255)) * f;
        return (M1(16), M1(8), M1(0));
    }

    private static unsafe Bitmap MakeRing((float, int)[] stops, int n, float w)
    {
        var bmp = new Bitmap(n, n, PixelFormat.Format32bppPArgb);
        var data = bmp.LockBits(new Rectangle(0, 0, n, n), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
        float c = n / 2f, ro = c - 0.5f, ri = ro - w, cr = w / 2, cy = c - (ro + ri) / 2;
        var cap = Mix3(stops, 1);
        for (int y = 0; y < n; y++)
        {
            byte* p = (byte*)data.Scan0 + y * data.Stride;
            for (int x = 0; x < n; x++, p += 4)
            {
                float dx = x + 0.5f - c, dy = y + 0.5f - c, d = MathF.Sqrt(dx * dx + dy * dy);
                float cov = Math.Clamp(ro - d + 0.5f, 0, 1) * Math.Clamp(d - ri + 0.5f, 0, 1);
                float e = Math.Clamp(cr - MathF.Sqrt(dx * dx + (y + 0.5f - cy) * (y + 0.5f - cy)) + 0.5f, 0, 1); // yuvarlak uç
                if (cov <= 0 && e <= 0) { *(int*)p = 0; continue; }
                float t = MathF.Atan2(dx, -dy) / (2 * MathF.PI); if (t < 0) t += 1;
                var q = Mix3(stops, t);
                float k = cov * (1 - e);
                p[0] = (byte)(q.b * k + cap.b * e); p[1] = (byte)(q.g * k + cap.g * e); p[2] = (byte)(q.r * k + cap.r * e); p[3] = (byte)(255 * (k + e));
            }
        }
        bmp.UnlockBits(data);
        return bmp;
    }

    private unsafe void Warm()
    {
        int w = (int)MathF.Round(W * K), h = (int)MathF.Round(H * K);
        if (_warm == null || _warm.Width != w || _warm.Height != h)
        {
            _warm?.Dispose(); _warm = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            (float, int)[] st = [(0, 0x4A2A08), (0.6f, 0x22160A), (1, 0x140E08)];
            var rnd = new Random(7);
            var data = _warm.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            for (int y = 0; y < h; y++)
            {
                byte* p = (byte*)data.Scan0 + y * data.Stride;
                for (int x = 0; x < w; x++, p += 4)
                {
                    float dx = (x / K - 400) / 420, dy = (y / K - H * 0.5f) / (H * 0.68f);
                    var q = Mix3(st, Math.Min(1, MathF.Sqrt(dx * dx + dy * dy)));
                    float n = rnd.NextSingle(); // bantlaşmayı önleyen hafif titreme
                    p[0] = (byte)(q.b + n); p[1] = (byte)(q.g + n); p[2] = (byte)(q.r + n); p[3] = 255;
                }
            }
            _warm.UnlockBits(data);
        }
        G.DrawImage(_warm, R(0, 0, W, H));
    }

    // ================================================================= girdi
    private void Tap(string id, RectangleF r, Action click) => _hits.Add(new Hit(id, r, click, _inScroll));

    private Hit? At(PointF p) => _hits.FindLast(h => h.R.Contains(p) && (!h.Scrolled || p.Y >= ViewTop));

    public RectangleF? Rect(string id) => _hits.Find(h => h.Id == id)?.R;
    public bool HoverHit => _hover != null;

    /// <summary>Yeniden çizmek gerekiyorsa true.</summary>
    public bool MouseMove(PointF? p) { string? h = p is { } q ? At(q)?.Id : null; if (h == _hover) return false; _hover = h; return true; }
    /// <summary>Bir denetime basıldıysa true; boş yerse pencere sürüklenir.</summary>
    public bool MouseDown(PointF p) { _focus = null; _down = At(p)?.Id; return _down != null; }
    public void MouseUp(PointF p) { var h = At(p); string? d = _down; _down = null; if (h != null && h.Id == d) h.Click(); }
    public void Wheel(int delta) { if (Settings) _scrollTo -= delta / 120f * 72; }

    public void FocusNext(int dir)
    {
        if (_hits.Count == 0) return;
        int i = _hits.FindIndex(h => h.Id == _focus);
        var n = _hits[i < 0 ? (dir > 0 ? 0 : _hits.Count - 1) : (i + dir + _hits.Count) % _hits.Count];
        _focus = n.Id;
        if (n.Scrolled) { if (n.R.Top < ViewTop + 10) _scrollTo += n.R.Top - ViewTop - 20; else if (n.R.Bottom > H - 20) _scrollTo += n.R.Bottom - H + 30; }
    }
    public void Activate() { if (_focus != null) _hits.Find(h => h.Id == _focus)?.Click(); }
    public void ScrollTo(float y) => _scroll = _scrollTo = y;
}
