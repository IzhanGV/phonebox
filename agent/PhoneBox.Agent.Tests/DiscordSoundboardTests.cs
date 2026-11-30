using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging.Abstractions;
using PhoneBox.Agent;
using Xunit;

/// <summary>The Discord widget's Soundboard tab (#922): read only in a call, played only from that list, with Control.</summary>
public sealed class DiscordSoundboardTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("phonebox-discord-sounds-").FullName;
    private string ConfigPath => Path.Combine(_dir, "config.json");
    private int _writes;

    public void Dispose() { try { Directory.Delete(_dir, recursive: true); } catch { } }

    private ConfigStore Store(bool control = true, bool allowControl = false, string type = "discord", bool pageEnabled = true)
    {
        File.WriteAllText(ConfigPath, JsonSerializer.Serialize(new
        {
            discord = new { enabled = true, clientId = "1", clientSecret = "s", allowControl },
            pages = new[]
            {
                new { id = "p", title = "P", enabled = pageEnabled, widgets = new object[] { new { id = "d", type, x = 0, y = 0, w = 12, h = 6, options = new { control, layout = "focus" } } } },
                new { id = "q", title = "Q", enabled = true, widgets = Array.Empty<object>() },
            },
        }));
        File.SetLastWriteTimeUtc(ConfigPath, DateTime.UtcNow.AddMinutes(++_writes));
        return new ConfigStore(ConfigPath);
    }

    private static DiscordMonitor Monitor(ConfigStore store, string? channel = "500")
    {
        var m = new DiscordMonitor(store, NullLogger<DiscordMonitor>.Instance);
        m.PublishPoll(0, false, false, new(true, null, "me", false, false, channel, channel is null ? null : "Game night", "voice", [], [], []));
        return m;
    }

    private const string List = """
        [
          {"sound_id":"1","name":"quack","volume":1,"emoji_id":null,"emoji_name":"🦆","guild_id":"0","available":true},
          {"sound_id":"11","name":"gg","volume":1,"emoji_id":null,"emoji_name":"🎉","guild_id":"900","available":true}
        ]
        """;

    // ---- the list ----

    [Fact]
    public void The_list_keeps_ids_names_unicode_emoji_and_the_server_only()
    {
        var sounds = DiscordMonitor.ParseSounds(JsonNode.Parse("""
            [
              {"sound_id":"1","name":"quack","volume":0.5,"emoji_id":null,"emoji_name":"🦆","guild_id":"0","available":true,"user":{"id":"7","username":"maker"}},
              {"sound_id":"2","name":"airhorn","emoji_name":"📯"},
              {"sound_id":"11","name":"gg","emoji_id":"123","emoji_name":"pepe","guild_id":"900","available":true},
              {"sound_id":"12","name":"gone","guild_id":"900","available":false},
              {"sound_id":"../x","name":"bad id"},
              {"sound_id":"13","name":"  "},
              {"sound_id":"14","name":"a\nb\u0007c","guild_id":900},
              {"sound_id":"1","name":"quack again","guild_id":"0"},
              {"sound_id":"15","name":"0123456789012345678901234567890123456789"},
              "not a sound"
            ]
            """));
        Assert.Equal(
        [
            new DiscordSound("1", "quack", "🦆", null),      // Discord's own: no server ("0")
            new DiscordSound("2", "airhorn", "📯", null),    // no guild_id at all
            new DiscordSound("11", "gg", null, "900"),       // a server's custom emoji is an image: left out
            new DiscordSound("14", "a b c", null, "900"),    // control characters → spaces; a number id is read too
            new DiscordSound("15", "01234567890123456789012345678901", null, null),
        ], sounds);
        // nothing else of Discord's answer reaches the phone (the creator, the volume)
        var json = JsonSerializer.Serialize(sounds, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.DoesNotContain("maker", json);
        Assert.DoesNotContain("volume", json);
    }

    [Fact]
    public void A_wrapped_list_is_read_and_anything_else_is_empty()
    {
        Assert.Single(DiscordMonitor.ParseSounds(JsonNode.Parse("""{"sounds":[{"sound_id":"1","name":"quack"}]}""")));
        Assert.Empty(DiscordMonitor.ParseSounds(JsonNode.Parse("""{"message":"no"}""")));
        Assert.Empty(DiscordMonitor.ParseSounds(null));
    }

    [Fact]
    public void The_list_is_bounded()
    {
        var many = new JsonArray([.. Enumerable.Range(1, 1000).Select(i => (JsonNode)new JsonObject { ["sound_id"] = i.ToString(), ["name"] = "s" + i })]);
        Assert.Equal(DiscordMonitor.SoundsMax, DiscordMonitor.ParseSounds(many).Count);
    }

    [Fact]
    public async Task Outside_a_voice_channel_Discord_is_not_asked()
    {
        var m = Monitor(Store(), channel: null);
        await WithDiscord(m, async discord =>
        {
            Assert.Equal("noCall", Code(await m.SoundsAsync(discord.Ct)));
            Assert.False(discord.HasRequest()); // nothing was sent
        });
    }

    [Fact]
    public async Task Without_a_Discord_widget_on_an_enabled_page_the_tab_is_off()
    {
        Assert.Equal("off", Code(await Monitor(Store(pageEnabled: false)).SoundsAsync(CancellationToken.None)));
        Assert.Equal("off", Code(await Monitor(Store(type: "discord-bar")).SoundsAsync(CancellationToken.None)));
    }

    [Fact]
    public async Task The_list_is_read_once_and_kept_for_a_while()
    {
        var m = Monitor(Store());
        await WithDiscord(m, async discord =>
        {
            var first = m.SoundsAsync(discord.Ct);
            await discord.Answer(await discord.Request("GET_SOUNDBOARD_SOUNDS"), List);
            var answer = Json(await first);
            Assert.True((bool?)answer["ready"]);
            Assert.True((bool?)answer["control"]);
            Assert.Equal(2, answer["sounds"]!.AsArray().Count);
            Assert.True((bool?)Json(await m.SoundsAsync(discord.Ct))["ready"]);
            Assert.False(discord.HasRequest()); // the second look came from the cache
        });
    }

    [Fact]
    public async Task A_command_Discord_does_not_know_turns_only_the_soundboard_off_for_a_while()
    {
        var m = Monitor(Store());
        await WithDiscord(m, async discord =>
        {
            var first = m.SoundsAsync(discord.Ct);
            await discord.Refuse(await discord.Request("GET_SOUNDBOARD_SOUNDS"), "Invalid command: GET_SOUNDBOARD_SOUNDS");
            var answer = Json(await first);
            Assert.Equal("unavailable", (string?)answer["code"]);
            Assert.Equal("Invalid command: GET_SOUNDBOARD_SOUNDS", (string?)answer["error"]);
            Assert.Equal("unavailable", Code(await m.SoundsAsync(discord.Ct)));
            Assert.False(discord.HasRequest()); // not asked again every 2 s
        });
    }

    // ---- playing ----

    [Fact]
    public async Task A_listed_sound_plays_with_the_server_it_came_from()
    {
        var m = Monitor(Store());
        await WithDiscord(m, async discord =>
        {
            await Listed(m, discord);
            var play = m.PlaySoundAsync("11", "900");
            var r = await discord.Request("PLAY_SOUNDBOARD_SOUND");
            Assert.Equal("""{"sound_id":"11","guild_id":"900"}""", r["args"]!.ToJsonString());
            await discord.Answer(r, "null");
            Assert.Null(await play);
            // Discord's own sound goes without a server
            play = m.PlaySoundAsync("1", null);
            r = await discord.Request("PLAY_SOUNDBOARD_SOUND");
            Assert.Equal("""{"sound_id":"1"}""", r["args"]!.ToJsonString());
            await discord.Answer(r, "null");
            Assert.Null(await play);
        });
    }

    [Theory]
    [InlineData("99", "900")]  // not listed
    [InlineData("11", null)]   // listed, but for another server
    [InlineData("11", "901")]
    [InlineData("1", "900")]   // Discord's own, claimed for a server
    [InlineData(null, null)]
    public async Task Anything_but_a_listed_sound_is_refused_without_asking_Discord(string? id, string? guild)
    {
        var m = Monitor(Store());
        await WithDiscord(m, async discord =>
        {
            await Listed(m, discord);
            Assert.Equal("unknown", (await m.PlaySoundAsync(id, guild))?.Code);
            Assert.False(discord.HasRequest());
        });
    }

    [Fact]
    public async Task Nothing_plays_before_the_list_was_read()
    {
        var m = Monitor(Store());
        await WithDiscord(m, async discord =>
        {
            Assert.Equal("unknown", (await m.PlaySoundAsync("1", null))?.Code);
            Assert.False(discord.HasRequest());
        });
    }

    [Theory]
    [InlineData(false, false, "discord", "off")]     // no Control anywhere
    [InlineData(false, false, "discord-bar", "off")] // the bar's Control is for mute, deafen and leave only
    [InlineData(false, true, "discord", null)]       // Settings › General › Discord › allow control
    [InlineData(true, false, "discord", null)]       // the widget's Control
    public async Task Playing_needs_the_same_Control_as_mute_and_deafen(bool control, bool allowControl, string type, string? expected)
    {
        // the list is read with the widget on screen; then the settings change
        var store = Store(control: true);
        var m = Monitor(store);
        await WithDiscord(m, async discord =>
        {
            await Listed(m, discord);
            var bar = type == "discord-bar";
            File.WriteAllText(ConfigPath, JsonSerializer.Serialize(new
            {
                discord = new { enabled = true, clientId = "1", clientSecret = "s", allowControl },
                pages = new[]
                {
                    new { id = "p", title = "P", enabled = true, widgets = new object[]
                    {
                        new { id = "d", type = "discord", x = 0, y = 0, w = 12, h = 5, options = new { control = !bar && control, layout = "focus" } },
                        new { id = "b", type = "discord-bar", x = 0, y = 5, w = 12, h = 1, options = new { control = bar } },
                    } },
                },
            }));
            File.SetLastWriteTimeUtc(ConfigPath, DateTime.UtcNow.AddMinutes(++_writes));
            await Until(() => DiscordMonitor.WidgetControl(store.Get()) == (!bar && control));
            var play = m.PlaySoundAsync("1", null);
            if (expected is null)
            {
                await discord.Answer(await discord.Request("PLAY_SOUNDBOARD_SOUND"), "null");
                Assert.Null(await play);
            }
            else
            {
                Assert.Equal(expected, (await play)?.Code);
                Assert.False(discord.HasRequest());
            }
        });
    }

    [Fact]
    public async Task Discords_refusal_is_passed_on_as_it_says_it()
    {
        var m = Monitor(Store());
        await WithDiscord(m, async discord =>
        {
            await Listed(m, discord);
            var play = m.PlaySoundAsync("11", "900");
            await discord.Refuse(await discord.Request("PLAY_SOUNDBOARD_SOUND"), "You are on cooldown");
            var e = await play;
            Assert.Equal("refused", e?.Code);
            Assert.Equal("You are on cooldown", e?.Error);
        });
    }

    [Fact]
    public async Task Out_of_the_channel_nothing_plays()
    {
        var m = Monitor(Store());
        await WithDiscord(m, async discord =>
        {
            await Listed(m, discord);
            m.PublishPoll(0, false, false, new(true, null, "me", false, false, null, null, null, [], [], []));
            Assert.Equal("noCall", (await m.PlaySoundAsync("1", null))?.Code);
            Assert.False(discord.HasRequest());
        });
    }

    [Fact]
    public async Task The_list_does_not_outlive_the_connection()
    {
        var m = Monitor(Store());
        await WithDiscord(m, async discord => await Listed(m, discord));
        Assert.Equal("notConnected", (await m.PlaySoundAsync("1", null))?.Code);
        // connected again: a sound from the old connection's list is unknown until the list is read again
        await WithDiscord(m, async discord =>
        {
            m.PublishPoll(0, false, false, new(true, null, "me", false, false, "500", "Game night", "voice", [], [], []));
            Assert.Equal("unknown", (await m.PlaySoundAsync("1", null))?.Code);
            Assert.False(discord.HasRequest());
        });
    }

    // ---- over a pipe that stands in for Discord ----

    private static async Task Listed(DiscordMonitor m, FakeDiscord discord)
    {
        var read = m.SoundsAsync(discord.Ct);
        await discord.Answer(await discord.Request("GET_SOUNDBOARD_SOUNDS"), List);
        Assert.True((bool?)Json(await read)["ready"]);
    }

    private static string? Code(object answer) => (string?)Json(answer)["code"];

    private static JsonObject Json(object o) => JsonNode.Parse(JsonSerializer.Serialize(o))!.AsObject();

    private static async Task Until(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++) await Task.Delay(25);
        Assert.True(condition());
    }

    private sealed class FakeDiscord(Stream s, CancellationToken ct)
    {
        public CancellationToken Ct => ct;
        private Task<int>? _peek;
        private readonly byte[] _first = new byte[1];

        /// <summary>Whether the agent sent anything within a short wait.</summary>
        public bool HasRequest()
        {
            _peek ??= s.ReadAsync(_first, 0, 1, ct);
            return _peek.Wait(300);
        }

        public async Task<JsonObject> Request(string cmd)
        {
            var head = new byte[8];
            if (_peek is { } peek)
            {
                await peek;
                _peek = null;
                head[0] = _first[0];
                await s.ReadExactlyAsync(head.AsMemory(1), ct);
            }
            else await s.ReadExactlyAsync(head, ct);
            var body = new byte[BitConverter.ToInt32(head, 4)];
            await s.ReadExactlyAsync(body, ct);
            var r = JsonNode.Parse(Encoding.UTF8.GetString(body))!.AsObject();
            Assert.Equal(cmd, (string?)r["cmd"]);
            return r;
        }

        public Task Answer(JsonObject request, string data) =>
            Send(new() { ["cmd"] = (string?)request["cmd"], ["nonce"] = (string?)request["nonce"], ["data"] = JsonNode.Parse(data) });

        public Task Refuse(JsonObject request, string message) =>
            Send(new() { ["cmd"] = (string?)request["cmd"], ["evt"] = "ERROR", ["nonce"] = (string?)request["nonce"], ["data"] = new JsonObject { ["code"] = 4002, ["message"] = message } });

        private async Task Send(JsonObject o)
        {
            var body = Encoding.UTF8.GetBytes(o.ToJsonString());
            var buf = new byte[8 + body.Length];
            BitConverter.TryWriteBytes(buf.AsSpan(0, 4), 1);
            BitConverter.TryWriteBytes(buf.AsSpan(4, 4), body.Length);
            body.CopyTo(buf, 8);
            await s.WriteAsync(buf, ct);
        }
    }

    private static async Task WithDiscord(DiscordMonitor monitor, Func<FakeDiscord, Task> test)
    {
        var name = "pbsb-" + Guid.NewGuid().ToString("N")[..12]; // short: macOS puts the socket under $TMPDIR
        await using var server = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        await using var client = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        await Task.WhenAll(server.WaitForConnectionAsync(cts.Token), client.ConnectAsync(cts.Token));
        monitor._io = client;
        var loop = monitor.ReadLoop(client, cts.Token);
        await test(new(server, cts.Token));
        cts.Cancel();
        try { await loop; } catch (OperationCanceledException) { }
    }
}
