using System.Diagnostics;
using System.Runtime.InteropServices;
using EchoCancel.Core;

namespace EchoCancel.App;

/// <summary>
/// Ana pencere: başlık çubuğu olmayan, köşeleri yumuşak yuvarlatılmış katmanlı pencere.
/// Görünüşü <see cref="MainView"/> çizer; burası motoru, ayarları ve pencere davranışını bağlar.
/// </summary>
internal sealed class MainForm : Form
{
    private readonly AppSettings _s;
    private readonly AudioEngine _e;
    private readonly Action _openSetup, _exit;
    private readonly Action<string> _setLanguage;
    /// <summary>Elle denetim ve "Güncelle" düğmesi için TrayContext'in verdiği işlemler.</summary>
    public Action? CheckForUpdates, StartUpdate;
    private static long _lastCheck = long.MinValue / 2;
    private string _iconKey = "off";
    private string? _warning;

    private readonly MainView _v;
    private readonly LayeredSurface _surface = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 50 };
    private readonly Process _proc = Process.GetCurrentProcess();
    private TimeSpan _lastCpu; private long _lastTick; private double _cpu; private int _tick;

    public MainForm(AppSettings s, AudioEngine e, Action openSetup, Action exit, Action<string> setLanguage, int tab = 0)
    {
        _s = s; _e = e; _openSetup = openSetup; _exit = exit; _setLanguage = setLanguage;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = true;
        KeyPreview = true;
        BackColor = Color.Black;
        Text = "EchoCancel";
        Icon = Icons.Get("off");
        _v = new MainView(s) { Settings = tab == 1, Act = Do };
        _v.M.CanUninstall = File.Exists(UninstallerPath);
        _v.M.CheckText = CheckLabel;
        try { _v.M.Autostart = Autostart.IsEnabled(); } catch { }
        Fit(Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1920, 1040));

        _timer.Tick += (_, _) => OnTick();
        VisibleChanged += (_, _) => { _timer.Enabled = Visible; if (Visible) { _lastTick = 0; RefreshAll(); if (_v.Settings) AutoCheck(); Render(); } };
        _e.DevicesChanged += OnEngineEvent;
        _e.StateChanged += OnEngineEvent;
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var p = base.CreateParams;
            p.ExStyle |= 0x80000;            // WS_EX_LAYERED: piksel başına saydamlık (yumuşak köşeler)
            p.Style |= 0x20000 | 0x80000;    // WS_MINIMIZEBOX | WS_SYSMENU: görev çubuğundan küçültme ve sağ tık menüsü
            return p;
        }
    }

    private void OnEngineEvent() { if (IsHandleCreated && !IsDisposed) try { BeginInvoke(() => { RefreshNames(); RefreshState(); Render(); }); } catch { } }

    /// <summary>Ekran ölçeğine uyar; kısa ekranda pencere sığacak kadar küçülür.</summary>
    private void Fit(Rectangle wa)
    {
        float k = Math.Min(DeviceDpi / 96f * MainView.Compact, (wa.Height - 16) / (float)MainView.MaxH);
        _v.K = Math.Max(0.6f, k);
        Size = Wanted;
    }

    private Size Wanted => new((int)MathF.Round(MainView.W * _v.K), (int)MathF.Round(_v.H * _v.K));

    /// <summary>Bir satır açılıp kapanınca alt kenar yerinde kalır, pencere yukarı doğru uzar.</summary>
    private void FitHeight()
    {
        var w = Wanted;
        if (Size == w) return;
        int top = Math.Max(Screen.FromControl(this).WorkingArea.Top, Bottom - w.Height);
        Bounds = new Rectangle(Left, top, w.Width, w.Height);
    }

    private void Render()
    {
        if (!IsHandleCreated || IsDisposed || !Visible || WindowState == FormWindowState.Minimized) return;
        FitHeight();
        try { _surface.Draw(Handle, Wanted.Width, Wanted.Height, MainView.Corner * _v.K, _v.Paint); }
        catch (Exception ex) { Log.Write("Render: " + ex.Message); }
        _timer.Interval = _v.Animating ? 15 : 50;
    }

    // ----------------------------------------------------------------- işlemler
    private void Do(string id, int v)
    {
        switch (id)
        {
            case "minimize": WindowState = FormWindowState.Minimized; return;
            case "close": Hide(); return;
            case "setup": _openSetup(); return;
            case "power": _s.Enabled = v == 1; _s.Save(); _e.SetEnabled(_s.Enabled); RefreshState(); break;
            case "guard": _s.EchoGuardDb = MainView.Guard(v); Live(); break;
            case "gate":
                _s.GateEnabled = v != 0;
                if (v > 0) _s.GateSensitivity = v switch { 1 => GateSensitivity.Low, 3 => GateSensitivity.High, _ => GateSensitivity.Medium };
                Live(); break;
            case "noise": _s.NoiseSuppression = v switch { 0 => NoiseSuppression.Off, 1 => NoiseSuppression.Low, 2 => NoiseSuppression.Moderate, 3 => NoiseSuppression.High, _ => NoiseSuppression.VeryHigh }; Rebuild(); break;
            case "look": _s.LookaheadMs = MainView.Look(v); Rebuild(); break;
            case "agc": _s.AutoGain = v == 1; Rebuild(); break;
            case "warmup": _s.WarmupMute = v == 1; Live(); break;
            case "lang": BeginInvoke(() => _setLanguage(v == 1 ? "en" : "tr")); return;
            case "autoupdate": _s.AutoUpdateCheck = v == 1; _s.Save(); if (v == 1) Check(); break;
            case "settings": AutoCheck(); break;
            case "exclusive": _s.ExclusiveOutput = v == 1; _s.Save(); _e.Restart(); RefreshState(); break;
            case "showperf": _s.ShowPerformance = v == 1; _s.Save(); RefreshStats(); break;
            case "showlevels": _s.ShowLevels = v == 1; _s.Save(); break;
            case "autostart":
                try { Autostart.Set(v == 1); _v.M.Autostart = v == 1; }
                catch (Exception ex) { Log.Write("Could not change autostart: " + ex.Message); }
                break;
            case "check": Check(); break;
            case "update": StartUpdate?.Invoke(); break;
            case "mic": ShowDevicePicker(id, DeviceKind.Mic); break;
            case "spk": ShowDevicePicker(id, DeviceKind.Speaker); break;
            case "out": ShowDevicePicker(id, DeviceKind.Output); break;
            case "log":
                try { Directory.CreateDirectory(AppSettings.Dir); Process.Start(new ProcessStartInfo("explorer.exe", $"\"{AppSettings.Dir}\"") { UseShellExecute = true }); } catch { }
                break;
            case "uninstall": Uninstall(); return;
            case "exit": _exit(); return;
        }
        Render();
    }

    private void Check()
    {
        if (_v.M.CheckBusy || _v.M.UpdateBusy) return;
        _lastCheck = Environment.TickCount64;
        _v.M.CheckBusy = true; _v.M.CheckText = _v.M.CheckNote = L.T("Denetleniyor…", "Checking…");
        CheckForUpdates?.Invoke();
    }

    /// <summary>Ayarlar her açıldığında yeni sürüme bakar; art arda girip çıkınca dakikada birden sık sormaz.</summary>
    private void AutoCheck() { if (_s.AutoUpdateCheck && Environment.TickCount64 - _lastCheck > 60_000) Check(); }

    private void Live() { _s.Save(); _e.ApplyLive(); }
    private void Rebuild() { _s.Save(); _e.RebuildPipeline(); }

    private static string UninstallerPath => Path.Combine(AppContext.BaseDirectory, "Uninstall.exe");
    private static string CheckLabel => L.T("Şimdi güncelleme denetle", "Check for updates now");

    private void Uninstall()
    {
        var answer = MessageBox.Show(this, L.T(
                "EchoCancel ve tüm ayarları bu bilgisayardan kaldırılsın mı?\n\n" +
                "• VB-CABLE sürücüsü kurulu kalır (başka uygulamalar da kullanabilir).\n" +
                "• Discord'da Giriş Aygıtı'nı mikrofonuna geri almayı unutma.",
                "Remove EchoCancel and all its settings from this PC?\n\n" +
                "• The VB-CABLE driver stays installed (other apps may use it).\n" +
                "• Remember to set Discord's Input Device back to your microphone."),
            L.T("EchoCancel'i kaldır", "Uninstall EchoCancel"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.Yes) return;
        try
        {
            // Sessiz kaldırma; Program Files'a yazabilmek için Windows yönetici onayı ister.
            Process.Start(new ProcessStartInfo(UninstallerPath, "/S") { UseShellExecute = true, Verb = "runas" });
            Log.Write("Uninstall started from settings.");
            _exit();
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223) { /* kullanıcı UAC'yi reddetti */ }
        catch (Exception ex)
        {
            MessageBox.Show(this, L.T("Kaldırma başlatılamadı: ", "Could not start uninstall: ") + ex.Message, "EchoCancel", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ----------------------------------------------------------------- aygıt seçimi (önbellekten; ses API'sine gitmez)
    private enum DeviceKind { Mic, Speaker, Output }

    private ContextMenuStrip? _menu;

    private void ShowDevicePicker(string id0, DeviceKind kind)
    {
        var devs = _e.Devices;
        _menu?.Dispose();
        var m = _menu = Theme.Menu();
        string? current = kind switch { DeviceKind.Mic => _s.MicId, DeviceKind.Speaker => _s.SpeakerId, _ => _s.OutputId };
        IEnumerable<AudioDevice> list = kind switch
        {
            DeviceKind.Mic => devs.Captures.Where(d => !d.Virtual),
            DeviceKind.Speaker => devs.Renders.Where(d => !d.Virtual),
            _ => devs.Renders.Where(d => d.Virtual),
        };
        void Add(string text, string? id)
        {
            var it = new ToolStripMenuItem(text) { Checked = current == id };
            it.Click += (_, _) => Choose(kind, id);
            m.Items.Add(it);
        }
        Add(kind == DeviceKind.Output ? L.T("Otomatik (CABLE Input)", "Automatic (CABLE Input)") : L.T("Otomatik (Windows varsayılanı)", "Automatic (Windows default)"), null);
        m.Items.Add(new ToolStripSeparator());
        int n = 0;
        foreach (var d in list) { Add(d.Name, d.Id); n++; }
        if (n == 0)
            m.Items.Add(new ToolStripMenuItem(kind == DeviceKind.Output
                ? L.T("VB-CABLE bulunamadı — Kurulum kontrolüne bak", "VB-CABLE not found — see Setup check")
                : L.T("Aygıt bulunamadı", "No devices found")) { Enabled = false });
        var r = _v.Rect(id0) ?? new RectangleF(16, 400, 200, 44);
        m.MinimumSize = new Size((int)(r.Width * _v.K), 0);
        m.Show(this, new Point((int)(r.X * _v.K), (int)((r.Bottom + 6) * _v.K)));
    }

    private void Choose(DeviceKind kind, string? id)
    {
        switch (kind)
        {
            case DeviceKind.Mic: _s.MicId = id; break;
            case DeviceKind.Speaker: _s.SpeakerId = id; break;
            default: _s.OutputId = id; break;
        }
        _s.Save();
        _e.Restart();
        RefreshNames(); Render();
    }

    /// <summary>"Mikrofon (Brio 100)" → "Brio 100", "Hoparlör (Realtek(R) Audio)" → "Realtek Audio".</summary>
    internal static string ShortName(string name)
    {
        int a = name.IndexOf('('), b = name.LastIndexOf(')');
        string n = a > 0 && b > a + 1 ? name[(a + 1)..b] : name;
        return n.Replace("(R)", "").Replace("(TM)", "").Replace("  ", " ").Trim();
    }

    private void RefreshNames()
    {
        var devs = _e.Devices;
        string Name(string? chosen, string? active, string none) =>
            chosen != null ? devs.Find(chosen) is { } d ? ShortName(d.Name) : L.T("Bağlı değil", "Not connected")
            : devs.Find(active) is { } a ? ShortName(a.Name) : none;
        _v.M.Mic = Name(_s.MicId, _e.ActiveMicId, L.T("Mikrofon", "Microphone"));
        _v.M.Speaker = Name(_s.SpeakerId, _e.ActiveSpeakerId, L.T("Hoparlör", "Speakers"));
        _v.M.Output = _s.OutputId == null
            ? !devs.HasCable && devs.Renders.Length > 0 ? L.T("VB-CABLE yok, Kurulum kontrolüne bak", "VB-CABLE missing, see Setup check") : L.T("Otomatik (CABLE Input)", "Automatic (CABLE Input)")
            : devs.Find(_s.OutputId)?.Name ?? L.T("Bağlı değil", "Not connected");
    }

    // ----------------------------------------------------------------- canlı güncelleme
    public void SetWarning(string? text) { _warning = text; RefreshState(); Render(); }

    private void RefreshAll() { RefreshNames(); RefreshState(); RefreshStats(); }

    /// <returns>Görünen bir şey değiştiyse true.</returns>
    private bool RefreshState()
    {
        var snap = _e.Snapshot(); var m = _v.M;
        (string t, string sub) = _e.State switch
        {
            EngineState.Off => (L.T("Kapalı", "Off"), L.T("Discord'a sessizlik gidiyor", "Discord receives silence")),
            EngineState.Starting => (L.T("Başlatılıyor", "Starting"), L.T("Bir saniye…", "One moment…")),
            EngineState.Waiting => (L.T("Bekliyor", "Waiting"), _warning ?? _e.Status),
            _ when _warning != null => (L.T("Bir eksik var", "Needs attention"), _warning),
            _ when snap.WarmingUp && snap.RenderActive => (L.T("Yankı öğreniliyor", "Learning echo"), L.T("Birkaç saniye sessiz kalır", "Muted for a few seconds")),
            _ when snap.GateOpen => (L.T("Sesin gidiyor", "You're on air"), L.T("Hoparlörün sesi temizleniyor", "Speaker sound is being removed")),
            _ => (L.T("Hazır", "Ready"), L.T("Sen konuşunca açılır", "Opens when you speak")),
        };
        bool click = _e.State != EngineState.Off && (_warning != null || _e.State == EngineState.Waiting);
        string key = IconKeyFor(_e);
        string hint = !_s.ExclusiveOutput
            ? L.T("Kapalı: tam ekran paylaşınca sesin yayına da gidebilir", "Off: your voice may also go into full-screen share audio")
            : _e.OutputShared ? L.T("Kablo özel modu kabul etmedi; koruma çalışmıyor", "The cable refused exclusive mode; protection inactive")
            : L.T("Tam ekranda sesin iki kez gitmez", "Keeps your voice out of the stream");
        bool changed = t != m.Title || sub != m.Sub || click != m.SubClickable || key != m.Key || hint != m.ExclusiveHint;
        (m.Title, m.Sub, m.SubClickable, m.Key, m.ExclusiveHint) = (t, sub, click, key, hint);
        if (key != _iconKey) { _iconKey = key; Icon = Icons.Get(key); if (IsHandleCreated) Taskbar.SetBadge(Handle, key, null); } // görev çubuğu simgesi ve rozeti duruma göre değişir
        return changed;
    }

    /// <summary>off (gri) · wait (sarı) · idle (turuncu) · talk (yeşil). Tepsi ve görev çubuğu aynı kuralı kullanır.</summary>
    public static string IconKeyFor(AudioEngine e) => e.State switch
    {
        EngineState.Off => "off",
        EngineState.Running => e.Snapshot().GateOpen ? "talk" : "idle",
        _ => "wait",
    };

    /// <summary>Yeni sürüm bulundu (null: yok). Ana ekranda ve ayarlarda "Güncelle" düğmesi çıkar.</summary>
    public void SetUpdate(UpdateInfo? u, string? checkResult = null)
    {
        var m = _v.M;
        m.CheckBusy = false; m.CheckText = checkResult ?? CheckLabel; m.CheckNote = checkResult?.Split(" (")[0] ?? "";
        m.HasUpdate = u != null; m.UpdateBusy = false;
        if (u != null) m.UpdateText = L.T($"v{u.Version} sürümüne güncelle", $"Update to v{u.Version}");
        Render();
    }

    public void SetUpdateProgress(string text, bool busy) { _v.M.UpdateText = text; _v.M.UpdateBusy = busy; Render(); }

    private void RefreshStats()
    {
        _proc.Refresh();
        long now = Stopwatch.GetTimestamp();
        if (_lastTick != 0)
        {
            double wall = (now - _lastTick) / (double)Stopwatch.Frequency;
            double cpu = (_proc.TotalProcessorTime - _lastCpu).TotalSeconds;
            if (wall > 0.2) _cpu += 0.4 * (cpu / wall * 100 / Environment.ProcessorCount - _cpu);
        }
        _lastTick = now; _lastCpu = _proc.TotalProcessorTime;
        var snap = _e.Snapshot();
        string c = _cpu.ToString("0.0");
        _v.M.Cpu = L.T("%" + c.Replace('.', ','), c + "%");
        _v.M.Ram = $"{_proc.PrivateMemorySize64 / 1048576.0:0} MB";
        _v.M.Latency = _e.State == EngineState.Running ? $"{snap.MicDelayMs + 15 + snap.LookaheadMs + snap.OutFillMs + 15:0} ms" : "—";
    }

    private void OnTick()
    {
        bool draw = _v.Animating, levels = false;
        _tick++;
        if (_s.ShowLevels && !_v.Settings)
        {
            bool running = _e.State == EngineState.Running; var snap = _e.Snapshot();
            (_v.M.MicDb, _v.M.SpeakerDb, _v.M.OutDb) = running ? (snap.MicDb, snap.RefDb, snap.OutDb) : (-100, -100, -100);
            levels = _v.LevelsMoving;
        }
        if (_tick % 2 == 0) draw |= RefreshState();
        if (_s.ShowPerformance && Stopwatch.GetElapsedTime(_lastTick).TotalSeconds >= 1) { RefreshStats(); draw |= !_v.Settings; }
        if (draw) Render();
        else if (levels && Visible && WindowState == FormWindowState.Normal) // yalnızca çubuklar: işlemci harcamasın
            try { _surface.DrawPart(Handle, _v.LevelsPixels, _v.PaintLevels); } catch (Exception ex) { Log.Write("Render: " + ex.Message); }
    }

    // ----------------------------------------------------------------- fare ve klavye
    private PointF P(Point p) => new(p.X / _v.K, p.Y / _v.K);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_v.MouseMove(P(e.Location))) { Cursor = _v.HoverHit ? Cursors.Hand : Cursors.Default; Render(); }
    }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (_v.MouseMove(null)) Render(); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        if (_v.MouseDown(P(e.Location))) { Render(); return; }
        ReleaseCapture(); SendMessage(Handle, 0xA1, 2, 0); // WM_NCLBUTTONDOWN + HTCAPTION: boş yerden tutup sürükle
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left) return;
        _v.MouseUp(P(e.Location));
        if (IsDisposed) return;
        _v.MouseMove(P(e.Location)); Render();
    }
    protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); _v.Wheel(e.Delta); Render(); }

    protected override bool ProcessCmdKey(ref Message msg, Keys k)
    {
        switch (k)
        {
            case Keys.Escape: if (_v.Settings) _v.Settings = false; else { Hide(); return true; } break;
            case Keys.Tab: case Keys.Down: case Keys.Right: _v.FocusNext(1); break;
            case Keys.Tab | Keys.Shift: case Keys.Up: case Keys.Left: _v.FocusNext(-1); break;
            case Keys.Enter: case Keys.Space: _v.Activate(); break;
            case Keys.PageDown: _v.Wheel(-600); break;
            case Keys.PageUp: _v.Wheel(600); break;
            default: return base.ProcessCmdKey(ref msg, k);
        }
        if (!IsDisposed) Render();
        return true;
    }

    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

    // ----------------------------------------------------------------- pencere davranışı
    public void ShowNearTray(Point? at = null)
    {
        if (!Visible)
        {
            var wa = Screen.FromPoint(at ?? Cursor.Position).WorkingArea;
            Fit(wa);
            Location = at ?? new Point(wa.Right - Width - 12, wa.Bottom - Height - 8);
        }
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        Show();
        Activate();
    }

    protected override void OnPaintBackground(PaintEventArgs e) { }
    protected override void OnPaint(PaintEventArgs e) { }
    protected override void OnResize(EventArgs e) { base.OnResize(e); if (_v != null && WindowState == FormWindowState.Normal) Render(); }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x51) { DefWndProc(ref m); return; } // WM_INPUTLANGCHANGE: WinForms, kültürsüz (invariant) modda klavye dili değişince hata veriyor
        base.WndProc(ref m);
        if (m.Msg == (int)Taskbar.ButtonCreatedMessage) Taskbar.SetBadge(Handle, _iconKey, null); // düğme (yeniden) oluşunca rozeti koy
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); return; }
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _e.DevicesChanged -= OnEngineEvent;
            _e.StateChanged -= OnEngineEvent;
            _timer.Dispose(); _proc.Dispose(); _menu?.Dispose(); _surface.Dispose();
        }
        base.Dispose(disposing);
    }
}
