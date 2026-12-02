using System.Text.Json;
using PhoneBox.Agent;
using Xunit;

/// <summary>The updater against this fork's releases: tags like v0.10.6-mod.2 and a checksum file named SHA256SUMS.txt.</summary>
public class ModUpdateTests
{
    [Theory]
    [InlineData("0.10.6-mod.2", "0.10.6-mod.1", true)]
    [InlineData("0.10.6-mod.1", "0.10.6-mod.1", false)]
    [InlineData("0.10.6-mod.1", "0.10.6", true)]      // the fork's build is newer than the official one it is made from
    [InlineData("0.10.6", "0.10.6-mod.1", false)]     // an official release of the same version never replaces it
    [InlineData("0.10.7-mod.1", "0.10.6-mod.9", true)]
    [InlineData("0.10.6-mod.9", "0.10.7", false)]
    [InlineData("v0.10.7", "0.10.6", true)]
    [InlineData("0.10.6", "0.10.6+local", false)]
    [InlineData("nonsense", "0.10.6", false)]
    public void ABuildIsNewerByVersionThenByTheForksBuildNumber(string candidate, string current, bool expected) =>
        Assert.Equal(expected, UpdateService.Newer(candidate, current));

    [Theory]
    [InlineData("    versionName=0.10.6-mod.1\n", "0.10.6-mod.1", true)]
    [InlineData("    versionName=0.10.6-mod.1\n", "0.10.6-mod.2", false)]
    [InlineData("    versionName=0.10.6\n", "0.10.6-mod.1", false)]
    [InlineData("    versionName=0.10.7\n", "0.10.6-mod.3", true)]
    public void ThePhoneAppCountsAsCurrentByTheSameRule(string dumpsys, string latest, bool expected) =>
        Assert.Equal(expected, UpdateService.AppCurrentOn(dumpsys, latest));

    [Fact]
    public void TheForksReleaseNamesAreFound()
    {
        const string json = """
        { "tag_name": "v0.10.6-mod.1", "html_url": "https://github.com/x/y/releases/tag/v0.10.6-mod.1", "assets": [
          { "name": "PhoneBox-0.10.6-mod.1.apk", "browser_download_url": "https://github.com/x/y/releases/download/v0.10.6-mod.1/PhoneBox-0.10.6-mod.1.apk" },
          { "name": "PhoneBoxAgent-0.10.6-mod.1-win-x64.zip", "browser_download_url": "https://github.com/x/y/releases/download/v0.10.6-mod.1/PhoneBoxAgent-0.10.6-mod.1-win-x64.zip" },
          { "name": "PhoneBoxAgent-0.10.6-mod.1-linux-x64.zip", "browser_download_url": "https://github.com/x/y/releases/download/v0.10.6-mod.1/PhoneBoxAgent-0.10.6-mod.1-linux-x64.zip" },
          { "name": "SHA256SUMS.txt", "browser_download_url": "https://github.com/x/y/releases/download/v0.10.6-mod.1/SHA256SUMS.txt" } ] }
        """;
        using var doc = JsonDocument.Parse(json);
        var r = UpdateService.SelectAssets(doc.RootElement, "win-x64");
        Assert.Equal("0.10.6-mod.1", r.Version);
        Assert.Equal("PhoneBoxAgent-0.10.6-mod.1-win-x64.zip", UpdateService.AssetName(r.AgentZip!));
        Assert.Equal("PhoneBox-0.10.6-mod.1.apk", UpdateService.AssetName(r.Apk!));
        Assert.Equal("SHA256SUMS.txt", UpdateService.AssetName(r.Sums!));
    }

    [Fact]
    public void TheBuildNumberIsInTheAssembly() => Assert.True(AppPaths.ModRevision >= 1 && AppPaths.Build.EndsWith($"-mod.{AppPaths.ModRevision}"));
}

public class ConfigBackupTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "phonebox-backup-" + Guid.NewGuid().ToString("N"));
    private readonly ConfigStore _store;

    public ConfigBackupTests()
    {
        Directory.CreateDirectory(_dir);
        _store = new ConfigStore(Path.Combine(_dir, "config.json"));
        Assert.Null(_store.Save("{\"pages\":[{\"template\":\"home\"}]}"));
    }

    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    [Fact]
    public void ACopyIsTakenOnlyWhenTheSettingsChanged()
    {
        Assert.NotNull(ConfigBackups.Snapshot(_store, "start-0.10.6"));
        Assert.Null(ConfigBackups.Snapshot(_store, "again"));
        Assert.Single(ConfigBackups.List(_store));
        Assert.Equal("start-0.10.6", ConfigBackups.List(_store)[0].Reason);
    }

    [Fact]
    public void ASettingsFileThatIsGoneComesBackFromTheCopy()
    {
        var name = ConfigBackups.Snapshot(_store, "by-hand")!;
        var original = File.ReadAllText(_store.Path);
        Assert.Null(_store.Save("{\"pages\":[{\"template\":\"ai\"}]}"));
        Assert.NotEqual(original, File.ReadAllText(_store.Path));
        Assert.Null(ConfigBackups.Restore(_store, name));
        Assert.Equal(original, File.ReadAllText(_store.Path));
        Assert.Contains(ConfigBackups.List(_store), e => e.Reason == "before-restore"); // what was there is kept too
    }

    [Theory]
    [InlineData("../config.json")]
    [InlineData("config-20260101-000000-x.json.bak")]
    [InlineData("config-1-2.json")]
    [InlineData("")]
    public void OnlyTheCopiesCanBePutBack(string name) => Assert.NotNull(ConfigBackups.Restore(_store, name));

    [Fact]
    public void OnlyTheNewestCopiesStay()
    {
        var folder = Path.Combine(_dir, "backups");
        Directory.CreateDirectory(folder);
        for (var i = 0; i < ConfigBackups.Keep + 5; i++) File.WriteAllText(Path.Combine(folder, $"config-2026010{1 + i / 24 % 9}-{i % 24:00}0000-old.json"), "{" + i + "}");
        Assert.NotNull(ConfigBackups.Snapshot(_store, "new"));
        Assert.Equal(ConfigBackups.Keep, ConfigBackups.List(_store).Count);
    }
}
