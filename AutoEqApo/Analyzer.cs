using System.Numerics;

namespace AutoEqApo;

/// <summary>Resultado de uma janela: nível de cada tom (dB), o quanto os tons se destacam do resto e a diferença entre os canais (dB).</summary>
public record Reading(double[] Levels, double Snr, double Imbalance)
{
    /// <summary>Abaixo deste SNR a leitura ainda serve para achar o cabo, mas não para guardar.</summary>
    public const double Clean = 25;
}

/// <summary>
/// Sinal com vários tons ao mesmo tempo, que se repete a cada janela, e a leitura do nível de cada um.
/// A janela de 0,7 s é o mínimo para separar bem os tons mais graves.
/// </summary>
public class Analyzer
{
    public const int Fs = 48000, N = 32768;
    const double Step = (double)Fs / N;

    // Antes de Signal, que já usa a FFT ao ser criado.
    static readonly Complex[] Twiddle = Enumerable.Range(0, N / 2).Select(k => Complex.FromPolarCoordinates(1, -2 * Math.PI * k / N)).ToArray();

    static readonly int[] Bins = ChooseBins();
    public static double[] Tones { get; } = Bins.Select(b => b * Step).ToArray();

    /// <summary>Um período do sinal, com pico em 1.</summary>
    public static float[] Signal { get; } = BuildSignal();

    static readonly double[] Window = Enumerable.Range(0, N).Select(i => 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / N)).ToArray();

    readonly float[] _left = new float[N], _right = new float[N];
    int _at, _filled;

    public float Peak { get; private set; }

    public void Clear() => (_filled, Peak) = (0, 0);

    public void Add(float l, float r)
    {
        _left[_at] = l; _right[_at] = r;
        _at = (_at + 1) % N;
        if (_filled < N) _filled++;
        Peak = Math.Max(Peak * 0.99999f, Math.Max(Math.Abs(l), Math.Abs(r)));
    }

    public Reading? Read()
    {
        if (_filled < N) return null;
        var a = Power(_left);
        var b = Power(_right);
        var levels = new double[Bins.Length];
        var snr = new List<double>();
        double left = 0, right = 0;
        for (int t = 0; t < Bins.Length; t++)
        {
            int bin = Bins[t];
            // Os relógios do aparelho e da placa-mãe não são iguais: nos agudos o tom se espalha, então soma os vizinhos.
            int side = bin < 100 ? 1 : bin < 3000 ? 3 : 5;
            double tone = 0;
            for (int k = bin - side; k <= bin + side; k++) tone += a[k] + b[k];
            for (int k = bin - side; k <= bin + side; k++) (left, right) = (left + a[k], right + b[k]);
            levels[t] = 10 * Math.Log10(tone / 2 + 1e-30);
            if (t + 1 < Bins.Length && bin > 150)
            {
                int gap = (bin + Bins[t + 1]) / 2;
                double noise = 0;
                for (int k = gap - 2; k <= gap + 2; k++) noise += a[k] + b[k];
                snr.Add(10 * Math.Log10((tone + 1e-30) / (noise + 1e-30)));
            }
        }
        snr.Sort();
        return new Reading(levels, snr[snr.Count / 2],
            Math.Abs(10 * Math.Log10((left + 1e-30) / (right + 1e-30))));
    }

    double[] Power(float[] ring)
    {
        var x = new Complex[N];
        for (int i = 0; i < N; i++) x[i] = ring[(_at + i) % N] * Window[i];
        Fft(x);
        var p = new double[N / 2];
        for (int i = 0; i < p.Length; i++) { var m = x[i].Magnitude * 4 / N; p[i] = m * m / 1.5; }
        return p;
    }

    static int[] ChooseBins()
    {
        var bins = new List<int>();
        for (double f = 20.5; f < 20000; f *= Math.Pow(2, 1 / 6.0))
        {
            int b = Math.Max((int)Math.Round(f / Step), bins.Count > 0 ? bins[^1] + 3 : 0);
            // Longe do zumbido da rede elétrica (60 Hz e múltiplos).
            while (b * Step < 400 && Math.Abs(b * Step - 60 * Math.Round(b * Step / 60)) < 4.5) b++;
            if (bins.Count == 0 || b > bins[^1] + 2) bins.Add(b);
            f = Math.Max(f, b * Step);
        }
        return [.. bins];
    }

    static float[] BuildSignal()
    {
        // Fases sorteadas: fica com a combinação de menor pico, que dá mais sinal pelo mesmo volume.
        double[]? best = null;
        var bestPeak = double.MaxValue;
        var rnd = new Random(5);
        for (int n = 0; n < 30; n++)
        {
            var x = new Complex[N];
            foreach (var b in Bins) x[b] = Complex.FromPolarCoordinates(1, rnd.NextDouble() * 2 * Math.PI);
            Fft(x);
            var y = x.Select(c => c.Real).ToArray();
            var peak = y.Max(Math.Abs);
            if (peak < bestPeak) (best, bestPeak) = (y, peak);
        }
        return best!.Select(v => (float)(v / bestPeak)).ToArray();
    }

    static void Fft(Complex[] a)
    {
        int n = a.Length;
        for (int i = 1, j = 0; i < n; i++)
        {
            int bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j ^= bit;
            if (i < j) (a[i], a[j]) = (a[j], a[i]);
        }
        for (int len = 2; len <= n; len <<= 1)
        {
            int step = n / len;
            for (int i = 0; i < n; i += len)
                for (int k = 0; k < len / 2; k++)
                {
                    var u = a[i + k];
                    var v = a[i + k + len / 2] * Twiddle[k * step];
                    a[i + k] = u + v;
                    a[i + k + len / 2] = u - v;
                }
        }
    }
}
