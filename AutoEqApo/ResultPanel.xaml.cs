using System.Windows.Controls;

namespace AutoEqApo;

/// <summary>O gráfico do som comparado com o alvo, e os três números que o resumem.</summary>
public partial class ResultPanel : UserControl
{
    public ResultPanel() => InitializeComponent();

    /// <param name="live">Falso deixa tudo apagado: a leitura é antiga.</param>
    /// <param name="best">Menor distância até agora, ao medir ao vivo.</param>
    public void Show(Target? target, double[]? heard, string heardName, string targetName, bool live = true, double? best = null)
    {
        Chart.Live = live;
        Chart.Set(target ?? Curves.Flat, target == null ? null : heard, heardName, targetName);
        if (target == null || heard == null)
        {
            Bass.Text = Treble.Text = Total.Text = "–";
            TotalLabel.Text = "Distância média";
            return;
        }
        var gap = Curves.Compare(heard, target.Values);
        Bass.Text = Words(gap.Bass);
        Treble.Text = Words(gap.Treble);
        Total.Text = $"{gap.Total:0.0} dB";
        TotalLabel.Text = best is { } b ? $"Distância média (menor {b:0.0})" : "Distância média";
        foreach (var t in new[] { Bass, Treble, Total }) t.Opacity = live ? 1 : 0.4;
    }

    static string Words(double db) => Math.Abs(db) < 0.25 ? "igual" : db < 0 ? $"falta {-db:0.0} dB" : $"sobra {db:0.0} dB";
}
