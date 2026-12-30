using System.IO;

namespace AutoEqApo;

public enum MeterState { Problem, Measuring }

/// <summary>
/// Uma medição contínua, em segundo plano, até ser parada. Enquanto não percebe o cabo, o sinal fica quase inaudível.
/// </summary>
/// <param name="outputMissing">O que dizer enquanto a saída não aparece no Windows.</param>
public sealed class Meter(Func<Endpoint, bool> output, Func<Endpoint, bool> input, string outputMissing)
{
    const double Loud = 0.063, Quiet = 0.063 / 32; // picos de -24 e -54 dBFS
    const int Hop = Analyzer.Fs / 10;

    /// <summary>A leitura sem nenhum desconto, ou nula com o motivo. Chega em outra thread.</summary>
    public event Action<MeterState, Reading?, string>? Updated;

    volatile bool _on;

    public void Start()
    {
        _on = true;
        new Thread(Run) { IsBackground = true, Priority = ThreadPriority.AboveNormal }.Start();
    }

    public void Stop() => _on = false;

    void Run()
    {
        while (_on)
        {
            try { Measure(); }
            catch (DeviceMissing e) { Say(e.Message); Wait(); }
            catch (Exception) when (_on) { Say(T("O áudio foi interrompido. Tentando de novo…")); Wait(); }
            catch { /* parando */ }
        }
    }

    void Measure()
    {
        using var audio = new Duplex(output, input, outputMissing);
        var analyzer = new Analyzer();
        double gain = 0, goal = Quiet;
        int pos = 0, since = 0, settle = 0, streak = 0;
        float Next()
        {
            // Muda de volume aos poucos (cerca de 0,1 s), sem estalo.
            gain += (goal - gain) * 0.0005;
            var v = (float)(Analyzer.Signal[pos] * gain);
            pos = (pos + 1) % Analyzer.N;
            return v;
        }
        void SetLevel(double level) { goal = level; streak = 0; settle = Analyzer.N + Analyzer.Fs / 2; }

        audio.Start(Next);
        SetLevel(Quiet);
        long checkedEq = Environment.TickCount64;
        var (eq, config) = (ActiveEq(), ConfigText());
        Say(T("Procurando o cabo…"));
        while (_on)
        {
            audio.Feed(Next);
            if (!audio.Read((l, r) => { analyzer.Add(l, r); since++; })) analyzer.Clear();
            if (Environment.TickCount64 - checkedEq > 300)
            {
                checkedEq = Environment.TickCount64;
                var now = ConfigText(); // o texto todo: duas equalizações do mesmo fone têm o mesmo título
                // A janela ainda tem som de antes da troca: espera ela se renovar para não misturar os dois.
                if (now != config) { (eq, config) = (ActiveEq(), now); analyzer.Clear(); settle = Math.Max(settle, Analyzer.N / 2); }
            }
            if (since >= Hop)
            {
                settle -= since;
                since = 0;
                if (settle <= 0 && analyzer.Read() is { } r)
                {
                    var heard = r.Snr > 10;
                    if (goal == Quiet)
                    {
                        streak = heard ? streak + 1 : 0;
                        if (streak >= 3) { SetLevel(Loud); Say(T("Cabo encontrado. Medindo…")); }
                        else if (!heard) Say(T("Sem sinal. Confira o cabo e o volume."));
                    }
                    else
                    {
                        streak = heard ? 0 : streak + 1;
                        if (streak >= 3) { SetLevel(Quiet); Say(T("O sinal sumiu. Confira o cabo e o volume.")); }
                        else if (analyzer.Peak > 0.97) Say(T("Sinal alto demais. Abaixe o volume do aparelho."));
                        else if (r.Imbalance > 20) Say(T("Só um canal chegou. Encaixe bem o cabo; ele precisa ser estéreo."));
                        else if (heard)
                            Updated?.Invoke(MeterState.Measuring, r,
                                r.Snr < Reading.Clean ? T("Medindo com ruído. Pause outros sons ou aumente o volume.")
                                : eq == null ? T("Medindo ao vivo") : T("Medindo com o equalizador ligado"));
                    }
                }
            }
            Thread.Sleep(5);
        }
    }

    void Say(string text) => Updated?.Invoke(MeterState.Problem, null, text);

    void Wait() { for (int i = 0; i < 10 && _on; i++) Thread.Sleep(100); }

    static string? ConfigText()
    {
        try { return File.ReadAllText(ApoConfig.OurFile); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>Perfil que está no EqualizerAPO agora, ou nulo com a equalização desligada.</summary>
    internal static string? ActiveEq()
    {
        if (!ApoConfig.IsInstalled) return null;
        const string title = "# Perfil: ";
        try
        {
            var lines = File.ReadAllLines(ApoConfig.OurFile);
            if (!lines.Any(l => l.StartsWith("Filter", StringComparison.OrdinalIgnoreCase))) return null;
            return lines.FirstOrDefault(l => l.StartsWith(title))?[title.Length..] ?? "perfil sem nome";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }
}

/// <summary>Junta 2 segundos de leituras seguidas e devolve a média, só quando a curva ficou parada.</summary>
public sealed class SteadyCurve
{
    const int Needed = 20;
    const double Tremor = 0.4;
    readonly Queue<double[]> _last = new();

    public double Progress => (double)_last.Count / Needed;

    public void Clear() => _last.Clear();

    public double[]? Add(Reading r)
    {
        if (r.Snr < Reading.Clean) { Clear(); return null; }
        _last.Enqueue(r.Levels);
        if (_last.Count > Needed) _last.Dequeue();
        if (_last.Count < Needed) return null;
        for (int i = 0; i < r.Levels.Length; i++)
            if (_last.Max(l => l[i]) - _last.Min(l => l[i]) > Tremor) return null;
        return Enumerable.Range(0, r.Levels.Length).Select(i => _last.Average(l => l[i])).ToArray();
    }
}
