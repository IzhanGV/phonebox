using System.Globalization;

namespace PhoneBox.Agent;

/// <summary>One reading of "adb shell dumpsys battery". <paramref name="Counter"/> is the charge left (µAh), when the phone tells.</summary>
public sealed record BatteryReading(bool Powered, bool Full, long? Counter, long At);

/// <summary>
/// The "rest" rule action, for a rule such as "away from the PC": while the rule is active the panel shows its night
/// screen (dimmed), and a phone that is not gaining charge also has its screen turned off over adb, to be woken again
/// when the rule ends. A phone behind a weak USB port can drain while plugged in, so the charge itself is watched
/// rather than the cable. A secure lock screen still asks for its PIN after the wake.
/// </summary>
public sealed class PhoneRest(ConfigStore config, RuleEngine rules, AdbReverse adb, ILogger<PhoneRest> log) : BackgroundService
{
    internal const long WindowMs = 5 * 60_000;
    /// <summary>Readings closer together than this say nothing about the direction of the charge.</summary>
    internal const long MinSpanMs = 60_000;
    private static readonly TimeSpan Tick = TimeSpan.FromSeconds(5);
    private const long ReadMs = 20_000;

    private readonly Dictionary<string, List<BatteryReading>> _readings = [];
    private readonly Dictionary<string, long> _readAt = [];
    private readonly HashSet<string> _asleep = [];

    internal static BatteryReading? Parse(string dump, long at)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in dump.Split('\n'))
        {
            var colon = line.IndexOf(':');
            if (colon > 0) values.TryAdd(line[..colon].Trim(), line[(colon + 1)..].Trim());
        }
        long? Long(string key) => values.TryGetValue(key, out var v) && long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : null;
        if (Long("level") is not { } level) return null;
        var powered = values.Any(v => v.Key.EndsWith(" powered", StringComparison.OrdinalIgnoreCase) && v.Value == "true");
        var full = Long("status") == 5 || level >= (Long("scale") ?? 100);
        return new BatteryReading(powered, full, Long("Charge counter") is > 0 and { } c ? c : null, at);
    }

    /// <summary>True: gaining charge (or full on power). False: losing it. Null: the readings cannot tell yet.</summary>
    internal static bool? Gaining(IReadOnlyList<BatteryReading> readings)
    {
        if (readings.Count == 0) return null;
        var last = readings[^1];
        if (!last.Powered) return false;
        if (last.Full) return true;
        // only the stretch since the power came on: a cable plugged in a moment ago must not be judged on the drain before it
        var first = last;
        for (var i = readings.Count - 2; i >= 0 && readings[i].Powered; i--) first = readings[i];
        if (last.At - first.At < MinSpanMs || first.Counter is not { } was || last.Counter is not { } now || now == was) return null;
        return now > was;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try { await Step(ct); }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; }
            catch (Exception ex) { log.LogDebug("phone rest: {Msg}", ex.Message); }
            try { await Task.Delay(Tick, ct); }
            catch (OperationCanceledException) { return; }
        }
    }

    private async Task Step(CancellationToken ct)
    {
        var rest = config.Get().Rules.Where(r => r is { Enabled: true, Then: "rest" }).Select(r => r.Id).ToHashSet();
        var active = rules.Active().Any(rest.Contains);
        var devices = adb.DeviceList;
        foreach (var gone in _readings.Keys.Concat(_asleep).Except(devices).ToList())
        {
            _readings.Remove(gone);
            _readAt.Remove(gone);
            _asleep.Remove(gone);
        }
        foreach (var device in devices)
        {
            if (!active)
            {
                if (_asleep.Contains(device))
                {
                    await adb.SetScreenAsync(device, asleep: false, ct);
                    _asleep.Remove(device);
                }
                if (rest.Count == 0) { _readings.Remove(device); continue; }
            }
            // read all along while such a rule exists, so the direction of the charge is known when it becomes active
            var now = Environment.TickCount64;
            if (rest.Count > 0 && (!_readAt.TryGetValue(device, out var at) || now - at >= ReadMs))
            {
                _readAt[device] = now;
                if (Parse(await adb.BatteryDumpAsync(device, ct), now) is { } reading)
                {
                    var list = _readings.TryGetValue(device, out var l) ? l : _readings[device] = [];
                    list.Add(reading);
                    list.RemoveAll(r => now - r.At > WindowMs);
                }
            }
            if (active && !_asleep.Contains(device) && _readings.TryGetValue(device, out var seen) && Gaining(seen) == false)
            {
                await adb.SetScreenAsync(device, asleep: true, ct);
                _asleep.Add(device);
            }
        }
    }
}
