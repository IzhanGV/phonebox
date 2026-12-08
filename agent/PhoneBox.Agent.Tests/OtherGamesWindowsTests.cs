using Microsoft.Extensions.Logging.Abstractions;
using PhoneBox.Agent;
using Xunit;

namespace PhoneBox.Agent.Tests;

public class OtherGamesWindowsTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), $"phonebox-games-win-{Guid.NewGuid():N}");

    public OtherGamesWindowsTests() => Directory.CreateDirectory(_dir);
    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    private string Make(string relative, string text = "x")
    {
        var file = Path.Combine(_dir, relative.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
        return file;
    }

    [Theory]
    [InlineData("CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US", "8wekyb3d8bbwe")]
    [InlineData("CN=6FEF9772-62F8-4C8B-8DE0-70F628846515", "55nm5eh3cm0pr")]
    public void ThePublisherHashIsWindows(string publisher, string hash) => Assert.Equal(hash, OtherGames.PublisherHash(publisher));

    [Fact]
    public void XboxGamesStartByTheirAppId()
    {
        Make("XboxGames/Pirates/Content/Pirates.exe");
        Make("XboxGames/Pirates/Content/MicrosoftGame.config",
            "<Game><ExecutableList><Executable Name=\"Pirates.exe\" Id=\"Game\"/></ExecutableList><ShellVisuals DefaultDisplayName=\"Pirate Seas\"/></Game>");
        Make("XboxGames/Pirates/Content/appxmanifest.xml",
            "<Package xmlns=\"urn:x\"><Identity Name=\"Studio.Pirates\" Publisher=\"CN=6FEF9772-62F8-4C8B-8DE0-70F628846515\"/><Applications><Application Id=\"Game\"/></Applications></Package>");
        Make("XboxGames/GameSave/save.dat");
        var g = Assert.Single(OtherGames.FromXbox([_dir]));
        Assert.Equal(("Pirate Seas", "xbox", @"shell:AppsFolder\Studio.Pirates_55nm5eh3cm0pr!Game"), (g.Name, g.Source, g.Url));
        Assert.EndsWith("Pirates.exe", g.Exe);
        Assert.Null(g.Logo); // none named
    }

    [Fact]
    public void AnXboxGameShowsItsPackagesLogo()
    {
        Make("XboxGames/Pirates/Content/MicrosoftGame.config",
            "<Game><ShellVisuals Square480x480Logo=\"Resources\\Big.png\" StoreLogo=\"Resources\\Store.png\"/></Game>");
        Make("XboxGames/Pirates/Content/appxmanifest.xml",
            "<Package xmlns=\"urn:x\"><Identity Name=\"Studio.Pirates\" Publisher=\"CN=x\"/><Applications><Application Id=\"Game\"/></Applications></Package>");
        Make("XboxGames/Pirates/Content/Resources/Store.png");
        // the big one is named but not there: the next one
        Assert.EndsWith("Store.png", Assert.Single(OtherGames.FromXbox([_dir])).Logo);
        Make("XboxGames/Pirates/Content/Resources/Big.png");
        Assert.EndsWith("Big.png", Assert.Single(OtherGames.FromXbox([_dir])).Logo);
    }

    [Fact]
    public void RiotGamesStartThroughTheClient()
    {
        var client = Make("Riot Client/RiotClientServices.exe");
        Make("Legends/LegendsClient.exe");
        Make("data/RiotClientInstalls.json", System.Text.Json.JsonSerializer.Serialize(new { rc_default = client }));
        Make("data/Metadata/legends.live/legends.live.product_settings.yaml",
            $"product_install_full_path: \"{Path.Combine(_dir, "Legends").Replace(Path.DirectorySeparatorChar, '/')}\"\nshortcut_name: \"Legends.lnk\"\n");
        var g = Assert.Single(OtherGames.FromRiot(Path.Combine(_dir, "data")));
        Assert.Equal(("Legends", "riot"), (g.Name, g.Source));
        Assert.Equal("--launch-product=legends --launch-patchline=live", g.Start!.Args);
        Assert.Equal("Riot Games", g.Start.SignedBy);
    }

    [Fact]
    public void EveryProgramFolderInAChosenFolderIsAGame()
    {
        if (!OperatingSystem.IsWindows()) return;
        Make("mine/Racer/racer.exe");
        Make("mine/Epic Games/Farm/farm.exe");
        Make("mine/notes/readme.txt");
        Make("lone/lone.exe");
        var games = OtherGames.FromChosen([Path.Combine(_dir, "mine"), Path.Combine(_dir, "lone"), Path.Combine(_dir, "gone")]).ToList();
        Assert.Equal(["Farm", "lone", "Racer"], games.Select(g => g.Name).Order(StringComparer.OrdinalIgnoreCase));
        Assert.All(games, g => Assert.True(g.Picked));
    }

    [Fact]
    public void WhatIsInAFolderCalledGamesNeedsNoSign()
    {
        Make("juegos/Frame/Downloaded/Public/Frame.exe");
        Make("Other/tool.exe");
        Assert.Equal(["Frame"], OtherGames.FromDrives([_dir]).Select(g => g.Name));
    }

    [Fact]
    public void ShortcutsGiveAGameItsStartAndFindGamesAnywhere()
    {
        var launcher = Make("home/Frame/Launcher.exe");
        var hidden = Make("home/Hidden/hidden.exe");
        Make("home/Hidden/steam_api64.dll");
        var plain = Make("home/Editor/editor.exe");
        var dir = Path.Combine(_dir, "games", "frame");
        var onDrive = new OtherGames.Found(OtherGames.IdOf(dir), "frame", "drive", dir, Path.Combine(dir, "x.exe"), null);
        var list = OtherGames.WithShortcuts([onDrive], [new("Frame", launcher, ""), new("Hidden Game", hidden, null), new("Editor", plain, null)]);
        Assert.Equal(["Frame", "Hidden Game"], list.Select(g => g.Name));
        Assert.Equal(launcher, list[0].Start!.Exe);
        Assert.Equal(onDrive.Id, list[0].Id);
    }
}
