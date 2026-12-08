using PhoneBox.Agent;
using Xunit;

namespace PhoneBox.Agent.Tests;

public class CustomCoversTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), $"phonebox-covers-{Guid.NewGuid():N}");
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1];
    private static readonly byte[] Jpg = [0xFF, 0xD8, 0xFF, 2];

    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    [Fact]
    public void APictureIsKeptPerGameAndListedWithItsRevision()
    {
        var covers = new CustomCovers(_dir);
        Assert.Empty(covers.All());
        Assert.Null(covers.Save("730", Png));
        Assert.Null(covers.Save("x:0123456789abcdef", Jpg));
        var all = new CustomCovers(_dir).All(); // read again from the files
        Assert.Equal(["730", "x:0123456789abcdef"], all.Keys.Order());
        Assert.Equal("image/jpeg", covers.Read("x:0123456789abcdef")!.Value.ContentType);
        var before = all["730"];
        Assert.Null(covers.Save("730", Jpg));
        Assert.NotEqual(before, covers.All()["730"]);
        Assert.Null(covers.Remove("730"));
        Assert.Null(covers.Read("730"));
        Assert.Equal(["x:0123456789abcdef"], covers.All().Keys);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("..")]
    [InlineData("../73")]
    [InlineData("x:../../0123456789")]
    [InlineData("x:0123456789ABCDEF")]
    [InlineData("sc:game")]
    [InlineData("12345678901")]
    public void AnythingButAGameIdHasNoFile(string? id)
    {
        var covers = new CustomCovers(_dir);
        Assert.NotNull(covers.Save(id, Png));
        Assert.Null(covers.Read(id));
        Assert.False(Directory.Exists(_dir));
    }

    [Fact]
    public void OnlyPicturesAreTaken()
    {
        var covers = new CustomCovers(_dir);
        Assert.NotNull(covers.Save("730", "<svg/>"u8.ToArray()));
        Assert.NotNull(covers.Save("730", null)); // too large
        Assert.Empty(covers.All());
    }
}
