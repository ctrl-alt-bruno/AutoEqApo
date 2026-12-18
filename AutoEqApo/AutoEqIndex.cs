using System.IO;
using System.Net.Http;
using System.Text.RegularExpressions;

namespace AutoEqApo;

public record IndexEntry(string Name, string Source, string RelPath)
{
    public string Haystack { get; } = (Name + " " + Source).ToLowerInvariant();

    public string ProfileUrl =>
        AutoEqIndex.RawBase + RelPath + "/" + RelPath[(RelPath.LastIndexOf('/') + 1)..] + "%20ParametricEQ.txt";
}

/// <summary>Lista de perfis do repositório do AutoEQ (results/INDEX.md), com cache local.</summary>
public static class AutoEqIndex
{
    public const string RawBase = "https://raw.githubusercontent.com/jaakkopasanen/AutoEq/master/results/";

    static readonly HttpClient Http = CreateClient();

    // - [Sennheiser HD 600](./oratory1990/over-ear/Sennheiser%20HD%20600) by oratory1990
    static readonly Regex LineRx = new(@"^- \[(?<name>.+?)\]\(\./(?<path>.+?)\) by (?<src>.+?)\s*$",
        RegexOptions.Multiline | RegexOptions.Compiled);

    static string CachePath => Path.Combine(Settings.Dir, "INDEX.md");

    static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("AutoEqApo/0.1");
        return c;
    }

    public static List<IndexEntry> Parse(string md) =>
        LineRx.Matches(md)
              .Select(m => new IndexEntry(m.Groups["name"].Value, m.Groups["src"].Value, m.Groups["path"].Value))
              .ToList();

    public static List<IndexEntry>? LoadCached()
    {
        try { return File.Exists(CachePath) ? Parse(File.ReadAllText(CachePath)) : null; }
        catch { return null; }
    }

    public static bool CacheIsFresh =>
        File.Exists(CachePath) && DateTime.Now - File.GetLastWriteTime(CachePath) < TimeSpan.FromDays(7);

    public static async Task<List<IndexEntry>> DownloadAsync()
    {
        var md = await Http.GetStringAsync(RawBase + "INDEX.md");
        var list = await Task.Run(() => Parse(md));
        if (list.Count > 0) File.WriteAllText(CachePath, md);
        return list;
    }

    public static Task<string> DownloadProfileAsync(IndexEntry e) => Http.GetStringAsync(e.ProfileUrl);

    public static List<IndexEntry> Search(List<IndexEntry> all, string query)
    {
        var q = query.Trim().ToLowerInvariant();
        if (q.Length == 0) return new();
        var tokens = q.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return all.Where(e => tokens.All(t => e.Haystack.Contains(t)))
                  .OrderBy(e => e.Name.ToLowerInvariant().Contains(q) ? 0 : 1)
                  .Take(200)
                  .ToList();
    }
}
