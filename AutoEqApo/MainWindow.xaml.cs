using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace AutoEqApo;

public partial class MainWindow : Window
{
    readonly Settings _s = Settings.Load();
    readonly DispatcherTimer _applyTimer = new() { Interval = TimeSpan.FromMilliseconds(150) };
    List<IndexEntry> _index = new();
    EqProfile? _profile;
    int _loadVersion;
    bool _ready; // evita aplicar enquanto a janela inicializa
    readonly Tray _tray = new();
    bool _exiting;
    bool _hintShown;
    bool _indexLoaded;

    public MainWindow()
    {
        InitializeComponent();

        BassKnob.Value = _s.Bass;
        MidKnob.Value = _s.Mid;
        TrebleKnob.Value = _s.Treble;
        EnabledToggle.IsChecked = _s.Enabled;
        if (_s.ProfileText != null) _profile = EqProfile.Parse(_s.ProfileText);
        ShowActive();

        _applyTimer.Tick += (_, _) => { _applyTimer.Stop(); Apply(); };
        foreach (var k in new[] { BassKnob, MidKnob, TrebleKnob })
            k.ValueChanged += (_, _) => ScheduleApply();

        Icon = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
            _tray.OnIcon.Handle, Int32Rect.Empty, System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
        _tray.ShowRequested += ShowFromTray;
        _tray.ToggleRequested += on => EnabledToggle.IsChecked = on; // dispara Apply
        _tray.ExitRequested += ExitApp;

        // Inicializa já no construtor: com "--tray" a janela pode nunca ser mostrada.
        _ready = true;
        RefreshSetupBanner();
        Apply();

        Loaded += async (_, _) =>
        {
            if (_indexLoaded) return;
            _indexLoaded = true;
            await LoadIndexAsync();
            SearchBox.Focus();
        };
        Activated += (_, _) => RefreshSetupBanner();
        Closing += (_, e) =>
        {
            _s.Save();
            if (_exiting) return;
            e.Cancel = true; // o X só esconde; sair é pelo menu da bandeja
            Hide();
            if (!_hintShown)
            {
                _hintShown = true;
                _tray.Balloon("AutoEQ continua rodando", "Clique no ícone perto do relógio para abrir ou desligar.");
            }
        };
    }

    public void ShowFromTray()
    {
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
    }

    void ExitApp()
    {
        _exiting = true;
        _s.Save();
        _tray.Dispose();
        Close();
        Application.Current.Shutdown();
    }

    // ---------- Índice e busca ----------

    async Task LoadIndexAsync()
    {
        var cached = AutoEqIndex.LoadCached();
        if (cached is { Count: > 0 }) _index = cached;
        UpdateResults();

        if (cached is { Count: > 0 } && AutoEqIndex.CacheIsFresh) return;
        try
        {
            if (_index.Count == 0) ResultsHint.Text = "Baixando a lista de fones do AutoEQ…";
            _index = await AutoEqIndex.DownloadAsync();
        }
        catch (Exception ex)
        {
            if (_index.Count == 0) ResultsHint.Text = "Não foi possível baixar a lista do AutoEQ.\n" + ex.Message;
            return;
        }
        UpdateResults();
    }

