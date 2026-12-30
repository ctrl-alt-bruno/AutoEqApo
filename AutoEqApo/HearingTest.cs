using System.Runtime.InteropServices;

namespace AutoEqApo;

/// <summary>
/// O teste dos limites de audição: um tom desliza devagar até a pessoa parar de ouvir e depois volta até ela ouvir de novo.
/// A demora para clicar erra para um lado na ida e para o outro na volta; a média das duas a cancela.
/// Aqui só se calcula o som: quem toca é o TonePlayer.
/// </summary>
public sealed class HearingTest
{
    public const double Lowest = 20, Highest = 20000;

    // Os picos ficam no nível dos sons de uma música, e nunca acima dele: um agudo que não se ouve não pode estar forte.
    const double Bass = 0.063, Treble = 0.02;

    // As duas voltas têm o mesmo tamanho em oitavas, então o tom anda na mesma velocidade.
    static readonly (double From, double To, double Level)[] Sweeps =
        [(100, Lowest, Bass), (Lowest, 100, Bass), (4000, Highest, Treble), (Highest, 4000, Treble)];

    const int Fs = Analyzer.Fs, Length = 20 * Fs, Rest = Fs * 6 / 5;
    const double TooFar = 1.5;       // a ida e a volta discordam demais
    const int TooSoon = Fs * 3 / 2;  // clicar já no começo: o tom nem chegou a ser ouvido

    readonly object _lock = new();
    int _step, _at, _rest = Rest;
    double _gain, _phase, _hz = 100, _level = Bass, _mark, _low, _high;
    bool _again;

    /// <summary>De 0 a 3; 4 quando acabou.</summary>
    public int Step { get { lock (_lock) return _step; } }
    /// <summary>O silêncio entre um tom e outro: ainda não há o que responder.</summary>
    public bool Resting { get { lock (_lock) return _rest > 0; } }
    /// <summary>Esta parte está sendo repetida, porque a resposta anterior não serviu.</summary>
    public bool Again { get { lock (_lock) return _again; } }
    public bool Done => Step == 4;
    public double Low { get { lock (_lock) return _low; } }
    public double High { get { lock (_lock) return _high; } }

    /// <summary>A próxima amostra do som.</summary>
    public float Next()
    {
        lock (_lock)
        {
            if (_step == 4 || _rest > 0)
            {
                _gain += (0 - _gain) * 0.0005; // some aos poucos, sem estalo
                if (_rest > 0) _rest--;
            }
            else
            {
                var (from, to, level) = Sweeps[_step];
                (_hz, _level) = (from * Math.Pow(to / from, (double)_at / Length), level);
                _gain += (1 - _gain) * 0.0005;
                if (++_at >= Length) Ended();
            }
            _phase = (_phase + _hz / Fs) % 1;
            return (float)(Math.Sin(2 * Math.PI * _phase) * _gain * _level);
        }
    }

    /// <summary>Na ida, parou de ouvir; na volta, voltou a ouvir.</summary>
    public void Press()
    {
        lock (_lock)
        {
            if (_step == 4 || _rest > 0) return;
            if (_step % 2 == 0)
            {
                if (_at < TooSoon) { Go(_step, true); return; }
                _mark = _hz;
                Go(_step + 1, false);
            }
            else if (Math.Max(_hz, _mark) / Math.Min(_hz, _mark) > TooFar) Go(_step - 1, true);
            else Found(Math.Sqrt(_hz * _mark));
        }
    }

    /// <summary>O tom chegou ao fim sem resposta: na ida, a pessoa ouviu tudo; na volta, algo deu errado.</summary>
    void Ended()
    {
        if (_step % 2 == 0) Found(Sweeps[_step].To);
        else Go(_step - 1, true);
    }

    void Found(double hz)
    {
        if (_step < 2) { _low = hz; Go(2, false); }
        else { _high = hz; Go(4, false); }
    }

    void Go(int step, bool again) => (_step, _again, _at, _rest) = (step, again, 0, Rest);
}

/// <summary>Toca no aparelho padrão do Windows, em segundo plano, até ser parado.</summary>
sealed unsafe class TonePlayer(Func<float> next)
{
    volatile bool _on;

    /// <summary>O som não pôde tocar. Chega em outra thread.</summary>
    public event Action? Failed;

    public void Start()
    {
        _on = true;
        new Thread(Run) { IsBackground = true, Priority = ThreadPriority.AboveNormal }.Start();
    }

    public void Stop() => _on = false;

    void Run()
    {
        IAudioClient? client = null;
        try
        {
            client = Duplex.OpenDefault(1_000_000);
            client.GetBufferSize(out var size);
            var render = Duplex.Service<IRenderClient>(client);
            float fade = 1;
            void Feed()
            {
                client.GetCurrentPadding(out var pad);
                var n = size - pad;
                if (n <= 0) return;
                render.GetBuffer(n, out var p);
                var f = (float*)p;
                for (int k = 0; k < n; k++)
                {
                    if (!_on) fade *= 0.997f; // parar no meio de um tom não pode estalar
                    f[2 * k] = f[2 * k + 1] = next() * fade;
                }
                render.ReleaseBuffer(n, 0);
            }
            Feed();
            client.Start();
            while (_on) { Feed(); Thread.Sleep(5); }
            for (int i = 0; i < 24; i++) { Feed(); Thread.Sleep(5); }
            client.Stop();
        }
        catch (Exception) { if (_on) Failed?.Invoke(); } // sem aparelho, ou ele foi desligado
        finally { if (client != null) Marshal.FinalReleaseComObject(client); }
    }
}
