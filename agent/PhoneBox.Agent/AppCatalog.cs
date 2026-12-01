using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace PhoneBox.Agent;

/// <summary><paramref name="Target"/> is, on Windows, the program a Start menu entry starts (none for a Store app).</summary>
public sealed record AppEntry(string Id, string Name, string Path, string? Target = null);

/// <summary>
/// The applications installed on the computer, for the All apps widget: the list, their icons and opening one.
/// The phone only ever sends an app's id; the agent looks it up in its own scan, so a request cannot name a path or a
/// command. Opening apps is allowed only while an All apps widget is on one of the pages. macOS (app bundles), Linux
/// (the menu's launchers, see AppCatalog.Linux.cs) and Windows (the Start menu, see AppCatalog.Windows.cs).
/// </summary>
public sealed partial class AppCatalog(ConfigStore config, ILogger<AppCatalog> log)
{
    public const string WidgetType = "apps";
    private const long RescanMs = 5 * 60_000;
    private const long EmptyRescanMs = 3_000;
    private readonly Lock _firstScan = new();

    private readonly Lock _lock = new();
    private IReadOnlyList<AppEntry> _apps = [];
    private Dictionary<string, AppEntry> _byId = [];
    private long _scannedAt = long.MinValue / 2;
    private int _scanning;
    private sealed record IconEntry(byte[]? Png, long At);
    private readonly ConcurrentDictionary<string, IconEntry> _icons = new();
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _iconGates = new(); // one conversion per app at a time
    private readonly SemaphoreSlim _iconSlots = new(2); // icon conversion spawns sips / qlmanage: at most two at a time

    /// <summary>
    /// How long a failed conversion is remembered before it is tried again (a timeout on a busy computer). Shorter than
    /// the panel's one retry after 15 s (widgets/pc.js), so that retry gets a fresh attempt instead of the cached failure.
    /// </summary>
    internal long FailureRetryMs { get; init; } = 10_000;

    /// <summary>For tests: the conversion instead of sips / Quick Look.</summary>
    internal Func<AppEntry, byte[]?> Converter { get; init; } = MakeIcon;

    /// <summary>Linux: each launcher's icon name, by app id, from the last scan.</summary>
    private Dictionary<string, string?> _linuxIcons = [];

