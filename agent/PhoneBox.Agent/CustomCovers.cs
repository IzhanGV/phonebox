using System.Globalization;

namespace PhoneBox.Agent;

/// <summary>
/// Your own covers for the Game library: a picture chosen in the settings page for one game (Steam's or one found outside
/// Steam), shown on its button in place of any other. One per game, kept like the wallpaper (JPEG, PNG or WEBP) under the
/// config folder and named after the game's id; it stays when the game is uninstalled, for when it comes back.
/// </summary>
public sealed class CustomCovers(string? dir = null)
{
    private readonly string _dir = dir ?? Path.Combine(AppPaths.ConfigDir, "custom-covers");
    private readonly Lock _gate = new();
    private readonly Dictionary<string, WallpaperStore> _stores = new(StringComparer.Ordinal);

    /// <summary>The file name for a game id: a Steam app id (digits) or a found game's ("x:" and 16 hex digits). Anything
    /// else has none, so no text from a request becomes a path.</summary>
    internal static string? Name(string? id) => id switch
    {
        { Length: > 0 and <= 10 } when id.All(char.IsAsciiDigit) => "steam-" + id,
        { Length: 18 } when id.StartsWith("x:", StringComparison.Ordinal) && id[2..].All(char.IsAsciiHexDigitLower) => "x-" + id[2..],
        _ => null,
    };

    private static string? IdOf(string name) =>
        (name.StartsWith("steam-", StringComparison.Ordinal) ? name[6..] : name.StartsWith("x-", StringComparison.Ordinal) ? "x:" + name[2..] : null)
        is { } id && Name(id) == name ? id : null;

    private WallpaperStore? For(string? id)
    {
        if (Name(id) is not { } name) return null;
        lock (_gate)
        {
            if (!_stores.TryGetValue(name, out var store)) _stores[name] = store = new WallpaperStore(_dir, name, "cover");
            return store;
        }
    }

    public (byte[] Bytes, string ContentType)? Read(string? id) => For(id)?.Read();

    /// <returns>An error message, or null on success.</returns>
    public string? Save(string? id, byte[]? bytes) => For(id) is { } store ? store.Save(bytes) : "Unknown game";

    public string? Remove(string? id) => For(id) is { } store ? store.Remove() : "Unknown game";

    /// <summary>The games with a cover of their own, each with a value that changes with the picture (as text: it does not
    /// fit a JavaScript number).</summary>
    public IReadOnlyDictionary<string, string> All()
    {
        var all = new Dictionary<string, string>(StringComparer.Ordinal);
        try
        {
            if (!Directory.Exists(_dir)) return all;
            foreach (var file in Directory.EnumerateFiles(_dir))
                if (IdOf(Path.GetFileNameWithoutExtension(file)) is { } id && For(id)!.Revision() is { } rev)
                    all[id] = rev.ToString(CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return all;
    }
}
