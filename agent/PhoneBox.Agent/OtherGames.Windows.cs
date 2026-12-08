using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace PhoneBox.Agent;

/// <summary>
/// Windows: the games the Xbox app and the Riot Client installed, and the Start menu and desktop shortcuts, which find a
/// game installed anywhere and give a game on a drive the program its own shortcut starts.
/// </summary>
public sealed partial class OtherGames
{
    /// <summary>A shortcut of the Start menu or the desktop: its name and the program it starts.</summary>
    internal sealed record Link(string Name, string Target, string? Args);

    /// <summary>A start other than the game's own program: a launcher's program, its arguments, and who must have signed it.</summary>
    internal sealed record Starter(string Exe, string? Args = null, string? SignedBy = null);

    /// <summary>Overridable for tests: the shortcuts of this computer (read only along with the real launchers).</summary>
    internal Func<IEnumerable<Link>>? Links { get; init; }
    /// <summary>Overridable for tests: whether a program carries a valid signature of this publisher.</summary>
    internal Func<string, string, bool> SignedBy { get; init; } = (exe, who) => OperatingSystem.IsWindows() && Signed(exe, who);

    private List<Link> ReadLinks()
    {
        try
        {
            if (Links is not null) return Links().ToList();
            return Launchers == DefaultLaunchers && OperatingSystem.IsWindows() ? DefaultLinks() : [];
        }
        catch (Exception ex) { log.LogDebug("could not read the shortcuts: {Msg}", ex.Message); return []; }
    }

    // ------------------------------------------------------------------ Xbox (Microsoft Store games)

    /// <summary>
    /// The games of the Xbox app: every folder of a drive's games folder (XboxGames, or the one its .GamingRoot file
    /// names) with a game's MicrosoftGame.config and a package manifest. They start by their app id, as the Start menu does.
    /// </summary>
    internal static IEnumerable<Found> FromXbox(IEnumerable<string> roots, Func<string, bool>? isLink = null)
    {
        foreach (var root in roots)
        {
            var holder = Path.Combine(root, GamingRoot(root) ?? "XboxGames");
            if (!Directory.Exists(holder)) continue;
            foreach (var dir in Folders(holder, MaxGamesPerFolder))
            {
                Found? g = null;
                try { g = XboxGame(dir, isLink); } catch { }
                if (g is not null) yield return g;
            }
        }
    }

    // "RGBX", a count, then the folder as zero-ended UTF-16
    private static string? GamingRoot(string root)
    {
        try
        {
            var file = new FileInfo(Path.Combine(root, ".GamingRoot"));
            if (!file.Exists || file.Length is < 10 or > 1024) return null;
            var bytes = File.ReadAllBytes(file.FullName);
            if (Encoding.ASCII.GetString(bytes, 0, 4) != "RGBX") return null;
            var name = Encoding.Unicode.GetString(bytes, 8, (bytes.Length - 8) & ~1).Split('\0')[0].Trim('\\', '/');
            return name.Length > 0 && !name.Contains("..") && !Path.IsPathRooted(name) ? name : null;
        }
        catch { return null; }
    }

    private static Found? XboxGame(string dir, Func<string, bool>? isLink)
    {
        var content = Path.Combine(dir, "Content");
        if (!Usable(content, isLink)) return null;
        var config = Xml(Path.Combine(content, "MicrosoftGame.config"));
        var manifest = Xml(Path.Combine(content, "appxmanifest.xml"));
        if (config is null || manifest is null) return null;
        XElement? Named(XDocument d, string name) => d.Descendants().FirstOrDefault(e => e.Name.LocalName == name);
        var identity = Named(manifest, "Identity");
        var package = identity?.Attribute("Name")?.Value;
        var publisher = identity?.Attribute("Publisher")?.Value;
        var app = Named(manifest, "Application")?.Attribute("Id")?.Value;
        if (package is null || publisher is null || app is null || !Plain(package) || !Plain(app)) return null;
        var shown = Named(config, "ShellVisuals")?.Attribute("DefaultDisplayName")?.Value;
        var name = string.IsNullOrWhiteSpace(shown) || shown.StartsWith("ms-resource:", StringComparison.OrdinalIgnoreCase)
            ? Path.GetFileName(dir) : shown.Trim();
        var exe = ProgramIn(content, Named(config, "Executable")?.Attribute("Name")?.Value);
        // the package's own logo (a program's icon is often the engine's plain one), the biggest it names that is there
        var logo = new[] { "Square480x480Logo", "Square150x150Logo", "StoreLogo" }
            .Select(a => Named(config, "ShellVisuals")?.Attribute(a)?.Value)
            .Where(f => f is not null && f.EndsWith(".png", StringComparison.OrdinalIgnoreCase) && !f.Contains("..") && !Path.IsPathRooted(f))
            .Select(f => Path.Combine(content, f!.Replace('\\', Path.DirectorySeparatorChar)))
            .FirstOrDefault(File.Exists);
        return new Found(IdOf(dir), name, "xbox", dir, exe, $@"shell:AppsFolder\{package}_{PublisherHash(publisher)}!{app}", Logo: logo);

        static bool Plain(string s) => s.Length is > 0 and < 200 && s.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_');
    }

