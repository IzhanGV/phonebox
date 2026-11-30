using System.Globalization;
using System.Text.Json.Nodes;

namespace PhoneBox.Agent;

public sealed record DiscordDevice(string Id, string Name);
/// <param name="Volume">How loud you hear this person, 0–200 % (Discord's own scale).</param>
/// <param name="Muted">Muted for you only.</param>
public sealed record DiscordUserVolume(string Id, string Name, double Volume, bool Muted);
/// <summary>Discord's voice settings, shown on a tap on a name in a Discord widget.</summary>
public sealed record DiscordVoice(double InputVolume, double OutputVolume, string? InputDevice, string? OutputDevice,
    IReadOnlyList<DiscordDevice> Inputs, IReadOnlyList<DiscordDevice> Outputs,
    bool NoiseSuppression, bool EchoCancellation, bool AutomaticGain, IReadOnlyList<DiscordUserVolume> Users, string? Self = null);

public sealed partial class DiscordMonitor
{
    /// <summary>The voice setting actions; only a Discord widget's "voice" option (or the global switch) allows them.</summary>
    internal static readonly string[] VoiceActions =
        ["inputvolume", "outputvolume", "inputdevice", "outputdevice", "noise", "echo", "gain", "uservolume", "usermute"];

    /// <summary>Voice settings are read and changed only while a Discord widget on an enabled page offers them.</summary>
    public static bool VoiceControl(AgentConfig cfg) => cfg.Discord.AllowControl
        || cfg.Widgets(enabledPagesOnly: true).Any(w => w.Type is "discord" or "discord-bar" && w.Bool("voice") == true);

    /// <summary>GET_VOICE_SETTINGS (and the answer to SET_VOICE_SETTINGS) with the people of the current channel.</summary>
    internal static DiscordVoice? VoiceOf(JsonNode? vs, IReadOnlyList<DiscordUserVolume> users, string? self = null)
    {
        if (vs?["input"] is not JsonObject input || vs["output"] is not JsonObject output) return null;
        static List<DiscordDevice> Devices(JsonObject side) => (side["available_devices"] as JsonArray ?? [])
            .Select(d => new DiscordDevice(JsonStr(d?["id"]) ?? "", JsonStr(d?["name"]) ?? ""))
            .Where(d => d.Id.Length > 0).ToList();
        static bool Flag(JsonNode? n) => n?.GetValueKind() == System.Text.Json.JsonValueKind.True;
        return new DiscordVoice(Number(input["volume"]) ?? 0, Number(output["volume"]) ?? 0,
            JsonStr(input["device_id"]), JsonStr(output["device_id"]), Devices(input), Devices(output),
            Flag(vs["noise_suppression"]), Flag(vs["echo_cancellation"]), Flag(vs["automatic_gain_control"]), users, self);
    }

    /// <summary>The other people in the current channel with the volume you hear them at.</summary>
    internal static List<DiscordUserVolume> UserVolumesOf(JsonNode? voiceStates, string? self) => (voiceStates as JsonArray ?? [])
        .Select(v => new DiscordUserVolume(JsonStr(v?["user"]?["id"]) ?? "",
            JsonStr(v?["nick"]) ?? JsonStr(v?["user"]?["global_name"]) ?? JsonStr(v?["user"]?["username"]) ?? "?", Number(v?["volume"]) ?? 100,
            v?["mute"]?.GetValueKind() == System.Text.Json.JsonValueKind.True))
        .Where(u => u.Id.Length > 0 && u.Id != self).ToList();

    private static double? Number(JsonNode? n) =>
        n?.GetValueKind() == System.Text.Json.JsonValueKind.Number ? double.Parse(n.ToJsonString(), CultureInfo.InvariantCulture) : null;

    /// <summary>
    /// The SET_VOICE_SETTINGS arguments for a voice action, or null when the value does not fit: volumes are clamped to
    /// Discord's ranges and a device must be one Discord reported.
    /// </summary>
    internal static JsonObject? VoiceArgs(string action, string? value, DiscordVoice voice)
    {
        double? Volume(double max) => double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && double.IsFinite(v)
            ? Math.Clamp(v, 0, max) : null;
        bool? On() => value switch { "true" => true, "false" => false, _ => null };
        return action switch
        {
            "inputvolume" => Volume(100) is { } v ? new JsonObject { ["input"] = new JsonObject { ["volume"] = v } } : null,
            "outputvolume" => Volume(200) is { } v ? new JsonObject { ["output"] = new JsonObject { ["volume"] = v } } : null,
            "inputdevice" => voice.Inputs.Any(d => d.Id == value) ? new JsonObject { ["input"] = new JsonObject { ["device_id"] = value } } : null,
            "outputdevice" => voice.Outputs.Any(d => d.Id == value) ? new JsonObject { ["output"] = new JsonObject { ["device_id"] = value } } : null,
            "noise" => On() is { } b ? new JsonObject { ["noise_suppression"] = b } : null,
            "echo" => On() is { } b ? new JsonObject { ["echo_cancellation"] = b } : null,
            "gain" => On() is { } b ? new JsonObject { ["automatic_gain_control"] = b } : null,
            _ => null,
        };
    }

    /// <summary>The person as "uservolume" or "usermute" would leave them, or null when the value does not fit.</summary>
    internal static DiscordUserVolume? UserChange(string action, string? value, DiscordUserVolume person) => action switch
    {
        "uservolume" when double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && double.IsFinite(v)
            => person with { Volume = Math.Clamp(v, 0, 200) },
        "usermute" when value is "true" or "false" => person with { Muted = value == "true" },
        _ => null,
    };

    /// <summary>Runs one voice action. <paramref name="user"/> names the person for "uservolume" and "usermute".</summary>
    private async Task<string?> VoiceActAsync(DiscordSnapshot s, string action, string? user, string? value)
    {
        if (s.Voice is not { } voice) return "Discord has not reported its voice settings yet";
        if (action is "uservolume" or "usermute")
        {
            if (voice.Users.FirstOrDefault(u => u.Id == user) is not { } person || UserChange(action, value, person) is not { } changed)
                return "unknown person or value";
            var request = new JsonObject { ["user_id"] = user };
            if (action == "uservolume") request["volume"] = changed.Volume; else request["mute"] = changed.Muted;
            await Request("SET_USER_VOICE_SETTINGS", request, null, CancellationToken.None);
            lock (_lock)
            {
                _voiceRev++;
                if (_snap.Voice is { } now)
                    _snap = _snap with { Voice = now with { Users = [.. now.Users.Select(u => u.Id == user ? changed : u)] } };
            }
            return null;
        }
        if (VoiceArgs(action, value, voice) is not { } args) return "unknown device or value";
        ApplyVoice(await Request("SET_VOICE_SETTINGS", args, null, CancellationToken.None));
        return null;
    }
}
