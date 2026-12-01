using Microsoft.Extensions.Logging.Abstractions;
using PhoneBox.Agent;
using Xunit;

namespace PhoneBox.Agent.Tests;

/// <summary>"not", further conditions (all or any) and the conditions that read the front window and the sound output.</summary>
public class RuleConditionTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "pb-rulecond-" + Guid.NewGuid().ToString("N"));
    private readonly PushStore _push;
    private readonly RuleEngine _engine;

    public RuleConditionTests()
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

    private static RuleConfig Always(bool? not = null) => new() { Id = "r", When = "always", Not = not };
    private static RuleCondition Never() => new() { When = "always", Not = true };
    private static RuleCondition Yes() => new() { When = "always" };

    [Fact]
    public void NotTurnsTheConditionAround()
    {
        Assert.True(_engine.Holds(Always()).Holds);
        Assert.False(_engine.Holds(Always(not: true)).Holds);
    }

    [Fact]
    public void AllConditionsMustHoldUnlessAnyOneIsEnough()
    {
        var rule = Always();
        rule.Also = [Yes(), Never()];
        Assert.False(_engine.Holds(rule).Holds);
        rule.Combine = "any";
        Assert.True(_engine.Holds(rule).Holds);

        var none = Always(not: true);
        none.Also = [Never()];
        none.Combine = "any";
        Assert.False(_engine.Holds(none).Holds);
        none.Also = [Never(), Yes()];
        Assert.True(_engine.Holds(none).Holds);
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
}
