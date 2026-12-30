namespace AutoEqApo;

/// <summary>
/// Calcula os filtros que levam o fone, tocando no aparelho medido, até a curva alvo escolhida.
/// Usa os mesmos tipos de filtro do AutoEQ: um para o grave, um para o agudo e oito no meio.
/// </summary>
public static class AutoFit
{
    // Reforço máximo, em dB. O preamp desconta tudo do volume geral, então não distorce, mas o som fica mais baixo.
    // O subgrave precisa de mais: é onde fones abertos caem e onde os alvos mais sobem.
    const double MaxBoost = 12, MaxBoostAboveBass = 8;
    static double Limit(double hz) => hz <= 200 ? MaxBoost : MaxBoostAboveBass;

    const double MaxCut = 15;

    const double Fs = 48000, MinFc = 20, MaxFc = 10000, MinQ = 0.3, MaxQ = 4;
    const int Peaks = 8;

    static readonly double[] Tones = Analyzer.Tones;
    static readonly double[] Weight = Tones.Select(f => f <= Curves.Reliable ? 1 : 0.5).ToArray();

    /// <summary>O que o equalizador precisa fazer em cada tom: alvo, menos o fone, menos o aparelho.</summary>
    public static double[] Wanted(double[] target, double[] headphone, double[] device)
    {
        var need = Curves.Align(target.Select((t, i) => t - headphone[i] - device[i]).ToArray());
        // Acima de 8 kHz as medições mudam com o encaixe: só a tendência geral conta, não cada pico.
        double Trend(double f)
        {
            var near = need.Where((_, i) => Tones[i] >= Curves.Reliable / 1.5 && Math.Abs(Math.Log2(Tones[i] / f)) <= 1).ToArray();
            return near.Average();
        }
        return need.Select((v, i) => Math.Clamp(Tones[i] <= Curves.Reliable ? v : Trend(Tones[i]), -MaxCut, Limit(Tones[i]))).ToArray();
    }

    /// <summary>O alvo pedia mais reforço que o permitido numa região audível, não só num ponto.</summary>
    public static bool AtLimit(double[] wanted) => wanted.Where((v, i) => Tones[i] <= Curves.Reliable && v >= Limit(Tones[i])).Count() >= 2;

    public static EqProfile Fit(double[] wanted)
    {
        // Conforme a largura inicial, o ajuste para em soluções diferentes: tenta algumas ao mesmo tempo e fica com a melhor.
        var filters = new[] { 0.7, 1.4, 2.0, 2.8 }.AsParallel().AsOrdered().Select(q => Search(wanted, q)).ToList()
            .MinBy(f => Cost(f, Left(f, wanted)))!;

        var profile = new EqProfile();
        // Arredonda como no arquivo, e deixa de fora o que não faz diferença.
        profile.Filters.AddRange(filters.Where(f => Math.Abs(f.Gain) >= 0.1).OrderBy(f => f.Type == FilterType.PK).ThenBy(f => f.Fc)
            .Select(f => new EqFilter(f.Type, Math.Round(f.Fc), Math.Round(f.Gain, 1), Math.Round(f.Q, 2))));
        return profile;
    }

    static List<EqFilter> Search(double[] wanted, double width)
    {
        var filters = new List<EqFilter> { new(FilterType.LSC, 105, 0, 0.7), new(FilterType.HSC, 10000, 0, 0.7) };
        Refine(filters, wanted, 10);
        for (int n = 0; n < Peaks; n++)
        {
            // O próximo filtro entra onde ainda falta ou sobra mais.
            var left = Left(filters, wanted);
            var smooth = left.Select((_, i) => left[Math.Max(0, i - 1)..Math.Min(left.Length, i + 2)].Average()).ToArray();
            int at = Enumerable.Range(0, left.Length).MaxBy(i => Math.Abs(smooth[i]) * Weight[i]);
            filters.Add(new(FilterType.PK, Math.Clamp(Tones[at], MinFc, MaxFc), smooth[at], width));
            Refine(filters, wanted, 12);
        }
        Refine(filters, wanted, 60);
        return filters;
    }

    public static string ToText(EqProfile p) => string.Join("\n", p.Filters.Select(f => f.ToApo()));

    static double[] Response(EqFilter f) => Tones.Select(t => f.ResponseDb(t, Fs)).ToArray();

    static double[] Left(List<EqFilter> filters, double[] wanted)
    {
        var sum = new double[wanted.Length];
        foreach (var f in filters) { var r = Response(f); for (int i = 0; i < sum.Length; i++) sum[i] += r[i]; }
        return wanted.Zip(sum, (w, s) => w - s).ToArray();
    }

