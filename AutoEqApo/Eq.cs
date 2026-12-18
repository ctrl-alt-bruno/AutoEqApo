using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;

namespace AutoEqApo;

public enum FilterType { PK, LSC, HSC }

public record EqFilter(FilterType Type, double Fc, double Gain, double Q)
{
    public string ToApo() => string.Format(CultureInfo.InvariantCulture,
        "Filter: ON {0} Fc {1:0.##} Hz Gain {2:0.0#} dB Q {3:0.00#}", Type, Fc, Gain, Q);

    /// <summary>Ganho em dB na frequência f (biquads do RBJ Audio EQ Cookbook, como o EqualizerAPO).</summary>
    public double ResponseDb(double f, double fs)
    {
        double A = Math.Pow(10, Gain / 40), w0 = 2 * Math.PI * Fc / fs;
        double cw = Math.Cos(w0), alpha = Math.Sin(w0) / (2 * Q), sA2 = 2 * Math.Sqrt(A) * alpha;
        double b0, b1, b2, a0, a1, a2;
        switch (Type)
        {
            case FilterType.LSC:
                b0 = A * ((A + 1) - (A - 1) * cw + sA2);
                b1 = 2 * A * ((A - 1) - (A + 1) * cw);
                b2 = A * ((A + 1) - (A - 1) * cw - sA2);
                a0 = (A + 1) + (A - 1) * cw + sA2;
                a1 = -2 * ((A - 1) + (A + 1) * cw);
                a2 = (A + 1) + (A - 1) * cw - sA2;
                break;
            case FilterType.HSC:
                b0 = A * ((A + 1) + (A - 1) * cw + sA2);
                b1 = -2 * A * ((A - 1) + (A + 1) * cw);
                b2 = A * ((A + 1) + (A - 1) * cw - sA2);
                a0 = (A + 1) - (A - 1) * cw + sA2;
                a1 = 2 * ((A - 1) - (A + 1) * cw);
                a2 = (A + 1) - (A - 1) * cw - sA2;
                break;
            default:
                b0 = 1 + alpha * A; b1 = -2 * cw; b2 = 1 - alpha * A;
                a0 = 1 + alpha / A; a1 = -2 * cw; a2 = 1 - alpha / A;
                break;
        }
        var z1 = Complex.FromPolarCoordinates(1, -2 * Math.PI * f / fs);
        var z2 = z1 * z1;
        var h = (b0 + b1 * z1 + b2 * z2) / (a0 + a1 * z1 + a2 * z2);
        return 20 * Math.Log10(h.Magnitude);
    }
}

public class EqProfile
{
    public List<EqFilter> Filters { get; } = new();

    static readonly Regex FilterRx = new(
        @"^\s*Filter\s*\d*\s*:\s*ON\s+(?<t>PK|PEQ|LSC|LS|HSC|HS)\s+Fc\s+(?<fc>[\d.]+)\s*Hz\s+Gain\s+(?<g>[-+\d.]+)\s*dB\s+Q\s+(?<q>[\d.]+)",
        RegexOptions.Multiline | RegexOptions.IgnoreCase);

    public static EqProfile Parse(string text)
    {
        var p = new EqProfile();
        foreach (Match m in FilterRx.Matches(text))
        {
            var t = m.Groups["t"].Value.ToUpperInvariant() switch
            {
                "LSC" or "LS" => FilterType.LSC,
                "HSC" or "HS" => FilterType.HSC,
                _ => FilterType.PK,
            };
            p.Filters.Add(new EqFilter(t,
                double.Parse(m.Groups["fc"].Value, CultureInfo.InvariantCulture),
                double.Parse(m.Groups["g"].Value, CultureInfo.InvariantCulture),
                double.Parse(m.Groups["q"].Value, CultureInfo.InvariantCulture)));
        }
        return p;
    }
}

public record BuildResult(double Preamp, double[] Curve, string ConfigText);

public static class Eq
{
    const double Fs = 48000;

    public static double[] Freqs { get; } = Enumerable.Range(0, 256)
        .Select(i => 20 * Math.Pow(1000, i / 255.0)).ToArray(); // 20 Hz .. 20 kHz

    public const string DisabledText = "# AutoEQ para EqualizerAPO: desligado\r\n";

    /// <summary>Monta o perfil do AutoEQ + os 3 knobs, calcula o preamp para não clipar e gera o texto de config.</summary>
    public static BuildResult Build(EqProfile? profile, string? name, double bass, double mid, double treble)
    {
        var filters = new List<EqFilter>(profile?.Filters ?? new());
        var tone = new List<EqFilter>();
        if (bass != 0) tone.Add(new EqFilter(FilterType.LSC, 105, bass, 0.71));
        if (mid != 0) tone.Add(new EqFilter(FilterType.PK, 1000, mid, 0.5));
        if (treble != 0) tone.Add(new EqFilter(FilterType.HSC, 8000, treble, 0.71));
        var all = filters.Concat(tone).ToList();

        var curve = Freqs.Select(f => all.Sum(x => x.ResponseDb(f, Fs))).ToArray();
        var max = curve.Length > 0 ? curve.Max() : 0;
        var preamp = -Math.Ceiling(Math.Max(0, max) * 10) / 10;

        var sb = new StringBuilder();
        sb.Append("# AutoEQ para EqualizerAPO - gerado automaticamente, nao edite\r\n");
        if (name != null) sb.Append("# Perfil: ").Append(Ascii(name)).Append("\r\n");
        sb.Append(string.Format(CultureInfo.InvariantCulture, "Preamp: {0:0.0} dB\r\n", preamp));
        foreach (var f in filters) sb.Append(f.ToApo()).Append("\r\n");
        if (tone.Count > 0)
        {
            sb.Append("# Graves / medios / agudos\r\n");
            foreach (var f in tone) sb.Append(f.ToApo()).Append("\r\n");
        }
        return new BuildResult(preamp, curve, sb.ToString());
    }

    static string Ascii(string s) => new(s.Normalize(NormalizationForm.FormD)
        .Where(c => c < 128 && c >= 32).ToArray());
}
