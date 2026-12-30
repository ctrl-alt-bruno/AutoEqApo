using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace AutoEqApo;

/// <summary>
/// Aba "DAC / AMP": os aparelhos medidos pela entrada de linha do PC, sem nenhum fone na conta.
/// O sinal só toca quando a pessoa pede, e para ao sair da aba ou fechar a janela.
/// </summary>
public partial class MainWindow
{
    readonly DeviceStore _store = DeviceStore.Load();
    readonly ObservableCollection<PickerRow> _deviceRows = new(), _targetRows = new(), _menuRows = new(), _outputRows = new(), _inputRows = new();

    Meter? _meter;
    SavedCurve? _live;            // última leitura ao vivo
    bool _clean;                  // a última leitura serve para guardar

    enum Compare { Flat, Preferred }
    Compare _compare;

    bool OnDac => DacTab.IsChecked == true;

    // ---------- Abas ----------

    void Tab_Changed(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        TargetPopup.IsOpen = DevicePopup.IsOpen = MenuPopup.IsOpen = false;
        CloseHearing();
        PhonesPage.Visibility = OnDac ? Visibility.Collapsed : Visibility.Visible;
        DacPage.Visibility = OnDac ? Visibility.Visible : Visibility.Collapsed;
        Status.Text = "";
        if (OnDac)
        {
            StopLive();
            LeaveSame();
            RefreshDac();
        }
        else LeaveDac();
    }

    void LeaveDac()
    {
        StopLive();
        if (Adding) CloseAdd();
        RefreshResult();
    }

    // ---------- Aparelho medido ----------

    void RefreshDac()
    {
        if (Adding) return;
        var device = _store.Active;
        DacEmpty.Visibility = device == null ? Visibility.Visible : Visibility.Collapsed;
        DacHome.Visibility = device == null ? Visibility.Collapsed : Visibility.Visible;
        if (device == null)
        {
            EmptyPc.Text = _store.References.Count > 0 ? T("1. A placa do seu PC já está medida. Este passo está pronto.")
                : T("1. O cabo liga a saída verde do PC na entrada azul, para o app conhecer a sua placa e descontar o efeito dela.");
            return;
        }
        DeviceTitle.Text = device.Name;
        PcText.Text = !_store.References.TryGetValue(device.Input, out var pc) ? T("Placa do PC ainda não medida")
            : pc.When is { } when ? T("Placa do PC medida em {0:d}", when) : T("Placa do PC medida");
        PcText.ToolTip = device.Input;

        if (device.Preferred == null) _compare = Compare.Flat;
        Update(DeviceList, _deviceRows, _store.Devices.Select(d => new DeviceRow(d, d == device)).ToList<PickerRow>());
        var targets = new List<PickerRow>();
        targets.Add(new ChoiceRow(T("Neutro"), T("som sem alteração"), _compare == Compare.Flat, Compare.Flat));
        if (device.Preferred != null) targets.Add(new ChoiceRow(T("Meu ajuste"), T("salvo por você"), _compare == Compare.Preferred, Compare.Preferred));
        Update(Targets, _targetRows, targets);
        // Sem um ajuste salvo não há o que escolher. O lugar fica reservado.
        Targets.Visibility = TargetsLabel.Visibility = device.Preferred == null ? Visibility.Hidden : Visibility.Visible;

        if (_meter == null)
            DacStatus.Text = !_store.References.ContainsKey(device.Input) ? T("Inclui o efeito da placa do PC, que não foi medida")
                : _compare == Compare.Preferred ? T("Medição do aparelho, comparada com o seu ajuste") : T("Uma linha reta é o ideal: o aparelho não muda o som");
        LiveButton.Content = _meter == null ? T("Medir ao vivo") : T("Parar");
        KeepButton.Visibility = _meter == null ? Visibility.Hidden : Visibility.Visible;
        KeepButton.IsEnabled = _live != null && _clean;
        ShowDevice(true);
    }

    void ShowDevice(bool live)
    {
        if (_store.Active is not { } device) return;
        var target = _compare == Compare.Preferred && device.Preferred is { } p
            ? new Target(T("Meu ajuste"), Curves.Align(WithoutPc(p, device.Input))) : Curves.Flat;
        var heard = target.Heard(WithoutPc(_live ?? device.Curve, device.Input));
        DacResult.Show(target, heard, T("aparelho"), target == Curves.Flat ? T("neutro") : T("meu ajuste"), live, measuring: _live != null);
    }

    System.Windows.Controls.TextBlock DacStatus => DacResult.Note;