    // Filtros grandes que se anulam soam pior e gastam volume: cada dB custa um pouco.
    const double GainCost = 0.03;

    static double Cost(List<EqFilter> filters, double[] left) =>
        left.Select((v, i) => v * v * Weight[i]).Sum() + filters.Sum(f => f.Gain * f.Gain * GainCost * GainCost);

    static double[] Values(EqFilter f) => f.Type == FilterType.PK ? [f.Gain, Math.Log(f.Fc), Math.Log(f.Q)] : [f.Gain];

    static EqFilter With(EqFilter f, double[] v) => f.Type != FilterType.PK ? f with { Gain = Math.Clamp(v[0], -MaxCut, MaxBoost) }
        : f with
        {
            Gain = Math.Clamp(v[0], -MaxCut, MaxBoost),
            Fc = Math.Clamp(Math.Exp(v[1]), MinFc, MaxFc),
            Q = Math.Clamp(Math.Exp(v[2]), MinQ, MaxQ),
        };

    /// <summary>Mínimos quadrados de Levenberg-Marquardt sobre ganho, frequência e largura de todos os filtros juntos.</summary>
    static void Refine(List<EqFilter> filters, double[] wanted, int rounds)
    {
        const double Step = 1e-4;
        double damp = 0.01;
        var left = Left(filters, wanted);
        var cost = Cost(filters, left);
        for (int round = 0; round < rounds; round++)
        {
            var slopes = new List<double[]>();
            var pull = new List<double>(); // o custo do ganho entra como mais uma medida por filtro
            foreach (var f in filters)
            {
                var at = Response(f);
                var v = Values(f);
                for (int k = 0; k < v.Length; k++)
                {
                    var moved = (double[])v.Clone();
                    // Para o lado de dentro, para o limite não zerar a inclinação.
                    var step = With(f, [.. v.Select((x, j) => j == k ? x + Step : x)]) == f ? -Step : Step;
                    moved[k] += step;
                    slopes.Add(Response(With(f, moved)).Zip(at, (a, b) => (a - b) / step).ToArray());
                    pull.Add(k == 0 ? f.Gain : double.NaN);
                }
            }
            int n = slopes.Count;
            var better = false;
            for (int attempt = 0; attempt < 6 && !better; attempt++)
            {
                var m = new double[n, n + 1];
                for (int a = 0; a < n; a++)
                {
                    for (int b = 0; b < n; b++)
                        for (int i = 0; i < left.Length; i++) m[a, b] += slopes[a][i] * slopes[b][i] * Weight[i];
                    for (int i = 0; i < left.Length; i++) m[a, n] += slopes[a][i] * left[i] * Weight[i];
                    if (!double.IsNaN(pull[a])) { m[a, a] += GainCost * GainCost; m[a, n] -= pull[a] * GainCost * GainCost; }
                    m[a, a] += damp * (m[a, a] + 1e-3);
                }
                var move = Solve(m);
                int p = 0;
                var next = filters.Select(f => With(f, Values(f).Select(v => v + Math.Clamp(move[p++], -3, 3)).ToArray())).ToList();
                var nextLeft = Left(next, wanted);
                var nextCost = Cost(next, nextLeft);
                if (nextCost < cost)
                {
                    better = cost - nextCost > 1e-7 * cost;
                    (left, cost, damp) = (nextLeft, nextCost, Math.Max(damp / 4, 1e-7));
                    for (int i = 0; i < next.Count; i++) filters[i] = next[i];
                    if (!better) return;
                }
                else damp *= 5;
            }
            if (!better) return;
        }
    }

    /// <summary>Eliminação de Gauss com pivô.</summary>
    static double[] Solve(double[,] m)
    {
        int n = m.GetLength(0);
        for (int c = 0; c < n; c++)
        {
            int best = c;
            for (int r = c + 1; r < n; r++) if (Math.Abs(m[r, c]) > Math.Abs(m[best, c])) best = r;
            if (best != c) for (int k = c; k <= n; k++) (m[c, k], m[best, k]) = (m[best, k], m[c, k]);
            if (Math.Abs(m[c, c]) < 1e-12) continue;
            for (int r = c + 1; r < n; r++)
            {
                var q = m[r, c] / m[c, c];
                if (q != 0) for (int k = c; k <= n; k++) m[r, k] -= q * m[c, k];
            }
        }
        var x = new double[n];
        for (int r = n - 1; r >= 0; r--)
        {
            var s = m[r, n];
            for (int k = r + 1; k < n; k++) s -= m[r, k] * x[k];
            x[r] = Math.Abs(m[r, r]) < 1e-12 ? 0 : s / m[r, r];
        }
        return x;
    }
}