    /// <summary>Folders scanned for .app bundles (top level and one folder deep, e.g. /Applications/Utilities).</summary>
    internal IReadOnlyList<string> Roots { get; init; } = OperatingSystem.IsMacOS()
        ? ["/Applications", "/System/Applications", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Applications")]
        : [];

#if WINDOWS
    public static bool Supported => true;
#else
    public static bool Supported => OperatingSystem.IsMacOS() || OperatingSystem.IsLinux();
#endif

    /// <summary>The computer's screens an app can be opened on (Windows only; elsewhere the system decides).</summary>
    public static IReadOnlyList<ScreenInfo> Screens() =>
#if WINDOWS
        AppWindows.Screens();
#else
        [];
#endif

    /// <summary>A file name that looks like an installer's or a document, not an app one would open from the phone.</summary>
    internal static bool IsWindowsApp(string name, string key, string? target)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(key) || key.Contains("://")) return false;
        if (name.Contains("uninstall", StringComparison.OrdinalIgnoreCase) || name.Contains("desinstalar", StringComparison.OrdinalIgnoreCase)) return false;
        // a Start menu entry for a help page, a web link or a read-me
        var file = string.IsNullOrEmpty(target) ? key : target;
        return !new[] { ".url", ".htm", ".html", ".chm", ".txt", ".pdf", ".rtf", ".md" }.Any(x => file.EndsWith(x, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Convert all icons in the background after a scan (off in tests, which scan fake bundles).</summary>
    internal bool WarmIcons { get; init; } = true;

    /// <summary>Only while an All apps widget is on a page that is shown (like AllowKill): hiding the page turns opening off.</summary>
    public bool OpenAllowed() => config.Get().Widgets(enabledPagesOnly: true).Any(w => w.Type == WidgetType);

    /// <summary>The installed apps by name. The first call scans; later calls return the last scan and rescan in the background.</summary>
    public IReadOnlyList<AppEntry> List()
    {
        // callers that arrive during the first scan wait for it instead of starting their own
        lock (_firstScan)
        {
            bool first;
            lock (_lock) first = _byId.Count == 0 && _scannedAt < 0;
            if (first) { Rescan(); return _apps; }
        }
        // an empty list is a scan that did not work: it is tried again soon
        var every = _apps.Count == 0 ? EmptyRescanMs : RescanMs;
        if (Environment.TickCount64 - Volatile.Read(ref _scannedAt) > every && Interlocked.CompareExchange(ref _scanning, 1, 0) == 0)
            _ = Task.Run(() => { try { Rescan(); } finally { Volatile.Write(ref _scanning, 0); } });
        return _apps;
    }

    public AppEntry? Find(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        List();
        lock (_lock) return _byId.GetValueOrDefault(id);
    }

    /// <summary>For tests: the Linux launcher folders instead of the system's.</summary>
    internal IEnumerable<string>? LinuxDirs { get; init; }

    internal void Rescan()
    {
        var found = new Dictionary<string, AppEntry>(StringComparer.Ordinal);
        var icons = new Dictionary<string, string?>(StringComparer.Ordinal);
        if (OperatingSystem.IsLinux() || LinuxDirs is not null)
            foreach (var l in ReadLaunchers(LinuxDirs ?? LinuxRoots(), Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP"), Language()))
            {
                var entry = new AppEntry(IdOf(l.Path), l.Name, l.Path);
                if (found.TryAdd(entry.Id, entry)) icons[entry.Id] = l.Icon;
            }
        foreach (var root in Roots)
            foreach (var app in Bundles(root))
            {
                var entry = new AppEntry(IdOf(app), System.IO.Path.GetFileNameWithoutExtension(app), app);
                found.TryAdd(entry.Id, entry);
            }
#if WINDOWS
        // only the real catalogue: a test names its own folders
        if (LinuxDirs is null && Roots.Count == 0)
            foreach (var entry in WindowsApps()) found.TryAdd(entry.Id, entry);
#endif
        var list = found.Values.OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase).ToList();
        lock (_lock)
        {
            _apps = list;
            _byId = found;
            _linuxIcons = icons;
            _scannedAt = Environment.TickCount64;
        }
        if (Supported && WarmIcons && Interlocked.CompareExchange(ref _warming, 1, 0) == 0)
            _ = Task.Run(async () => { try { await WarmIconsAsync(list); } finally { Volatile.Write(ref _warming, 0); } });
    }

    private int _warming;

    /// <summary>
    /// Converts the icons one after another in the background, so the phone gets them from the cache: a first
    /// conversion (sips / Quick Look) can take longer than the phone waits for an image on a busy computer.
    /// </summary>
    private async Task WarmIconsAsync(IReadOnlyList<AppEntry> apps)
    {
        foreach (var a in apps)
        {
            if (TryCached(a.Id, out _)) continue;
            try { await IconAsync(a.Id, CancellationToken.None); } catch { }
        }
    }

    private static IEnumerable<string> Bundles(string root)
    {
        if (!Directory.Exists(root)) yield break;
        IEnumerable<string> dirs;
        try { dirs = Directory.EnumerateDirectories(root).ToList(); } catch { yield break; }
        foreach (var d in dirs)
        {
            if (System.IO.Path.GetFileName(d).StartsWith('.')) continue; // hidden apps and folders are helpers, not apps to open
            if (d.EndsWith(".app", StringComparison.OrdinalIgnoreCase)) { yield return d; continue; }
            IEnumerable<string> inner;
            try { inner = Directory.EnumerateDirectories(d, "*.app").Where(a => !System.IO.Path.GetFileName(a).StartsWith('.')).ToList(); } catch { continue; }
            foreach (var a in inner) yield return a;
        }
    }

    /// <summary>A short id that stays the same for the same bundle path.</summary>
    internal static string IdOf(string path) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(path)))[..16];

    /// <summary>Opens (or brings forward) an app from the last scan; returns an error message, or null when it worked.</summary>
    public string? Open(string id, CancellationToken ct = default, int? screen = null, bool fromRule = false)
    {
        if (!Supported) return "Opening apps is not supported on this computer";
        // a rule is the computer's own setting; the phone may open apps only while the widget is on a page
        if (!fromRule && !OpenAllowed()) return "Add an All apps widget to a page to open apps from the phone";
        if (Find(id) is not { } app) return "Unknown app";
#if !WINDOWS
        // here the system places the window: settings brought from a Windows computer still open their app
        screen = null;
#endif
        if (screen is { } n && (n < 1 || n > Screens().Count)) return "That screen is not connected";
#if WINDOWS
        if (app.Path.StartsWith(AppsFolder, StringComparison.Ordinal)) return OpenOnWindows(app, screen, ct);
#endif
        if (OperatingSystem.IsLinux())
        {
            if (!File.Exists(app.Path)) return $"{app.Name} is no longer installed";
            // the launcher's own file as a single argument: gio runs its Exec line, no shell and nothing from the request
#if WINDOWS
            string[]? command = null;
#else
            var command = LinuxOpenCommand(app.Path, Sh.Which);
#endif
            if (command is null) return "Opening apps needs gio (GLib) or kioclient (KDE)";
            var started = Launch(command, 10_000, ct);
            log.LogInformation("app {Name} opened from the phone: {Result}", app.Name, started ? "ok" : "failed");
            return started ? null : $"Could not open {app.Name}";
        }
        if (!Directory.Exists(app.Path)) return $"{app.Name} is no longer installed";
        // open(1) with the bundle path as a single argument: no shell, nothing from the request but the id.
        var ok = Launch(["/usr/bin/open", app.Path], 10_000, ct);
        log.LogInformation("app {Name} opened from the phone: {Result}", app.Name, ok ? "ok" : "failed");
        return ok ? null : $"Could not open {app.Name}";
    }

    /// <summary>
    /// A 96 px PNG of the app's icon. Successes are kept; a failure is kept for <see cref="FailureRetryMs"/>, then the
    /// next request converts again.
    /// </summary>
    public async Task<byte[]?> IconAsync(string id, CancellationToken ct)
    {
        if (!Supported || Find(id) is not { } app) return null;
        if (TryCached(id, out var cached)) return cached;
        // background warming and a phone request can ask for the same app at once: the second waits for the first
        var gate = _iconGates.GetOrAdd(id, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            if (TryCached(id, out cached)) return cached;
            await _iconSlots.WaitAsync(ct);
            try
            {
                Dictionary<string, string?> linuxIcons;
                lock (_lock) linuxIcons = _linuxIcons;
                var png = linuxIcons.TryGetValue(id, out var icon) && Converter == MakeIcon ? LinuxIcon(icon) : Converter(app);
                _icons[id] = new IconEntry(png, Environment.TickCount64);
                return png;
            }
            finally { _iconSlots.Release(); }
        }
        finally { gate.Release(); }
    }

    private bool TryCached(string id, out byte[]? png)
    {
        png = null;
        if (!_icons.TryGetValue(id, out var e)) return false;
        if (e.Png is null && Environment.TickCount64 - e.At >= FailureRetryMs) return false; // failed a while ago: try again
        png = e.Png;
        return true;
    }

    private static byte[]? MakeIcon(AppEntry app)
    {
#if WINDOWS
        if (app.Path.StartsWith(AppsFolder, StringComparison.Ordinal)) return WindowsIcon(app);
#endif
        var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "phonebox-app-icons");
        var id = IdOf(app.Path);
        // converters write to names of their own; only a finished PNG is moved (renamed) to the cached name, so a reader
        // never sees a half-written file, now or after a restart
        var tmp = System.IO.Path.Combine(dir, $"{id}.{Guid.NewGuid():N}.tmp.png");
        var ql = System.IO.Path.Combine(dir, $"ql-{id}-{Guid.NewGuid():N}");
        try
        {
            Directory.CreateDirectory(dir);
            var out1 = System.IO.Path.Combine(dir, id + ".png");
            if (File.Exists(out1)) return File.ReadAllBytes(out1);

            // 1) the icon file the bundle names in Info.plist (.icns)
            var plist = System.IO.Path.Combine(app.Path, "Contents", "Info.plist");
            var iconName = File.Exists(plist) ? Run(3000, "/usr/bin/plutil", "-extract", "CFBundleIconFile", "raw", "-o", "-", plist)?.Trim() : null;
            if (!string.IsNullOrEmpty(iconName))
            {
                if (!iconName.EndsWith(".icns", StringComparison.OrdinalIgnoreCase)) iconName += ".icns";
                var icns = System.IO.Path.Combine(app.Path, "Contents", "Resources", System.IO.Path.GetFileName(iconName));
                if (File.Exists(icns) && Run(8000, "/usr/bin/sips", "-s", "format", "png", "--resampleWidth", "96", icns, "--out", tmp) is not null && File.Exists(tmp))
                    return Publish(tmp, out1);
            }

            // 2) apps whose icon lives only in an asset catalog: Quick Look renders the bundle's icon
            Directory.CreateDirectory(ql);
            Run(10_000, "/usr/bin/qlmanage", "-t", "-s", "96", "-o", ql, app.Path);
            if (Directory.EnumerateFiles(ql, "*.png").FirstOrDefault() is { } thumb) return Publish(thumb, out1);
        }
        catch { }
        finally
        {
            try { File.Delete(tmp); } catch { }
            try { if (Directory.Exists(ql)) Directory.Delete(ql, true); } catch { }
        }
        return null;
    }

