using System.Windows;
using System.Windows.Controls;

namespace AutoEqApo;

/// <summary>O gráfico do som comparado com o alvo e, embaixo, de onde ele vem.</summary>
public partial class ResultPanel : UserControl
{
    public ResultPanel() => InitializeComponent();

    /// <summary>Na aba Fones: legenda fora do gráfico, com o fone de fundo e o botão de medir ao lado.</summary>
    public bool WithPhone
    {
        get => KeyRow.Visibility == Visibility.Visible;
        set
        {
            KeyRow.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
            Chart.Legend = !value;
            Note.Margin = new Thickness(value ? 34 : 0, 16, 0, 0); // alinhado com a legenda
        }
    }

    /// <summary>O fone que está de fundo; nulo enquanto a curva dele não chega.</summary>
    public void ShowName(string? phone)
    {
        PhoneText.Text = phone ?? "";
        PhoneKey.Visibility = phone == null ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <param name="target">O nome dele aparece para leitores de tela; na legenda é só o alvo.</param>
    /// <param name="alone">O fone sem nenhum ajuste, como fundo.</param>
    /// <param name="measuring">A curva vem do cabo agora: mostra a diferença em cada faixa.</param>
    /// <param name="live">Falso deixa a curva apagada: a leitura é antiga.</param>
    public void Show(Target? target, double[]? heard, string heardName, string targetName, bool live = true, double[]? alone = null, bool measuring = false)
    {
        HeardText.Text = heardName;
        Chart.Measuring = measuring && live && target != null;
        Chart.Live = live;
        Chart.Set(target ?? Curves.Flat, target == null ? null : heard, heardName, targetName, target == null ? null : alone);
    }
}
