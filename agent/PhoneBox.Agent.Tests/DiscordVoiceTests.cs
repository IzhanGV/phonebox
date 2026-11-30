using System.Text.Json.Nodes;
using Xunit;

namespace PhoneBox.Agent.Tests;

public class DiscordVoiceTests
{
    private static readonly DiscordVoice Voice = new(50, 100, "mic", "out", [new("mic", "Mic")], [new("out", "Speakers")], true, true, false, []);

    [Fact]
    public void Volumes_are_clamped_and_devices_must_be_known()
    {
        Assert.Equal("""{"input":{"volume":100}}""", DiscordMonitor.VoiceArgs("inputvolume", "250", Voice)!.ToJsonString());
        Assert.Equal("""{"output":{"device_id":"out"}}""", DiscordMonitor.VoiceArgs("outputdevice", "out", Voice)!.ToJsonString());
        Assert.Equal("""{"echo_cancellation":false}""", DiscordMonitor.VoiceArgs("echo", "false", Voice)!.ToJsonString());
        Assert.Null(DiscordMonitor.VoiceArgs("outputdevice", "other", Voice));
        Assert.Null(DiscordMonitor.VoiceArgs("inputvolume", "NaN", Voice));
        Assert.Null(DiscordMonitor.VoiceArgs("noise", "yes", Voice));
    }

    [Fact]
    public void A_person_can_be_turned_down_or_muted_for_you()
    {
        var person = new DiscordUserVolume("1", "Ana", 100, false);
        Assert.Equal(200, DiscordMonitor.UserChange("uservolume", "900", person)!.Volume);
        Assert.True(DiscordMonitor.UserChange("usermute", "true", person)!.Muted);
        Assert.Null(DiscordMonitor.UserChange("usermute", "1", person));
        Assert.Null(DiscordMonitor.UserChange("uservolume", "loud", person));
    }

    [Fact]
    public void The_people_of_the_channel_are_listed_without_you()
    {
        var states = JsonNode.Parse("""[{"nick":"Me","user":{"id":"9"}},{"nick":"Ana","volume":80,"mute":true,"user":{"id":"1"}}]""");
        Assert.Equal([new DiscordUserVolume("1", "Ana", 80, true)], DiscordMonitor.UserVolumesOf(states, "9"));
    }

    [Fact]
    public void Voice_actions_need_the_widget_option()
    {
        var cfg = new AgentConfig { Pages = [new PageConfig { Id = "a", Widgets = [new WidgetConfig { Type = "discord-bar", Options = new() }] }] };
        Assert.False(DiscordMonitor.ControlAllowed(cfg, "uservolume"));
        cfg.Pages[0].Widgets[0].Options = new() { ["voice"] = System.Text.Json.JsonSerializer.SerializeToElement(true) };
        Assert.True(DiscordMonitor.ControlAllowed(cfg, "uservolume"));
        Assert.False(DiscordMonitor.ControlAllowed(cfg, "mute"));
    }
}
