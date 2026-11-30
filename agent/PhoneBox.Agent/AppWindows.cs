#if WINDOWS
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
#endif

namespace PhoneBox.Agent;

/// <summary>A screen of the computer as the phone names it: numbered from left to right, then top to bottom.</summary>
public sealed record ScreenInfo(int N, bool Primary, int Width, int Height);

/// <summary>
/// Windows: finds an opened app's window and puts it on a screen. Windows does not say which window a Start menu entry
/// opened, so a window is matched by its package, its program or its name.
/// </summary>
internal static class AppWindows
{
    /// <summary>
    /// Whether a window belongs to the app. <paramref name="key"/> is the app's name inside the Applications folder (a
    /// package's app ID, or a program path), <paramref name="target"/> the program its Start menu entry starts.
    /// </summary>
    internal static bool Matches(string name, string key, string? target, string process, string? exe, string? appId, string title)
    {
        if (appId is not null && appId.Equals(key, StringComparison.OrdinalIgnoreCase)) return true;
        foreach (var program in new[] { target, key })
        {
            if (program is null || !program.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) continue;
            // an updater starts many apps (Discord, Slack…): its name says nothing about which one
            var file = FileName(program);
            if (file.Equals("update.exe", StringComparison.OrdinalIgnoreCase)) continue;
            if (exe is not null && (exe.Equals(program, StringComparison.OrdinalIgnoreCase) || FileName(exe).Equals(file, StringComparison.OrdinalIgnoreCase))) return true;
            if (file[..^4].Equals(process, StringComparison.OrdinalIgnoreCase)) return true;
        }
        if (Plain(process) is { Length: > 0 } p && p == Plain(name)) return true;
        // a Store app's window belongs to the frame host: only its title tells which app it is
        if (process.Equals("ApplicationFrameHost", StringComparison.OrdinalIgnoreCase)) return title.Contains(name, StringComparison.OrdinalIgnoreCase);
        return title.Equals(name, StringComparison.OrdinalIgnoreCase);
    }

    private static string FileName(string path) => path[(path.LastIndexOfAny(['\\', '/']) + 1)..];
    private static string Plain(string s) => new([.. s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant)]);

    /// <summary>Where a window goes on another screen: its size, made to fit, in the middle of that screen's free area.</summary>
    internal static (int X, int Y, int Width, int Height) Centered(int width, int height, int areaX, int areaY, int areaWidth, int areaHeight)
    {
        var w = Math.Clamp(width, 1, areaWidth);
        var h = Math.Clamp(height, 1, areaHeight);
        return (areaX + (areaWidth - w) / 2, areaY + (areaHeight - h) / 2, w, h);
    }

