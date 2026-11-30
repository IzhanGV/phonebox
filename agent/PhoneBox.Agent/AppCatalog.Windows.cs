#if WINDOWS
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace PhoneBox.Agent;

/// <summary>
/// Windows: the apps of the Start menu (the shell's Applications folder, so desktop programs and Store apps alike),
/// their icons, and opening one on a chosen screen.
/// </summary>
public sealed partial class AppCatalog
{
    private const string AppsFolder = @"shell:AppsFolder\";

    // the screen asked for last wins: an earlier request still waiting for the app's window gives up
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> _placing = new();

    /// <summary>
    /// Brings the app's window forward when it has one, otherwise starts it; with a screen number the window goes there,
    /// for a new one as soon as it appears (the request does not wait for that).
    /// </summary>
    private string? OpenOnWindows(AppEntry app, int? screen, CancellationToken ct)
    {
        var key = app.Path[AppsFolder.Length..];
        var turn = _placing.AddOrUpdate(app.Id, 1, (_, n) => n + 1);
        var running = AppWindows.Find(app, key);
        if (running != 0)
        {
            if (screen is { } there) AppWindows.MoveTo(running, there);
            var focused = WindowsDeckNative.FocusWindow(running);
            log.LogInformation("app {Name} brought forward from the phone: {Result}", app.Name, focused ? "ok" : "failed");
            return focused ? null : $"Could not bring {app.Name} forward";
        }
        if (ct.IsCancellationRequested) return $"Could not open {app.Name}";
        var before = AppWindows.Windows().ToHashSet();
        try
        {
            Shortcuts.LetTheNewWindowComeForward();
            // explorer with the entry as its single argument: what the Start menu does, no shell and nothing from the request
            var start = new System.Diagnostics.ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe")) { WorkingDirectory = AppPaths.NeutralCwd };
            start.ArgumentList.Add(app.Path);
            System.Diagnostics.Process.Start(start)?.Dispose();
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or IOException)
        {
            log.LogWarning("app {Name} not opened: {Msg}", app.Name, e.Message);
            return $"Could not open {app.Name}";
        }
        log.LogInformation("app {Name} opened from the phone", app.Name);
        if (screen is { } target)
            _ = Task.Run(async () =>
            {
                try
                {
                    var placed = await AppWindows.PlaceWhenOpenedAsync(app, key, before, target, () => _placing[app.Id] != turn);
                    log.LogInformation("app {Name} on screen {Screen}: {Result}", app.Name, target, placed ? "ok" : "no window moved");
                }
                catch (Exception e) { log.LogWarning("app {Name} not moved: {Msg}", app.Name, e.Message); }
            });
        return null;
    }

    private List<AppEntry> WindowsApps() => OnStaThread(() =>
    {
        var found = new List<AppEntry>();
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
        dynamic items = shell.NameSpace("shell:AppsFolder").Items();
        foreach (dynamic item in items)
        {
            string name = item.Name, key = item.Path;
            var target = item.ExtendedProperty("System.Link.TargetParsingPath") as string;
            if (!IsWindowsApp(name, key, target)) continue;
            var path = AppsFolder + key;
            found.Add(new AppEntry(IdOf(path), name, path, string.IsNullOrEmpty(target) ? null : target));
        }
        return found;
    }, [], e => log.LogWarning("apps list not read: {Msg}", e));

    private static byte[]? WindowsIcon(AppEntry app) => OnStaThread<byte[]?>(() =>
    {
        var iid = typeof(IShellItemImageFactory).GUID;
        SHCreateItemFromParsingName(app.Path, 0, ref iid, out var factory);
        // SIIGBF_ICONONLY | SIIGBF_BIGGERSIZEOK
        if (factory.GetImage(new NativeSize { Width = 96, Height = 96 }, 0x4 | 0x1, out var handle) != 0) return null;
        try
        {
            if (GetObject(handle, Marshal.SizeOf<NativeBitmap>(), out var info) == 0 || info.Width <= 0 || info.Height == 0) return null;
            int width = info.Width, height = Math.Abs(info.Height);
            using var bitmap = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
            var data = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, bitmap.PixelFormat);
            try
            {
                // a negative height asks for the rows from the top down, whichever way the bitmap holds them
                var header = new BitmapHeader { Size = Marshal.SizeOf<BitmapHeader>(), Width = width, Height = -height, Planes = 1, BitCount = 32 };
                var screen = GetDC(0);
                try { if (GetDIBits(screen, handle, 0, (uint)height, data.Scan0, ref header, 0) == 0) return null; }
                finally { ReleaseDC(0, screen); }
            }
            finally { bitmap.UnlockBits(data); }
            using var png = new MemoryStream();
            bitmap.Save(png, ImageFormat.Png);
            return png.ToArray();
        }
        finally { DeleteObject(handle); }
    }, null);

    /// <summary>The shell's objects want a single-threaded apartment; a hung shell extension is not waited for forever.</summary>
    private static T OnStaThread<T>(Func<T> work, T otherwise, Action<string>? failed = null)
    {
        var result = otherwise;
        var thread = new Thread(() => { try { result = work(); } catch (Exception e) { failed?.Invoke(e.Message); } }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        if (thread.Join(20_000)) return result;
        failed?.Invoke("the shell did not answer in 20 s");
        return otherwise;
    }

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        [PreserveSig] int GetImage(NativeSize size, int flags, out nint bitmap);
    }
    [StructLayout(LayoutKind.Sequential)] private struct NativeSize { public int Width, Height; }
    [StructLayout(LayoutKind.Sequential)] private struct NativeBitmap { public int Type, Width, Height, WidthBytes; public ushort Planes, BitsPixel; public nint Bits; }
    [StructLayout(LayoutKind.Sequential)] private struct BitmapHeader
    {
        public int Size, Width, Height; public ushort Planes, BitCount;
        public int Compression, SizeImage, XPelsPerMeter, YPelsPerMeter, ColorsUsed, ColorsImportant;
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    private static extern void SHCreateItemFromParsingName(string path, nint context, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory item);
    [DllImport("gdi32.dll")] private static extern int GetObject(nint handle, int size, out NativeBitmap bitmap);
    [DllImport("gdi32.dll")] private static extern int GetDIBits(nint dc, nint bitmap, uint start, uint lines, nint bits, ref BitmapHeader info, uint usage);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint handle);
    [DllImport("user32.dll")] private static extern nint GetDC(nint window);
    [DllImport("user32.dll")] private static extern int ReleaseDC(nint window, nint dc);
}
#endif
