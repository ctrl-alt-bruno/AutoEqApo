using System.IO;
using System.Net.Http;
using System.Text.RegularExpressions;

namespace AutoEqApo;

/// <summary>Uma medição de um fone no AutoEQ. "HIFIMAN HE400se (stealth magnet)" vira BaseName + Variant.</summary>
public record IndexEntry(string Name, string Source, string RelPath, bool Recommended)
{
    static readonly Regex VariantRx = new(@"^(?<base>.+?)\s*\((?<var>[^()]*)\)\s*$", RegexOptions.Compiled);

    public static (string Base, string? Variant) SplitVariant(string name) =>
        VariantRx.Match(name) is { Success: true } m ? (m.Groups["base"].Value, m.Groups["var"].Value) : (name, null);

    public string BaseName { get; } = SplitVariant(Name).Base;
    public string? Variant { get; } = SplitVariant(Name).Variant;

    /// <summary>over-ear, in-ear ou earbud (última palavra da pasta: "GRAS%2043AG-7%20over-ear").</summary>
    public string Type { get; } = RelPath.Split('/') is { Length: > 2 } p ? p[1].Split("%20")[^1] : "";

    string FileUrl => AutoEqIndex.RawBase + RelPath + "/" + RelPath[(RelPath.LastIndexOf('/') + 1)..];
    public string ProfileUrl => FileUrl + "%20ParametricEQ.txt";
    public string CurveUrl => FileUrl + ".csv";
}

/// <summary>Baixa e guarda as listas do AutoEQ: todas as medições (INDEX.md) e as recomendadas (README.md).</summary>
public static class AutoEqIndex
{
    public const string RawBase = "https://raw.githubusercontent.com/jaakkopasanen/AutoEq/master/results/";

    static readonly HttpClient Http = CreateClient();

    // - [Sennheiser HD 600](./oratory1990/over-ear/Sennheiser%20HD%20600) by oratory1990
    static readonly Regex LineRx = new(@"^- \[(?<name>.+?)\]\(\./(?<path>.+?)\) by (?<src>.+?)\s*$",
        RegexOptions.Multiline | RegexOptions.Compiled);

    // A lista recomendada tem um perfil por fone, o da medição mais precisa, sem o "by".
    static readonly Regex RecommendedRx = new(@"^- \[.+?\]\(\./(?<path>.+)\)\s*$",
        RegexOptions.Multiline | RegexOptions.Compiled);

    static string IndexPath => Path.Combine(Settings.Dir, "INDEX.md");
    static string RecommendedPath => Path.Combine(Settings.Dir, "RECOMMENDED.md");

    static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("AutoEqApo");
        return c;
    }

    static List<IndexEntry> Parse(string index, string recommended)
    {
        var best = RecommendedRx.Matches(recommended).Select(m => m.Groups["path"].Value).ToHashSet();
        return LineRx.Matches(index)
            .Select(m => new IndexEntry(m.Groups["name"].Value, m.Groups["src"].Value, m.Groups["path"].Value,
                best.Contains(m.Groups["path"].Value)))
            .ToList();
    }

    public static Catalog? LoadCached()
    {
        try
        {
            if (!File.Exists(IndexPath)) return null;
            var list = Parse(File.ReadAllText(IndexPath),
                File.Exists(RecommendedPath) ? File.ReadAllText(RecommendedPath) : "");
            return list.Count > 0 ? new Catalog(list) : null;
        }
        catch { return null; }
    }

    public static bool CacheIsFresh => new[] { IndexPath, RecommendedPath }.All(p =>
        File.Exists(p) && DateTime.Now - File.GetLastWriteTime(p) < TimeSpan.FromDays(7));

    public static async Task<Catalog> DownloadAsync()
    {
        var index = Http.GetStringAsync(RawBase + "INDEX.md");
        var recommended = Http.GetStringAsync(RawBase + "README.md");
        await Task.WhenAll(index, recommended);
        return await Task.Run(() =>
        {
            var list = Parse(index.Result, recommended.Result);
            if (list.Count == 0) throw new InvalidDataException(T("lista vazia"));
            File.WriteAllText(IndexPath, index.Result);
            File.WriteAllText(RecommendedPath, recommended.Result);
            return new Catalog(list);
        });
    }

    public static Task<string> DownloadProfileAsync(IndexEntry e) => Http.GetStringAsync(e.ProfileUrl);

    public static Task<string> DownloadTargetAsync(string name) =>
        Http.GetStringAsync(RawBase.Replace("/results/", "/targets/") + Uri.EscapeDataString(name) + ".csv");

    static string CurvePath(string name, string? source) =>
        Path.Combine(Settings.Dir, "curvas", string.Join("_", $"{name} - {source}.csv".Split(Path.GetInvalidFileNameChars())));

    /// <summary>A resposta do fone de fábrica e o alvo, já baixados antes.</summary>
    public static Target? LoadCurve(string name, string? source)
    {
        try { return Curves.FromAutoEq(name, File.ReadAllText(CurvePath(name, source))); }
        catch { return null; } // não baixada ainda ou ilegível: baixa de novo
    }

    public static async Task<Target> DownloadCurveAsync(IndexEntry e)
    {
        var text = await Http.GetStringAsync(e.CurveUrl);
        var target = Curves.FromAutoEq(e.Name, text);
        try
        {
            Directory.CreateDirectory(Path.Combine(Settings.Dir, "curvas"));
            File.WriteAllText(CurvePath(e.Name, e.Source), text);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* só perde o uso sem internet */ }
        return target;
    }
}
