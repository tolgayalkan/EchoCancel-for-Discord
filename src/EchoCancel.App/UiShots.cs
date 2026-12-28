using System.Drawing.Imaging;

namespace EchoCancel.App;

/// <summary>EchoCancel.exe --ui-shots KLASÖR [ölçek]: arayüzü örnek değerlerle PNG'ye çizer (README görselleri ve gözle kontrol).</summary>
internal static class UiShots
{
    public static unsafe int Run(string dir, float k2 = 2)
    {
        Directory.CreateDirectory(dir);
        void Shot(string name, string lang, float k, Action<MainView> set)
        {
            L.Init(lang);
            var v = new MainView(new AppSettings()) { K = k };
            v.M = v.M with
            {
                Key = "idle", Title = L.T("Hazır", "Ready"), Sub = L.T("Sen konuşunca açılır", "Opens when you speak"),
                Mic = "Brio 100", Speaker = "Realtek Audio", Output = L.T("Otomatik (CABLE Input)", "Automatic (CABLE Input)"),
                MicDb = -50, SpeakerDb = -26, Cpu = L.T("%0,5", "0.5%"), Ram = "24 MB", Latency = "100 ms", Autostart = true, CanUninstall = true,
                ExclusiveHint = L.T("Tam ekranda sesin iki kez gitmez", "Keeps your voice out of the stream"),
                CheckNote = L.T("Güncel", "Up to date"), CheckText = L.T("Şimdi güncelleme denetle", "Check for updates now"), UpdateText = L.T("v0.6.0 sürümüne güncelle", "Update to v0.6.0"),
            };
            set(v);
            int w = (int)(MainView.W * k), h = (int)(v.H * k);
            using var bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(bmp)) { v.Paint(g); set(v); for (int i = 0; i < 60; i++) { v.Paint(g); if (!v.Animating) break; } }
            var d = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb);
            LayeredSurface.RoundCorners((byte*)d.Scan0, w, h, d.Stride, MainView.Corner * k);
            bmp.UnlockBits(d);
            bmp.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png);
        }
        void Talk(MainView v) { v.M.Key = "talk"; v.M.Title = L.T("Sesin gidiyor", "You're on air"); v.M.Sub = L.T("Hoparlörün sesi temizleniyor", "Speaker sound is being removed"); v.M.MicDb = -18; v.M.OutDb = -19; }
        foreach (string lang in new[] { "tr", "en" })
        {
            Shot($"{lang}-ready", lang, k2, _ => { });
            Shot($"{lang}-talk-advanced", lang, k2, v => { Talk(v); v.S.ShowPerformance = v.S.ShowLevels = true; });
            Shot($"{lang}-settings", lang, k2, v => v.Settings = true);
            Shot($"{lang}-settings2", lang, k2, v => { v.Settings = true; v.ScrollTo(440); });
            Shot($"{lang}-settings3", lang, k2, v => { v.Settings = true; v.ScrollTo(5000); });
        }
        Shot("tr-upd", "tr", k2, v => { v.Settings = true; v.M.HasUpdate = true; v.M.UpdateText = "v0.6.0 sürümüne güncelle"; });
        Shot("tr-upd-busy", "tr", k2, v => { v.Settings = true; v.M.HasUpdate = v.M.UpdateBusy = true; v.M.UpdateText = "İndiriliyor… %42"; });
        Shot("en-upd", "en", k2, v => { v.Settings = true; v.M.HasUpdate = true; });
        Shot("tr-perf-1x", "tr", MainView.Compact, v => v.S.ShowPerformance = true);
        Shot("tr-off", "tr", MainView.Compact, v => { v.S.Enabled = false; v.M.Key = "off"; v.M.Title = "Kapalı"; v.M.Sub = "Discord'a sessizlik gidiyor"; });
        Shot("tr-worst", "tr", 1.25f, v => { v.S.ShowPerformance = v.S.ShowLevels = true; v.M.HasUpdate = true; v.M.SubClickable = true; v.M.Key = "wait"; v.M.Title = "Bir eksik var"; v.M.Sub = "Discord girişi: Discord'un mikrofonu CABLE Output değil, bu yüzden sesin gitmiyor"; });
        return 0;
    }
}
