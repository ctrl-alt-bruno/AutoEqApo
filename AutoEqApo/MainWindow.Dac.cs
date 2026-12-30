using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace AutoEqApo;

/// <summary>
/// Aba "DAC / AMP": o aparelho medido pela entrada de linha do PC, comparado com o alvo do fone em uso.
/// O sinal só toca quando a pessoa pede, e para ao sair da aba ou fechar a janela.
/// </summary>
public partial class MainWindow
{
    readonly DeviceStore _store = DeviceStore.Load();
    readonly ObservableCollection<PickerRow> _deviceRows = new(), _targetRows = new(), _outputRows = new(), _inputRows = new();

    Meter? _meter;
    SavedCurve? _live;            // última leitura ao vivo
    bool _clean;                  // a última leitura serve para guardar
    double _best = double.MaxValue;
    string? _mode;

    Target? _phone;               // curva do fone em uso
    (string?, string?) _phoneOf;  // de qual fone e medição ela é
    string? _phoneFailed;
    enum Compare { Phone, Flat, Preferred }
    Compare _compare = Compare.Phone;

    bool OnDac => DacTab.IsChecked == true;

    // ---------- Abas ----------

    void Tab_Changed(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        PhonesPage.Visibility = OnDac ? Visibility.Collapsed : Visibility.Visible;
        DacPage.Visibility = OnDac ? Visibility.Visible : Visibility.Collapsed;
        Status.Text = "";
        if (OnDac)
        {
            if (Curve.Reset()) Apply(); // o som original só vale enquanto a curva do fone está à vista
            RefreshDac();
        }
        else LeaveDac();
    }

    void LeaveDac()
    {
        StopLive();
        if (Adding) CloseAdd();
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
            EmptyPc.Text = _store.References.Count > 0 ? "1. A placa do seu PC já está medida. Este passo está pronto."
                : "1. O cabo liga a saída verde do PC na entrada azul, para o app conhecer a sua placa e descontar o efeito dela.";
            return;
        }
        DeviceTitle.Text = device.Name;
        PcText.Text = !_store.References.TryGetValue(device.Input, out var pc) ? "Ainda não medida"
            : pc.When is { } when ? $"{device.Input}, {when:d}" : device.Input;

        _ = LoadPhoneAsync();
        if (_compare == Compare.Phone && _s.ProfileName == null || _compare == Compare.Preferred && device.Preferred == null) _compare = Compare.Flat;

        Update(DeviceList, _deviceRows, _store.Devices.Select(d => new DeviceRow(d, d == device)).ToList<PickerRow>());
        var targets = new List<PickerRow>();
        if (_s.ProfileName is { } name) targets.Add(new ChoiceRow(IndexEntry.SplitVariant(name).Base, "fone em uso", _compare == Compare.Phone, Compare.Phone));
        targets.Add(new ChoiceRow("Neutro", "som sem alteração", _compare == Compare.Flat, Compare.Flat));
        if (device.Preferred != null) targets.Add(new ChoiceRow("Posição guardada", null, _compare == Compare.Preferred, Compare.Preferred));
        Update(Targets, _targetRows, targets);

