using System.IO;
using System.Text.Json;

namespace AutoEqApo;

/// <summary>Estado do app, salvo em %LOCALAPPDATA%\AutoEqApo\settings.json.</summary>
public class Settings
{
    public static string Dir { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AutoEqApo");

    static string FilePath => Path.Combine(Dir, "settings.json");

    public string? ProfileName { get; set; }
    public string? ProfileSource { get; set; }
    public string? ProfileText { get; set; }
    public bool Enabled { get; set; } = true;
    public double Bass { get; set; }
    public double Mid { get; set; }
    public double Treble { get; set; }

    public static Settings Load()
    {
        Directory.CreateDirectory(Dir);
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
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
