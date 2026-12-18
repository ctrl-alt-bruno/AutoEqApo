using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace AutoEqApo;

/// <summary>Knob giratório: arraste na vertical, roda do mouse ou setas; duplo clique zera.</summary>
public class Knob : FrameworkElement
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(double), typeof(Knob),
        new FrameworkPropertyMetadata(0.0,
            FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            (d, e) => ((Knob)d).ValueChanged?.Invoke(d, EventArgs.Empty),
            (d, v) => ((Knob)d).Clamp((double)v)));

    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Minimum { get; set; } = -10;
    public double Maximum { get; set; } = 10;
    public double Step { get; set; } = 0.5;
    public event EventHandler? ValueChanged;

    static readonly Brush Face = Frozen(new SolidColorBrush(Color.FromRgb(0x24, 0x27, 0x2E)));
    static readonly Pen Track = Frozen(new Pen(new SolidColorBrush(Color.FromRgb(0x36, 0x3A, 0x44)), 4) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
    static readonly Pen Active = Frozen(new Pen(new SolidColorBrush(Color.FromRgb(0x4C, 0x9A, 0xFF)), 4) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
    static readonly Pen Needle = Frozen(new Pen(Brushes.White, 3) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
    static readonly Pen Rim = Frozen(new Pen(new SolidColorBrush(Color.FromRgb(0x32, 0x36, 0x3F)), 1));

    Point _start;
    double _startValue;

    public Knob()
    {
        Focusable = true;
        FocusVisualStyle = null;
        Cursor = Cursors.SizeNS;
    }

    double Clamp(double v) => Math.Clamp(Math.Round(v / Step) * Step, Minimum, Maximum);

    double AngleOf(double v) => -135 + 270 * (v - Minimum) / (Maximum - Minimum);

    static Point At(Point c, double r, double deg)
    {
        var rad = deg * Math.PI / 180;
        return new Point(c.X + r * Math.Sin(rad), c.Y - r * Math.Cos(rad));
    }

    static Geometry Arc(Point c, double r, double from, double to)
    {
        var g = new StreamGeometry();
        using (var ctx = g.Open())
        {
            ctx.BeginFigure(At(c, r, from), false, false);
            ctx.ArcTo(At(c, r, to), new Size(r, r), 0, Math.Abs(to - from) > 180,
                to > from ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, true, false);
        }
        g.Freeze();
        return g;
    }

    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        var size = Math.Min(ActualWidth, ActualHeight);
        var c = new Point(ActualWidth / 2, ActualHeight / 2);
        var rArc = size / 2 - 3;
        var rFace = rArc - 8;

        dc.DrawGeometry(null, Track, Arc(c, rArc, -135, 135));
        var a0 = AngleOf(0);
        var av = AngleOf(Value);
        if (Math.Abs(av - a0) > 0.5) dc.DrawGeometry(null, Active, Arc(c, rArc, a0, av));

        dc.DrawEllipse(Face, Rim, c, rFace, rFace);
        dc.DrawLine(Needle, At(c, rFace * 0.35, av), At(c, rFace * 0.8, av));
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        Focus();
        if (e.ClickCount == 2) { Value = 0; e.Handled = true; return; }
        _start = e.GetPosition(this);
        _startValue = Value;
        CaptureMouse();
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!IsMouseCaptured) return;
        var dy = _start.Y - e.GetPosition(this).Y;
        Value = _startValue + dy * (Maximum - Minimum) / 200;
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) => ReleaseMouseCapture();

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        Value += Math.Sign(e.Delta) * Step;
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Up or Key.Right: Value += Step; e.Handled = true; break;
            case Key.Down or Key.Left: Value -= Step; e.Handled = true; break;
            case Key.D0 or Key.NumPad0 or Key.Back or Key.Delete: Value = 0; e.Handled = true; break;
        }
    }

    static T Frozen<T>(T f) where T : Freezable { f.Freeze(); return f; }
}

/// <summary>Gráfico da curva de resposta (20 Hz – 20 kHz, ±15 dB).</summary>
public class ResponseView : FrameworkElement
{
    double[]? _curve;
    bool _active = true;

    public void SetCurve(double[]? curve, bool active)
    {
        _curve = curve;
        _active = active;
        InvalidateVisual();
    }

    const double Range = 15;

    static readonly Brush Bg = Frozen(new SolidColorBrush(Color.FromRgb(0x1C, 0x1F, 0x25)));
    static readonly Pen Grid = Frozen(new Pen(new SolidColorBrush(Color.FromRgb(0x2A, 0x2E, 0x36)), 1));
    static readonly Pen Zero = Frozen(new Pen(new SolidColorBrush(Color.FromRgb(0x40, 0x45, 0x50)), 1));
    static readonly Pen Line = Frozen(new Pen(new SolidColorBrush(Color.FromRgb(0x4C, 0x9A, 0xFF)), 2) { LineJoin = PenLineJoin.Round });
    static readonly Pen LineOff = Frozen(new Pen(new SolidColorBrush(Color.FromRgb(0x55, 0x5A, 0x66)), 2) { LineJoin = PenLineJoin.Round });
    static readonly Brush Label = Frozen(new SolidColorBrush(Color.FromRgb(0x6B, 0x71, 0x7E)));

    double X(double f) => Math.Log10(f / 20) / 3 * ActualWidth;
    double Y(double db) => ActualHeight / 2 - Math.Clamp(db, -Range, Range) / Range * (ActualHeight / 2 - 6);

    protected override void OnRender(DrawingContext dc)
    {
        var w = ActualWidth; var h = ActualHeight;
        dc.PushClip(new RectangleGeometry(new Rect(0, 0, w, h), 8, 8));
        dc.DrawRectangle(Bg, null, new Rect(0, 0, w, h));

        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        foreach (var db in new[] { -12.0, -6, 6, 12 })
            dc.DrawLine(Grid, new Point(0, Y(db)), new Point(w, Y(db)));
        dc.DrawLine(Zero, new Point(0, Y(0)), new Point(w, Y(0)));
        foreach (var (f, txt) in new[] { (100.0, "100"), (1000.0, "1k"), (10000.0, "10k") })
        {
            dc.DrawLine(Grid, new Point(X(f), 0), new Point(X(f), h));
            var ft = new FormattedText(txt, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface("Segoe UI"), 10, Label, dpi);
            dc.DrawText(ft, new Point(X(f) + 3, h - ft.Height - 2));
        }

        if (_curve is { Length: > 1 })
        {
            var g = new StreamGeometry();
            using (var ctx = g.Open())
            {
                ctx.BeginFigure(new Point(X(Eq.Freqs[0]), Y(_curve[0])), false, false);
                for (int i = 1; i < _curve.Length; i++)
                    ctx.LineTo(new Point(X(Eq.Freqs[i]), Y(_curve[i])), true, false);
            }
            g.Freeze();
            dc.DrawGeometry(null, _active ? Line : LineOff, g);
        }
        dc.Pop();
    }

    static T Frozen<T>(T f) where T : Freezable { f.Freeze(); return f; }
}
