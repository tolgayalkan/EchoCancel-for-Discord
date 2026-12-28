namespace EchoCancel.App;

/// <summary>Origami tilki simgeleri (tools/draw_icons.py ile üretilir). Durum: off, wait, idle (turuncu), talk (yeşil).</summary>
internal static class Icons
{
    private static readonly Dictionary<string, Icon> Cache = new();
    private static readonly Dictionary<(string, int), Bitmap> Bitmaps = new();

    /// <summary>Çok boyutlu simge (görev çubuğu / pencere).</summary>
    public static Icon Get(string key)
    {
        lock (Cache)
        {
            if (Cache.TryGetValue(key, out var ic)) return ic;
            string name = key == "app" ? "app.ico" : $"tray-{key}.ico";
            using var s = typeof(Icons).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException(name);
            ic = new Icon(s);
            Cache[key] = ic;
            return ic;
        }
    }

    /// <summary>Tepsi için sistemin küçük simge boyutunda (DPI'ya göre 16/20/24/32) seçilmiş simge.</summary>
    public static Icon Tray(string key)
    {
        string k = "tray:" + key;
        lock (Cache)
        {
            if (Cache.TryGetValue(k, out var ic)) return ic;
            ic = new Icon(Get(key), SystemInformation.SmallIconSize);
            Cache[k] = ic;
            return ic;
        }
    }

    /// <summary>Başlıkta çizmek için belirli boyutta bit eşlem.</summary>
    public static Bitmap Image(string key, int size)
    {
        lock (Bitmaps)
        {
            if (Bitmaps.TryGetValue((key, size), out var b)) return b;
            using var ic = new Icon(Get(key), new Size(size, size));
            b = ic.ToBitmap();
            Bitmaps[(key, size)] = b;
            return b;
        }
    }
}
