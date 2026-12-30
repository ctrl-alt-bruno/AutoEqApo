using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Media;
using System.Windows.Threading;

namespace AutoEqApo;

[ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioMeter { void GetPeakValue(out float peak); }

/// <summary>
/// Acompanha o pico do som que sai pelo aparelho padrão do Windows, já com a equalização: o medidor do Windows
/// lê depois do EqualizerAPO (conferido com música tocando). Só escuta, não abre nem toca nenhum som.
/// </summary>
sealed class PeakWatch
{
    readonly object _lock = new();
    double _peak;
    volatile bool _on;

    public void Start()
    {
        if (_on) return;
        _on = true;
        new Thread(Run) { IsBackground = true }.Start();
    }

    public void Stop() => _on = false;

    /// <summary>O maior pico desde a última chamada; 1 é o máximo digital.</summary>
    public double Take() { lock (_lock) { var p = _peak; _peak = 0; return p; } }

    void Run()
    {
        while (_on)
        {
            try
            {
                using var meter = new DefaultMeter();
                // Reabre de vez em quando: a pessoa pode ter trocado de aparelho.
                for (var until = Environment.TickCount64 + 2000; _on && Environment.TickCount64 < until; Thread.Sleep(3))
                {
                    var p = meter.Read();
                    lock (_lock) _peak = Math.Max(_peak, p);
                }
            }
            catch (Exception) { for (int i = 0; i < 10 && _on; i++) Thread.Sleep(100); } // nenhum aparelho agora
        }
    }

    sealed class DefaultMeter : IDisposable
    {
        readonly IDevice _device;
        readonly IAudioMeter _meter;

        public DefaultMeter()
        {
            var all = (IDeviceEnumerator)new MMDeviceEnumerator();
            all.GetDefaultAudioEndpoint(0, 1, out _device);
            Marshal.FinalReleaseComObject(all);
            var iid = typeof(IAudioMeter).GUID;
            _device.Activate(ref iid, 23, IntPtr.Zero, out var o);
            _meter = (IAudioMeter)o;
        }

        public double Read() { _meter.GetPeakValue(out var p); return p; }

        public void Dispose() { Marshal.FinalReleaseComObject(_meter); Marshal.FinalReleaseComObject(_device); }
    }
}

public enum Light { Off, On, Clip }

/// <summary>
/// A luz ao lado do botão de ligar: verde ligado, transparente desligado e vermelha se o som bater no limite.
/// </summary>
public class StateLight : FrameworkElement
{
    // O limitador do Windows segura o som um pouco antes de 1; chegar aqui já é bater no teto.
    const double Top = 0.98;
    const int HoldMs = 5000; // um estouro dura milésimos: sem segurar, ninguém veria

    readonly PeakWatch _watch = new();
    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    long _topAt = -HoldMs;
    bool _on, _hasRoom;

    public Light State { get; private set; }
    public event Action? Changed;

    public StateLight()
    {
        _timer.Tick += (_, _) => Feed(_watch.Take(), Environment.TickCount64);
        IsVisibleChanged += (_, _) => Watch();
        ToolTip = Meaning;
        Theme.Changed += InvalidateVisual;
        Lang.Changed += () => ToolTip = Meaning;
    }

    /// <param name="hasRoom">
    /// A equalização baixa o volume para abrir espaço. Sem isso, bater no máximo é comum e vem da própria gravação: não é clipagem.
    /// </param>
    public void Set(bool on, bool hasRoom)
    {
        (_on, _hasRoom) = (on, hasRoom);
        if (!on || !hasRoom) _topAt = -HoldMs;
        Watch();
        Show(!on ? Light.Off : State == Light.Clip && hasRoom ? Light.Clip : Light.On);
    }

    /// <summary>Para os testes: só o que eles mandarem.</summary>
    internal void Freeze() { _timer.Stop(); _watch.Stop(); }

    void Watch()
    {
        if (IsVisible && _on && _hasRoom)
        {
            if (_timer.IsEnabled) return;
            _watch.Take();
            _watch.Start();
            _timer.Start();
        }
        else Freeze();
    }

    internal void Feed(double peak, long now)
    {
        if (!_on || !_hasRoom) return;
        if (peak >= Top) _topAt = now;
        Show(now - _topAt < HoldMs ? Light.Clip : Light.On);
    }

    void Show(Light state)
    {
        if (State == state) return;
        State = state;
        ToolTip = Meaning;
        UIElementAutomationPeer.FromElement(this)?.InvalidatePeer();
        InvalidateVisual();
        Changed?.Invoke();
    }

    string Meaning => State switch
    {
        Light.On => T("Equalização ligada, sem clipar"),
        Light.Clip => T("O som está clipando"),
        _ => T("Equalização desligada"),
    };

    protected override Size MeasureOverride(Size available) => new(10, 10);

    protected override void OnRender(DrawingContext dc)
    {
        var at = new Point(ActualWidth / 2, ActualHeight / 2);
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize)); // para a dica aparecer
        var (fill, edge) = State switch
        {
            Light.On => (Paint(0x34C26A), Paint(0x1F7F45)),
            Light.Clip => (Paint(0xFF4B42), Paint(0xA8201A)),
            _ => ((Brush)Brushes.Transparent, (Brush)Application.Current.Resources["Dim"]),
        };
        dc.DrawEllipse(fill, new Pen(edge, 1), at, 4, 4);
    }

    static Brush Paint(int c) => new SolidColorBrush(Color.FromRgb((byte)(c >> 16), (byte)(c >> 8), (byte)c));

    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    sealed class Peer(StateLight light) : FrameworkElementAutomationPeer(light)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;
        protected override string GetNameCore() => ((StateLight)Owner).Meaning;
    }
}
