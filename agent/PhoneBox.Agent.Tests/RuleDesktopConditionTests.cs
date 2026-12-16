using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using PhoneBox.Agent;
using Xunit;

namespace PhoneBox.Agent.Tests;

/// <summary>The conditions that read the front window and the sound output, and the rules of earlier builds of this fork.</summary>
public class RuleDesktopConditionTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "pb-rulecond-" + Guid.NewGuid().ToString("N"));
    private readonly PushStore _push;
    private readonly RuleEngine _engine;

    public RuleDesktopConditionTests()
    {
        Directory.CreateDirectory(_dir);
        var path = Path.Combine(_dir, "config.json");
        File.WriteAllText(path, "{}");
        var cfg = new ConfigStore(path);
        _push = new PushStore(NullLogger<PushStore>.Instance, Path.Combine(_dir, "push.json"));
        _engine = new RuleEngine(cfg, _push,
            new SessionMonitor(NullLogger<SessionMonitor>.Instance), new MediaMonitor(NullLogger<MediaMonitor>.Instance),
            new SystemMonitor(NullLogger<SystemMonitor>.Instance), new PrivacyMonitor(NullLogger<PrivacyMonitor>.Instance),
            new CalendarMonitor(cfg, NullLogger<CalendarMonitor>.Instance), new ObsMonitor(cfg, NullLogger<ObsMonitor>.Instance),
            new QuotaMonitor(NullLogger<QuotaMonitor>.Instance), new GitHubMonitor(NullLogger<GitHubMonitor>.Instance),
            new BatteryMonitor(NullLogger<BatteryMonitor>.Instance), new PingMonitor(), new AudioControl(),
            NullLogger<RuleEngine>.Instance);
    }

    public void Dispose()
    {
        _push.Dispose();
        Directory.Delete(_dir, true);
    }


    [Fact]
    public void X11WindowReadsTheTitleAndFullScreen()
    {
        static Func<string, string[], string?> Tools(string? id, string? props, string? title) => (tool, args) =>
            tool == "xprop" ? props : args[0] == "getactivewindow" ? id : title;

        Assert.Equal(("Video - YouTube", true), RuleEngine.X11Window(Tools("4194311\n",
            "_NET_WM_STATE(ATOM) = _NET_WM_STATE_FULLSCREEN\n_NET_WM_WINDOW_TYPE(ATOM) = _NET_WM_WINDOW_TYPE_NORMAL\n", "Video - YouTube\n")));
        Assert.Equal(("Editor", false), RuleEngine.X11Window(Tools("7", "_NET_WM_STATE(ATOM) = _NET_WM_STATE_FOCUSED\n", "Editor\n")));
        // no xprop: the title still counts
        Assert.Equal(("Editor", false), RuleEngine.X11Window(Tools("7", null, "Editor")));
        Assert.Null(RuleEngine.X11Window(Tools("7", "_NET_WM_WINDOW_TYPE(ATOM) = _NET_WM_WINDOW_TYPE_DESKTOP\n", "Desktop")));
        Assert.Null(RuleEngine.X11Window(Tools("7", "_NET_WM_WINDOW_TYPE(ATOM) = _NET_WM_WINDOW_TYPE_DOCK\n", "Panel")));
        Assert.Null(RuleEngine.X11Window(Tools(null, "", "x"))); // no xdotool, or no window in front
        Assert.Null(RuleEngine.X11Window(Tools("not a window", "", "x")));
        Assert.Null(RuleEngine.X11Window(Tools("7", "", null))); // the window closed meanwhile
    }

    [Fact]
    public void X11ClassAsksXpropWhenXdotoolCannotNameIt()
    {
        static Func<string, string[], string?> Tools(string? named, string? id, string? props) => (tool, args) =>
            tool == "xprop" ? props : args.Length == 2 ? named : id;

        Assert.Equal("firefox", RuleEngine.X11Class(Tools("firefox\n", "7", null)));
        Assert.Equal("XTerm", RuleEngine.X11Class(Tools(null, "7\n", "WM_CLASS(STRING) = \"xterm\", \"XTerm\"\n")));
        Assert.Null(RuleEngine.X11Class(Tools(null, "7", "WM_CLASS:  not found.\n")));
        Assert.Null(RuleEngine.X11Class(Tools(null, "7", null))); // no xprop
        Assert.Null(RuleEngine.X11Class(Tools(null, null, null))); // no xdotool, or no window in front
    }

    [Fact]
    public void FrontWindowConditionsReadTheTitleAndFullScreen()
    {
        _engine.WindowProbe = () => ("Vídeo - YouTube", true);
        Assert.True(_engine.Holds(new RuleConfig { When = "window-title", Match = "netflix|youtube" }).Holds);
        Assert.False(_engine.Holds(new RuleConfig { When = "window-title", Match = "netflix" }).Holds);
        Assert.False(_engine.Holds(new RuleConfig { When = "window-title" }).Holds); // needs a name
        Assert.True(_engine.Holds(new RuleConfig { When = "fullscreen" }).Holds);
        _engine.WindowProbe = () => null;
        Assert.False(_engine.Holds(new RuleConfig { When = "fullscreen" }).Holds);
    }

    [Fact]
    public void SoundOutputAndMutedMicrophoneAreNotHeldWithoutADevice()
    {
        _engine.AudioProbe = _ => null;
        Assert.False(_engine.Holds(new RuleConfig { When = "audio-output", Match = "Headphones" }).Holds);
        Assert.False(_engine.Holds(new RuleConfig { When = "mic-muted" }).Holds);
        Assert.False(_engine.Holds(new RuleConfig { When = "discord-voice" }).Holds);
    }

    [Fact]
    public void RulesOfEarlierBuildsKeepTheirMeaning()
    {
        // before conditions could be grouped: the rule's own condition plus "also", joined by "combine", and "keepSec"
        var path = Path.Combine(_dir, "older.json");
        File.WriteAllText(path, """
            { "rules": [
              { "id": "a", "when": "mic-in-use", "not": true, "also": [ { "when": "idle", "value": 5 } ], "combine": "any", "keepSec": 30, "then": "notify", "text": "x" },
              { "id": "b", "when": "idle", "value": 10, "also": [ { "when": "camera-in-use", "not": true } ], "then": "goto", "page": "home" } ] }
            """);
        var rules = new ConfigStore(path).Get().Rules;
        Assert.Equal(2, rules.Count);
        var a = rules[0];
        Assert.Equal("any", a.When);
        Assert.Equal(30, a.HoldSec);
        Assert.Null(a.Also);
        Assert.Collection(a.Conditions!,
            first => { Assert.Equal("mic-in-use", first.When); Assert.True(first.Not); },
            second => Assert.Equal(("idle", 5.0), (second.When, second.Value)));
        Assert.Equal("all", rules[1].When);
        Assert.Equal(2, rules[1].Conditions!.Count);
        // and they are saved in the new shape only
        var json = JsonSerializer.Serialize(a, ConfigStore.WriteOpts);
        Assert.DoesNotContain("\"also\"", json);
        Assert.DoesNotContain("\"combine\"", json);
        Assert.DoesNotContain("\"keepSec\"", json);
    }
}

