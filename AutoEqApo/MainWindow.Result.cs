using System.Windows;

namespace AutoEqApo;

/// <summary>
/// O gráfico da aba Fones: o fone em uso, com a equalização e o aparelho, comparado com o alvo.
/// Sem cabo é uma previsão, que muda junto com a escolha na lista. A última medição com o cabo fica no lugar dela enquanto valer.
/// </summary>
public partial class MainWindow
{
    System.Windows.Controls.TextBlock PhoneStatus => PhoneResult.Note;
    System.Windows.Controls.Button PhoneLive => PhoneResult.Check;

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

    bool EqAudible => _profile != null && Playing == Sound.On;

    void RefreshResult()
    {
        if (OnDac) return;
        _ = LoadPhoneAsync();
        _ = LoadGoalAsync();
        TargetText.Text = TargetCurves.Display(TargetName);
        UpdateAuto();
        var device = _store.Active;
        if (_meter == null)
            PhoneStatus.Text = _phone != null && LastCheck is { When: { } when } ? when.Date == DateTime.Today
                    ? T("Medido hoje às {0:t} no {1}", when, device!.Name) : T("Medido em {0:d} no {1}", when, device!.Name)
                : _phone == null ? _phoneLoading ? T("Baixando a curva do fone…") : ""
                : AtLimit ? T("Previsto. Este alvo pede mais que o reforço máximo")
                : device == null ? T("Previsto, sem contar o DAC") : T("Previsto no {0}", device.Name);
        PhoneLive.Content = device == null ? T("Medir meu DAC") : _meter == null ? T("Conferir com o cabo") : T("Parar");
        DimBottom();
        ShowResult(!_switching);
    }

    void ShowResult(bool live)
    {
        var device = _store.Active;
        double[]? heard = null, alone = null;
        var measured = _live ?? LastCheck;
        var target = _goal == null ? null : new Target(TargetCurves.Display(TargetName), _goal, _phone?.Factory);
        if (_phone != null)
        {
            var plain = device == null ? Curves.Flat.Values : WithoutPc(device.Curve, device.Input);
            var eq = _profile == null ? plain : plain.Zip(Eq.AtTones(_profile), (a, b) => a + b).ToArray();
            heard = _phone.Heard(measured != null && device != null ? WithoutPc(measured, device.Input) // já passou pelo equalizador
                : EqAudible ? eq : plain);
            alone = _phone.Heard(plain);
        }
        PhoneResult.Chart.Hears = _s is { HearsFrom: { } low, HearsTo: { } high } ? (low, high) : null;
        PhoneResult.ShowName(_phone == null ? null : Baseline.Name);
        PhoneResult.Show(target, heard, measured != null ? T("medido") : T("previsto"), T("alvo"), live, alone, _live != null);
    }

    // ---------- A última medição fica ----------

    string? PhoneKey => _s.ProfileName is { } n ? new SavedProfile(n, "", "").HeadphoneKey : null;
    string? Filters => EqAudible ? _s.ProfileText : null;

    /// <summary>A medição guardada que vale para o que toca agora.</summary>
    SavedCurve? LastCheck => PhoneKey is { } phone ? _store.Active?.CheckOf(phone, Filters) : null;

    /// <summary>
    /// O último segundo de leituras. Só a que saiu daqui sem problemas é guardada: ao puxar o cabo,
    /// as últimas antes de o sinal sumir já vêm estragadas.
    /// </summary>
    readonly Queue<Check> _recent = new();
    bool _unsaved;

    void Remember(Reading? r)
    {
        if (r == null) { _recent.Clear(); return; }
        if (r.Snr < Reading.Clean || PhoneKey is not { } phone) return;
        _recent.Enqueue(new(phone, Filters, SavedCurve.Of(r.Levels) with { When = DateTime.Now }));
        if (_recent.Count > 10) KeepCheck(_recent.Dequeue());
    }

    void KeepCheck(Check? check)
    {
        if (check == null || _store.Active is not { } device) return;
        _store.Replace(device, device.Checked(check));
        _unsaved = true;
    }

    void PhoneLive_Click(object sender, RoutedEventArgs e)
    {
        if (_store.Active is not { } device) { DacTab.IsChecked = true; return; }
        if (_meter != null) { StopLive(); RefreshResult(); return; }
        StartLive(device, ShowPhoneLive);
        PhoneStatus.Text = T("Procurando o cabo…");
        RefreshResult();
    }

    internal void ShowPhoneLive(MeterState state, Reading? r, string text)
    {
        TakeLive(r);
        Remember(r);
        PhoneStatus.Text = text;
        ShowResult(state == MeterState.Measuring);
    }

    // ---------- Equalização automática ----------

    bool _autoWanted;                    // pediu a automática e as curvas ainda estão baixando
    (double[] Wanted, string Text)? _fit; // o último cálculo

    bool AtLimit => EqAudible && _s.ProfileAuto && _fit is { } f && f.Text == _s.ProfileText && AutoFit.AtLimit(f.Wanted);

    void UseAuto()
    {
        _loadVersion++; // cancela um download em andamento
        if (_s.ProfileAuto) { Playing = Sound.On; return; }
        _autoWanted = true;
        Status.Text = T("Calculando a equalização…");
        RefreshResult();
    }

