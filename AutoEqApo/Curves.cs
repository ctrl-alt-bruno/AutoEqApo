using System.Globalization;
using System.IO;

namespace AutoEqApo;

/// <param name="Values">Curva alvo em cada tom do sinal, em dB.</param>
/// <param name="Factory">Resposta do fone de fábrica. Com ela, o aparelho medido vira a previsão de como o fone soa.</param>
public record Target(string Name, double[] Values, double[]? Factory = null)
{
    /// <summary>O que comparar com o alvo: o fone ligado no aparelho ou, sem fone, o próprio aparelho.</summary>
    public double[] Heard(double[] device) => Curves.Align(Factory == null ? device : device.Zip(Factory, (a, b) => a + b).ToArray());
}

/// <summary>Quanto o som está acima (+) ou abaixo (-) do alvo em cada região, e a distância média.</summary>
public record Gap(double Bass, double Treble, double Total);

public static class Curves
{
    /// <summary>Acima disto a medição de um fone muda com o encaixe: aparece no gráfico, mas não entra nas contas.</summary>
    public const double Reliable = 8000;

    static readonly double[] Tones = Analyzer.Tones;

    public static Target Flat { get; } = new("Neutro", new double[Tones.Length]);

    /// <summary>Lê o CSV do AutoEQ: a primeira linha dá o nome das colunas; interessam "frequency", "raw" e "target".</summary>
    public static Target FromAutoEq(string name, string csv)
    {
        var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var head = lines[0].Split(',');
        int Col(string c) => Array.IndexOf(head, c) is >= 0 and var i ? i : throw new InvalidDataException(T("curva sem a coluna {0}", c));
        int hz = Col("frequency"), raw = Col("raw"), target = Col("target");
        var rows = lines.Skip(1).Select(l => l.Split(','))
            .Select(c => new[] { Number(c[hz]), Number(c[raw]), Number(c[target]) }).ToArray();
        return new(name, Align(Smooth(rows, 2)), Align(Smooth(rows, 1)));
    }

    /// <summary>Média em torno de cada tom, para um vale estreito entre dois tons não virar outra coisa.</summary>
    public static double[] Smooth(double[][] rows, int column) => Tones.Select(f =>
        rows.Where(r => Math.Abs(Math.Log2(r[0] / f)) <= 1 / 12.0).Average(r => r[column])).ToArray();

    static double Number(string s) => double.Parse(s, CultureInfo.InvariantCulture);

    /// <summary>O volume não importa: zera a curva na região de 300 a 600 Hz, a que os botões menos mudam.</summary>
    public static double[] Align(double[] curve)
    {
        var zero = Mean(curve, 300, 600);
        return curve.Select(v => v - zero).ToArray();
    }

    public static Gap Compare(double[] heard, double[] target)
    {
        var d = heard.Zip(target, (m, t) => m - t).ToArray();
        return new(Mean(d, 20, 200), Mean(d, 4000, Reliable), Mean(d.Select(Math.Abs).ToArray(), 20, Reliable));
    }

    static double Mean(double[] v, double from, double to) =>
        v.Where((_, i) => Tones[i] >= from && Tones[i] <= to).Average();
}
