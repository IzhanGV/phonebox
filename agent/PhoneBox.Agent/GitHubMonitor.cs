using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PhoneBox.Agent;

public sealed record GhPr(string Repo, int Number, string Title, string? Author, bool Draft, string? Review, string? Ci, long Updated);

public sealed record GhSnapshot(string? User, int Notifications, IReadOnlyList<GhPr> ReviewRequests, IReadOnlyList<GhPr> MyPrs,
    long? UpdatedAt, string? Error)
{
    /// <summary>The latest release of each repository a GitHub widget follows.</summary>
    public IReadOnlyList<GhRelease> Releases { get; init; } = [];
}

public sealed record GhRelease(string Repo, string Tag, long Published);

/// <summary>Collects a pull request and notification summary through the GitHub CLI (gh) every 3 minutes.</summary>
public sealed class GitHubMonitor(ILogger<GitHubMonitor> log, ConfigStore? cfg = null, PushStore? push = null) : BackgroundService
{
    private const string Query = """
        query {
          viewer {
            login
            pullRequests(states: OPEN, first: 8, orderBy: {field: UPDATED_AT, direction: DESC}) {
              nodes {
                number title isDraft reviewDecision updatedAt
                repository { nameWithOwner }
                commits(last: 1) { nodes { commit { statusCheckRollup { state } } } }
              }
            }
          }
          search(query: "is:pr is:open archived:false review-requested:@me", type: ISSUE, first: 8) {
            nodes {
              ... on PullRequest { number title isDraft updatedAt author { login } repository { nameWithOwner } }
            }
          }
        }
        """;

