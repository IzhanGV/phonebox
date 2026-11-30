using System.Text.Json.Nodes;

namespace PhoneBox.Agent;

/// <param name="GuildId">The server the sound comes from; null for Discord's own sounds, which every server has.</param>
/// <param name="Emoji">The sound's emoji when it is a Unicode one; a server's custom emoji is left out (it would be an image).</param>
public sealed record DiscordSound(string Id, string Name, string? Emoji, string? GuildId);

/// <summary>
/// The Discord widget's Soundboard tab (Side by side layout): the sounds you can play in the voice channel you are in,
/// from Discord's GET_SOUNDBOARD_SOUNDS, played with PLAY_SOUNDBOARD_SOUND. Both are covered by the permissions
/// PhoneBox already asks for (rpc, rpc.voice.write), so Discord asks for no new approval. The list is read only while
/// the tab is on screen and you are in a voice channel, and kept for a short while; the phone gets ids, names, emoji and
/// the server only. A sound plays only from that list, for the server it came from, and only with the same Control as
/// mute and deafen. What Discord refuses (its cooldown, Nitro for another server's sound, a channel without the
/// soundboard) is passed on as Discord says it.
/// </summary>
public sealed partial class DiscordMonitor
{
    /// <summary>The most sounds sent to the phone (Discord's own plus up to 48 per server, over a few servers).</summary>
    internal const int SoundsMax = 300;
    /// <summary>How long a list read from Discord is reused before it is asked for again.</summary>
    internal int SoundsCacheMs = 30_000; // internal: tests make it old
    /// <summary>After Discord didn't know the command (an older or changed Discord): how long before it is asked again.</summary>
    internal int SoundsRetryMs = 5 * 60_000;

    // guarded by _lock; cleared when the connection ends
    private List<DiscordSound> _sounds = [];
    private long _soundsAt;
    private string? _soundsError; // Discord refused the list: kept for SoundsRetryMs, so a tab on screen doesn't ask every 2 s
    private long _soundsErrorAt;
    private readonly SemaphoreSlim _soundsRead = new(1, 1); // one read at a time: two widgets on screen share it

    /// <summary>The tab answers only while Discord is on and a Discord widget is on an enabled page.</summary>
    internal static bool SoundsWanted(AgentConfig cfg) =>
        cfg.Discord.Enabled && cfg.Widgets(enabledPagesOnly: true).Any(w => w.Type == "discord");

    private void ClearSounds()
    {
        lock (_lock) { _sounds = []; _soundsAt = 0; _soundsError = null; _soundsErrorAt = 0; }
    }

    /// <summary>
    /// What the tab shows: <c>code</c> says why there are no sounds (off, notConnected, noCall, unavailable), in the
    /// panel's language; <c>error</c> is Discord's own words. <c>control</c>: whether a tap may play one.
    /// </summary>
    public async Task<object> SoundsAsync(CancellationToken ct)
    {
        var cfg = config.Get();
        if (!SoundsWanted(cfg)) return new { ready = false, code = "off" };
        var control = ControlAllowed(cfg, "sound");
        if (!_snap.Connected) return new { ready = false, code = "notConnected", error = _snap.Error };
        if (_snap.ChannelId is null) return new { ready = false, code = "noCall", control };
        var (sounds, error) = await ReadSounds(ct);
        return error is not null
            ? new { ready = false, code = "unavailable", error, control }
            : new { ready = true, sounds, control };
    }

    /// <summary>The list, from the cache while it is fresh; otherwise read from Discord.</summary>
    internal async Task<(List<DiscordSound> Sounds, string? Error)> ReadSounds(CancellationToken ct)
    {
        await _soundsRead.WaitAsync(ct);
        try
        {
            lock (_lock)
            {
                var now = Environment.TickCount64;
                if (_soundsError is not null && now - _soundsErrorAt < SoundsRetryMs) return ([], _soundsError);
                if (_soundsAt != 0 && now - _soundsAt < SoundsCacheMs) return (_sounds, null);
            }
            try
            {
                var list = ParseSounds(await Request("GET_SOUNDBOARD_SOUNDS", null, null, ct));
                lock (_lock) { _sounds = list; _soundsAt = Environment.TickCount64; _soundsError = null; }
                return (list, null);
            }
            catch (TimeoutException) { return ([], "Discord did not answer"); } // asked again on the next look
            // the connection ended meanwhile: not Discord's answer, so nothing is kept
            catch (Exception ex) when (ex is not OperationCanceledException && _io is null) { return ([], ex.Message); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Discord answered with a refusal (an unknown command after an update, or no permission): nothing else
                // in the widget depends on it, and it is not asked again for a while
                log.LogDebug("discord: soundboard: {Msg}", ex.Message);
                lock (_lock) { _soundsError = ex.Message; _soundsErrorAt = Environment.TickCount64; _sounds = []; _soundsAt = 0; }
                return ([], ex.Message);
            }
        }
        finally { _soundsRead.Release(); }
    }

