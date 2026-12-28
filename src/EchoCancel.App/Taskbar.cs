using System.Runtime.InteropServices;

namespace EchoCancel.App;

/// <summary>
/// Görev çubuğu düğmesine durum rozeti koyar (ITaskbarList3.SetOverlayIcon).
/// Uygulama görev çubuğuna sabitlenmişse Windows pencere simgesi yerine kısayolun simgesini gösterir;
/// rozet her iki durumda da görünür.
/// </summary>
internal static class Taskbar
{
    [ComImport, Guid("ea1afb91-9e28-4b86-90e9-9e9f8a5eefaf"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ITaskbarList3
    {
        void HrInit();
        void AddTab(IntPtr hwnd);
        void DeleteTab(IntPtr hwnd);
        void ActivateTab(IntPtr hwnd);
        void SetActiveAlt(IntPtr hwnd);
        void MarkFullscreenWindow(IntPtr hwnd, [MarshalAs(UnmanagedType.Bool)] bool full);
        void SetProgressValue(IntPtr hwnd, ulong done, ulong total);
        void SetProgressState(IntPtr hwnd, int flags);
        void RegisterTab(IntPtr tab, IntPtr mdi);
        void UnregisterTab(IntPtr tab);
        void SetTabOrder(IntPtr tab, IntPtr before);
        void SetTabActive(IntPtr tab, IntPtr mdi, uint reserved);
        void ThumbBarAddButtons(IntPtr hwnd, uint count, IntPtr buttons);
        void ThumbBarUpdateButtons(IntPtr hwnd, uint count, IntPtr buttons);
        void ThumbBarSetImageList(IntPtr hwnd, IntPtr himl);
        void SetOverlayIcon(IntPtr hwnd, IntPtr hIcon, [MarshalAs(UnmanagedType.LPWStr)] string? description);
    }

    [ComImport, Guid("56FDF344-FD6D-11d0-958A-006097C9A090"), ClassInterface(ClassInterfaceType.None)]
    private class TaskbarListClass { }

    private static ITaskbarList3? _tb;
    private static readonly Dictionary<string, Icon> _badges = new();
    public static readonly uint ButtonCreatedMessage = RegisterWindowMessage("TaskbarButtonCreated");

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern uint RegisterWindowMessage(string s);

    public static void SetBadge(IntPtr hwnd, string key, string? text)
    {
        try
        {
            if (_tb == null) { _tb = (ITaskbarList3)new TaskbarListClass(); _tb.HrInit(); }
            if (key == "idle") { _tb.SetOverlayIcon(hwnd, IntPtr.Zero, null); return; } // hazır: rozet yok
            if (!_badges.TryGetValue(key, out var ic)) _badges[key] = ic = MakeBadge(key);
            _tb.SetOverlayIcon(hwnd, ic.Handle, text);
        }
        catch { }
    }

    private static Icon MakeBadge(string key)
    {
        var c = key switch { "talk" => Color.FromArgb(34, 197, 94), "wait" => Color.FromArgb(240, 190, 30), _ => Color.FromArgb(140, 140, 150) };
        using var bmp = new Bitmap(16, 16);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using var ring = new SolidBrush(Color.FromArgb(32, 32, 36)); g.FillEllipse(ring, 0, 0, 15, 15);
            using var dot = new SolidBrush(c); g.FillEllipse(dot, 2, 2, 11, 11);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }
}
