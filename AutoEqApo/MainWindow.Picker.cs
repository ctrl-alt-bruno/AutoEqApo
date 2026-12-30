using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace AutoEqApo;

/// <summary>
/// Na tela principal, "Meus fones" e as medições do fone em uso, em listas separadas: clicar nunca move nem esconde uma linha.
/// A busca só aparece para adicionar um fone.
/// </summary>
public partial class MainWindow
{
    Catalog? _catalog;
    int _loadVersion;

    // Meus fones
    readonly ObservableCollection<PickerRow> _mine = new();
    readonly ObservableCollection<PickerRow> _options = new(); // medições do fone em uso

    // Busca
    readonly ObservableCollection<PickerRow> _found = new();
    Brand? _brand;              // marca aberta
    HeadphoneModel? _versions;  // fone com as versões à mostra

    bool Searching => SearchPage.Visibility == Visibility.Visible;

    async Task LoadCatalogAsync()
    {
        _catalog = await Task.Run(AutoEqIndex.LoadCached);
        RefreshLists();
        if (_catalog != null && AutoEqIndex.CacheIsFresh) return;
        try
        {
            if (_catalog == null) ResultsHint.Text = T("Baixando a lista de fones…");
            var fresh = await AutoEqIndex.DownloadAsync();
            // A lista nova tem outros objetos: reencontra o que estava aberto.
            var (brand, versions) = (_brand?.Name, _versions?.Measurements[0].Name);
            _catalog = fresh;
            _brand = fresh.Brands.FirstOrDefault(b => b.Name == brand);
            _versions = versions == null ? null : fresh.Find(versions);
        }
        catch (Exception ex)
        {
            if (_catalog == null) ResultsHint.Text = T("Não foi possível baixar a lista do AutoEQ.\n{0}", ex.Message);
            return;
        }
        RefreshLists();
    }

    void RefreshLists()
    {
        RefreshMine();
        RefreshFound();
        RefreshResult(); // com a lista em mãos já dá para baixar a curva do fone
    }

    bool InUse(string name, string? source, bool auto = false) => name == _s.ProfileName && source == _s.ProfileSource && auto == _s.ProfileAuto;

    IEnumerable<PickerRow> MeasurementRows(HeadphoneModel m) =>
        m.Measurements.Select(e => new MeasurementRow(e, InUse(e.Name, e.Source), e == m.Default));

    // ---------- Meus fones ----------

    void RefreshMine()
    {
        Update(Mine, _mine, _s.Recent.Select(p => new MyHeadphoneRow(p, InUse(p.Name, p.Source, p.Auto))).ToList<PickerRow>());

        // Sem o catálogo (ou fora dele), mostra ao menos a medição que está em uso.
        var rows = _s.ProfileName == null ? []
            : _catalog?.Find(_s.ProfileName) is { } model ? MeasurementRows(model).ToList()
            : [new MeasurementRow(new IndexEntry(_s.ProfileName, _s.ProfileSource ?? "", "", false), !_s.ProfileAuto, false)];
        if (rows.Count > 0) rows.Insert(0, new ChoiceRow(T("Automática"), T("segue o alvo"), _s.ProfileAuto, new AutoChoice()));
        var otherHeadphone = !rows.Select(r => r.Label.Replace(T(", em uso"), "")).SequenceEqual(_options.Select(r => r.Label.Replace(T(", em uso"), "")));
        Update(Options, _options, rows, toTop: otherHeadphone);
        if (otherHeadphone && rows.Find(r => r is MeasurementRow { Active: true } or ChoiceRow { Active: true }) is { } active) Options.ScrollIntoView(active);
    }

