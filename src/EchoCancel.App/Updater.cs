using System.Diagnostics;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

namespace EchoCancel.App;

public sealed record UpdateInfo(Version Version, string Tag, string DownloadUrl, long Size, string? Sha256, string Notes);

/// <summary>
/// GitHub'daki son sürümü denetler; tıklanınca kurulumu indirir, doğrular ve sessiz kurar.
/// Kurulum programı EchoCancel'i kapatır, yeni sürümü kurar ve yeniden başlatır.
/// </summary>
internal static class Updater
{
    private const string Repo = "tolgayalkan/EchoCancel-for-Discord";
    private const string Api = "https://api.github.com/repos/" + Repo + "/releases/latest";
    private const string AllowedPrefix = "https://github.com/" + Repo + "/releases/download/";
    public const string ReleasesPage = "https://github.com/" + Repo + "/releases/latest";

    public static Version Current { get; } = ParseVersion(
        Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0") ?? new Version(0, 0, 0);

    private static Version? ParseVersion(string s)
    {
        s = s.Trim().TrimStart('v', 'V');
        int cut = s.IndexOfAny(['+', '-', ' ']);
        if (cut >= 0) s = s[..cut];
        if (!Version.TryParse(s, out var v)) return null;
        return new Version(v.Major, v.Minor, Math.Max(0, v.Build));
    }

    private static HttpClient NewClient(TimeSpan timeout)
    {
        var http = new HttpClient { Timeout = timeout };
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("EchoCancel", Current.ToString()));
        return http;
    }

    /// <summary>Yeni sürüm varsa bilgisini, yoksa null döner. Ağ hatasında istisna fırlatır.</summary>
    public static async Task<UpdateInfo?> CheckAsync()
    {
        using var http = NewClient(TimeSpan.FromSeconds(20));
        http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        using var resp = await http.GetAsync(Api);
        resp.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        if (root.TryGetProperty("draft", out var dr) && dr.GetBoolean()) return null;
        if (root.TryGetProperty("prerelease", out var pr) && pr.GetBoolean()) return null;
        string tag = root.GetProperty("tag_name").GetString() ?? "";
        var ver = ParseVersion(tag);
        if (ver == null || ver <= Current) return null;
        foreach (var a in root.GetProperty("assets").EnumerateArray())
        {
            string name = a.GetProperty("name").GetString() ?? "";
            string url = a.GetProperty("browser_download_url").GetString() ?? "";
            if (!name.StartsWith("EchoCancel-Setup", StringComparison.OrdinalIgnoreCase) || !name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) continue;
            if (!url.StartsWith(AllowedPrefix, StringComparison.Ordinal)) continue;
            long size = a.TryGetProperty("size", out var sz) ? sz.GetInt64() : 0;
            string? sha = null;
            if (a.TryGetProperty("digest", out var dg) && dg.ValueKind == JsonValueKind.String && dg.GetString() is string d && d.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                sha = d[7..].ToLowerInvariant();
            string notes = root.TryGetProperty("body", out var b) ? b.GetString() ?? "" : "";
            return new UpdateInfo(ver, tag, url, size, sha, notes);
        }
        return null;
    }

    /// <summary>
    /// Kurulumu indirir, boyut ve SHA-256 ile doğrular, yönetici izniyle sessiz başlatır.
    /// true dönerse kurulum başladı demektir; çağıran uygulamadan çıkmalı.
    /// </summary>
    public static async Task<(bool started, string message)> DownloadAndRunAsync(UpdateInfo u, IProgress<int>? progress)
    {
        string dir = Path.Combine(Path.GetTempPath(), "EchoCancel-update");
        try
        {
            Directory.CreateDirectory(dir);
            foreach (var old in Directory.EnumerateFiles(dir, "*.exe")) try { File.Delete(old); } catch { }
            string file = Path.Combine(dir, $"EchoCancel-Setup-{u.Version}.exe");
            using (var http = NewClient(TimeSpan.FromMinutes(10)))
            using (var resp = await http.GetAsync(u.DownloadUrl, HttpCompletionOption.ResponseHeadersRead))
            {
                resp.EnsureSuccessStatusCode();
                long total = resp.Content.Headers.ContentLength ?? u.Size;
                await using var src = await resp.Content.ReadAsStreamAsync();
                await using var dst = File.Create(file);
                var buf = new byte[81920]; long done = 0; int last = -1, n;
                while ((n = await src.ReadAsync(buf)) > 0)
                {
                    await dst.WriteAsync(buf.AsMemory(0, n));
                    done += n;
                    int pct = total > 0 ? (int)(done * 100 / total) : 0;
                    if (pct != last) { last = pct; progress?.Report(pct); }
                }
            }
            var info = new FileInfo(file);
            if (u.Size > 0 && info.Length != u.Size)
                return (false, L.T("İndirilen dosya eksik. Tekrar dene.", "The download is incomplete. Try again."));
            if (u.Sha256 != null)
            {
                await using var fs = File.OpenRead(file);
                string hash = Convert.ToHexString(await SHA256.HashDataAsync(fs)).ToLowerInvariant();
                if (hash != u.Sha256)
                {
                    try { File.Delete(file); } catch { }
                    Log.Write($"Update rejected: SHA-256 mismatch ({hash} != {u.Sha256}).");
                    return (false, L.T("İndirilen dosya doğrulanamadı; kurulmadı.", "The download could not be verified; not installed."));
                }
            }
            Log.Write($"Update {u.Version} downloaded ({info.Length} bytes{(u.Sha256 != null ? ", SHA-256 ok" : "")}); starting silent install.");
            // /S: sessiz kurulum. Kurulum EchoCancel'i kapatır, kurar ve yeniden açar.
            Process.Start(new ProcessStartInfo(file, "/S") { UseShellExecute = true, Verb = "runas" });
            return (true, "");
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            return (false, L.T("Yönetici izni verilmedi; güncelleme iptal edildi.", "Administrator permission was denied; update cancelled."));
        }
        catch (Exception ex)
        {
            Log.Write("Update failed: " + ex);
            return (false, L.T("Güncelleme indirilemedi: ", "Update download failed: ") + ex.Message);
        }
    }
}