        if (_meter == null)
        {
            DacStatus.Text = !_store.References.ContainsKey(device.Input) ? "Medição guardada, com o efeito do PC junto"
                : _s.Enabled ? "Medição guardada, sem o equalizador" : "Medição guardada, botões no centro";
            Chart.Live = true;
        }
        LiveButton.Content = _meter == null ? "Medir ao vivo" : "Parar";
        KeepButton.Visibility = _meter == null ? Visibility.Hidden : Visibility.Visible;
        KeepButton.IsEnabled = _live != null && _clean && Chart.Live;
        ShowCurves();
    }

    void ShowCurves()
    {
        if (_store.Active is not { } device) return;
        var target = _compare switch
        {
            Compare.Preferred when device.Preferred is { } p => new Target("Posição guardada", Curves.Align(WithoutPc(p, device.Input))),
            Compare.Phone when _phone != null => _phone,
            Compare.Phone => null, // ainda baixando
            _ => Curves.Flat,
        };
        var heard = target?.Heard(WithoutPc(_live ?? device.Curve, device.Input));
        Chart.Set(target ?? Curves.Flat, heard);
        if (heard == null || target == null)
        {
            Bass.Text = Treble.Text = Total.Text = "–";
            TotalLabel.Text = "Distância média";
            return;
        }
        var gap = Curves.Compare(heard, target.Values);
        Bass.Text = Words(gap.Bass);
        Treble.Text = Words(gap.Treble);
        Total.Text = $"{gap.Total:0.0} dB";
        if (_meter != null && _live != null && Chart.Live) _best = Math.Min(_best, gap.Total);
        TotalLabel.Text = _meter != null && _best < 99 ? $"Distância (menor {_best:0.0})" : "Distância média";
        foreach (var t in new[] { Bass, Treble, Total }) t.Opacity = Chart.Live ? 1 : 0.4;
    }

    static string Words(double db) => Math.Abs(db) < 0.25 ? "igual" : db < 0 ? $"falta {-db:0.0} dB" : $"sobra {db:0.0} dB";

    /// <summary>A curva de fábrica do fone em uso. Baixa uma vez e depois funciona sem internet.</summary>
    async Task LoadPhoneAsync()
    {
        var of = (_s.ProfileName, _s.ProfileSource);
        if (_phoneOf == of && _phone != null) return;
        if (_phoneOf != of) (_phone, _phoneOf, _phoneFailed, _best) = (null, of, null, double.MaxValue);
        if (of.ProfileName == null) return;
        _phone = AutoEqIndex.LoadCurve(of.ProfileName, of.ProfileSource);
        if (_phone != null) return;

        var entry = _catalog?.Find(of.ProfileName)?.Measurements.FirstOrDefault(e => e.Name == of.ProfileName && e.Source == of.ProfileSource);
        if (entry == null || _phoneFailed == "baixando") return;
        _phoneFailed = "baixando";
        try
        {
            var loaded = await AutoEqIndex.DownloadCurveAsync(entry);
            if (_phoneOf != of) return; // trocou de fone enquanto baixava
            (_phone, _phoneFailed) = (loaded, null);
            if (OnDac) RefreshDac();
        }
        catch (Exception)
        {
            if (_phoneOf != of) return;
            _phoneFailed = "falhou";
            if (OnDac) Status.Text = "Não foi possível baixar a curva deste fone. Confira a internet ou compare com Neutro.";
        }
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
        if (!Ask("Apagar medição", $"Apagar a medição de {d.Name}?\n\nA medição da placa do PC continua guardada.")) return;
        if (d == _store.Active) StopLive();
        DeviceStore.Backup();
        _store.Remove(d);
        Status.Text = $"Medição de {d.Name} apagada.";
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
        var ask = new Microsoft.Win32.SaveFileDialog { Title = "Exportar medições", Filter = "Medições|*.json", FileName = $"AutoEqApo medições {DateTime.Now:yyyy-MM-dd}.json" };
        if (ask.ShowDialog(this) == true) Export(ask.FileName);
    }

    void Export(string file) => Status.Text = _store.Save(file)
        ? "Exportado: a placa do PC e todos os aparelhos." : "Não foi possível gravar esse arquivo.";

    void Import_Click(object sender, RoutedEventArgs e)
    {
        var ask = new Microsoft.Win32.OpenFileDialog { Title = "Importar medições", Filter = "Medições|*.json" };
        if (ask.ShowDialog(this) == true) Import(ask.FileName);
    }

    void Import(string file)
    {
        if (DeviceStore.Read(file) is not { } other) { Status.Text = "Esse arquivo não é um backup de medições."; return; }
        if (other.References.Any(r => _store.References.TryGetValue(r.Key, out var mine) && !mine.Db.SequenceEqual(r.Value.Db))
            && !Ask("Importar medições", "O arquivo traz outra medição da placa do PC. Trocar a atual por ela?")) return;
        StopLive();
        DeviceStore.Backup();
        var added = _store.Merge(other);
        Status.Text = added == 0 ? "Importado. Nenhum aparelho novo." : added == 1 ? "Importado: 1 aparelho novo." : $"Importado: {added} aparelhos novos.";
        SaveStore();
        RefreshDac();
    }

    void SaveStore()
    {
        if (!_store.Save()) Status.Text = "Não foi possível guardar a medição neste computador.";
    }

    void Choose(ChoiceRow row)
    {
        switch (row.Value)
        {
            case Compare c:
                _compare = c;
                _best = double.MaxValue;
                RefreshDac();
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
        (_live, _mode, _best) = (null, null, double.MaxValue);
        Listen(new Meter(o => o.Name == device.Output, i => i.Name == device.Input, $"{device.Name} não encontrado. Confira se está ligado."), ShowLive);
        Chart.Live = false;
        DacStatus.Text = "Procurando o cabo…";
        RefreshDac();
    }

    internal void ShowLive(MeterState state, Reading? r, string text)
    {
        if (_store.Active is not { } device) return;
        _clean = r?.Snr >= Reading.Clean;
        // Ligar ou desligar o equalizador é outra tentativa; ruído passageiro, não.
        if (_clean && text != _mode) (_mode, _best) = (text, double.MaxValue);
        DacStatus.Text = text;
        // Num problema a última curva continua na tela, apagada, em vez de sumir.
        if (r != null) _live = SavedCurve.Of(r.Levels);
        Chart.Live = state == MeterState.Measuring;
        KeepButton.IsEnabled = _clean;
        ShowCurves();
    }

    /// <summary>Uma medição por vez. Avisos atrasados de uma medição já parada são ignorados.</summary>
    void Listen(Meter meter, Action<MeterState, Reading?, string> show)
    {
        _meter?.Stop();
        _meter = meter;
        meter.Updated += (state, r, text) => Dispatcher.BeginInvoke(() => { if (_meter == meter) show(state, r, text); });
        meter.Start();
    }

    void StopLive()
    {
        _meter?.Stop();
        (_meter, _live) = (null, null);
    }

    void KeepButton_Click(object sender, RoutedEventArgs e)
    {
        if (_store.Active is not { } device || _live == null || !_clean) return;
        if (Meter.ActiveEq() != null) { Status.Text = "Desligue a equalização para guardar só a posição dos botões."; return; }
        if (device.Preferred != null && !Ask("Guardar posição", "Trocar a posição guardada pela de agora?")) return;
        if (_live == null) return; // parou enquanto a pergunta estava aberta
        _store.Replace(device, device with { Preferred = _live });
        Status.Text = "Posição guardada.";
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
        AddNext.Content = step == Step.Choose ? "Continuar" : "Começar";
        AddNext.IsEnabled = true;
        AddOther.Visibility = Visibility.Visible;
        switch (step)
        {
            case Step.Choose:
                AddTitle.Text = "Medir um aparelho";
                AddHelp.Text = "Escolha o DAC ou amplificador e a entrada de linha do PC, em geral a azul.";
                AddOther.Content = "Procurar de novo";
                RefreshChoices();
                break;
            case Step.Pc:
                AddTitle.Text = "Primeiro, o seu PC";
                AddHelp.Text = "Ligue o cabo da saída verde do PC na entrada azul. O app mede a sua placa uma vez, para descontar o efeito dela.\n\n"
                    + "Tire o fone do ouvido: durante a medição toca um chiado.";
                AddOther.Content = "Pular";
                break;
            case Step.Device:
                AddTitle.Text = _replacing?.Name ?? _output!.Adapter;
                AddHelp.Text = "Passe o cabo para a saída de fone do aparelho; a outra ponta continua na entrada azul. "
                    + "Deixe os botões de grave e agudo no centro e o volume na metade.\n\nNinguém deve usar o fone agora.";
                AddOther.Content = _store.References.ContainsKey(_input!.Name) ? "Medir o PC de novo" : "Medir o PC";
                break;
        }
    }

    void RefreshChoices()
    {
        List<Endpoint> outputs, inputs;
        try { (outputs, inputs) = (Duplex.Outputs(), Duplex.Inputs()); }
        catch (Exception ex) { Status.Text = "Não foi possível listar os aparelhos: " + ex.Message; return; }

        _input = inputs.Find(i => i.Name == _input?.Name) ?? inputs.Find(i => i.Name == _store.Active?.Input) ?? inputs.Find(i => i.Form == 2) ?? inputs.FirstOrDefault();
        // A própria placa da entrada não é o aparelho a medir, e saídas digitais não chegam na entrada.
        outputs = outputs.Where(o => o.Form is not (8 or 9) && o.Adapter != _input?.Adapter).ToList();
        _output = outputs.Find(o => o.Name == _output?.Name) ?? (outputs.Count == 1 ? outputs[0] : null); // com vários, a pessoa escolhe: o sinal vai tocar nele

        Update(OutputList, _outputRows, outputs.Select(o => new ChoiceRow(o.Adapter, null, o == _output, o)).ToList<PickerRow>());
        Update(InputList, _inputRows, inputs.Select(i => new ChoiceRow(i.Name, null, i == _input, i)).ToList<PickerRow>());
        AddNext.IsEnabled = _output != null && _input != null;
        Status.Text = _output == null && outputs.Count > 0 ? "Escolha o aparelho para continuar."
            : _output == null ? "Nenhum aparelho encontrado. Ligue o seu e procure de novo."
            : _input == null ? "Nenhuma entrada encontrada. Ligue o cabo na entrada azul e procure de novo." : "";
    }

    void AddOther_Click(object sender, RoutedEventArgs e)
    {
        if (_step == Step.Choose) { RefreshChoices(); return; }
        if (_step == Step.Device && _store.References.ContainsKey(_input!.Name)
            && !Ask("Medir o PC de novo", "A placa do PC já está medida, e o app só troca a medição se a nova terminar bem.\n\nMedir de novo?")) return;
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
            ? new Meter(o => o.Adapter == input.Adapter && o.Form is not (8 or 9), i => i.Name == input.Name, "Ligue o cabo na saída verde do PC.")
            : new Meter(o => o.Name == output.Name, i => i.Name == input.Name, $"{output.Adapter} não encontrado. Confira se está ligado."), ShowAdd);
        AddStatus.Text = "Procurando o cabo…";
        AddNext.Content = "Parar";
        AddOther.Visibility = Visibility.Hidden;
    }

    internal void ShowAdd(MeterState state, Reading? r, string text)
    {
        if (r == null || r.Snr < Reading.Clean) { _steady.Clear(); AddStatus.Text = text; return; }
        if (_steady.Add(r) is not { } levels)
        {
            AddStatus.Text = _steady.Progress < 1 ? $"Medindo… {_steady.Progress:0%}" : "Medindo… não mexa nos botões nem no cabo.";
            return;
        }
        if (_step == Step.Pc)
        {
            DeviceStore.Backup(); // a anterior
            _store.References[_input!.Name] = SavedCurve.Of(levels) with { When = DateTime.Now };
            SaveStore();
            DeviceStore.Backup(); // e a nova: é a mais trabalhosa de refazer
            GoTo(Step.Device);
            AddStatus.Text = "Placa do PC medida. Agora passe o cabo para o aparelho.";
            return;
        }
        if (_replacing is { } old)
        {
            DeviceStore.Backup();
            _store.Replace(old, old with { When = DateTime.Now, Curve = SavedCurve.Of(levels) });
        }
        else _store.Add(new(_output!.Adapter, _output.Name, _input!.Name, DateTime.Now, SavedCurve.Of(levels)));
        CloseAdd();
        if (r.Imbalance > 3) Status.Text = $"Os canais estão com {r.Imbalance:0.0} dB de diferença. Confira o cabo e aumente um pouco o volume do aparelho.";
        SaveStore();
    }
}