    /// <summary>
    /// Refaz os filtros quando muda o alvo, o fone ou o aparelho. Usa a medição guardada do aparelho, com os botões no centro:
    /// o grave que a pessoa põe no botão é gosto dela e não deve ser anulado.
    /// </summary>
    void UpdateAuto()
    {
        if (!_autoWanted && !_s.ProfileAuto) return;
        if (_goal == null || _phone?.Factory is not { } phone || _phoneOf is not ({ } name, { } source) || _phoneOf != Baseline || _goalOf != TargetName) return;
        var device = _store.Active is { } d ? WithoutPc(d.Curve, d.Input) : Curves.Flat.Values;
        var wanted = AutoFit.Wanted(_goal, phone, device);
        if (_fit is not { } fit || !fit.Wanted.SequenceEqual(wanted)) _fit = fit = (wanted, AutoFit.ToText(AutoFit.Fit(wanted)));
        var next = new SavedProfile(name, source, fit.Text, true);
        if (_autoWanted)
        {
            _autoWanted = false;
            UseProfile(next);
        }
        else if (!InUse(name, source, true) || fit.Text != _s.ProfileText)
        {
            // Só troca os filtros: se estiver desligada, continua desligada.
            _profile = EqProfile.Parse(next.Text);
            _s.Use(next);
            Apply();
            RefreshMine();
        }
    }

    // ---------- Curva alvo ----------

    readonly System.Collections.ObjectModel.ObservableCollection<PickerRow> _goalRows = new();

    bool PickingTarget => TargetPopup.IsOpen;
    bool _allTargets; // a lista completa, e não só os mais usados
    long _popupClosedAt;

    /// <summary>Clicar no botão com a lista aberta já a fecha: sem isto ela abriria de novo.</summary>
    bool JustClosed => Environment.TickCount64 - _popupClosedAt < 250;
    void Popup_Closed(object? sender, EventArgs e) => _popupClosedAt = Environment.TickCount64;

    void TargetButton_Click(object sender, RoutedEventArgs e)
    {
        if (JustClosed) return;
        _allTargets = !TargetCurves.Common.Contains(TargetName);
        TargetPopup.IsOpen = true;
        RefreshGoals(toTop: true);
        FocusRow(GoalList, _goalRows, _goalRows.ToList().FindIndex(r => r is ChoiceRow { Active: true }));
    }

    void CloseTargets()
    {
        TargetPopup.IsOpen = false;
        TargetButton.Focus();
    }

    void ShowAllTargets()
    {
        _allTargets = true;
        RefreshGoals();
        FocusRow(GoalList, _goalRows, TargetCurves.Common.Length + 1);
    }

    void RefreshGoals(bool toTop = false)
    {
        IEnumerable<PickerRow> Rows(IEnumerable<string> names) => names.Select(n =>
        {
            // "sem reforço" vai à direita: no fim de um nome comprido ele seria cortado, e é o que diferencia as duas.
            var name = TargetCurves.Display(n);
            var plain = name.EndsWith(TargetCurves.NoBoost);
            return new ChoiceRow(plain ? name[..^TargetCurves.NoBoost.Length] : name,
                plain ? T("sem reforço de grave") : n == TargetCurves.Suggested ? T("sugerido") : null, n == TargetName, new TargetChoice(n));
        });
        List<PickerRow> rows = [.. Rows(TargetCurves.Common)];
        if (!_allTargets) rows.Add(new ChoiceRow(T("Ver todos"), T("mais {0}", TargetCurves.Others.Length), false, new MoreTargets()));
        else rows.AddRange([new SectionRow(T("Outros")), .. Rows(TargetCurves.Others.Where(n => !TargetCurves.OtherRig(n))),
            new SectionRow(T("Feitos para outro equipamento de medição")), .. Rows(TargetCurves.Others.Where(TargetCurves.OtherRig))]);
        Update(GoalList, _goalRows, rows, toTop);
    }

    void UseTarget(string name)
    {
        _s.Target = name;
        _s.Save();
        Status.Text = "";
        RefreshResult();
    }

    async Task LoadGoalAsync()
    {
        var of = TargetName;
        if (_goalOf == of && (_goal != null || _goalLoading)) return;
        if (_goalOf != of) (_goal, _goalOf, _goalLoading) = (null, of, false);
        _goal = TargetCurves.Load(of);
        if (_goal != null) return;
        _goalLoading = true;
        double[]? loaded = null;
        try { loaded = await TargetCurves.DownloadAsync(of); }
        catch (Exception) { /* a mensagem vem abaixo */ }
        if (_goalOf != of) return; // já escolheu outro
        (_goal, _goalLoading) = (loaded, false);
        if (OnDac) return;
        if (loaded == null) { _autoWanted = false; Status.Text = T("Não foi possível baixar o alvo {0}. Confira a internet.", TargetCurves.Display(of)); }
        else RefreshResult();
    }

    /// <summary>Baixa uma vez e depois funciona sem internet.</summary>
    async Task LoadPhoneAsync()
    {
        var of = Baseline;
        if (_phoneOf == of && (_phone != null || _phoneLoading)) return;
        if (_phoneOf != of) (_phone, _phoneOf, _phoneLoading) = (null, of, false);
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
        if (loaded == null) { _autoWanted = false; Status.Text = ""; PhoneStatus.Text = T("Não foi possível baixar a curva deste fone. Confira a internet."); }
        else RefreshResult();
    }
}
