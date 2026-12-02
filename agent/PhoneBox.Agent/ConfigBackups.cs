using System.Globalization;
using System.Text.RegularExpressions;

namespace PhoneBox.Agent;

/// <summary>
/// Copies of the settings file in a "backups" folder next to it, kept so that settings lost to an update or a mistake
/// can be put back from Settings. A copy is taken when the agent starts, before it replaces itself, before a restore
/// and on request; one identical to the newest copy is not taken again, and only the newest <see cref="Keep"/> stay.
/// The copies are as private as the settings file (they hold the same keys).
/// </summary>
public sealed record BackupRestoreRequest(string Name);

public static partial class ConfigBackups
{
    public const int Keep = 30;

    public sealed record Entry(string Name, long Bytes, long At, string Reason);

    [GeneratedRegex(@"^config-(\d{8}-\d{6})-([a-z0-9.-]{1,40})\.json$")]
    private static partial Regex NameRx();

    private static string Folder(ConfigStore store) => System.IO.Path.Combine(store.DataDir, "backups");

    /// <summary>Takes a copy of the settings now; the file name, or null when nothing was copied (no file, or the same as the newest copy).</summary>
    public static string? Snapshot(ConfigStore store, string reason)
    {
        try
        {
            if (!File.Exists(store.Path)) return null;
            reason = Regex.Replace(reason.ToLowerInvariant(), "[^a-z0-9.]+", "-").Trim('-');
            if (reason.Length is 0 or > 40) reason = reason.Length == 0 ? "copy" : reason[..40].Trim('-');
            var folder = Folder(store);
            Directory.CreateDirectory(folder);
            var bytes = File.ReadAllBytes(store.Path);
            if (List(store).FirstOrDefault() is { } newest
                && File.ReadAllBytes(System.IO.Path.Combine(folder, newest.Name)).AsSpan().SequenceEqual(bytes)) return null;
            var name = $"config-{DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}-{reason}.json";
            var target = System.IO.Path.Combine(folder, name);
            if (File.Exists(target)) return null; // two copies in the same second
            using (var dst = AppPaths.CreatePrivate(target)) dst.Write(bytes);
            foreach (var old in List(store).Skip(Keep))
                try { File.Delete(System.IO.Path.Combine(folder, old.Name)); } catch { }
            return name;
        }
        catch { return null; } // a copy that cannot be taken must never stop the agent or an update
    }

    /// <summary>The copies, newest first.</summary>
    public static List<Entry> List(ConfigStore store)
    {
        var folder = Folder(store);
        if (!Directory.Exists(folder)) return [];
        var list = new List<Entry>();
        foreach (var file in new DirectoryInfo(folder).EnumerateFiles("config-*.json"))
        {
            if (NameRx().Match(file.Name) is not { Success: true } m) continue;
            var at = DateTime.TryParseExact(m.Groups[1].Value, "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)
                ? new DateTimeOffset(t).ToUnixTimeMilliseconds() : 0;
            list.Add(new Entry(file.Name, file.Length, at, m.Groups[2].Value));
        }
        return list.OrderByDescending(e => e.Name, StringComparer.Ordinal).ToList();
    }

    /// <summary>Puts a copy back as the settings (the current ones are copied first); an error text, or null when done.</summary>
    public static string? Restore(ConfigStore store, string name)
    {
        if (!NameRx().IsMatch(name ?? "")) return "That is not one of the copies";
        var file = System.IO.Path.Combine(Folder(store), name!);
        if (!File.Exists(file)) return "That copy no longer exists";
        Snapshot(store, "before-restore");
        return store.Save(File.ReadAllText(file));
    }
}
