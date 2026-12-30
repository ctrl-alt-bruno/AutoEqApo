using System.IO;
using System.Text.Json;

namespace AutoEqApo;

/// <summary>Uma curva guardada com as frequências dela, para continuar valendo se os tons do sinal mudarem.</summary>
public record SavedCurve(double[] Hz, double[] Db, DateTime? When = null)
{
    public static SavedCurve Of(double[] atTones) =>
        new(Analyzer.Tones.Select(f => Math.Round(f, 2)).ToArray(), atTones.Select(v => Math.Round(v, 3)).ToArray());

    public double[] AtTones() => Analyzer.Tones.Select(f =>
    {
        int i = Math.Clamp(Array.FindIndex(Hz, h => h >= f), 0, Hz.Length - 1);
        if (Hz[^1] < f) return Db[^1];
        if (i == 0) return Db[0];
        return Db[i - 1] + (Db[i] - Db[i - 1]) * Math.Log(f / Hz[i - 1]) / Math.Log(Hz[i] / Hz[i - 1]);
    }).ToArray();
}

/// <summary>Um DAC ou amplificador que a pessoa mediu.</summary>
/// <param name="Output">Saída do Windows em que ele aparece.</param>
/// <param name="Input">Entrada do PC usada na medição.</param>
/// <param name="Curve">Leitura com os botões no centro, ainda com o efeito da placa do PC.</param>
/// <param name="Preferred">Posição dos botões que a pessoa guardou.</param>
/// <param name="Checks">As últimas medições feitas na aba Fones.</param>
public record MeasuredDevice(string Name, string Output, string Input, DateTime When, SavedCurve Curve, SavedCurve? Preferred = null, Check[]? Checks = null)
{
    /// <summary>A medição deste fone com estes filtros. Com outros filtros ela já não vale.</summary>
    public SavedCurve? CheckOf(string phone, string? filters) => Checks?.FirstOrDefault(c => c.Phone == phone && c.Filters == filters)?.Curve;

    /// <summary>Guarda uma por fone com a equalização ligada e outra desligada: a nova toma o lugar da anterior.</summary>
    public MeasuredDevice Checked(Check now) =>
        this with { Checks = [.. (Checks ?? []).Where(c => c.Phone != now.Phone || (c.Filters == null) != (now.Filters == null)), now] };
}

/// <summary>O que saiu do aparelho, medido pelo cabo, com o que estivesse ligado: a equalização e os botões dele.</summary>
/// <param name="Filters">Os filtros que tocavam; nulo com a equalização desligada.</param>
public record Check(string Phone, string? Filters, SavedCurve Curve);

/// <summary>As medições da pessoa. Ficam só neste computador, em %LOCALAPPDATA%\AutoEqApo\aparelhos.json.</summary>
public class DeviceStore
{
    static string FilePath => Path.Combine(Settings.Dir, "aparelhos.json");

    /// <summary>Por entrada do PC: a placa medida com a própria saída ligada nela.</summary>
    public Dictionary<string, SavedCurve> References { get; set; } = new();
    public List<MeasuredDevice> Devices { get; set; } = new();
    public string? Current { get; set; }

    public MeasuredDevice? Active => Devices.Find(d => d.Name == Current) ?? Devices.FirstOrDefault();

    /// <summary>Entra no fim da lista. O mesmo aparelho pode ser medido mais de uma vez, com nomes diferentes.</summary>
    public void Add(MeasuredDevice d)
    {
        d = d with { Name = FreeName(d.Name) };
        Devices.Add(d);
        Current = d.Name;
    }

    public void Replace(MeasuredDevice old, MeasuredDevice now)
    {
        var i = Devices.IndexOf(old);
        if (i < 0) return;
        Devices[i] = now;
        Current = now.Name;
    }

    /// <summary>Apagado o que está em uso, passa para o vizinho na lista.</summary>
    public void Remove(MeasuredDevice d)
    {
        var i = Devices.IndexOf(d);
        if (i < 0) return;
        var active = Active == d;
        Devices.RemoveAt(i);
        if (active) Current = Devices.Count == 0 ? null : Devices[Math.Min(i, Devices.Count - 1)].Name;
    }

    /// <summary>O nome identifica o aparelho: um repetido ganha um número.</summary>
    public string FreeName(string name, MeasuredDevice? self = null)
    {
        bool Taken(string n) => Devices.Any(d => d != self && d.Name.Equals(n, StringComparison.CurrentCultureIgnoreCase));
        if (!Taken(name)) return name;
        for (int i = 2; ; i++) if (!Taken($"{name} {i}")) return $"{name} {i}";
    }

    /// <summary>Junta as medições de um backup e diz quantos aparelhos eram novos.</summary>
    public int Merge(DeviceStore other)
    {
        foreach (var (input, curve) in other.References) References[input] = curve;
        var added = other.Devices.Where(o => !Devices.Any(d => d.When == o.When && d.Output == o.Output)).ToList();
        var current = Current;
        foreach (var d in added) Add(d);
        if (Devices.Any(d => d.Name == current)) Current = current; // a escolha da pessoa não muda
        return added.Count;
    }

    // ---------- Arquivos ----------

    static string BackupDir => Path.Combine(Settings.Dir, "backup");

    public static DeviceStore Load()
    {
        if (!File.Exists(FilePath)) return new();
        if (Read(FilePath) is { } store)
        {
            if (store.References.Count > 0 && !Directory.Exists(BackupDir)) Backup(); // medições feitas antes de existir backup
            return store;
        }
        // Arquivo estragado: guarda como está e volta ao último backup que abrir.
        try { File.Copy(FilePath, FilePath + ".ruim", true); } catch { }
        try { return Directory.GetFiles(BackupDir, "*.json").OrderDescending().Select(Read).FirstOrDefault(s => s != null) ?? new(); }
        catch { return new(); }
    }

    /// <summary>Lê e confere um arquivo. Nulo se não abrir ou não for de medições.</summary>
    public static DeviceStore? Read(string file)
    {
        static bool Good(SavedCurve? c) => c is { Hz: { Length: > 1 } hz, Db: { } db } && hz.Length == db.Length
            && hz.All(h => h > 0) && hz.Zip(hz.Skip(1)).All(p => p.First < p.Second) && db.All(double.IsFinite);
        try
        {
            var s = JsonSerializer.Deserialize<DeviceStore>(File.ReadAllText(file));
            if (s is not { References: not null, Devices: not null } || s.References.Count + s.Devices.Count == 0 && file != FilePath) return null;
            return s.References.Values.All(Good) && s.Devices.All(d => d is { Name: not null, Output: not null, Input: not null }
                && Good(d.Curve) && (d.Preferred == null || Good(d.Preferred))
                && (d.Checks ?? []).All(c => c is { Phone: not null } && Good(c.Curve))) ? s : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException) { return null; }
    }

    /// <summary>Cópia com data do que está gravado. Nunca é apagada nem trocada pelo app.</summary>
    public static void Backup()
    {
        try
        {
            if (!File.Exists(FilePath)) return;
            Directory.CreateDirectory(BackupDir);
            File.Copy(FilePath, Path.Combine(BackupDir, $"aparelhos {DateTime.Now:yyyy-MM-dd HH-mm-ss-fff}.json"), true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* a medição atual continua no lugar */ }
    }

    public bool Save(string? file = null)
    {
        file ??= FilePath;
        try
        {
            File.WriteAllText(file + ".novo", JsonSerializer.Serialize(this));
            File.Move(file + ".novo", file, true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }
}
