using System.Windows;
using System.Windows.Threading;

namespace AutoEqApo;

/// <summary>O teste que acha de onde até onde a pessoa ouve, para o gráfico apagar o que fica fora.</summary>
public partial class MainWindow
{
    HearingTest? _hearing;
    TonePlayer? _tone;
    readonly DispatcherTimer _hearingTimer = new() { Interval = TimeSpan.FromMilliseconds(50) };
    bool _heardAll;       // acabou agora, e o resultado está na tela
    string? _hearingError;

    /// <summary>Quem toca o tom; nos testes, ninguém.</summary>
    internal Func<Func<float>, TonePlayer?> PlayTone = next => { var t = new TonePlayer(next); t.Start(); return t; };

    bool OnHearing => HearingPage.Visibility == Visibility.Visible;

    internal static string Hertz(double hz) => hz < 1000 ? $"{hz:0} Hz" : $"{hz / 1000:0.#} kHz";
    string? HearingRange => _s is { HearsFrom: { } low, HearsTo: { } high } ? T("{0} a {1}", Hertz(low), Hertz(high)) : null;

    void OpenHearing()
    {
        MenuPopup.IsOpen = false;
        PhonesTab.IsChecked = true;
        StopLive();
        LeaveSame();
        (_heardAll, _hearingError) = (false, null);
        PhonesPage.Visibility = Visibility.Collapsed;
        HearingPage.Visibility = Visibility.Visible;
        SayHearing();
        HearingNext.Focus();
    }

    void CloseHearing()
    {
        if (!OnHearing) return;
        StopHearing();
        HearingPage.Visibility = Visibility.Collapsed;
        PhonesPage.Visibility = OnDac ? Visibility.Collapsed : Visibility.Visible;
        if (OnDac) return;
        RefreshResult();
        FocusSound();
    }

    void StopHearing()
    {
        _hearingTimer.Stop();
        _tone?.Stop();
        (_hearing, _tone) = (null, null);
    }

    void HearingBack_Click(object sender, RoutedEventArgs e) => CloseHearing();

    void HearingNext_Click(object sender, RoutedEventArgs e)
    {
        if (_heardAll) { CloseHearing(); return; }
        if (_hearing != null) { _hearing.Press(); TickHearing(); return; }
        _hearingError = null;
        var test = _hearing = new HearingTest();
        var tone = _tone = PlayTone(test.Next);
        if (tone != null) tone.Failed += () => Dispatcher.BeginInvoke(() =>
        {
            if (_tone != tone) return;
            StopHearing();
            _hearingError = T("Não foi possível tocar o som. Confira se o aparelho está ligado.");
            SayHearing();
        });
        _hearingTimer.Start();
        SayHearing();
    }

    /// <summary>Durante o teste, para; fora dele, esquece os limites guardados.</summary>
    void HearingOther_Click(object sender, RoutedEventArgs e)
    {
        if (_hearing != null) StopHearing();
        else
        {
            (_s.HearsFrom, _s.HearsTo, _heardAll) = (null, null, false);
            _s.Save();
        }
        SayHearing();
        HearingNext.Focus();
    }

    void TickHearing()
    {
        if (_hearing is { Done: true } done)
        {
            StopHearing();
            (_s.HearsFrom, _s.HearsTo, _heardAll) = (Math.Round(done.Low), Math.Round(done.High / 100) * 100, true);
            _s.Save();
        }
        SayHearing();
    }

    void SayHearing()
    {
        HearingHelp.Text = T("Coloque o fone, deixe o volume que você usa para ouvir música e pause outros sons. Um tom vai sumir aos poucos e depois voltar, primeiro no grave e depois no agudo. Leva cerca de um minuto.\n\nNão aumente o volume durante o teste: um som que você não ouve pode estar forte.");
        if (_hearing is { } test)
        {
            var (step, going) = (test.Step, test.Step % 2 == 0);
            HearingStep.Text = T("Parte {0} de 4", step + 1);
            HearingText.Text = test.Again && test.Resting ? T("Não deu para ter certeza. Vamos repetir esta parte.")
                : step switch
                {
                    0 => T("O tom está ficando mais grave. Clique quando parar de ouvir."),
                    1 => T("Agora ele está voltando. Clique quando ouvir de novo."),
                    2 => T("O tom está ficando mais agudo. Clique quando parar de ouvir."),
                    _ => T("Agora ele está voltando. Clique quando ouvir de novo."),
                };
            HearingNext.Content = going ? T("Parei de ouvir") : T("Voltei a ouvir");
        }
        else
        {
            HearingStep.Text = _heardAll ? T("Pronto") : HearingRange != null ? T("Último teste") : "";
            HearingText.Text = _hearingError ?? (HearingRange is { } range ? T("Você ouve de {0}.", range) : "");
            HearingNext.Content = _heardAll ? T("Ver no gráfico") : HearingRange != null ? T("Testar de novo") : T("Começar");
        }
        HearingOther.Content = _hearing != null ? T("Parar") : T("Esquecer meus limites");
        HearingOther.Visibility = _hearing != null || HearingRange != null ? Visibility.Visible : Visibility.Hidden;
    }
}