    private static XDocument? Xml(string file)
    {
        var info = new FileInfo(file);
        return info.Exists && info.Length <= 1 << 20 ? XDocument.Load(file) : null;
    }

    /// <summary>The publisher part of a package family name: the start of the publisher's SHA-256 in Windows' base 32.</summary>
    internal static string PublisherHash(string publisher)
    {
        var hash = SHA256.HashData(Encoding.Unicode.GetBytes(publisher));
        var bits = string.Concat(hash.Take(8).Select(b => Convert.ToString(b, 2).PadLeft(8, '0'))) + "0";
        return string.Concat(Enumerable.Range(0, 13).Select(i => "0123456789abcdefghjkmnpqrstvwxyz"[Convert.ToInt32(bits.Substring(i * 5, 5), 2)]));
    }

    // ------------------------------------------------------------------ Riot Client

    /// <summary>
    /// The games of the Riot Client (League of Legends, Teamfight Tactics, VALORANT...), from the records it keeps under
    /// ProgramData. They start through the Riot Client, which must carry Riot's signature (<see cref="SignedBy"/>): its
    /// folder can be changed by any account of the computer, so the permissions check of other games would refuse it.
    /// </summary>
    internal static IEnumerable<Found> FromRiot(string data, Func<string, bool>? isLink = null)
    {
        var installs = Path.Combine(data, "RiotClientInstalls.json");
        if (!File.Exists(installs) || new FileInfo(installs).Length > 1 << 20) yield break;
        string? client = null;
        using (var doc = JsonDocument.Parse(File.ReadAllText(installs)))
            foreach (var key in new[] { "rc_default", "rc_live" })
                if (client is null && doc.RootElement.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String) client = v.GetString();
        if (client is null || Path.GetDirectoryName(client) is not { } home || !Usable(home, isLink) || ProgramIn(home, client) is not { } exe) yield break;
        var metadata = Path.Combine(data, "Metadata");
        if (!Directory.Exists(metadata)) yield break;
        foreach (var folder in Directory.EnumerateDirectories(metadata, "*.live").Take(50))
        {
            var product = Path.GetFileName(folder)[..^".live".Length];
            if (!Regex.IsMatch(product, "^[a-z0-9_]{2,60}$")) continue;
            var settings = new FileInfo(Path.Combine(folder, Path.GetFileName(folder) + ".product_settings.yaml"));
            if (!settings.Exists || settings.Length > 1 << 20) continue;
            var text = File.ReadAllText(settings.FullName);
            string? Value(string key) => Regex.Match(text, "^" + key + ":\\s*\"([^\"\r\n]*)\"", RegexOptions.Multiline) is { Success: true } m ? m.Groups[1].Value : null;
            var dir = Value("product_install_full_path");
            if (dir is null || !Usable(dir, isLink)) continue;
            var name = Value("shortcut_name") is { Length: > 4 } link ? Path.GetFileNameWithoutExtension(link) : product;
            yield return new Found(IdOf(dir), name, "riot", dir, PickExe(dir, name), null,
                new Starter(exe, $"--launch-product={product} --launch-patchline=live", "Riot Games"));
        }
    }

    // ------------------------------------------------------------------ shortcuts

