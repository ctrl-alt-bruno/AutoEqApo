using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace AutoEqApo;

/// <summary>De 20 Hz a 20 kHz: alvo tracejado, som atual em linha cheia e, na aba Fones, o fone sem nenhum ajuste como fundo.</summary>
public class CompareView : FrameworkElement
{
    const double Gutter = 34;
    double Footer => Legend ? 98 : 70;

    // Fora daqui não vale se preocupar: embaixo quase não se ouve, em cima as medições de fone são imprecisas.
    const double Audible = 30, Trusted = 10000;

    internal static readonly (double From, double To, string Name)[] Bands =
    [
        (20, 40, "subgrave"), (40, 100, "impacto"), (100, 300, "corpo"), (300, 1300, "médios"),
        (1300, 4000, "clareza"), (4000, Trusted, "brilho"), (Trusted, 20000, "ar"),
    ];

    Target? _target;
    string _heardName = "", _targetName = "";
    double[]? _heard, _alone;
    double _range = 12; // só cresce, para a escala não pular enquanto se gira o botão

    public bool Live { get; set; }
    public bool Legend { get; set; } = true;
    /// <summary>Equalização desligada: a escala se apaga, e ficam o som e o alvo.</summary>
    public bool Resting { get; set; }
    /// <summary>Medindo: mostra quanto cada faixa está acima ou abaixo do alvo.</summary>
    public bool Measuring { get; set; }
    /// <summary>De onde até onde a pessoa ouve: o que fica fora se apaga. Nulo sem teste.</summary>
    public (double From, double To)? Hears { get; set; }
    /// <summary>A diferença de cada faixa, em dB inteiros; vazia fora da medição.</summary>
    internal int[] Gaps { get; private set; } = [];

    public CompareView()
    {
        FocusVisualStyle = null;
        Theme.Changed += InvalidateVisual;
        Lang.Changed += InvalidateVisual;
    }

    public void Set(Target target, double[]? heard, string heardName, string targetName, double[]? alone = null)
    {
        (_target, _heard, _heardName, _targetName, _alone) = (target, heard, heardName, targetName, alone);
        // O extremo agudo de um fone despenca; ele pode sair pela borda, em vez de achatar o resto.
        var max = new[] { target.Values, alone, heard }.Where(c => c != null)
            .Max(c => c!.Where((_, i) => Analyzer.Tones[i] <= Curves.Reliable).Max(Math.Abs));
        while (max > _range - 0.5) _range += 6;
        UpdateGaps();
        InvalidateVisual();
    }

    void UpdateGaps()
    {
        if (!Measuring || _heard == null || _target == null) { Gaps = []; return; }
        var before = Gaps;
        Gaps = Bands.Where(b => b.From < Trusted).Select((b, i) =>
        {
            var (from, to) = Heard(b.From, b.To) ?? (b.From, b.To);
            var gap = Average(_heard, from, to) - Average(_target.Values, from, to);
            // Entre dois números, fica o que já estava: senão ele piscaria a cada leitura.
            return before.Length > 0 && Math.Abs(gap - before[i]) < 0.65 ? before[i] : (int)Math.Round(gap);
        }).ToArray();
    }

    /// <summary>A parte da faixa que a pessoa ouve; nula se nenhuma.</summary>
    (double From, double To)? Heard(double from, double to)
    {
        if (Hears is { } h) (from, to) = (Math.Max(from, h.From), Math.Min(to, h.To));
        return from < to ? (from, to) : null;
    }

    /// <summary>Média da faixa com o mesmo peso para cada oitava, como no gráfico.</summary>
    static double Average(double[] curve, double from, double to)
    {
        const int Steps = 48;
        double sum = 0;
        for (int s = 0; s < Steps; s++)
        {
            var f = from * Math.Pow(to / from, (s + 0.5) / Steps);
            int i = 0;
            while (i < curve.Length - 2 && Analyzer.Tones[i + 1] < f) i++;
            var t = Math.Clamp(Math.Log(f / Analyzer.Tones[i]) / Math.Log(Analyzer.Tones[i + 1] / Analyzer.Tones[i]), 0, 1);
            sum += curve[i] + (curve[i + 1] - curve[i]) * t;
        }
        return sum / Steps;
    }

    // ---------- Transição ao ligar e desligar ----------

