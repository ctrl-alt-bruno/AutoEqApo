using System.IO;
using System.Text.Json;

namespace AutoEqApo;

/// <param name="Auto">Filtros calculados pelo app para a curva alvo, a partir da medição em Source.</param>
public record SavedProfile(string Name, string Source, string Text, bool Auto = false)
{
    /// <summary>Igual para todas as versões do mesmo fone ("ANC On", "ANC Off"...).</summary>
    internal string HeadphoneKey => Catalog.Normalize(IndexEntry.SplitVariant(Name).Base);
}

/// <summary>Estado do app, salvo em %LOCALAPPDATA%\AutoEqApo\settings.json.</summary>
public class Settings
{
    public static string Dir { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AutoEqApo");

    static string FilePath => Path.Combine(Dir, "settings.json");

    public string? ProfileName { get; set; }
    public string? ProfileSource { get; set; }
    public string? ProfileText { get; set; }
    public bool ProfileAuto { get; set; }
    public bool Enabled { get; set; } = true;

    /// <summary>Curva alvo escolhida, a mesma para todos os fones. Nula segue a sugestão do app.</summary>
    public string? Target { get; set; }

    /// <summary>"light" ou "dark". Nulo segue o Windows.</summary>
    public string? Theme { get; set; }

    /// <summary>"en", "pt" ou "es". Nulo segue o Windows.</summary>
    public string? Language { get; set; }

    /// <summary>De onde até onde a pessoa ouve, em Hz, achado no teste. Nulos sem teste.</summary>
    public double? HearsFrom { get; set; }
    public double? HearsTo { get; set; }

    /// <summary>Meus fones, na ordem em que foram adicionados. O perfil fica guardado: trocar entre eles funciona sem internet.</summary>
    public List<SavedProfile> Recent { get; set; } = new();

    public void Use(SavedProfile p)
    {
        (ProfileName, ProfileSource, ProfileText, ProfileAuto) = (p.Name, p.Source, p.Text, p.Auto);
        // Outra medição ou versão do mesmo fone toma o lugar da anterior, e a ordem não muda embaixo do cursor.
        var i = Recent.FindIndex(r => r.HeadphoneKey == p.HeadphoneKey);
        if (i >= 0) Recent[i] = p;
        else Recent.Add(p); // no fim: os outros não saem do lugar
    }

    public static Settings Load()
    {
        Directory.CreateDirectory(Dir);
        try
        {
            if (File.Exists(FilePath))
            {
                var s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
                s.Recent = (s.Recent ?? new()).DistinctBy(r => r.HeadphoneKey).ToList();
                if (s is not { HearsFrom: >= HearingTest.Lowest and <= 100, HearsTo: >= 4000 and <= HearingTest.Highest }) (s.HearsFrom, s.HearsTo) = (null, null);
                // Versões antigas só guardavam o fone em uso.
                if (s.Recent.Count == 0 && s is { ProfileName: { } n, ProfileSource: { } src, ProfileText: { } t })
                    s.Recent.Add(new SavedProfile(n, src, t));
                return s;
            }
        }
        catch { /* arquivo corrompido: começa do zero */ }
        return new Settings();
    }

    public void Save()
    {
        try
        {
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { /* não é crítico */ }
    }
}
