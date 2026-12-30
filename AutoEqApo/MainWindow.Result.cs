using System.Windows;

namespace AutoEqApo;

/// <summary>
/// Embaixo da curva do equalizador, o resultado: o fone em uso, com a equalização e o aparelho, comparado com o alvo.
/// Sem cabo é uma previsão, que muda junto com a escolha na lista; ao vivo é medido.
/// </summary>
public partial class MainWindow
{
    Target? _phone;               // o fone sozinho e o alvo dele
    (string?, string?) _phoneOf;  // de qual fone e medição são
    bool _phoneLoading;

    double[]? _goal;              // a curva alvo
    string? _goalOf;              // qual ela é
    bool _goalLoading;

    string TargetName => TargetCurves.Exists(_s.Target) ? _s.Target! : TargetCurves.Suggested;

    /// <summary>O fone sozinho vem sempre da medição recomendada, para só a equalização mudar entre uma escolha e outra.</summary>
    (string? Name, string? Source) Baseline =>
        _s.ProfileName is { } n && _catalog?.Find(n)?.Default is { } best ? (best.Name, best.Source) : (_s.ProfileName, _s.ProfileSource);

    bool EqAudible => _s.Enabled && _profile != null && !Curve.IsBefore;

    void RefreshResult()
    {
        if (OnDac) return;
        _ = LoadPhoneAsync();
        _ = LoadGoalAsync();
        TargetText.Text = TargetCurves.Display(TargetName);
        var device = _store.Active;
        if (_meter == null)
            PhoneStatus.Text = _phone == null ? _phoneLoading ? "Baixando a curva do fone…" : ""
                : device == null ? "Resultado previsto, sem contar o DAC" : $"Resultado previsto no {device.Name}, botões no centro";
        PhoneLive.Content = device == null ? "Medir meu DAC" : _meter == null ? "Medir ao vivo" : "Parar";
        ShowResult(!_switching);
    }

    void ShowResult(bool live)
    {
        var device = _store.Active;
        double[]? heard = null;
        var target = _goal == null ? null : new Target(TargetName, _goal, _phone?.Factory);
        if (_phone != null)
        {
            var chain = _live != null && device != null ? WithoutPc(_live, device.Input) // já passou pelo equalizador
                : (device == null ? Curves.Flat.Values : WithoutPc(device.Curve, device.Input))
                    .Zip(EqAudible ? Eq.AtTones(_profile!) : Curves.Flat.Values, (a, b) => a + b).ToArray();
            heard = _phone.Heard(chain);
            if (_live != null && live && _goal != null) _best = Math.Min(_best, Curves.Compare(heard, _goal!).Total);
        }
        var name = (EqAudible, device != null) switch
        {
            (true, true) => "com equalizador e DAC",
            (true, false) => "com equalizador",
            (false, true) => "com o DAC",
            _ => "agora",
        };
        PhoneResult.Show(target, heard, name, "alvo: " + TargetCurves.Display(TargetName), live, _live != null && _best < 99 ? _best : null);
    }

    void PhoneLive_Click(object sender, RoutedEventArgs e)
    {
        if (_store.Active is not { } device) { DacTab.IsChecked = true; return; }
        if (_meter != null) { StopLive(); RefreshResult(); return; }
        StartLive(device, ShowPhoneLive);
        PhoneStatus.Text = "Procurando o cabo…";
        RefreshResult();
    }

    internal void ShowPhoneLive(MeterState state, Reading? r, string text)
    {
        TakeLive(r, $"{text} {_s.ProfileName} {_s.ProfileSource}");
        PhoneStatus.Text = text;
        ShowResult(state == MeterState.Measuring);
    }

    // ---------- Curva alvo ----------

    readonly System.Collections.ObjectModel.ObservableCollection<PickerRow> _goalRows = new();

    bool PickingTarget => TargetPage.Visibility == Visibility.Visible;

    void TargetButton_Click(object sender, RoutedEventArgs e)
    {
        HomePage.Visibility = Visibility.Collapsed;
        TargetPage.Visibility = Visibility.Visible;
        RefreshGoals(toTop: true);
        FocusRow(GoalList, _goalRows, _goalRows.ToList().FindIndex(r => r is ChoiceRow { Active: true }));
    }

    void CloseTargets()
    {
        TargetPage.Visibility = Visibility.Collapsed;
        HomePage.Visibility = Visibility.Visible;
        TargetButton.Focus();
    }

    void TargetBack_Click(object sender, RoutedEventArgs e) => CloseTargets();

    void RefreshGoals(bool toTop = false)
    {
        IEnumerable<PickerRow> Rows(string[] names) => names.Select(n =>
        {
            // "sem reforço" vai à direita: no fim de um nome comprido ele seria cortado, e é o que diferencia as duas.
            var name = TargetCurves.Display(n);
            var plain = name.EndsWith(TargetCurves.NoBoost);
            return new ChoiceRow(plain ? name[..^TargetCurves.NoBoost.Length] : name,
                plain ? TargetCurves.NoBoost.Trim() : n == TargetCurves.Suggested ? "sugerido" : null, n == TargetName, new TargetChoice(n));
        });
        Update(GoalList, _goalRows, [new SectionRow("Mais usados"), .. Rows(TargetCurves.Common), new SectionRow("Todos os outros"), .. Rows(TargetCurves.Others)], toTop);
    }

    /// <summary>A lista continua aberta: dá para passar de um alvo a outro olhando o gráfico.</summary>
    void UseTarget(string name)
    {
        _s.Target = name;
        _s.Save();
        Status.Text = "";
        RefreshGoals();
        RefreshResult();
    }

    async Task LoadGoalAsync()
    {
        var of = TargetName;
        if (_goalOf == of && (_goal != null || _goalLoading)) return;
        if (_goalOf != of) (_goal, _goalOf, _goalLoading, _best) = (null, of, false, double.MaxValue);
        _goal = TargetCurves.Load(of);
        if (_goal != null) return;
        _goalLoading = true;
        double[]? loaded = null;
        try { loaded = await TargetCurves.DownloadAsync(of); }
        catch (Exception) { /* a mensagem vem abaixo */ }
        if (_goalOf != of) return; // já escolheu outro
        (_goal, _goalLoading) = (loaded, false);
        if (OnDac) return;
        if (loaded == null) Status.Text = $"Não foi possível baixar o alvo {TargetCurves.Display(of)}. Confira a internet.";
        else RefreshResult();
    }

    /// <summary>Baixa uma vez e depois funciona sem internet.</summary>
    async Task LoadPhoneAsync()
    {
        var of = Baseline;
        if (_phoneOf == of && (_phone != null || _phoneLoading)) return;
        if (_phoneOf != of) (_phone, _phoneOf, _phoneLoading, _best) = (null, of, false, double.MaxValue);
        if (of.Name == null) return;
        _phone = AutoEqIndex.LoadCurve(of.Name, of.Source);
        if (_phone != null) return;

        var entry = _catalog?.Find(of.Name)?.Measurements.FirstOrDefault(e => e.Name == of.Name && e.Source == of.Source);
        if (entry == null) return;
        _phoneLoading = true;
        Target? loaded = null;
        try { loaded = await AutoEqIndex.DownloadCurveAsync(entry); }
        catch (Exception) { /* sem internet ou sem a curva: a mensagem abaixo */ }
        if (_phoneOf != of) return; // trocou de fone enquanto baixava
        (_phone, _phoneLoading) = (loaded, false);
        if (OnDac) return;
        if (loaded == null) PhoneStatus.Text = "Não foi possível baixar a curva deste fone. Confira a internet.";
        else RefreshResult();
    }
}
