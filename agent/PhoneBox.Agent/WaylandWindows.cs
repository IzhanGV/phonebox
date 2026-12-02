using System.Text.Json;

namespace PhoneBox.Agent;

/// <summary>
/// The window in front under the Wayland desktops that can be asked for it: sway (swaymsg) and Hyprland (hyprctl). KDE
/// Plasma has its own route (the KWin script) and GNOME offers no way, so there this finds nothing and the rules that
/// need a window stay off, as before.
/// </summary>
internal static class WaylandWindows
{
    internal sealed record Front(string Title, bool Fullscreen, string? Class);

    /// <param name="run">Runs a tool and gives its output, or null when it is missing or fails.</param>
    /// <param name="env">Reads an environment variable.</param>
    internal static Front? Read(Func<string, string[], string?> run, Func<string, string?> env)
    {
        try
        {
            if (!string.IsNullOrEmpty(env("HYPRLAND_INSTANCE_SIGNATURE")) && run("hyprctl", ["activewindow", "-j"]) is { } hypr && Hyprland(hypr) is { } h) return h;
            if (!string.IsNullOrEmpty(env("SWAYSOCK")) && run("swaymsg", ["-t", "get_tree"]) is { } tree) return Sway(tree);
        }
        catch (JsonException) { }
        return null;
    }

    /// <summary>hyprctl activewindow -j: "{}" or an empty answer when no window has the focus.</summary>
    internal static Front? Hyprland(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var w = doc.RootElement;
        if (w.ValueKind != JsonValueKind.Object || !w.TryGetProperty("title", out var title)) return null;
        var full = w.TryGetProperty("fullscreen", out var f) && f.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.Number => f.GetInt32() > 0,
            _ => false,
        };
        return new Front(title.GetString() ?? "", full, w.TryGetProperty("class", out var c) && c.GetString() is { Length: > 0 } cls ? cls : null);
    }

    /// <summary>swaymsg -t get_tree: the focused window is the leaf with "focused": true (a container can be focused too, and has no app).</summary>
    internal static Front? Sway(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return Find(doc.RootElement);
    }

    private static Front? Find(JsonElement node)
    {
        if (node.ValueKind != JsonValueKind.Object) return null;
        foreach (var key in new[] { "nodes", "floating_nodes" })
            if (node.TryGetProperty(key, out var kids) && kids.ValueKind == JsonValueKind.Array)
                foreach (var kid in kids.EnumerateArray())
                    if (Find(kid) is { } found) return found;
        if (!(node.TryGetProperty("focused", out var focused) && focused.ValueKind == JsonValueKind.True)) return null;
        var app = node.TryGetProperty("app_id", out var id) && id.ValueKind == JsonValueKind.String ? id.GetString() : null;
        if (string.IsNullOrEmpty(app) && node.TryGetProperty("window_properties", out var props) && props.TryGetProperty("class", out var cls)) app = cls.GetString();
        if (string.IsNullOrEmpty(app)) return null; // a workspace or container that has the focus: no window
        var full = node.TryGetProperty("fullscreen_mode", out var mode) && mode.ValueKind == JsonValueKind.Number && mode.GetInt32() > 0;
        return new Front(node.TryGetProperty("name", out var name) ? name.GetString() ?? "" : "", full, app);
    }
}
