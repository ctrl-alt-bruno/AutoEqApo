using System.Text;
using System.Text.RegularExpressions;

namespace AutoEqApo;

/// <summary>Um fone, com todas as medições e variantes (espumas, ANC, revisões) que o AutoEQ tem dele.</summary>
public class HeadphoneModel
{
    public string Name { get; }
    public string Type { get; }
    public string Brand { get; internal set; } = "";
    public IReadOnlyList<IndexEntry> Measurements { get; }

    /// <summary>Medição aplicada ao clicar no fone. Nula quando só há variantes: aí quem sabe qual é a certa é o dono.</summary>
    public IndexEntry? Default { get; }

    internal string Key { get; }
    internal string Extra { get; }
    internal string[] Words { get; }
    static readonly Regex CamelRx = new(@"\b(?:[A-Z][a-z]{2,}){2,}\b", RegexOptions.Compiled);
    readonly HashSet<int> _edges = new(); // onde cada palavra começa ou termina dentro de Key

    public HeadphoneModel(IEnumerable<IndexEntry> entries)
    {
        // O índice já vem ordenado da fonte mais precisa para a menos precisa; OrderBy preserva isso.
        Measurements = entries.OrderBy(e => e.Variant != null).ThenBy(e => e.Variant).ThenBy(e => !e.Recommended).ToList();
        Name = Measurements[0].BaseName;
        Type = Measurements[0].Type;
        Default = Measurements[0].Variant == null || Measurements.Count == 1 ? Measurements[0] : null;

        Words = Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Catalog.Normalize).Where(w => w != "").ToArray();
        Key = string.Concat(Words);
        var at = 0;
        _edges.Add(0);
        foreach (var w in Words) _edges.Add(at += w.Length);
        // Apelidos: "QuietComfort 45" também atende por "QC45".
        var nick = Catalog.Normalize(CamelRx.Replace(Name, m => string.Concat(m.Value.Where(char.IsUpper))));
        Extra = string.Join(' ', Measurements.SelectMany(e => new[] { e.Source, e.Type, e.Variant ?? "" }).Distinct()
            .Select(Catalog.Normalize).Append(nick));
    }

    /// <summary>0 = é exatamente o modelo; 1 = palavras inteiras; 2 = começo de palavra; 3 = no meio; 4 = palavras soltas.</summary>
    internal int Rank(string q)
    {
        if (Key == q || Key == Catalog.Normalize(Brand) + q) return 0;
        var best = 4;
        for (var i = Key.IndexOf(q, StringComparison.Ordinal); i >= 0; i = Key.IndexOf(q, i + 1, StringComparison.Ordinal))
            best = Math.Min(best, !_edges.Contains(i) ? 3 : _edges.Contains(i + q.Length) ? 1 : 2);
        return best;
    }
}

public record Brand(string Name, IReadOnlyList<HeadphoneModel> Models);

public record SearchResult(IReadOnlyList<Brand> Brands, IReadOnlyList<HeadphoneModel> Models, bool Approximate);

/// <summary>Agrupa as medições por fone e por marca, e faz a busca.</summary>
public class Catalog
{
    const int MaxModels = 150;