    void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        SearchHint.Visibility = SearchBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        UpdateResults();
    }

    void UpdateResults()
    {
        var q = SearchBox.Text.Trim();
        var list = AutoEqIndex.Search(_index, q);
        Results.ItemsSource = list;

        if (_index.Count == 0) return; // mensagem de download/erro já está no hint
        ResultsHint.Text = q.Length == 0 ? $"{_index.Count:N0} perfis disponíveis.\nDigite o modelo do seu fone."
                         : list.Count == 0 ? "Nenhum fone encontrado."
                         : "";
    }

    async void Results_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Results.SelectedItem is not IndexEntry entry) return;
        var version = ++_loadVersion;
        Status.Text = $"Baixando {entry.Name}…";
        try
        {
            var text = await AutoEqIndex.DownloadProfileAsync(entry);
            if (version != _loadVersion) return; // usuário já clicou em outro
            var profile = EqProfile.Parse(text);
            if (profile.Filters.Count == 0) throw new InvalidDataException("perfil sem filtros");

            _profile = profile;
            _s.ProfileName = entry.Name;
            _s.ProfileSource = entry.Source;
            _s.ProfileText = text;
            ShowActive();
            if (EnabledToggle.IsChecked != true) EnabledToggle.IsChecked = true; // dispara Apply
            else Apply();
        }
        catch (Exception ex)
        {
            if (version == _loadVersion) Status.Text = "Erro ao baixar o perfil: " + ex.Message;
        }
    }

    void ShowActive()
    {
        ActiveName.Text = _s.ProfileName ?? "Nenhum perfil selecionado";
        ActiveSource.Text = _s.ProfileSource != null ? "AutoEQ · " + _s.ProfileSource : "Escolha um fone na lista acima";
    }

    // ---------- Aplicar no EqualizerAPO ----------

    void EnabledToggle_Changed(object sender, RoutedEventArgs e) { if (_ready) Apply(); }

    void ScheduleApply()
    {
        if (!_ready) return;
        _applyTimer.Stop();
        _applyTimer.Start();
        UpdateCurveOnly();
    }

    void UpdateCurveOnly()
    {
        var r = Eq.Build(_profile, _s.ProfileName, BassKnob.Value, MidKnob.Value, TrebleKnob.Value);
        Curve.SetCurve(r.Curve, EnabledToggle.IsChecked == true);
    }

    void Apply()
    {
        var enabled = EnabledToggle.IsChecked == true;
        _s.Enabled = enabled;
        _s.Bass = BassKnob.Value;
        _s.Mid = MidKnob.Value;
        _s.Treble = TrebleKnob.Value;
        _s.Save();

        var r = Eq.Build(_profile, _s.ProfileName, _s.Bass, _s.Mid, _s.Treble);
        Curve.SetCurve(r.Curve, enabled);
        _tray.Update(enabled, _s.ProfileName);

        if (!ApoConfig.IsInstalled) { Status.Text = "EqualizerAPO não encontrado."; return; }
        try
        {
            ApoConfig.Write(enabled ? r.ConfigText : Eq.DisabledText);
            Status.Text = !enabled ? "Equalização desligada."
                        : !ApoConfig.IsIncluded ? "Gravado, mas o EqualizerAPO ainda não lê este arquivo — clique em Configurar."
                        : $"Aplicado · preamp {r.Preamp:0.0} dB";
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            Status.Text = "Sem permissão para gravar na pasta do EqualizerAPO — clique em Configurar.";
            RefreshSetupBanner();
        }
    }

    void RefreshSetupBanner()
    {
        if (!ApoConfig.IsInstalled)
        {
            SetupText.Text = "EqualizerAPO não está instalado neste computador.";
            SetupButton.Visibility = Visibility.Collapsed;
            SetupBanner.Visibility = Visibility.Visible;
            return;
        }
        if (ApoConfig.IsReady) { SetupBanner.Visibility = Visibility.Collapsed; return; }

        SetupText.Text = "O EqualizerAPO ainda não está lendo este app. Configurar adiciona uma linha no config.txt.";
        SetupButton.Visibility = Visibility.Visible;
        SetupBanner.Visibility = Visibility.Visible;
    }

    async void SetupButton_Click(object sender, RoutedEventArgs e)
    {
        SetupButton.IsEnabled = false;
        Status.Text = "Configurando…";
        var ok = await Task.Run(ApoConfig.RunSetup);
        SetupButton.IsEnabled = true;
        RefreshSetupBanner();
        if (ok) Apply();
        else Status.Text = "Configuração não concluída.";
    }
}
