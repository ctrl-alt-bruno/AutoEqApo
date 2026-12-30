using System.Windows;
using System.Windows.Controls;

namespace AutoEqApo;

/// <summary>O gráfico do som comparado com o alvo e, embaixo, de onde ele vem.</summary>
public partial class ResultPanel : UserControl
{
    public ResultPanel()
    {
        InitializeComponent();
        Chart.OtherChosen += () => Chosen?.Invoke(!_eqPlaying);
    }

    bool _eqPlaying;

    /// <summary>Clicaram numa curva ou na legenda; verdadeiro é a equalizada.</summary>
    public event Action<bool>? Chosen;

    /// <summary>As curvas com e sem equalização podem ser escolhidas; a legenda vira botões.</summary>
    public bool Choosable
    {
        get => KeyRow.Visibility == Visibility.Visible;
        set
        {
            KeyRow.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
            Chart.Legend = !value;
            Note.Margin = new Thickness(value ? 34 : 0, 16, 0, 0); // alinhado com a legenda
        }
    }

    /// <summary>Marca qual das duas está tocando.</summary>
    public void SetPlaying(bool eq)
    {
        _eqPlaying = eq;
        (eq ? WithEq : WithoutEq).IsChecked = true;
    }

    void Key_Click(object sender, RoutedEventArgs e) => Chosen?.Invoke(sender == WithEq);

    /// <param name="target">O nome dele aparece para leitores de tela; na legenda é só o alvo.</param>
    /// <param name="other">A outra curva que dá para ouvir, em linha fina.</param>
    /// <param name="measuring">A curva vem do cabo agora: mostra a diferença em cada faixa.</param>
    /// <param name="live">Falso deixa a curva apagada: a leitura é antiga.</param>
    public void Show(Target? target, double[]? heard, string heardName, string targetName, bool live = true, double[]? other = null, bool measuring = false)
    {
        Chart.Measuring = measuring && live && target != null;
        Chart.Live = live;
        Chart.Set(target ?? Curves.Flat, target == null ? null : heard, heardName, targetName, target == null ? null : other);
    }
}