    static readonly DependencyProperty TurnProperty = DependencyProperty.Register("Turn", typeof(double), typeof(CompareView),
        new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>De 0 a 1 durante a transição; 1 é parado.</summary>
    double Turn => (double)GetValue(TurnProperty);

    double[]? _from;                             // de onde a curva sai
    double _fromRest;

    /// <summary>A próxima mudança de curva sai de onde ela está agora: aproxima-se do alvo ao ligar e se afasta ao desligar.</summary>
    public void Glide()
    {
        if (!Motion.Wanted() || !IsVisible) return;
        (_from, _fromRest) = (Drawn(), RestNow);
        BeginAnimation(TurnProperty, new DoubleAnimation(0, 1, Motion.Time) { FillBehavior = FillBehavior.Stop });
    }

    /// <summary>Ao ligar, passa um pouco do alvo e assenta nele; ao desligar, sai devagar.</summary>
    double Moved => Resting ? Motion.Smooth(Turn) : 1 + 2.3 * Math.Pow(Turn - 1, 3) + 1.3 * Math.Pow(Turn - 1, 2);
    double Faded => 1 - Math.Pow(1 - Turn, 3);
    double RestNow => Turn >= 1 ? Resting ? 1 : 0 : _fromRest + ((Resting ? 1 : 0) - _fromRest) * Faded;

    bool Moving => Turn < 1 && !Measuring && _from != null && _heard != null && !_from.SequenceEqual(_heard);

    internal double[]? Drawn()
    {
        if (!Moving) return _heard;
        var k = Moved;
        return _from!.Zip(_heard!, (a, b) => a + (b - a) * k).ToArray();
    }

    static string Say(int gap) => gap == 0 ? T("no alvo") : gap.ToString("+0;\u22120") + " dB";

    Point At(double[] curve, int i) => new(X(Analyzer.Tones[i]), Y(curve[i]));

    // ---------- Desenho ----------

    double X(double f) => Gutter + Math.Log10(f / 20) / 3 * (ActualWidth - Gutter);
    double Y(double db) => (ActualHeight - Footer) / 2 * (1 - db / _range);

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 100 || h < 80 || _target == null) return;
        var rest = RestNow;
        dc.PushOpacity(1 - 0.55 * rest); // a escala
        if (Legend) // com o fone de fundo, seriam áreas demais
        {
            dc.DrawRectangle(Theme.Brush("Band"), null, new Rect(new Point(Gutter, 0), new Point(X(Audible), h - Footer)));
            dc.DrawRectangle(Theme.Brush("Band"), null, new Rect(new Point(X(Trusted), 0), new Point(w, h - Footer)));
        }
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
            dc.DrawText(t, new Point(Math.Max(Gutter, X(f) - t.Width / 2), h - Footer + 8));
        }

        dc.Pop();
        DrawBands(dc, h - Footer + 28);

        var dashed = new Pen(Motion.Mix("Soft", "Ink", rest), 1.5 + 0.25 * rest) { DashStyle = new DashStyle([4, 3], 0) };
        dc.PushClip(new RectangleGeometry(new Rect(Gutter, 0, w - Gutter, h - Footer)));
        var drawn = Drawn();
        if (_alone != null)
        {
            dc.PushOpacity(Backdrop);
            dc.DrawGeometry(Theme.Brush("Ink"), null, Under(_alone, h - Footer));
            dc.Pop();
        }
        else if (Gaps.Length > 0)
        {
            dc.PushClip(new RectangleGeometry(new Rect(new Point(Gutter, 0), new Point(X(Trusted), h - Footer))));
            dc.PushOpacity(0.13);
            dc.DrawGeometry(Theme.Brush("Ink"), null, Between(drawn!, _target.Values));
            dc.Pop();
            dc.Pop();
        }
        dc.DrawGeometry(null, dashed, Shape(_target.Values));
        if (drawn != null) dc.DrawGeometry(null, Live ? Stroke("Ink", 2.25 + 0.75 * rest) : Stroke("Dim", 1.5), Shape(drawn));
        if (Hears is { } hears)
        {
            DrawLimit(dc, hears.From, Gutter, hears.From <= HearingTest.Lowest);
            DrawLimit(dc, hears.To, w, hears.To >= HearingTest.Highest);
        }
        dc.Pop();

        if (!Legend) return;
        // Legenda embaixo, onde nenhuma curva passa
        double x = Gutter;
        (string, Pen)[] legend = [(_heardName, Stroke("Ink", 2.25)), (_targetName, dashed)];
        foreach (var (label, pen) in legend)
        {
            var t = Text(label, "Soft");
            var top = h - t.Height;
            dc.DrawLine(pen, new Point(x, top + t.Height / 2 + 1), new Point(x + 22, top + t.Height / 2 + 1));
            dc.DrawText(t, new Point(x + 30, top));
            x += t.Width + 56;
        }
    }

    /// <summary>Apaga do limite de audição até a borda. Quem ouve até o fim da escala não tem o que apagar.</summary>
    void DrawLimit(DrawingContext dc, double hz, double edge, bool whole)
    {
        if (whole) return;
        var (x, floor) = (X(hz), ActualHeight - Footer);
        dc.PushOpacity(0.8);
        dc.DrawRectangle(Theme.Brush("Paper"), null, new Rect(new Point(edge, 0), new Point(x, floor)));
        dc.Pop();
        dc.DrawLine(Stroke("Dim", 1), new Point(x, 0), new Point(x, floor));
        var t = Text(MainWindow.Hertz(hz), "Soft");
        dc.DrawText(t, new Point(edge < x ? x + 6 : x - 6 - t.Width, floor - t.Height - 5));
    }

    /// <summary>O nome de cada faixa e, medindo, a distância até o alvo. O lugar do número fica reservado.</summary>
    void DrawBands(DrawingContext dc, double top)
    {
        dc.PushOpacity(Gaps.Length == 0 ? 1 - 0.55 * RestNow : 1);
        for (int i = 0; i < Bands.Length; i++)
        {
            var (from, to, name) = Bands[i];
            var middle = (X(from) + X(to)) / 2;
            var t = Text(T(name), "Soft");
            dc.DrawText(t, new Point(middle - t.Width / 2, top));
            if (i > 0) dc.DrawLine(Stroke("Line", 1), new Point(X(from), top + 2), new Point(X(from), top + (Gaps.Length > 0 ? 32 : 14)));
            if (i >= Gaps.Length || Heard(from, to) == null) continue;
            var n = Text(Say(Gaps[i]), Gaps[i] == 0 ? "Faint" : "Ink", 12);
            dc.DrawText(n, new Point(middle - n.Width / 2, top + 16));
        }
        dc.Pop();
    }

    Geometry Shape(double[] v)
    {
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            var p = Points(v);
            c.BeginFigure(p[0], false, false);
            Trace(c, p);
        }
        g.Freeze();
        return g;
    }

    /// <summary>O fundo que representa o fone; a legenda usa o mesmo tom.</summary>
    public const double Backdrop = 0.1;

    Geometry Under(double[] v, double floor)
    {
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            var p = Points(v);
            c.BeginFigure(new(p[0].X, floor), true, true);
            c.LineTo(p[0], false, false);
            Trace(c, p);
            c.LineTo(new(p[^1].X, floor), false, false);
        }
        g.Freeze();
        return g;
    }

    Geometry Between(double[] a, double[] b)
    {
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            Point[] there = Points(a), back = Points(b);
            Array.Reverse(back);
            c.BeginFigure(there[0], true, true);
            Trace(c, there);
            c.LineTo(back[0], false, false);
            Trace(c, back);
        }
        g.Freeze();
        return g;
    }

    Point[] Points(double[] v) => v.Select((_, i) => At(v, i)).ToArray();

    /// <summary>Curva suave que passa por todos os pontos.</summary>
    static void Trace(StreamGeometryContext c, Point[] p)
    {
        for (int i = 0; i + 1 < p.Length; i++)
        {
            var before = p[Math.Max(i - 1, 0)];
            var after = p[Math.Min(i + 2, p.Length - 1)];
            c.BezierTo(p[i] + (p[i + 1] - before) / 6, p[i + 1] - (after - p[i]) / 6, p[i + 1], true, true);
        }
    }

    FormattedText Text(string s, string color, double size = 11) => new(s, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
        new Typeface("Segoe UI"), size, Theme.Brush(color), VisualTreeHelper.GetDpi(this).PixelsPerDip);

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
        protected override string GetNameCore() => T("Gráfico: {0}, comparado com {1} ({2})", v._heardName, v._targetName, v._target == Curves.Flat ? T("Neutro") : v._target?.Name)
            + string.Concat(v.Gaps.Select((g, i) => v.Heard(Bands[i].From, Bands[i].To) == null ? "" : $", {T(Bands[i].Name)} {Say(g)}"));
    }
}