    void DeviceMenu_Click(object sender, RoutedEventArgs e)
    {
        if (JustClosed) return;
        ChoiceRow Item(string name, Action run) => new(name, null, false, new MenuChoice(run));
        DevicePopup.HorizontalOffset = DeviceMenuButton.ActualWidth; // a largura muda com o idioma
        DevicePopup.IsOpen = true;
        Update(DeviceMenu, _menuRows, [
            Item(T("Renomear"), () => Rename_Click(this, new())),
            Item(T("Medir de novo"), () => Again_Click(this, new())),
            Item(T("Apagar"), () => Delete_Click(this, new())),
            Item(T("Exportar medições"), () => Export_Click(this, new())),
            Item(T("Importar medições"), () => Import_Click(this, new()))], toTop: true);
        FocusRow(DeviceMenu, _menuRows, 0);
    }

    void UseDevice(MeasuredDevice d)
    {
        if (d == _store.Active) return;
        StopLive();
        _store.Current = d.Name;
        SaveStore();
        RefreshDac();
    }

    /// <summary>Apagar e trocar pedem confirmação: medir de novo dá trabalho. (Os testes respondem no lugar da pessoa.)</summary>
    internal Func<string, string, bool> Ask;
    bool AskPerson(string title, string text) =>
        MessageBox.Show(this, text, title, MessageBoxButton.YesNo, MessageBoxImage.None, MessageBoxResult.No) == MessageBoxResult.Yes;

    void Delete_Click(object sender, RoutedEventArgs e) { if (_store.Active is { } d) DeleteDevice(d); }

    void DeleteDevice(MeasuredDevice d)
    {
        if (!Ask(T("Apagar medição"), T("Apagar a medição de {0}?\n\nA medição da placa do PC continua guardada.", d.Name))) return;
        if (d == _store.Active) StopLive();
        DeviceStore.Backup();
        _store.Remove(d);
        Status.Text = T("Medição de {0} apagada.", d.Name);
        SaveStore();
        RefreshDac();
    }

    void Again_Click(object sender, RoutedEventArgs e)
    {
        if (_store.Active is not { } d) return;
        StartAdd(d);
    }

    // ---------- Nome ----------

    void Rename_Click(object sender, RoutedEventArgs e)
    {
        if (_store.Active is not { } d) return;
        RenameBox.Text = d.Name;
        DeviceTitle.Visibility = Visibility.Hidden;
        RenameBox.Visibility = Visibility.Visible;
        RenameBox.Focus();
        RenameBox.SelectAll();
    }

    void EndRename(bool keep)
    {
        if (RenameBox.Visibility != Visibility.Visible) return;
        RenameBox.Visibility = Visibility.Collapsed; // também tira o foco, o que chama este método de novo
        DeviceTitle.Visibility = Visibility.Visible;
        var name = RenameBox.Text.Trim();
        if (!keep || _store.Active is not { } d || name == "" || name == d.Name) return;
        _store.Replace(d, d with { Name = _store.FreeName(name, d) });
        SaveStore();
        RefreshDac();
    }

