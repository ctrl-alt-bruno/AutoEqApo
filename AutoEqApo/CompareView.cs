using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Media;

namespace AutoEqApo;

/// <summary>De 20 Hz a 20 kHz: alvo tracejado, som atual em linha cheia e, para um fone, a curva de fábrica em linha fina.</summary>
public class CompareView : FrameworkElement
{
    const double Footer = 24, Gutter = 34;

    Target? _target;
    string _heardName = "", _targetName = "";
    double[]? _heard;
    double _range = 12; // só cresce, para a escala não pular enquanto se gira o botão

    public bool Live { get; set; }

    public CompareView() => Theme.Changed += InvalidateVisual;

    public void Set(Target target, double[]? heard, string heardName, string targetName)
    {
        (_target, _heard, _heardName, _targetName) = (target, heard, heardName, targetName.Length > 48 ? targetName[..47].TrimEnd() + "…" : targetName);
        // O extremo agudo de um fone despenca; ele pode sair pela borda, em vez de achatar o resto.
        var max = new[] { target.Values, target.Factory, heard }.Where(c => c != null)
            .Max(c => c!.Where((_, i) => Analyzer.Tones[i] <= Curves.Reliable).Max(Math.Abs));
        while (max > _range - 0.5) _range += 6;
        InvalidateVisual();
    }

    double X(double f) => Gutter + Math.Log10(f / 20) / 3 * (ActualWidth - Gutter);
    double Y(double db) => (ActualHeight - Footer) / 2 * (1 - db / _range);

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 100 || h < 80 || _target == null) return;

        for (double db = -_range + 6; db < _range; db += 6)
        {
            dc.PushOpacity(db == 0 ? 1 : 0.5);
            dc.DrawLine(Stroke("Line", 1), new Point(Gutter, Y(db)), new Point(w, Y(db)));
            dc.Pop();
            var t = Text(db == 0 ? "0 dB" : db.ToString("+0;-0"), "Faint");
            dc.DrawText(t, new Point(0, Y(db) - t.Height / 2));
        }
        foreach (var (f, label) in new[] { (20.0, "20 Hz"), (100.0, "100 Hz"), (1000.0, "1 kHz"), (10000.0, "10 kHz") })
        {
            var t = Text(label, "Faint");
            dc.DrawText(t, new Point(Math.Max(Gutter, X(f) - t.Width / 2), h - t.Height));
        }

        var dashed = new Pen(Theme.Brush("Soft"), 1.5) { DashStyle = new DashStyle([4, 3], 0) };
        dc.PushClip(new RectangleGeometry(new Rect(Gutter, 0, w - Gutter, h - Footer)));
        if (_target.Factory != null) dc.DrawGeometry(null, Stroke("Dim", 1), Shape(_target.Factory));
        dc.DrawGeometry(null, dashed, Shape(_target.Values));
        if (_heard != null) dc.DrawGeometry(null, Live ? Stroke("Ink", 2.25) : Stroke("Dim", 1.5), Shape(_heard));
        dc.Pop();

        // Legenda no canto de cima, onde as curvas quase nunca chegam
        double x = w;
        (string, Pen)[] legend = _target.Factory == null
            ? [(_heardName, Stroke("Ink", 2.25)), (_targetName, dashed)]
            : [(_heardName, Stroke("Ink", 2.25)), (_targetName, dashed), ("fone sozinho", Stroke("Dim", 1))];
        foreach (var (label, pen) in legend)
        {
            var t = Text(label, "Soft");
            dc.DrawText(t, new Point(x - t.Width, 0));
            dc.DrawLine(pen, new Point(x - t.Width - 30, t.Height / 2 + 1), new Point(x - t.Width - 8, t.Height / 2 + 1));
            x -= t.Width + 48;
        }
    }

    Geometry Shape(double[] v)
    {
        var p = v.Select((db, i) => new Point(X(Analyzer.Tones[i]), Y(db))).ToArray();
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(p[0], false, false);
            for (int i = 0; i + 1 < p.Length; i++) // curva suave que passa por todos os pontos
            {
                var before = p[Math.Max(i - 1, 0)];
                var after = p[Math.Min(i + 2, p.Length - 1)];
                c.BezierTo(p[i] + (p[i + 1] - before) / 6, p[i + 1] - (after - p[i]) / 6, p[i + 1], true, true);
            }
        }
        g.Freeze();
        return g;
    }

    FormattedText Text(string s, string color) => new(s, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
        new Typeface("Segoe UI"), 11, Theme.Brush(color), VisualTreeHelper.GetDpi(this).PixelsPerDip);

    static Pen Stroke(string color, double width)
    {
        var p = new Pen(Theme.Brush(color), width) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        p.Freeze();
        return p;
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    sealed class Peer(CompareView v) : FrameworkElementAutomationPeer(v)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;
        protected override string GetNameCore() => $"Gráfico: {v._heardName}, comparado com {v._targetName}";
    }
}
