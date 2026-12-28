using System.Diagnostics;

namespace EchoCancel.App;

internal sealed class TrayContext : ApplicationContext
{
    private readonly AppSettings _settings;
    private readonly AudioEngine _engine;
    private readonly NotifyIcon _tray;
    private ContextMenuStrip _menu;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 400 };
    private readonly System.Windows.Forms.Timer _updateTimer = new();
    private UpdateInfo? _update;
    private bool _updating;
    private MainForm _main;
    private SetupForm? _setup;
    private string _iconKey = "";
    private string? _warning;
    private readonly RegisteredWaitHandle _showWait;
    private readonly Control _ui = new();
    private int _opens;

    public TrayContext(AppSettings settings, bool showWindow, EventWaitHandle showEvent)
    {
        _settings = settings;
        _ = _ui.Handle; // arayüz iş parçacığına geri çağrı için

        _engine = new AudioEngine(_settings);
        _main = CreateMain(0);
        _menu = BuildMenu();

        _tray = new NotifyIcon { Icon = Icons.Tray("off"), Text = "EchoCancel", Visible = true, ContextMenuStrip = _menu };
        _tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) ShowMain(); };
        _tray.BalloonTipClicked += (_, _) => { if (_update != null) StartUpdate(); };

        _timer.Tick += (_, _) => UpdateIcon();
        _timer.Start();

        // Güncelleme denetimi haftada bir: son denetimden 7 gün geçtiyse (açılıştan 20 sn sonra, sonra saatte bir bakılır).
        _updateTimer.Interval = 20_000;
        _updateTimer.Tick += (_, _) =>
        {
            _updateTimer.Interval = 3600 * 1000;
            var last = _settings.LastUpdateCheckUtc;
            if (_settings.AutoUpdateCheck && (last == null || DateTime.UtcNow - last.Value >= TimeSpan.FromDays(7) || last.Value > DateTime.UtcNow.AddDays(1)))
                _ = CheckUpdatesAsync(manual: false);
        };
        _updateTimer.Start();

        // Masaüstü kısayoluna yeniden tıklanınca (ikinci kopya) pencereyi öne getir.
        _showWait = ThreadPool.RegisterWaitForSingleObject(showEvent, (_, _) =>
        {
            try { _ui.BeginInvoke(ShowMain); } catch { }
        }, null, Timeout.Infinite, false);

        if (showWindow) ShowMain();
        try { Log.Write($"UI ready {(DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds:0} ms after process start."); } catch { }

        // Eksik varsa (ör. VB-CABLE) kurulum kontrolünü kendiliğinden aç.
        Task.Run(async () =>
        {
            await Task.Delay(1200);
            List<CheckResult> r;
            try { r = SetupChecks.Run(_settings); } catch (Exception ex) { Log.Write("Startup check: " + ex.Message); return; }
            try { _ui.BeginInvoke(() => ApplyChecks(r, autoOpen: true)); } catch { }
        });
    }

    private MainForm CreateMain(int tab)
    {
        var m = new MainForm(_settings, _engine, OpenSetup, ExitThread, SetLanguage, tab);
        _ = m.Handle; // pencere tutamacını şimdi oluştur: ilk açılış beklemesin
        m.SetWarning(_warning);
        m.CheckForUpdates = () => _ = CheckUpdatesAsync(manual: true);
        m.StartUpdate = StartUpdate;
        m.SetUpdate(_update);
        return m;
    }

    private ContextMenuStrip BuildMenu()
    {
        var menu = Theme.Menu();
        var open = new ToolStripMenuItem(L.T("EchoCancel'i aç", "Open EchoCancel")) { Font = Theme.Bold };
        open.Click += (_, _) => ShowMain();
        var enabled = new ToolStripMenuItem(L.T("Etkin", "Enabled"));
        enabled.Click += (_, _) => { _settings.Enabled = !_settings.Enabled; _settings.Save(); _engine.SetEnabled(_settings.Enabled); };
        var update = new ToolStripMenuItem("") { Visible = false, Font = Theme.Bold };
        update.Click += (_, _) => StartUpdate();
        var setup = new ToolStripMenuItem(L.T("Kurulum kontrolü", "Setup check")); setup.Click += (_, _) => OpenSetup();
        var exit = new ToolStripMenuItem(L.T("Çıkış", "Quit")); exit.Click += (_, _) => ExitThread();
        menu.Items.AddRange([open, enabled, update, new ToolStripSeparator(), setup, new ToolStripSeparator(), exit]);
        menu.Opening += (_, _) =>
        {
            enabled.Checked = _settings.Enabled;
            update.Visible = _update != null && !_updating;
            if (_update != null) update.Text = L.T($"⬆ v{_update.Version} sürümüne güncelle", $"⬆ Update to v{_update.Version}");
        };
        return menu;
    }

    /// <summary>Dil değişince pencereleri yeni dille yeniden kurar; ses akışı etkilenmez.</summary>
    private void SetLanguage(string lang)
    {
        if (_settings.Language == lang && (lang == "en") == L.En) return;
        _settings.Language = lang;
        _settings.Save();
        L.Init(lang);
        Log.Write("Language: " + lang);

        Point loc = _main.Location;
        bool visible = _main.Visible;
        var old = _main;
        _main = CreateMain(1);
        if (visible) _main.ShowNearTray(loc);
        old.Hide(); old.Dispose();

        if (_setup != null) { bool sv = _setup.Visible; _setup.Dispose(); _setup = null; if (sv) OpenSetup(); }

        var oldMenu = _menu;
        _menu = BuildMenu();
        _tray.ContextMenuStrip = _menu;
        oldMenu.Dispose();
        _iconKey = ""; UpdateIcon();
    }

    private void ApplyChecks(List<CheckResult> r, bool autoOpen)
    {
        var err = r.FirstOrDefault(c => c.State == CheckState.Error);
        _warning = err == null ? null : $"{err.Title}: {err.Detail.Split(" — ")[0]}";
        _main.SetWarning(_warning);
        if (err != null && autoOpen) OpenSetup();
    }

    private void ShowMain()
    {
        var sw = Stopwatch.StartNew();
        _main.ShowNearTray();
        _main.Update();
        if (_opens++ < 3 || sw.ElapsedMilliseconds > 300) Log.Write($"Window shown in {sw.ElapsedMilliseconds} ms.");
    }

    private void OpenSetup()
    {
        if (_setup == null)
        {
            _setup = new SetupForm(_settings, _engine);
            _setup.Checked += r => ApplyChecks(r, autoOpen: false);
        }
        _setup.Show();
        _setup.Activate();
        _setup.RunChecks();
    }

    private async Task CheckUpdatesAsync(bool manual)
    {
        if (_updating) return;
        UpdateInfo? u = null; string? result = null;
        try
        {
            u = await Updater.CheckAsync();
            _settings.LastUpdateCheckUtc = DateTime.UtcNow; _settings.Save();
            if (u == null) result = L.T($"Güncel (v{Updater.Current})", $"Up to date (v{Updater.Current})");
            Log.Write(u == null ? $"Update check: up to date ({Updater.Current})." : $"Update check: {u.Version} available.");
        }
        catch (Exception ex)
        {
            Log.Write("Update check failed: " + ex.Message);
            result = L.T("Denetlenemedi (internet?)", "Check failed (internet?)");
        }
        _update = u;
        _main.SetUpdate(u, manual ? result : null);
        if (u != null && _settings.NotifiedVersion != u.Version.ToString())
        {
            _settings.NotifiedVersion = u.Version.ToString(); _settings.Save();
            _tray.ShowBalloonTip(10000, L.T($"EchoCancel v{u.Version} hazır", $"EchoCancel v{u.Version} is available"),
                L.T("Güncellemek için tıkla. Uygulama kendini kapatıp yeni sürümle yeniden açılır.", "Click to update. The app closes and reopens on the new version."), ToolTipIcon.Info);
        }
    }

    private async void StartUpdate()
    {
        var u = _update;
        if (u == null || _updating) return;
        _updating = true;
        _main.SetUpdateProgress(L.T("İndiriliyor…", "Downloading…"), busy: true);
        var progress = new Progress<int>(p => _main.SetUpdateProgress(L.T($"İndiriliyor… %{p}", $"Downloading… {p}%"), busy: true));
        var (started, msg) = await Updater.DownloadAndRunAsync(u, progress);
        if (started)
        {
            _main.SetUpdateProgress(L.T("Kuruluyor… uygulama yeniden açılacak", "Installing… the app will reopen"), busy: true);
            await Task.Delay(800);
            ExitThread(); // ses aygıtlarını bırak; kurulum yeni sürümü kurup açar
            return;
        }
        _updating = false;
        _main.SetUpdate(u);
        var answer = MessageBox.Show(_main.Visible ? _main : null, msg + L.T("\n\nİndirme sayfası açılsın mı?", "\n\nOpen the download page?"), "EchoCancel", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (answer == DialogResult.Yes) try { Process.Start(new ProcessStartInfo(Updater.ReleasesPage) { UseShellExecute = true }); } catch { }
    }

    private void UpdateIcon()
    {
        string key = EchoCancel.App.MainForm.IconKeyFor(_engine), tip;
        switch (_engine.State)
        {
            case EngineState.Off: tip = L.T("EchoCancel: kapalı (Discord'a sessizlik)", "EchoCancel: off (Discord gets silence)"); break;
            case EngineState.Running:
                bool open = key == "talk";
                tip = open ? L.T("EchoCancel: sesin gidiyor", "EchoCancel: you're on air") : L.T("EchoCancel: hazır", "EchoCancel: ready");
                break;
            default: tip = "EchoCancel: " + _engine.Status; break;
        }
        if (key != _iconKey) { _iconKey = key; _tray.Icon = Icons.Tray(key); }
        if (tip.Length > 63) tip = tip[..63];
        if (_tray.Text != tip) _tray.Text = tip;
    }

    protected override void ExitThreadCore()
    {
        _timer.Stop();
        _tray.Visible = false;
        _showWait.Unregister(null);
        _engine.Dispose();
        _settings.Save();
        base.ExitThreadCore();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose(); _tray.Dispose(); _menu.Dispose(); _setup?.Dispose(); _main.Dispose(); _ui.Dispose();
            _updateTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}