    void ForgetButton_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is MyHeadphoneRow row) Forget(row);
    }

    /// <summary>O fone em uso não sai da lista: ele ficaria tocando sem aparecer em lugar nenhum.</summary>
    void Forget(MyHeadphoneRow row)
    {
        if (row.Active) return;
        _s.Recent.Remove(row.Profile);
        _s.Save();
        RefreshMine();
    }

    void Home_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.OriginalSource is not ListBoxItem || ((ListBox)sender).SelectedItem is not PickerRow row) return;
        if (e.Key is Key.Enter or Key.Space) Activate(row);
        else if (e.Key == Key.Delete && row is MyHeadphoneRow mine) Forget(mine);
        else if (e.Key == Key.Delete && row is DeviceRow device) DeleteDevice(device.Device);
        else return;
        e.Handled = true;
    }

    // ---------- Busca ----------

    void AddButton_Click(object sender, RoutedEventArgs e) => OpenSearch();

    void OpenSearch()
    {
        (_brand, _versions) = (null, null);
        HomePage.Visibility = Visibility.Collapsed;
        SearchPage.Visibility = Visibility.Visible;
        SearchBox.Clear();
        RefreshFound(toTop: true);
        SearchBox.Focus();
    }

    void CloseSearch()
    {
        SearchPage.Visibility = Visibility.Collapsed;
        HomePage.Visibility = Visibility.Visible;
        FocusSound();
        if (_mine.FirstOrDefault(r => r is MyHeadphoneRow { Active: true }) is { } row) Mine.ScrollIntoView(row);
    }

    void RefreshFound(bool toTop = false)
    {
        if (!Searching) return;
        SearchHint.Text = _brand == null ? T("Marca ou modelo") : T("Buscar em {0}", _brand.Name);
        SearchHint.Visibility = SearchBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        // Sem nenhum fone ainda, não há para onde voltar.
        BackButton.Visibility = CanGoBack ? Visibility.Visible : Visibility.Collapsed;
        Update(Results, _found, FoundRows().ToList(), toTop);
        if (_catalog != null) ResultsHint.Text = _found.Count > 0 ? "" : T("Nenhum fone encontrado. Tente só a marca ou parte do modelo.");
        else if (ResultsHint.Text == "") ResultsHint.Text = T("Carregando a lista de fones…");
    }

    IEnumerable<PickerRow> FoundRows()
    {
        if (_catalog == null) yield break;
        var query = SearchBox.Text.Trim();
        var found = query.Length > 0 ? _catalog.Search(query, _brand)
            : _brand != null ? new SearchResult([], _brand.Models, false)
            : new SearchResult(_catalog.Brands, [], false);
        if (found.Approximate && found.Models.Count > 0) yield return new SectionRow(T("Nada exato. Parecidos:"));
        foreach (var b in found.Brands) yield return new BrandRow(b);
        foreach (var m in found.Models)
        {
            yield return new ModelRow(m, m == _versions);
            if (m == _versions) foreach (var r in MeasurementRows(m)) yield return r;
        }
    }

    bool CanGoBack => _s.Recent.Count > 0 || _brand != null || SearchBox.Text.Length > 0;

    void BackButton_Click(object sender, RoutedEventArgs e) => GoBack();

    /// <summary>Um passo de cada vez: limpa a busca, sai da marca, volta para a tela principal.</summary>
    void GoBack()
    {
        if (SearchBox.Text.Length > 0) { SearchBox.Clear(); SearchBox.Focus(); return; }
        if (_brand is not { } left) { if (_s.Recent.Count > 0) CloseSearch(); return; }
        (_brand, _versions) = (null, null);
        RefreshFound(toTop: true);
        // volta para onde a pessoa estava na lista de marcas
        Results.UpdateLayout();
        if (_found.FirstOrDefault(r => r is BrandRow b && b.Brand == left) is { } row) Results.ScrollIntoView(row);
        SearchBox.Focus();
    }

    void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _versions = null;
        RefreshFound(toTop: true);
    }

    void SearchBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Down && _found.Count > 0) FocusRow(Results, _found, 0);
        else if (e.Key == Key.Enter && SearchBox.Text.Trim().Length > 0)
        {
            if (_found.FirstOrDefault(r => r.CanActivate) is { } first) Activate(first);
        }
        else return;
        e.Handled = true;
    }

    void Results_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Space && Results.SelectedItem is PickerRow row && e.OriginalSource is ListBoxItem) Activate(row);
        else if (e.Key == Key.Up && !_found.Take(Results.SelectedIndex).Any(r => r.CanActivate)) SearchBox.Focus();
        else return;
        e.Handled = true;
    }

    void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Space && SpaceCompares(e.OriginalSource))
        {
            if (!e.IsRepeat) Playing = Playing == Sound.On ? Sound.Same : Sound.On;
        }
        else if (e.Key == Key.Escape && OnDac && Adding) CloseAdd();
        else if (e.Key == Key.Escape && PickingTarget) CloseTargets();
        else if (e.Key == Key.Escape && OnHearing && !MenuPopup.IsOpen) CloseHearing();
        else if (e.Key == Key.Escape && MenuPopup.IsOpen) { MenuPopup.IsOpen = false; MenuButton.Focus(); }
        else if (e.Key == Key.Escape && DevicePopup.IsOpen) { DevicePopup.IsOpen = false; DeviceMenuButton.Focus(); }
        else if (e.Key == Key.Escape && !OnDac && Searching) GoBack();
        else if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            PhonesTab.IsChecked = true;
            CloseHearing();
            if (PickingTarget) CloseTargets();
            if (Searching) SearchBox.Focus(); else OpenSearch();
        }
        else return;
        e.Handled = true;
    }

    // ---------- Escolher ----------

    void Row_Click(object sender, MouseButtonEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is PickerRow row) Activate(row);
    }

    async void Activate(PickerRow row)
    {
        switch (row)
        {
            case MyHeadphoneRow r:
                if (r.Active) Playing = Sound.On; // já em uso: no máximo liga
                else UseSaved(r.Profile);
                break;
            case BrandRow b:
                (_brand, _versions) = (b.Brand, null);
                if (SearchBox.Text.Length > 0) SearchBox.Clear(); // já redesenha a lista
                else RefreshFound(toTop: true);
                SearchBox.Focus();
                break;
            case ModelRow m when _s.Recent.Find(p => _catalog?.Find(p.Name) == m.Model) is { } mine:
                // Já é um dos meus fones: volta para ele com a medição que a pessoa tinha escolhido.
                if (!InUse(mine.Name, mine.Source, mine.Auto)) UseSaved(mine);
                CloseSearch();
                break;
            case ModelRow { Model.Default: { } best }:
                await DownloadAndUseAsync(best);
                break;
            case ModelRow m:
                _versions = m.Expanded ? null : m.Model;
                RefreshFound();
                break;
            case MeasurementRow { Active: true }:
                Playing = Sound.On;
                break;
            case DeviceRow d:
                UseDevice(d.Device);
                break;
            case ChoiceRow c:
                Choose(c);
                break;
            case MeasurementRow x:
                await DownloadAndUseAsync(x.Entry);
                break;
        }
    }

    void UseSaved(SavedProfile p)
    {
        _autoWanted = false;
        _loadVersion++; // cancela um download em andamento
        UseProfile(p);
    }

    async Task DownloadAndUseAsync(IndexEntry entry)
    {
        var version = ++_loadVersion;
        _autoWanted = false;
        Status.Text = T("Baixando {0}…", entry.Name);
        try
        {
            var text = await AutoEqIndex.DownloadProfileAsync(entry);
            if (version != _loadVersion) return; // já clicaram em outro
            if (EqProfile.Parse(text).Filters.Count == 0) throw new InvalidDataException(T("perfil sem filtros"));
            UseProfile(new SavedProfile(entry.Name, entry.Source, text));
            if (Searching) CloseSearch();
        }
        catch (Exception ex)
        {
            if (version == _loadVersion) Status.Text = T("Erro ao baixar o perfil: {0}", ex.Message);
        }
    }

    void UseProfile(SavedProfile p)
    {
        _profile = EqProfile.Parse(p.Text);
        _s.Use(p);
        if (Playing != Sound.On) Playing = Sound.On; // já aplica
        else Apply();
        RefreshMine();
    }

    // ---------- Listas ----------

    /// <summary>Troca só as linhas que mudaram, para a lista não pular nem perder a posição.</summary>
    static void Update(ListBox list, ObservableCollection<PickerRow> rows, List<PickerRow> next, bool toTop = false)
    {
        var hadFocus = list.IsKeyboardFocusWithin;
        var selected = list.SelectedIndex;

        int head = 0, tail = 0;
        while (head < next.Count && head < rows.Count && next[head] == rows[head]) head++;
        while (tail < next.Count - head && tail < rows.Count - head && next[^(tail + 1)] == rows[^(tail + 1)]) tail++;
        if (toTop || list.ItemsSource == null || next.Count - tail - head > 400)
        {
            list.ItemsSource = null; // troca de tela: mais rápido que avisar linha por linha
            rows.Clear();
            foreach (var r in next) rows.Add(r);
            list.ItemsSource = rows;
        }
        else
        {
            int before = rows.Count - tail, after = next.Count - tail, i = head;
            for (; i < before && i < after; i++) if (rows[i] != next[i]) rows[i] = next[i];
            for (var k = before - 1; k >= i; k--) rows.RemoveAt(k);
            for (; i < after; i++) rows.Insert(i, next[i]);
        }
        if (toTop && rows.Count > 0) list.ScrollIntoView(rows[0]);
        if (hadFocus) FocusRow(list, rows, toTop ? 0 : selected);
    }

    static void FocusRow(ListBox list, ObservableCollection<PickerRow> rows, int index)
    {
        while (index >= 0 && index < rows.Count && !rows[index].CanActivate) index++;
        if (index < 0 || index >= rows.Count) return;
        list.SelectedIndex = index;
        list.ScrollIntoView(rows[index]);
        list.UpdateLayout();
        (list.ItemContainerGenerator.ContainerFromIndex(index) as ListBoxItem)?.Focus();
    }
}
