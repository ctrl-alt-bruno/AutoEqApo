using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace AutoEqApo;

/// <summary>A transição de ligar e desligar. O som muda na hora; só o desenho leva este tempo.</summary>
static class Motion
{
    public static readonly TimeSpan Time = TimeSpan.FromMilliseconds(650);

    /// <summary>Quem desliga as animações do Windows não vê nenhuma aqui.</summary>
    internal static Func<bool> Wanted = () => SystemParameters.ClientAreaAnimation;

    public static double Smooth(double t) => t < 0.5 ? 4 * t * t * t : 1 - Math.Pow(2 - 2 * t, 3) / 2;

    /// <summary>Repetir o mesmo valor não interrompe a mudança em andamento.</summary>
    public static void Fade(UIElement e, double to, bool slowly)
    {
        if ((double)e.GetAnimationBaseValue(UIElement.OpacityProperty) == to) return;
        var now = e.Opacity;
        e.Opacity = to;
        e.BeginAnimation(UIElement.OpacityProperty, !slowly || !Wanted() ? null
            : new DoubleAnimation(now, to, Time) { FillBehavior = FillBehavior.Stop, EasingFunction = new CubicEase() });
    }

    public static Brush Mix(string from, string to, double k)
    {
        if (k <= 0 || k >= 1) return Theme.Brush(k <= 0 ? from : to);
        Color a = Theme.Brush(from).Color, b = Theme.Brush(to).Color;
        byte Part(byte x, byte y) => (byte)Math.Round(x + (y - x) * k);
        return new SolidColorBrush(Color.FromRgb(Part(a.R, b.R), Part(a.G, b.G), Part(a.B, b.B)));
    }
}