public class GitHubFollowTests
{
    [Fact]
    public void OnlyRepositoryNamesAreFollowedAtMostTen()
    {
        Assert.Equal(["a/b", "ersinkoc/phonebox"], GitHubMonitor.ParseRepos([" a/b ", "https://github.com/ersinkoc/phonebox/", "A/B", "nonsense", "a/..", "a/b/c", ""]));
        Assert.Equal(GitHubMonitor.MaxFollowed, GitHubMonitor.ParseRepos(Enumerable.Range(0, 15).Select(i => $"a/r{i}")).Count);
    }

    [Fact]
    public void AReleaseIsAnnouncedOnceAndNotWhenTheRepositoryIsNewToTheList()
    {
        var told = new Dictionary<string, string>();
        Assert.Empty(GitHubMonitor.News(told, [new GhRelease("a/b", "v1", 0), new GhRelease("c/d", "", 0)]));
        Assert.Equal(["a/b", "c/d"], GitHubMonitor.News(told, [new GhRelease("a/b", "v2", 0), new GhRelease("c/d", "v1", 0)]).Select(r => r.Repo));
        Assert.Empty(GitHubMonitor.News(told, [new GhRelease("a/b", "v2", 0)]));
    }
}

public class WaylandWindowTests
{
    private const string SwayTree = """
    { "type": "root", "focused": false, "nodes": [
      { "type": "output", "name": "DP-1", "focused": false, "nodes": [
        { "type": "workspace", "name": "1", "focused": false, "nodes": [
          { "type": "con", "name": "Terminal", "app_id": "foot", "focused": false, "fullscreen_mode": 0, "nodes": [] },
          { "type": "con", "name": "Film - Videos", "app_id": "mpv", "focused": true, "fullscreen_mode": 1, "nodes": [] } ] } ] } ],
      "floating_nodes": [] }
    """;

    [Fact]
    public void SwayTellsTheFocusedWindowItsTitleAppAndFullScreen()
    {
        var f = WaylandWindows.Sway(SwayTree);
        Assert.Equal(new WaylandWindows.Front("Film - Videos", true, "mpv"), f);
    }

    [Fact]
    public void SwayWithAnXWaylandWindowUsesItsClass() =>
        Assert.Equal("Steam", WaylandWindows.Sway("""{"nodes":[{"name":"Steam","app_id":null,"window_properties":{"class":"Steam"},"focused":true,"fullscreen_mode":0,"nodes":[]}]}""")!.Class);

    [Fact]
    public void SwayWithOnlyAFocusedWorkspaceHasNoWindow() =>
        Assert.Null(WaylandWindows.Sway("""{"nodes":[{"type":"workspace","name":"1","focused":true,"nodes":[]}]}"""));

    [Theory]
    [InlineData("""{"class":"firefox","title":"Home","fullscreen":0}""", false)]
    [InlineData("""{"class":"firefox","title":"Home","fullscreen":2}""", true)]
    [InlineData("""{"class":"firefox","title":"Home","fullscreen":true}""", true)]
    public void HyprlandTellsTheActiveWindow(string json, bool full) =>
        Assert.Equal(new WaylandWindows.Front("Home", full, "firefox"), WaylandWindows.Hyprland(json));

    [Fact]
    public void HyprlandWithNoWindowGivesNothing() => Assert.Null(WaylandWindows.Hyprland("{}"));

    [Fact]
    public void ADesktopWithoutEitherToolGivesNothing() =>
        Assert.Null(WaylandWindows.Read((_, _) => null, _ => null));

    [Fact]
    public void TheToolOfTheRunningDesktopIsTheOneAsked()
    {
        var asked = new List<string>();
        var front = WaylandWindows.Read((tool, _) => { asked.Add(tool); return tool == "swaymsg" ? SwayTree : null; }, k => k == "SWAYSOCK" ? "/run/sway.sock" : null);
        Assert.Equal(["swaymsg"], asked);
        Assert.Equal("mpv", front!.Class);
    }

    [Fact]
    public void AnAnswerThatIsNotJsonIsNoWindow() =>
        Assert.Null(WaylandWindows.Read((_, _) => "not json", k => k == "SWAYSOCK" ? "x" : null));
}
