using System.Globalization;
using System.IO;

namespace AutoEqApo;

/// <summary>
/// As curvas alvo publicadas pelo AutoEQ. A escolha é da pessoa e vale para todos os fones.
/// O alvo é uma régua: só muda o som com a equalização Automática.
/// </summary>
public static class TargetCurves
{
    public const string Suggested = "Harman over-ear 2018";

    /// <summary>Nomes dos arquivos em "targets" no AutoEQ, sem os que são diferenças entre curvas.</summary>
    public static readonly string[] Common =
    [
        "Harman over-ear 2018",
        "Harman over-ear 2018 without bass",
        "Harman in-ear 2019",
        "Harman in-ear 2019 without bass",
        "oratory1990 optimum hifi over-ear",
        "AutoEq in-ear",
        "JM-1 with Harman filters",
        "Diffuse field ISO 11904-1",
        "zero",
    ];

    public static readonly string[] Others =
    [
        "crinacle EARS + 711 Harman over-ear 2018",
        "crinacle EARS + 711 Harman over-ear 2018 without bass",
        "Diffuse field 5128",
        "Diffuse field 5128 -1dB per octave",
        "Diffuse field GRAS KEMAR",
        "Harman in-ear 2016",
        "Harman in-ear 2016 without bass",
        "Harman in-ear 2017-1",
        "Harman in-ear 2017-1 without bass",
        "Harman in-ear 2017-2",
        "Harman in-ear 2017-2 without bass",
        "Harman loudspeaker in-room flat 2013",
        "Harman over-ear 2013",
        "Harman over-ear 2013 without bass",
        "Harman over-ear 2015",
        "Harman over-ear 2015 without bass",
        "Headphone.com Legacy AutoEq in-ear",
        "Headphone.com Legacy Harman in-ear 2019",
        "Headphone.com Legacy Harman in-ear 2019 without bass",
        "Headphone.com Legacy Harman over-ear 2018",
        "Headphone.com Legacy Harman over-ear 2018 without bass",
        "Headphone.com Legacy original",
        "Headphone.com Legacy SBAF-Serious",
        "HMS II.3 AutoEq in-ear",
        "HMS II.3 Harman in-ear 2019 without bass",
        "HMS II.3 Harman over-ear 2018 without bass",
        "Innerfidelity 2016",
        "Innerfidelity 2017",
        "Innerfidelity AutoEq in-ear",
        "Innerfidelity Harman in-ear 2019",
        "Innerfidelity Harman in-ear 2019 without bass",
        "Innerfidelity Harman over-ear 2018",
        "Innerfidelity Harman over-ear 2018 without bass",
        "Innerfidelity SBAF Serious",
        "JM-1 with Harman treble filter",
        "LMG 5128 0.6",
        "LMG 5128 0.6 without bass",
        "oratory1990 in-ear",
        "oratory1990 in-ear without bass",
        "Rtings AutoEq in-ear",
        "Rtings Harman in-ear 2019",
        "Rtings Harman in-ear 2019 without bass",
        "Rtings Harman over-ear 2018",
        "Rtings Harman over-ear 2018 without bass",
        "Rtings in-ear origianl with bass",
        "Rtings orginal average",
        "Rtings original",
        "Rtings original with bass",
        "Rtings SBAF-Serious",
    ];

    /// <summary>Feitos para outro equipamento de medição: com os fones do catálogo, a conta sai diferente do esperado.</summary>
    public static bool OtherRig(string name) => new[] { "5128", "HMS", "Rtings", "Innerfidelity", "Headphone.com", "EARS" }.Any(name.Contains);

    public static bool Exists(string? name) => name != null && (Common.Contains(name) || Others.Contains(name));

    public static string NoBoost => T(" sem reforço");

    public static string Display(string name) => name == "zero" ? T("Plano")
        : name.Replace(" without bass", NoBoost).Replace(" with bass", T(" com grave")).Replace("Diffuse field", T("Campo difuso"))
            .Replace("origianl", "original").Replace("orginal", "original").Replace("AutoEq", "AutoEQ").Replace("optimum hifi", "Optimum HiFi")
            .Replace("with Harman filters", T("com filtros Harman")).Replace("with Harman treble filter", T("com filtro de agudo Harman"))
            .Replace("-1dB per octave", T("-1 dB por oitava"));

    static string PathOf(string name) => Path.Combine(Settings.Dir, "alvos", name + ".csv");

    public static double[]? Load(string name)
    {
        try { return Parse(File.ReadAllText(PathOf(name))); }
        catch { return null; } // não baixada ainda ou ilegível: baixa de novo
    }

    public static async Task<double[]> DownloadAsync(string name)
    {
        var text = await AutoEqIndex.DownloadTargetAsync(name);
        var curve = Parse(text);
        try
        {
            Directory.CreateDirectory(Path.Combine(Settings.Dir, "alvos"));
            File.WriteAllText(PathOf(name), text);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* só perde o uso sem internet */ }
        return curve;
    }

    /// <summary>"frequência, dB" por linha. O cabeçalho varia entre os arquivos, então só valem as linhas com números.</summary>
    static double[] Parse(string csv)
    {
        static double? Number(string s) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;
        var rows = csv.Split('\n').Select(l => l.Split(',', ';', '\t')).Where(c => c.Length > 1)
            .Select(c => (Hz: Number(c[0]), Db: Number(c[1]))).Where(r => r.Hz > 0 && r.Db != null)
            .Select(r => new[] { r.Hz!.Value, r.Db!.Value }).ToArray();
        return Curves.Align(Curves.Smooth(rows, 1));
    }
}