    void RenameBox_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key is not (System.Windows.Input.Key.Enter or System.Windows.Input.Key.Escape)) return;
        EndRename(e.Key == System.Windows.Input.Key.Enter);
        e.Handled = true;
    }

    void RenameBox_LostFocus(object sender, System.Windows.Input.KeyboardFocusChangedEventArgs e) => EndRename(true);

    // ---------- Backup ----------

    void Export_Click(object sender, RoutedEventArgs e)
    {
        var ask = new Microsoft.Win32.SaveFileDialog { Title = T("Exportar medições"), Filter = T("Medições") + "|*.json", FileName = T("AutoEqApo medições {0:yyyy-MM-dd}.json", DateTime.Now) };
        if (ask.ShowDialog(this) == true) Export(ask.FileName);
    }

    void Export(string file) => Status.Text = _store.Save(file)
        ? T("Exportado: a placa do PC e todos os aparelhos.") : T("Não foi possível gravar esse arquivo.");

    void Import_Click(object sender, RoutedEventArgs e)
    {
        var ask = new Microsoft.Win32.OpenFileDialog { Title = T("Importar medições"), Filter = T("Medições") + "|*.json" };
        if (ask.ShowDialog(this) == true) Import(ask.FileName);
    }

    void Import(string file)
    {
        if (DeviceStore.Read(file) is not { } other) { Status.Text = T("Esse arquivo não é um backup de medições."); return; }
        if (other.References.Any(r => _store.References.TryGetValue(r.Key, out var mine) && !mine.Db.SequenceEqual(r.Value.Db))
            && !Ask(T("Importar medições"), T("O arquivo traz outra medição da placa do PC. Trocar a atual por ela?"))) return;
        StopLive();
        DeviceStore.Backup();
        var added = _store.Merge(other);
        Status.Text = added == 0 ? T("Importado. Nenhum aparelho novo.") : added == 1 ? T("Importado: 1 aparelho novo.") : T("Importado: {0} aparelhos novos.", added);
        SaveStore();
        RefreshDac();
    }

    void SaveStore()
    {
        UpdateAuto(); // outro aparelho, ou uma medição nova, pede outros filtros
        if (!_store.Save()) Status.Text = T("Não foi possível guardar a medição neste computador.");
    }

    void Choose(ChoiceRow row)
    {
        switch (row.Value)
        {
            case Compare c:
                _compare = c;
                RefreshDac();
                break;
            case AutoChoice:
                UseAuto();
                break;
            case TargetChoice t:
                CloseTargets();
                UseTarget(t.Name);
                break;
            case MoreTargets:
                ShowAllTargets();
                break;
            case ThemeChoice t:
                _s.Theme = t.Name;
                _s.Save();
                Theme.Use(t.Name);
                RefreshMenu();
                break;
            case LanguageChoice l:
                _s.Language = l.Code;
                _s.Save();
                Lang.Use(l.Code);
                RefreshMenu();
                break;
            case MenuChoice m:
                DevicePopup.IsOpen = MenuPopup.IsOpen = false;
                m.Run();
                break;
            case Endpoint e when _outputRows.Contains(row):
                _output = e;
                RefreshChoices();
                break;
            case Endpoint e:
                _input = e;
                RefreshChoices();
                break;
        }
    }

    // ---------- Ao vivo ----------

    /// <summary>Desconta a placa do PC na hora de mostrar: medir a placa depois também corrige o que já estava guardado.</summary>
    double[] WithoutPc(SavedCurve c, string input) =>
        _store.References.TryGetValue(input, out var r) ? c.AtTones().Zip(r.AtTones(), (a, b) => a - b).ToArray() : c.AtTones();

    void LiveButton_Click(object sender, RoutedEventArgs e)
    {
        if (_meter != null) { StopLive(); RefreshDac(); return; }
        if (_store.Active is not { } device) return;
        StartLive(device, ShowLive);
        DacStatus.Text = T("Procurando o cabo…");
        RefreshDac();
    }

    void StartLive(MeasuredDevice device, Action<MeterState, Reading?, string> show)
    {
        (_live, _clean, _switching) = (null, false, false);
        _recent.Clear();
        Listen(new Meter(o => o.Name == device.Output, i => i.Name == device.Input, T("{0} não encontrado. Confira se está ligado.", device.Name)), show);
    }

    /// <summary>Num problema a última curva continua valendo, para a tela só apagá-la em vez de sumir com ela.</summary>
    void TakeLive(Reading? r)
    {
        _clean = r?.Snr >= Reading.Clean;
        if (r != null) (_live, _switching) = (SavedCurve.Of(r.Levels), false);
    }

    internal void ShowLive(MeterState state, Reading? r, string text)
    {
        TakeLive(r);
        DacStatus.Text = text;
        KeepButton.IsEnabled = _clean;
        ShowDevice(state == MeterState.Measuring);
    }

    bool _switching;   // a equalização mudou e ainda não chegou uma leitura com ela
    long _switchedAt;

    /// <summary>A leitura na tela ainda é da equalização anterior: fica apagada até chegar a nova.</summary>
    void SwitchLive()
    {
        if (_meter == null || _live == null || Adding) return;
        (_switching, _switchedAt) = (true, Environment.TickCount64);
        _recent.Clear();
        KeepButton.IsEnabled = _clean = false;
        var text = T("Trocando a equalização…");
        if (OnDac) { DacStatus.Text = text; ShowDevice(false); }
        else { PhoneStatus.Text = text; ShowResult(false); }
    }

    /// <summary>Uma medição por vez. Avisos atrasados de uma medição já parada são ignorados.</summary>
    void Listen(Meter meter, Action<MeterState, Reading?, string> show)
    {
        _meter?.Stop();
        _meter = meter;
        meter.Updated += (state, r, text) => Dispatcher.BeginInvoke(() => { if (_meter == meter && !(r != null && Environment.TickCount64 < _switchedAt + 500)) show(state, r, text); });
        meter.Start();
    }

    void StopLive()
    {
        _meter?.Stop();
        KeepCheck(_recent.LastOrDefault());
        _recent.Clear();
        if (_unsaved) SaveStore();
        (_meter, _live, _unsaved) = (null, null, false);
    }

    void KeepButton_Click(object sender, RoutedEventArgs e)
    {
        if (_store.Active is not { } device || _live == null || !_clean) return;
        if (Meter.ActiveEq() != null) { Status.Text = T("Desligue a equalização para salvar só o ajuste do aparelho."); return; }
        if (device.Preferred != null && !Ask(T("Salvar ajuste"), T("Trocar o ajuste salvo pelo de agora?"))) return;
        if (_live == null) return; // parou enquanto a pergunta estava aberta
        _store.Replace(device, device with { Preferred = _live });
        Status.Text = T("Ajuste salvo. Para voltar a ele, compare com \"Meu ajuste\" e mude o aparelho até as linhas se encontrarem.");
        SaveStore();
        RefreshDac();
    }

    // ---------- Medir um aparelho ----------

    enum Step { Choose, Pc, Device }
    Step _step;
    Endpoint? _output, _input;
    readonly SteadyCurve _steady = new();
    bool _bypass; // a medição é do aparelho: o equalizador sai do caminho até ela acabar

    bool Adding => DacAdd.Visibility == Visibility.Visible;

    MeasuredDevice? _replacing; // medindo de novo um aparelho que já está na lista

    void AddDevice_Click(object sender, RoutedEventArgs e) => StartAdd(null);

    void StartAdd(MeasuredDevice? replacing)
    {
        EndRename(true);
        StopLive();
        Status.Text = "";
        DacEmpty.Visibility = DacHome.Visibility = Visibility.Collapsed;
        DacAdd.Visibility = Visibility.Visible;
        _replacing = replacing;
        (_output, _input) = (null, null);
        if (replacing == null) { GoTo(Step.Choose); return; }
        _output = new(replacing.Output, AdapterOf(replacing.Output), 0);
        _input = new(replacing.Input, AdapterOf(replacing.Input), 2);
        GoTo(FirstStep);
    }

    /// <summary>"Entrada (Realtek(R) Audio)" vira "Realtek(R) Audio": o Windows junta os dois nomes assim.</summary>
    static string AdapterOf(string name) => name.IndexOf('(') is > 0 and var i && name.EndsWith(')') ? name[(i + 1)..^1] : name;

    Step FirstStep => _store.References.ContainsKey(_input!.Name) ? Step.Device : Step.Pc;

    void CloseAdd()
    {
        StopAdd();
        DacAdd.Visibility = Visibility.Collapsed;
        Status.Text = "";
        if (OnDac) RefreshDac();
    }

    void StopAdd()
    {
        StopLive();
        if (!_bypass) return;
        _bypass = false;
        Apply();
    }

    void AddBack_Click(object sender, RoutedEventArgs e)
    {
        if (_step == Step.Choose || _replacing != null) CloseAdd();
        else GoTo(Step.Choose);
    }

    void GoTo(Step step)
    {
        StopAdd();
        _step = step;
        AddStatus.Text = "";
        AddChoose.Visibility = step == Step.Choose ? Visibility.Visible : Visibility.Collapsed;
        AddNext.IsEnabled = true;
        AddOther.Visibility = Visibility.Visible;
        SayStep();
        if (step == Step.Choose) RefreshChoices();
    }

    void SayStep()
    {
        AddNext.Content = _meter != null ? T("Parar") : _step == Step.Choose ? T("Continuar") : T("Começar");
        switch (_step)
        {
            case Step.Choose:
                AddTitle.Text = T("Medir um aparelho");
                AddHelp.Text = T("Escolha o DAC ou amplificador e a entrada de linha do PC, em geral a azul.");
                AddOther.Content = T("Procurar de novo");
                break;
            case Step.Pc:
                AddTitle.Text = T("Primeiro, o seu PC");
                AddHelp.Text = T("Ligue o cabo da saída verde do PC na entrada azul. O app mede a sua placa uma vez, para descontar o efeito dela.\n\nTire o fone do ouvido: durante a medição toca um chiado.");
                AddOther.Content = T("Pular");
                break;
            case Step.Device:
                AddTitle.Text = _replacing?.Name ?? _output!.Adapter;
                AddHelp.Text = T("Passe o cabo para a saída de fone do aparelho; a outra ponta continua na entrada azul. Deixe o volume na metade. Se houver controles de grave e agudo, deixe-os no neutro.\n\nNinguém deve usar o fone agora.");
                AddOther.Content = _store.References.ContainsKey(_input!.Name) ? T("Medir o PC de novo") : T("Medir o PC");
                break;
        }
    }

    void RefreshChoices()
    {
        List<Endpoint> outputs, inputs;
        try { (outputs, inputs) = (Duplex.Outputs(), Duplex.Inputs()); }
        catch (Exception ex) { Status.Text = T("Não foi possível listar os aparelhos: {0}", ex.Message); return; }

        _input = inputs.Find(i => i.Name == _input?.Name) ?? inputs.Find(i => i.Name == _store.Active?.Input) ?? inputs.Find(i => i.Form == 2) ?? inputs.FirstOrDefault();
        // A própria placa da entrada não é o aparelho a medir, e saídas digitais não chegam na entrada.
        outputs = outputs.Where(o => o.Form is not (8 or 9) && o.Adapter != _input?.Adapter).ToList();
        _output = outputs.Find(o => o.Name == _output?.Name) ?? (outputs.Count == 1 ? outputs[0] : null); // com vários, a pessoa escolhe: o sinal vai tocar nele

        Update(OutputList, _outputRows, outputs.Select(o => new ChoiceRow(o.Adapter, null, o == _output, o)).ToList<PickerRow>());
        Update(InputList, _inputRows, inputs.Select(i => new ChoiceRow(i.Name, null, i == _input, i)).ToList<PickerRow>());
        AddNext.IsEnabled = _output != null && _input != null;
        Status.Text = _output == null && outputs.Count > 0 ? T("Escolha o aparelho para continuar.")
            : _output == null ? T("Nenhum aparelho encontrado. Ligue o seu e procure de novo.")
            : _input == null ? T("Nenhuma entrada encontrada. Ligue o cabo na entrada azul e procure de novo.") : "";
    }

    void AddOther_Click(object sender, RoutedEventArgs e)
    {
        if (_step == Step.Choose) { RefreshChoices(); return; }
        if (_step == Step.Device && _store.References.ContainsKey(_input!.Name)
            && !Ask(T("Medir o PC de novo"), T("A placa do PC já está medida, e o app só troca a medição se a nova terminar bem.\n\nMedir de novo?"))) return;
        GoTo(_step == Step.Pc ? Step.Device : Step.Pc);
    }

    void AddNext_Click(object sender, RoutedEventArgs e)
    {
        if (_step == Step.Choose)
        {
            GoTo(FirstStep);
            return;
        }
        if (_meter != null) { GoTo(_step); return; } // Parar
        _bypass = true;
        Apply();
        _steady.Clear();
        var (step, input, output) = (_step, _input!, _output!);
        Listen(step == Step.Pc
            ? new Meter(o => o.Adapter == input.Adapter && o.Form is not (8 or 9), i => i.Name == input.Name, T("Ligue o cabo na saída verde do PC."))
            : new Meter(o => o.Name == output.Name, i => i.Name == input.Name, T("{0} não encontrado. Confira se está ligado.", output.Adapter)), ShowAdd);
        AddStatus.Text = T("Procurando o cabo…");
        AddNext.Content = T("Parar");
        AddOther.Visibility = Visibility.Hidden;
    }

    internal void ShowAdd(MeterState state, Reading? r, string text)
    {
        if (r == null || r.Snr < Reading.Clean) { _steady.Clear(); AddStatus.Text = text; return; }
        if (_steady.Add(r) is not { } levels)
        {
            AddStatus.Text = _steady.Progress < 1 ? T("Medindo… {0:0%}", _steady.Progress) : T("Medindo… não mexa no aparelho nem no cabo.");
            return;
        }
        if (_step == Step.Pc)
        {
            DeviceStore.Backup(); // a anterior
            _store.References[_input!.Name] = SavedCurve.Of(levels) with { When = DateTime.Now };
            SaveStore();
            DeviceStore.Backup(); // e a nova: é a mais trabalhosa de refazer
            GoTo(Step.Device);
            AddStatus.Text = T("Placa do PC medida. Agora passe o cabo para o aparelho.");
            return;
        }
        if (_replacing is { } old)
        {
            DeviceStore.Backup();
            _store.Replace(old, old with { When = DateTime.Now, Curve = SavedCurve.Of(levels) });
        }
        else _store.Add(new(_output!.Adapter, _output.Name, _input!.Name, DateTime.Now, SavedCurve.Of(levels)));
        CloseAdd();
        if (r.Imbalance > 3) Status.Text = T("Os canais estão com {0:0.0} dB de diferença. Confira o cabo e aumente um pouco o volume do aparelho.", r.Imbalance);
        SaveStore();
    }
}
