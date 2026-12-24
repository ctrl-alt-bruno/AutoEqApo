using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace AutoEqApo;

/// <summary>
/// Curva de resposta, de 20 Hz a 20 kHz.
/// Também é o "antes e depois":
/// segurar (mouse ou espaço) mostra o original e soltar volta; um toque rápido trava no original até o próximo toque.
/// </summary>
public class ResponseView : FrameworkElement
{
    const double MinRange = 10; // dB para cada lado; só cresce se a curva não couber
    const int TapMs = 300;

    /// <summary>1 = curva equalizada, 0 = linha reta (original). Animado na troca.</summary>
    static readonly DependencyProperty MorphProperty = DependencyProperty.Register(
        "Morph", typeof(double), typeof(ResponseView),
        new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));

    double[]? _curve;
    double _range = MinRange;
    bool _interactive;
    bool _pressed;
    bool _wasBefore;
    long _pressedAt;

    // O Windows pode tirar a captura do mouse sem disparar LostMouseCapture; sem isto o som ficaria preso no original.
    readonly DispatcherTimer _captureWatch = new() { Interval = TimeSpan.FromMilliseconds(100) };

    /// <summary>True enquanto o som original (sem equalização) está tocando.</summary>
    public bool IsBefore { get; private set; }
    public event Action? BeforeChanged;

    public ResponseView()
    {
        Focusable = true;
        FocusVisualStyle = null;
        _captureWatch.Tick += (_, _) => { if (!IsMouseCaptured) Release(canceled: true); };
    }

    public void SetCurve(double[]? curve, bool interactive)
    {
        _curve = curve;
        _range = Math.Max(MinRange, (curve?.Max(Math.Abs) ?? 0) + 1);
        _interactive = interactive;
        Cursor = interactive ? Cursors.Hand : null;
        InvalidateVisual();
    }

    /// <summary>Volta ao som equalizado sem disparar o evento. Retorna true se estava no original.</summary>
    public bool Reset()
    {
        _captureWatch.Stop();
        _pressed = false;
        if (!IsBefore) return false;
        SetBefore(false, notify: false);
        return true;
    }

    // ---------- Segurar / tocar ----------

    void Press()
    {
        if (!_interactive || _pressed) return;
        _pressed = true;
        _wasBefore = IsBefore;
        _pressedAt = Environment.TickCount64;
        SetBefore(true);
    }

    void Release(bool canceled = false)
    {
        _captureWatch.Stop();
        if (!_pressed) return;
        _pressed = false;
        var tap = Environment.TickCount64 - _pressedAt < TapMs;
        SetBefore(tap && !_wasBefore && !canceled);
    }

    void SetBefore(bool before, bool notify = true)
    {
        if (IsBefore == before) { InvalidateVisual(); return; }
        IsBefore = before;
        BeginAnimation(MorphProperty, new DoubleAnimation(before ? 0 : 1, TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        });
        InvalidateVisual();
        if (notify) BeforeChanged?.Invoke();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        Focus();
        Press(); // antes da captura: se ela falhar ou se perder, o som volta ao equalizado
        if (CaptureMouse()) _captureWatch.Start();
        else Release(canceled: true);
        e.Handled = true;
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        Release();
        ReleaseMouseCapture();
    }

    protected override void OnLostMouseCapture(MouseEventArgs e) => Release(canceled: true);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key != Key.Space) return;
        if (!e.IsRepeat) Press();
        e.Handled = true;
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (e.Key != Key.Space) return;
        Release();
        e.Handled = true;
    }

    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e) => InvalidateVisual();

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        Release(canceled: true);
        InvalidateVisual();
    }

    // ---------- Desenho ----------

    static readonly Brush Label = Solid(0x74747C);
    static readonly Pen Zero = Stroke(0x2A2A2E, 1);
    static readonly Pen Equalized = Stroke(0xEDEDEF, 2);
    static readonly Pen Off = Stroke(0x5C5C64, 1.5);
    static readonly Pen Ghost = Stroke(0x5C5C64, 1);
    static readonly Pen Focus1 = Stroke(0x92929A, 1);

    const double Footer = 24; // altura das legendas
    double Axis => (ActualHeight - Footer) / 2;
    double X(double f) => Math.Log10(f / 20) / 3 * ActualWidth;
    double Y(double db) => Axis - db / _range * (Axis - 2);

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight, morph = (double)GetValue(MorphProperty);
        if (w < 50 || h < 60) return;
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h)); // clicável por inteiro
        dc.DrawLine(Zero, new Point(0, Axis), new Point(w, Axis));

        foreach (var (f, txt) in new[] { (100.0, "100 Hz"), (1000.0, "1 kHz"), (10000.0, "10 kHz") })
        {
            var t = new FormattedText(txt, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"),
                11, Label, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            dc.DrawText(t, new Point(X(f) - t.Width / 2, h - t.Height));
        }

        if (_curve is { Length: > 1 })
        {
            if (_interactive && morph < 1)
            {
                dc.PushOpacity(1 - morph);
                dc.DrawGeometry(null, Ghost, Shape(1)); // onde a equalização estava
                dc.Pop();
            }
            dc.DrawGeometry(null, _interactive ? Equalized : Off, Shape(morph));
        }

        if (IsKeyboardFocused && InputManager.Current.MostRecentInputDevice is KeyboardDevice)
            dc.DrawRoundedRectangle(null, Focus1, new Rect(0.5, 0.5, w - 1, h - 1), 6, 6);
    }

    Geometry Shape(double scale)
    {
        var g = new StreamGeometry();
        using (var ctx = g.Open())
            for (int i = 0; i < _curve!.Length; i++)
            {
                var p = new Point(X(Eq.Freqs[i]), Y(_curve[i] * scale));
                if (i == 0) ctx.BeginFigure(p, false, false);
                else ctx.LineTo(p, true, true);
            }
        g.Freeze();
        return g;
    }

    static SolidColorBrush Solid(int c)
    {
        var b = new SolidColorBrush(Color.FromRgb((byte)(c >> 16), (byte)(c >> 8), (byte)c));
        b.Freeze();
        return b;
    }

    static Pen Stroke(int color, double width)
    {
        var p = new Pen(Solid(color), width) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        p.Freeze();
        return p;
    }

    // ---------- Leitor de tela: aparece como um botão que alterna ----------

    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    sealed class Peer(ResponseView view) : FrameworkElementAutomationPeer(view), IToggleProvider
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;
        protected override string GetNameCore() => "Ouvir o som original no mesmo volume";
        public override object? GetPattern(PatternInterface p) => p == PatternInterface.Toggle ? this : base.GetPattern(p);
        public ToggleState ToggleState => view.IsBefore ? ToggleState.On : ToggleState.Off;
        public void Toggle()
        {
            if (!view._interactive) throw new ElementNotEnabledException();
            view.SetBefore(!view.IsBefore);
        }
    }
}