    // Segunda palavra que faz parte do nome da marca ("Campfire Audio"), quando todos os modelos dela a têm.
    static readonly HashSet<string> BrandSuffixes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Audio", "Acoustics", "Acoustic", "Ears", "Ear", "HiFi", "Hi-Fi", "Labs", "Lab", "Sound", "Sounds", "Electronics",
        "Design", "Research", "Beach", "Customs", "Custom", "Fidelity", "Master", "Kardon",
    };

    public IReadOnlyList<HeadphoneModel> Models { get; }
    public IReadOnlyList<Brand> Brands { get; }

    public Catalog(IEnumerable<IndexEntry> entries)
    {
        Models = entries
            .GroupBy(e => e.BaseName.Replace(" ", "").Replace("-", ""), StringComparer.OrdinalIgnoreCase) // "HD600" e "HD 600" são o mesmo
           .Select(g => new HeadphoneModel(g)).ToList();
        Brands = Models.GroupBy(m => m.Name.Split(' ')[0], StringComparer.OrdinalIgnoreCase)
            .Select(g => new Brand(BrandName(g.ToList()), g.ToList()))
            .OrderBy(b => b.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        foreach (var b in Brands)
            foreach (var m in b.Models) m.Brand = b.Name;
    }

    static string BrandName(List<HeadphoneModel> models)
    {
        var first = models[0].Name.Split(' ');
        // "Astell & Kern": o "&" traz a palavra seguinte junto
        var n = first.Length > 3 && first[1] is "&" or "and" && Shared(1) && Shared(2) ? 3 : 1;
        while (n < first.Length - 1 && BrandSuffixes.Contains(first[n]) && Shared(n)) n++;
        return string.Join(' ', first.Take(n));

        bool Shared(int i) => first.Length > i + 1 &&
            models.All(m => m.Name.Split(' ') is var w && w.Length > i && w[i].Equals(first[i], StringComparison.OrdinalIgnoreCase));
    }

    public HeadphoneModel? Find(string name) => Models.FirstOrDefault(m => m.Measurements.Any(e => e.Name == name));

    /// <summary>Ignora espaços, hífens, acentos e maiúsculas. Se nada bater, aceita erro de digitação nas palavras (nunca nos números).</summary>
    public SearchResult Search(string query, Brand? within = null)
    {
        var tokens = query.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Normalize).Where(t => t != "").ToArray();
        if (tokens.Length == 0) return new([], [], false);
        var q = string.Concat(tokens);
        var all = within?.Models ?? Models;

        var brands = within != null || q.Length < 2 ? [] : Brands.Where(b => Normalize(b.Name).StartsWith(q)).Take(3).ToList();
        var hits = all.Where(m => m.Key.Contains(q) || tokens.All(t => m.Key.Contains(t) || m.Extra.Contains(t)));
        var models = Sort(hits, q);
        if (models.Count > 0 || brands.Count > 0) return new(brands, models, false);

        hits = all.Where(m => tokens.All(t => m.Key.Contains(t) || m.Words.Any(w => IsTypo(t, w))));
        return new([], Sort(hits, q), true);
    }

    static List<HeadphoneModel> Sort(IEnumerable<HeadphoneModel> hits, string q) =>
        hits.OrderBy(m => m.Rank(q)).ThenByDescending(m => m.Measurements.Count).ThenBy(m => m.Name.Length)
            .Take(MaxModels).ToList();

    public static string Normalize(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var c in s.Normalize(NormalizationForm.FormD))
            if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
        return sb.ToString();
    }

    static bool IsTypo(string typed, string word)
    {
        // Em número não se adivinha: HD 600 e HD 650 são fones diferentes.
        if (typed.Length < 4 || typed.Any(char.IsDigit)) return false;
        var max = typed.Length < 8 ? 1 : 2;
        if (word.Length < typed.Length - max) return false;
        for (var len = Math.Max(1, typed.Length - max); len <= Math.Min(word.Length, typed.Length + max); len++)
            if (Distance(typed, word[..len]) <= max) return true; // compara com o começo: a pessoa pode não ter terminado
        return false;
    }

    /// <summary>Letras a mais, a menos, trocadas ou invertidas.</summary>
    static int Distance(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (int j = 0; j <= b.Length; j++) d[0, j] = j;
        for (int i = 1; i <= a.Length; i++)
            for (int j = 1; j <= b.Length; j++)
            {
                d[i, j] = Math.Min(Math.Min(d[i - 1, j], d[i, j - 1]) + 1, d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1]) d[i, j] = Math.Min(d[i, j], d[i - 2, j - 2] + 1);
            }
        return d[a.Length, b.Length];
    }
}