    /// <summary>
    /// Adds what the shortcuts know: a found game with the name of a shortcut starts as that shortcut does (Soulframe's
    /// files are on one drive and its launcher in the user's folder), and a shortcut to a program whose folder looks like
    /// a game adds that game, wherever it is installed.
    /// </summary>
    internal static List<Found> WithShortcuts(List<Found> games, IEnumerable<Link> links)
    {
        static string Key(string name) => new(name.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
        var list = games.ToList();
        var budget = new Budget(MaxFoldersPerDrive);
        foreach (var link in links)
        {
            if (link.Target.Replace('/', '\\').Contains(@"\steamapps\", StringComparison.OrdinalIgnoreCase) || NotTheGame(link.Target)
                || Path.GetDirectoryName(link.Target) is not { } dir || !Usable(dir) || ProgramIn(dir, link.Target) is not { } exe) continue;
            var same = list.FindIndex(g => Key(g.Name) == Key(link.Name));
            if (same >= 0)
            {
                // only a game found on a drive: a launcher's record already says how its games start
                if (list[same].Source == "drive")
                    list[same] = list[same] with { Name = link.Name, Start = new Starter(exe, string.IsNullOrWhiteSpace(link.Args) ? null : link.Args) };
                continue;
            }
            var norm = Norm(dir);
            if (list.Any(g => norm.StartsWith(Norm(g.Dir), StringComparison.OrdinalIgnoreCase) || Norm(g.Dir).StartsWith(norm, StringComparison.OrdinalIgnoreCase))) continue;
            // a launcher is not a game, though it carries game stores' libraries
            if (link.Name.Contains("Launcher", StringComparison.OrdinalIgnoreCase)) continue;
            if (!LooksLikeAGame(dir, dir, new Budget(MaxFoldersPerGame, budget))) continue;
            list.Add(new Found(IdOf(dir), link.Name, "drive", dir, exe, null,
                string.IsNullOrWhiteSpace(link.Args) ? null : new Starter(exe, link.Args)));
        }
        return list;
    }

    [SupportedOSPlatform("windows")]
    private static List<Link> DefaultLinks()
    {
        var links = new List<Link>();
        if (Type.GetTypeFromProgID("WScript.Shell") is not { } type) return links;
        dynamic shell = Activator.CreateInstance(type)!;
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        foreach (var folder in new[] { Environment.SpecialFolder.Programs, Environment.SpecialFolder.CommonPrograms,
                     Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory })
        {
            var root = Environment.GetFolderPath(folder);
            if (root.Length == 0 || !Directory.Exists(root)) continue;
            var options = new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 3, IgnoreInaccessible = true };
            foreach (var file in Directory.EnumerateFiles(root, "*.lnk", options).Take(500))
            {
                try
                {
                    dynamic lnk = shell.CreateShortcut(file);
                    string target = lnk.TargetPath, args = lnk.Arguments;
                    if (target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && Local(target)
                        && !target.StartsWith(windows, StringComparison.OrdinalIgnoreCase))
                        links.Add(new Link(Path.GetFileNameWithoutExtension(file), target, args));
                }
                catch { }
            }
        }
        return links;
    }

    // ------------------------------------------------------------------ signature

    [StructLayout(LayoutKind.Sequential)]
    private struct TrustFile
    {
        public int Size;
        [MarshalAs(UnmanagedType.LPWStr)] public string Path;
        public IntPtr Handle, Subject;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TrustData
    {
        public int Size;
        public IntPtr Policy, Sip;
        public int Ui, Revocation, Choice;
        public IntPtr File;
        public int State;
        public IntPtr StateData, Url;
        public int Flags, Context;
        public IntPtr Settings;
    }

    [DllImport("wintrust.dll")]
    private static extern int WinVerifyTrust(IntPtr window, ref Guid action, ref TrustData data);

    /// <summary>The program's signature is valid (Windows checks the file against it) and its signer is this publisher.</summary>
    [SupportedOSPlatform("windows")]
    private static bool Signed(string exe, string publisher)
    {
        var file = Marshal.AllocHGlobal(Marshal.SizeOf<TrustFile>());
        try
        {
            Marshal.StructureToPtr(new TrustFile { Size = Marshal.SizeOf<TrustFile>(), Path = exe }, file, false);
            // no window, no revocation lookup over the network, a file
            var data = new TrustData { Size = Marshal.SizeOf<TrustData>(), Ui = 2, Choice = 1, File = file, Flags = 0x1000 };
            var verify = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
            if (WinVerifyTrust(new IntPtr(-1), ref verify, ref data) != 0) return false;
#pragma warning disable SYSLIB0057 // there is no loader for the certificate of a signed program
            using var cert = X509Certificate.CreateFromSignedFile(exe);
#pragma warning restore SYSLIB0057
            return cert.Subject.Contains("O=\"" + publisher, StringComparison.Ordinal) || cert.Subject.Contains("O=" + publisher, StringComparison.Ordinal);
        }
        catch { return false; }
        finally { Marshal.DestroyStructure<TrustFile>(file); Marshal.FreeHGlobal(file); }
    }
}