    /// <summary>
    /// GET_SOUNDBOARD_SOUNDS' answer: a list of soundboard sound objects (also accepted wrapped as <c>{"sounds": […]}</c>).
    /// A sound Discord marks unavailable is left out, and so is anything that doesn't look like one: only numeric ids,
    /// names cut to 32 characters, a Unicode emoji up to 16 characters, at most <see cref="SoundsMax"/>.
    /// </summary>
    internal static List<DiscordSound> ParseSounds(JsonNode? answer)
    {
        var items = answer as JsonArray ?? (answer as JsonObject)?["sounds"] as JsonArray;
        if (items is null) return [];
        var list = new List<DiscordSound>();
        var seen = new HashSet<(string, string?)>();
        foreach (var n in items)
        {
            if (n is not JsonObject o || o["available"]?.GetValueKind() == System.Text.Json.JsonValueKind.False) continue;
            var id = Snowflake(o["sound_id"]);
            var name = JsonStr(o["name"])?.Trim();
            if (id is null || string.IsNullOrEmpty(name)) continue;
            // Discord's own sounds come without a server, or with 0
            var guild = Snowflake(o["guild_id"]) is { } g && g != "0" ? g : null;
            if (!seen.Add((id, guild))) continue;
            var emoji = JsonStr(o["emoji_name"]) is { Length: > 0 and <= 16 } e && Snowflake(o["emoji_id"]) is null ? e : null;
            list.Add(new DiscordSound(id, Printable(name.Length > 32 ? name[..32] : name), emoji, guild));
            if (list.Count == SoundsMax) break;
        }
        return list;
    }

    /// <summary>A Discord id: digits only, as Discord sends them (a string, or a number in some answers).</summary>
    private static string? Snowflake(JsonNode? n)
    {
        var s = JsonStr(n) ?? (n is JsonValue v && v.TryGetValue<ulong>(out var u) ? u.ToString(System.Globalization.CultureInfo.InvariantCulture) : null);
        return s is { Length: > 0 and <= 24 } && s.All(char.IsAsciiDigit) ? s : null;
    }

    private static string Printable(string s) => string.Concat(s.Select(c => char.IsControl(c) ? ' ' : c));

    /// <summary>
    /// Plays a sound in the voice channel you are in. Only with Control (as mute and deafen), only a sound from the
    /// list the agent read, and with the server it came from; Discord's own refusal (cooldown, Nitro, a channel
    /// without the soundboard) is passed on. Code: off, notConnected, noCall, unknown, refused.
    /// </summary>
    public async Task<DiscordShareError?> PlaySoundAsync(string? id, string? guild)
    {
        if (!ControlAllowed(config.Get(), "sound") || !SoundsWanted(config.Get()))
            return new("off", "controlling Discord is turned off in the widget's settings and in Settings › General › Discord");
        if (!_snap.Connected) return new("notConnected", "Discord is not connected");
        DiscordSound? sound;
        lock (_lock) sound = _sounds.FirstOrDefault(s => s.Id == id && s.GuildId == (string.IsNullOrEmpty(guild) ? null : guild));
        if (sound is null) return new("unknown", "not a sound Discord listed");
        await _act.WaitAsync();
        try
        {
            // checked again: the widget's option may have gone off, or you left the channel, while this press was queued
            if (!ControlAllowed(config.Get(), "sound") || !SoundsWanted(config.Get())) return new("off", "controlling Discord is turned off");
            if (_snap.ChannelId is null) return new("noCall", "join a voice channel to play sounds");
            var args = new JsonObject { ["sound_id"] = sound.Id };
            if (sound.GuildId is not null) args["guild_id"] = sound.GuildId;
            await Request("PLAY_SOUNDBOARD_SOUND", args, null, CancellationToken.None);
            log.LogInformation("discord: sound {Sound}", sound.Id);
            return null;
        }
        catch (Exception ex) { return new("refused", ex.Message); }
        finally { _act.Release(); }
    }
}
