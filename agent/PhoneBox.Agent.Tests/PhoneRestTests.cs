using Xunit;

namespace PhoneBox.Agent.Tests;

public class PhoneRestTests
{
    private const string Dump = """
        Current Battery Service state:
          AC powered: false
          USB powered: true
          Wireless powered: false
          status: 2
          level: 80
          scale: 100
          Charge counter: 3200000
        """;

    private static BatteryReading R(long at, long? counter, bool powered = true, bool full = false) => new(powered, full, counter, at);

    [Fact]
    public void Dumpsys_is_read()
    {
        Assert.Equal(new BatteryReading(true, false, 3200000, 7), PhoneRest.Parse(Dump.Replace("\n", "\r\n"), 7));
        Assert.True(PhoneRest.Parse(Dump.Replace("status: 2", "status: 5"), 0)!.Full);
        Assert.False(PhoneRest.Parse(Dump.Replace("USB powered: true", "USB powered: false"), 0)!.Powered);
        Assert.Null(PhoneRest.Parse("", 0));
    }

    [Fact]
    public void The_charge_decides_not_the_cable()
    {
        Assert.True(PhoneRest.Gaining([R(0, 1000), R(90_000, 1100)]));
        Assert.False(PhoneRest.Gaining([R(0, 1000), R(90_000, 900)]));
        Assert.False(PhoneRest.Gaining([R(0, 1000, powered: false)]));
        Assert.True(PhoneRest.Gaining([R(0, 1000, full: true)]));
    }

    [Fact]
    public void Too_little_to_tell_is_unknown()
    {
        Assert.Null(PhoneRest.Gaining([]));
        Assert.Null(PhoneRest.Gaining([R(0, 1000), R(20_000, 900)]));
        Assert.Null(PhoneRest.Gaining([R(0, 1000), R(90_000, 1000)]));
        Assert.Null(PhoneRest.Gaining([R(0, null), R(90_000, null)]));
        // the drain before the cable went in does not count
        Assert.Null(PhoneRest.Gaining([R(0, 2000), R(60_000, 1000, powered: false), R(120_000, 900)]));
    }
}
