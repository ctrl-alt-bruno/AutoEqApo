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

/// <param name="MatchedGain">Ganho (dB) que deixa o som sem equalização no mesmo volume percebido do equalizado.</param>
public record BuildResult(double Preamp, double[] Curve, string ConfigText, double MatchedGain);

public static class Eq
{
    const double Fs = 48000;

    public static double[] Freqs { get; } = Enumerable.Range(0, 256)
        .Select(i => 20 * Math.Pow(1000, i / 255.0)).ToArray(); // 20 Hz .. 20 kHz

    public const string DisabledText = "# AutoEQ para EqualizerAPO: desligado\r\n";

    /// <summary>Monta o perfil do AutoEQ, calcula o preamp para não clipar e gera o texto de config.</summary>
    public static BuildResult Build(EqProfile? profile, string? name)
    {
        var filters = profile?.Filters ?? new();

        var curve = Freqs.Select(f => filters.Sum(x => x.ResponseDb(f, Fs))).ToArray();
        var max = curve.Length > 0 ? curve.Max() : 0;
        var preamp = -Math.Ceiling(Math.Max(0, max) * 10) / 10;

        var sb = new StringBuilder();
        sb.Append("# AutoEQ para EqualizerAPO - gerado automaticamente, nao edite\r\n");
        if (name != null) sb.Append("# Perfil: ").Append(Ascii(name)).Append("\r\n");
        sb.Append(string.Format(CultureInfo.InvariantCulture, "Preamp: {0:0.0} dB\r\n", preamp));
        foreach (var f in filters) sb.Append(f.ToApo()).Append("\r\n");
        return new BuildResult(preamp, curve, sb.ToString(), preamp + LoudnessChangeDb(curve));
    }

    /// <summary>A resposta do perfil em cada tom da medição, para prever o resultado.</summary>
    public static double[] AtTones(EqProfile p) => Analyzer.Tones.Select(f => p.Filters.Sum(x => x.ResponseDb(f, Fs))).ToArray();

    /// <summary>Config do "Antes": sem filtros, só o ganho que iguala o volume.</summary>
    public static string BeforeText(double matchedGain) =>
        "# AutoEQ para EqualizerAPO: comparacao (sem equalizacao, volume igualado)\r\n" +
        string.Format(CultureInfo.InvariantCulture, "Preamp: {0:0.0#} dB\r\n", matchedGain);

    /// <summary>
    /// Quanto a curva muda o volume percebido, em dB: energia de ruído rosa (igual por oitava, parecido com música)
    /// ponderada pela curva K da ITU-R BS.1770, a mesma da medição em LUFS. Nunca passa do pico da curva,
    /// então o ganho igualado nunca é positivo e não clipa.
    /// </summary>
    static double LoudnessChangeDb(double[] curve)
    {
        double before = 0, after = 0;
        for (int i = 0; i < curve.Length; i++)
        {
            before += KWeight[i];
            after += KWeight[i] * Math.Pow(10, curve[i] / 10);
        }
        return 10 * Math.Log10(after / before);
    }

    static readonly double[] KWeight = Freqs.Select(f =>
        Power(f, 1.53512485958697, -2.69169618940638, 1.19839281085285, -1.69065929318241, 0.73248077421585) *
        Power(f, 1, -2, 1, -1.99004745483398, 0.99007225036621)).ToArray();

    static double Power(double f, double b0, double b1, double b2, double a1, double a2)
    {
        var z1 = Complex.FromPolarCoordinates(1, -2 * Math.PI * f / Fs);
        var m = ((b0 + b1 * z1 + b2 * z1 * z1) / (1 + a1 * z1 + a2 * z1 * z1)).Magnitude;
        return m * m;
    }

    static string Ascii(string s) => new(s.Normalize(NormalizationForm.FormD)
        .Where(c => c < 128 && c >= 32).ToArray());
}
