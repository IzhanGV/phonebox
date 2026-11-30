using Xunit;

namespace PhoneBox.Agent.Tests;

public sealed class AppWindowsTests
{
    private const string Code = @"C:\Programs\VS Code\Code.exe";

    [Theory]
    // a desktop program by the program its Start menu entry starts
    [InlineData("Visual Studio Code", "Microsoft.VisualStudioCode", Code, "Code", Code, null, "x - Visual Studio Code", true)]
    // a Store app by its app ID, or by its title when the frame host owns the window
    [InlineData("Spotify", "SpotifyAB.SpotifyMusic_x!Spotify", null, "Spotify", null, "SpotifyAB.SpotifyMusic_x!Spotify", "Song", true)]
    [InlineData("Calculator", "Microsoft.WindowsCalculator_x!App", null, "ApplicationFrameHost", null, null, "Calculator", true)]
    // an updater's name matches nothing: the app is found by its own
    [InlineData("Discord", "com.squirrel.Discord.Discord", @"C:\D\Update.exe", "Discord", @"C:\D\app\Discord.exe", null, "#general", true)]
    [InlineData("Slack", "com.squirrel.slack.slack", @"C:\S\Update.exe", "Update", @"C:\D\Update.exe", null, "Updating", false)]
    [InlineData("Visual Studio Code", "Microsoft.VisualStudioCode", Code, "brave", @"C:\B\brave.exe", "Brave", "Visual Studio Code - Search", false)]
    public void AWindowIsMatchedToItsApp(string name, string key, string? target, string process, string? exe, string? appId, string title, bool expected) =>
        Assert.Equal(expected, AppWindows.Matches(name, key, target, process, exe, appId, title));

    [Fact]
    public void AWindowIsCentredAndMadeToFit()
    {
        Assert.Equal((2380, 220, 1000, 600), AppWindows.Centered(1000, 600, 1920, 0, 1920, 1040));
        Assert.Equal((1920, 0, 1920, 1040), AppWindows.Centered(2600, 1400, 1920, 0, 1920, 1040));
    }

    [Theory]
    [InlineData("Brave", "Brave", @"C:\B\brave.exe", true)]
    [InlineData("Spotify", "SpotifyAB.SpotifyMusic_x!Spotify", null, true)]
    [InlineData("Uninstall Thing", "Thing.Uninstall", @"C:\T\unins000.exe", false)]
    [InlineData("Thing website", "https://example.com", null, false)]
    [InlineData("Thing help", "Thing.Help", @"C:\T\help.chm", false)]
    public void HelpPagesAndUninstallersAreLeftOut(string name, string key, string? target, bool expected) =>
        Assert.Equal(expected, AppCatalog.IsWindowsApp(name, key, target));
}