    private static byte[] Publish(string finished, string target)
    {
        File.Move(finished, target, overwrite: true); // a rename within the folder: atomic
        return File.ReadAllBytes(target);
    }

    /// <summary>
    /// Starts an app through a launcher tool (gio launch) and waits only for the tool: the app it starts keeps the
    /// tool's output pipes, so they are drained in the background and never waited for (reading them to the end would
    /// wait until the app closes, and leaving them unread could fill them and stall the app).
    /// </summary>
    internal static bool Launch(string[] command, int timeoutMs, CancellationToken ct = default)
    {
        Process? p = null;
        try
        {
            var psi = new ProcessStartInfo(command[0])
            {
                RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, WorkingDirectory = AppPaths.NeutralCwd,
            };
            foreach (var a in command[1..]) psi.ArgumentList.Add(a);
            // a request that went away while the launchers were looked up starts nothing
            if (ct.IsCancellationRequested) return false;
            p = Process.Start(psi);
            if (p is null) return false;
            var started = p;
            p = null; // released below, once both the pipes and this method are done with it
            var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var drains = Task.WhenAll(Drain(started.StandardOutput.BaseStream), Drain(started.StandardError.BaseStream));
            _ = Task.WhenAll(drains, done.Task).ContinueWith(_ => started.Dispose(), TaskScheduler.Default);
            try
            {
                // the phone that asked may go away (the request is cancelled): the tool is not waited for any longer
                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
                deadline.CancelAfter(timeoutMs);
                try { started.WaitForExitAsync(deadline.Token).GetAwaiter().GetResult(); }
                catch (OperationCanceledException) { try { started.Kill(); } catch { } return false; } // the tool only, never the app
                return started.ExitCode == 0;
            }
            finally { done.SetResult(); }
        }
        catch { p?.Dispose(); return false; }
    }

    private static async Task Drain(Stream stream)
    {
        var buffer = new byte[4096];
        try { while (await stream.ReadAsync(buffer) > 0) { } } catch { }
    }

    private static string? Run(int timeoutMs, string exe, params string[] args)
    {
        try
        {
            var psi = new ProcessStartInfo(exe) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            foreach (var a in args) psi.ArgumentList.Add(a);
            using var p = Process.Start(psi)!;
            var output = p.StandardOutput.ReadToEndAsync();
            _ = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(timeoutMs)) { try { p.Kill(true); } catch { } return null; }
            return p.ExitCode == 0 ? output.Result : null;
        }
        catch { return null; }
    }
}