#if WINDOWS
    private static Screen[] Ordered() => [.. Screen.AllScreens.OrderBy(s => s.Bounds.X).ThenBy(s => s.Bounds.Y)];

    public static IReadOnlyList<ScreenInfo> Screens() =>
        [.. Ordered().Select((s, i) => new ScreenInfo(i + 1, s.Primary, s.Bounds.Width, s.Bounds.Height))];

    /// <summary>The app's window in front of the others, or 0 when it has none.</summary>
    public static nint Find(AppEntry app, string key) =>
        Windows().FirstOrDefault(w => Belongs(w, app, key));

    /// <summary>The windows on screen that a person would call windows: titled, not a tool window, not hidden by Windows.</summary>
    public static List<nint> Windows()
    {
        var list = new List<nint>();
        var own = Environment.ProcessId;
        EnumWindows((window, _) =>
        {
            if (!IsWindowVisible(window) || GetWindow(window, 4 /* GW_OWNER */) != 0 || GetWindowTextLength(window) == 0) return true;
            if ((GetWindowLongPtr(window, -20 /* GWL_EXSTYLE */) & 0x80 /* WS_EX_TOOLWINDOW */) != 0) return true;
            if (DwmGetWindowAttribute(window, 14 /* DWMWA_CLOAKED */, out var cloaked, sizeof(int)) == 0 && cloaked != 0) return true;
            GetWindowThreadProcessId(window, out var pid);
            if (pid != own) list.Add(window);
            return true;
        }, 0);
        return list;
    }

    private static bool Belongs(nint window, AppEntry app, string key)
    {
        GetWindowThreadProcessId(window, out var pid);
        string process;
        try { using var p = Process.GetProcessById((int)pid); process = p.ProcessName; }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException) { return false; } // it has just closed
        var title = new StringBuilder(512);
        GetWindowText(window, title, title.Capacity);
        string? exe = null, appId = null;
        var handle = OpenProcess(0x1000 /* PROCESS_QUERY_LIMITED_INFORMATION */, false, pid);
        if (handle != 0)
        {
            try
            {
                var text = new StringBuilder(1024);
                var length = text.Capacity;
                if (QueryFullProcessImageName(handle, 0, text, ref length)) exe = text.ToString();
                text.Clear();
                var size = (uint)text.Capacity;
                if (GetApplicationUserModelId(handle, ref size, text) == 0) appId = text.ToString();
            }
            finally { CloseHandle(handle); }
        }
        return Matches(app.Name, key, app.Target, process, exe, appId, title.ToString());
    }

    /// <summary>Puts the window on the screen with that number; maximized stays maximized. False when it did not move.</summary>
    public static bool MoveTo(nint window, int number)
    {
        var screens = Ordered();
        if (number < 1 || number > screens.Length) return false;
        var to = screens[number - 1];
        if (IsIconic(window)) ShowWindow(window, 9 /* SW_RESTORE */);
        if (Screen.FromHandle(window).DeviceName == to.DeviceName) return true;
        var maximized = IsZoomed(window);
        var from = Screen.FromHandle(window).Bounds;
        if (maximized) ShowWindow(window, 9);
        if (!GetWindowRect(window, out var r)) return false;
        // a window covering its whole screen (a game or video without borders) covers the whole new one
        var fullscreen = !maximized && Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom) == from;
        var area = to.WorkingArea;
        var (x, y, w, h) = fullscreen
            ? (to.Bounds.X, to.Bounds.Y, to.Bounds.Width, to.Bounds.Height)
            : Centered(r.Right - r.Left, r.Bottom - r.Top, area.X, area.Y, area.Width, area.Height);
        var moved = SetWindowPos(window, 0, x, y, w, h, 0x14 /* SWP_NOZORDER | SWP_NOACTIVATE */);
        if (maximized) ShowWindow(window, 3 /* SW_MAXIMIZE */);
        return moved;
    }

    /// <summary>
    /// Follows an app that was just opened and moves its windows to the screen as they appear (a splash screen first,
    /// then the app itself). A window that matches nothing is taken only if it came to the front and none matched.
    /// </summary>
    public static async Task<bool> PlaceWhenOpenedAsync(AppEntry app, string key, IReadOnlySet<nint> before, int screen, Func<bool> superseded)
    {
        var moved = new HashSet<nint>();
        var clock = Stopwatch.StartNew();
        long firstMove = 0;
        while (clock.ElapsedMilliseconds < 30_000 && (moved.Count == 0 || clock.ElapsedMilliseconds - firstMove < 6000))
        {
            await Task.Delay(300);
            if (superseded()) break;
            foreach (var window in Windows())
            {
                if (before.Contains(window) || moved.Contains(window) || !Belongs(window, app, key)) continue;
                if (!MoveTo(window, screen)) continue;
                if (moved.Count == 0) firstMove = clock.ElapsedMilliseconds;
                moved.Add(window);
            }
            if (moved.Count == 0 && clock.ElapsedMilliseconds > 8000)
            {
                var front = GetForegroundWindow();
                if (!before.Contains(front) && Windows().Contains(front) && MoveTo(front, screen)) return true;
            }
        }
        return moved.Count > 0;
    }

    private delegate bool WindowVisitor(nint window, nint parameter);
    [StructLayout(LayoutKind.Sequential)] private struct Rect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] private static extern bool EnumWindows(WindowVisitor visitor, nint parameter);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(nint window, StringBuilder text, int max);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowTextLength(nint window);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint window);
    [DllImport("user32.dll")] private static extern nint GetWindow(nint window, uint command);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern nint GetWindowLongPtr(nint window, int index);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint window, out uint process);
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool ShowWindow(nint window, int mode);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint window);
    [DllImport("user32.dll")] private static extern bool IsZoomed(nint window);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint window, out Rect rect);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(nint window, int attribute, out int value, int size);
    [DllImport("kernel32.dll")] private static extern nint OpenProcess(uint access, bool inherit, uint process);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(nint handle);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern bool QueryFullProcessImageName(nint process, int flags, StringBuilder text, ref int size);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern int GetApplicationUserModelId(nint process, ref uint length, StringBuilder text);
#endif
}