    private volatile GhSnapshot? _snap;
    public GhSnapshot? Snapshot() => _snap;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await Task.Delay(3000, ct);
        while (!ct.IsCancellationRequested)
        {
            try { _snap = await Fetch(ct) with { Releases = _snap?.Releases ?? [] }; }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; }
            catch (Exception ex)
            {
                log.LogDebug("github: {Msg}", ex.Message);
                _snap = (_snap ?? new GhSnapshot(null, 0, [], [], null, null)) with { Error = ex.Message };
            }
            try { await Follow(ct); }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; }
            catch (Exception ex) { log.LogDebug("github releases: {Msg}", ex.Message); }
            await Wake.Delay(TimeSpan.FromMinutes(3), ct);
        }
    }

    internal const int MaxFollowed = 10;

    /// <summary>"owner/name" or a github.com address per line; anything else is left out (the name goes into an API path).</summary>
    internal static List<string> ParseRepos(IEnumerable<string> lines) => lines
        .Select(l => Regex.Replace(l.Trim(), @"^(https?://)?(www\.)?github\.com/", "", RegexOptions.IgnoreCase).TrimEnd('/'))
        .Where(l => Regex.IsMatch(l, @"^[A-Za-z0-9][A-Za-z0-9-]{0,38}/[A-Za-z0-9._-]{1,100}$") && !l.EndsWith("/.") && !l.EndsWith("/.."))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .Take(MaxFollowed)
        .ToList();

    /// <summary>The repositories of the GitHub widgets; with <paramref name="notifyOnly"/>, of those that announce releases.</summary>
    private List<string> Followed(bool notifyOnly = false) => cfg is null ? [] : Followed(cfg.Get(), notifyOnly);

    internal static List<string> Followed(AgentConfig config, bool notifyOnly) => ParseRepos(config.Widgets(enabledPagesOnly: true)
        .Where(w => w.Type == "github" && (!notifyOnly || w.Bool("notify") != false))
        .SelectMany(w => w.Opt("repos") is { ValueKind: JsonValueKind.Array } a
            ? a.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!).ToList()
            : []));

    /// <summary>
    /// Which releases are news: one whose repository was already followed and had another tag. A repository seen for the
    /// first time is only remembered. <paramref name="told"/> is brought up to date.
    /// </summary>
    internal static List<GhRelease> News(Dictionary<string, string> told, IEnumerable<GhRelease> releases)
    {
        var news = new List<GhRelease>();
        foreach (var r in releases)
        {
            if (told.TryGetValue(r.Repo, out var before) && before != r.Tag && r.Tag.Length > 0) news.Add(r);
            told[r.Repo] = r.Tag;
        }
        return news;
    }

    private async Task Follow(CancellationToken ct)
    {
        var repos = Followed();
        var found = new List<GhRelease>();
        foreach (var repo in repos)
        {
            try
            {
                using var doc = JsonDocument.Parse(await Gh(["api", $"repos/{repo}/releases/latest"], ct));
                found.Add(new GhRelease(repo, Str(doc.RootElement, "tag_name") ?? "",
                    DateTimeOffset.TryParse(Str(doc.RootElement, "published_at"), out var at) ? at.ToUnixTimeMilliseconds() : 0));
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex)
            {
                // no release yet (404) is remembered as such, so its first one is announced; any other failure keeps what was shown
                if (ex.Message.Contains("404")) found.Add(new GhRelease(repo, "", 0));
                else if (_snap?.Releases.FirstOrDefault(r => r.Repo == repo) is { } old) found.Add(old);
            }
        }
        var snap = _snap ?? new GhSnapshot(null, 0, [], [], null, null);
        _snap = snap with { Releases = found };
        if (cfg is null || found.Count == 0) return;
        var file = System.IO.Path.Combine(cfg.DataDir, "github-releases.json");
        Dictionary<string, string> told = [];
        try { told = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(file)) ?? []; } catch { }
        var news = News(told, found);
        File.WriteAllText(file, JsonSerializer.Serialize(told));
        var loud = Followed(notifyOnly: true).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var r in news.Where(r => loud.Contains(r.Repo)))
            push?.Emit("notify", JsonSerializer.SerializeToElement(new { title = "GitHub", text = $"{r.Repo} {r.Tag}", level = "info", wake = false }));
    }

    private static async Task<GhSnapshot> Fetch(CancellationToken ct)
    {
        using var doc = JsonDocument.Parse(await Gh(["api", "graphql", "-f", "query=" + Query], ct));
        var data = doc.RootElement.GetProperty("data");
        var viewer = data.GetProperty("viewer");

        var mine = viewer.GetProperty("pullRequests").GetProperty("nodes").EnumerateArray().Select(n =>
        {
            string? ci = null;
            var commits = n.GetProperty("commits").GetProperty("nodes");
            if (commits.GetArrayLength() > 0 && commits[0].GetProperty("commit").GetProperty("statusCheckRollup") is { ValueKind: JsonValueKind.Object } r)
                ci = r.GetProperty("state").GetString();
            return Pr(n, null, ci, Str(n, "reviewDecision"));
        }).ToList();

        var reviews = data.GetProperty("search").GetProperty("nodes").EnumerateArray()
            .Where(n => n.TryGetProperty("number", out _))
            .Select(n => Pr(n, n.TryGetProperty("author", out var a) && a.ValueKind == JsonValueKind.Object ? Str(a, "login") : null, null, null))
            .ToList();

        var notifications = 0;
        try
        {
            using var nd = JsonDocument.Parse(await Gh(["api", "notifications?per_page=50"], ct));
            notifications = nd.RootElement.GetArrayLength();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch { }

        return new GhSnapshot(Str(viewer, "login"), notifications, reviews, mine, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), null);
    }

    private static GhPr Pr(JsonElement n, string? author, string? ci, string? review) => new(
        n.GetProperty("repository").GetProperty("nameWithOwner").GetString() ?? "",
        n.GetProperty("number").GetInt32(),
        Str(n, "title") ?? "",
        author,
        n.TryGetProperty("isDraft", out var d) && d.ValueKind == JsonValueKind.True,
        review, ci,
        DateTimeOffset.TryParse(Str(n, "updatedAt"), out var u) ? u.ToUnixTimeMilliseconds() : 0);

    internal static Task<string> Gh(string[] args, CancellationToken ct)
    {
        var psi = new ProcessStartInfo("gh");
        foreach (var a in args) psi.ArgumentList.Add(a);
        return RunGh(psi, ct);
    }

    internal static async Task<string> RunGh(ProcessStartInfo psi, CancellationToken ct)
    {
        var result = await ToolProcess.RunAsync(psi, TimeSpan.FromSeconds(20), ct);
        if (result.ExitCode != 0) throw new InvalidOperationException("gh: " + result.Error.Trim().Split('\n')[0]);
        return result.Output;
    }

    private static string? Str(JsonElement e, string p) => e.TryGetProperty(p, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
