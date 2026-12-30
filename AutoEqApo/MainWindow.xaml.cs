using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace AutoEqApo;

/// <summary>O que toca: equalizado, sem equalização no mesmo volume, ou o som puro do Windows.</summary>
public enum Sound { On, Same, Off }

public partial class MainWindow : Window
{
    readonly Settings _s = Settings.Load();
    EqProfile? _profile;
    bool _ready; // evita aplicar enquanto a janela inicializa
    readonly Tray _tray = new();
    bool _exiting;
    bool _hintShown;
    bool _indexLoaded;

    public MainWindow()
    {
        Lang.Use(_s.Language);
        Theme.Use(_s.Theme);
        InitializeComponent();
        _tray.Translate();
        Lang.Changed += Translate;
        Ask = AskPerson;

        _sound = _s.Enabled ? Sound.On : Sound.Off;
        foreach (var e in new UIElement[] { HomePage, PhoneLive }) // apagados, ainda dá para ler sob o mouse
        {
            e.MouseEnter += (_, _) => DimBottom();
            e.MouseLeave += (_, _) => DimBottom();
        }
        Led.Changed += () => ClipText.Visibility = Led.State == Light.Clip ? Visibility.Visible : Visibility.Collapsed;
        PhoneLive.Click += PhoneLive_Click;
        _hearingTimer.Tick += (_, _) => TickHearing();
        if (_s.ProfileText != null) _profile = EqProfile.Parse(_s.ProfileText);
        RefreshMine();
        if (_s.Recent.Count == 0) OpenSearch(); // primeira vez: começa escolhendo o fone

        _tray.ShowRequested += ShowFromTray;
        _tray.ToggleRequested += on => Playing = on ? Sound.On : Sound.Off;
        _tray.ExitRequested += ExitApp;

        // Inicializa já no construtor: com "--tray" a janela pode nunca ser mostrada.
        _ready = true;
        RefreshSetupBanner();
        Apply();

        Loaded += async (_, _) =>
        {
            if (_indexLoaded) return;
            _indexLoaded = true;
            if (Searching) SearchBox.Focus();
            else FocusSound();
            await LoadCatalogAsync();
        };
        Activated += (_, _) => RefreshSetupBanner();
        Closing += (_, e) =>
        {
            LeaveSame(); // não deixa o som original ativo com a janela escondida
            CloseHearing();
            LeaveDac(); // nenhum sinal toca com a janela fechada
            _s.Save();
            if (_exiting) return;
            e.Cancel = true; // o X só esconde; sair é pelo menu da bandeja
            Hide();
            if (!_hintShown)
            {
                _hintShown = true;
                _tray.Balloon(T("AutoEQ continua rodando"), T("Clique no ícone perto do relógio para abrir ou desligar."));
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
        LeaveSame();
        _s.Save();
        _tray.Dispose();
        Close();
        Application.Current.Shutdown();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        PaintTitleBar(hwnd);
        Theme.Changed += () => PaintTitleBar(hwnd);
        // A janela só cresce para baixo ou para cima: maximizar não faz sentido.
        SetWindowLong(hwnd, GWL_STYLE, GetWindowLong(hwnd, GWL_STYLE) & ~WS_MAXIMIZEBOX);
        System.Windows.Interop.HwndSource.FromHwnd(hwnd).AddHook(VerticalResizeOnly);
    }

    /// <summary>Barra de título na cor da janela (Windows 11; versões antigas ignoram).</summary>
    static void PaintTitleBar(IntPtr hwnd)
    {
        var c = Theme.Brush("Paper").Color;
        int dark = Theme.IsLight ? 0 : 1, color = c.B << 16 | c.G << 8 | c.R;
        DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int));
        DwmSetWindowAttribute(hwnd, 35, ref color, sizeof(int));
    }

    /// <summary>As bordas laterais deixam de ser alças, e os cantos só mudam a altura.</summary>
    static IntPtr VerticalResizeOnly(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int WM_NCHITTEST = 0x84, Left = 10, Right = 11, Top = 12, TopLeft = 13, TopRight = 14, Bottom = 15, BottomLeft = 16, BottomRight = 17, Border = 18;
        if (msg != WM_NCHITTEST) return IntPtr.Zero;
        var hit = (int)DefWindowProc(hwnd, msg, wParam, lParam);
        var vertical = hit switch
        {
            Left or Right => Border,
            TopLeft or TopRight => Top,
            BottomLeft or BottomRight => Bottom,
            _ => hit,
        };
        if (vertical == hit) return IntPtr.Zero;
        handled = true;
        return vertical;
    }

    const int GWL_STYLE = -16, WS_MAXIMIZEBOX = 0x10000;
    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    static extern int GetWindowLong(IntPtr hwnd, int index);
    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    static extern int SetWindowLong(IntPtr hwnd, int index, int value);
    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "DefWindowProcW")]
    static extern IntPtr DefWindowProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    // ---------- Menu: tema e idioma ----------

    readonly System.Collections.ObjectModel.ObservableCollection<PickerRow> _appRows = new();

    void MenuButton_Click(object sender, RoutedEventArgs e)
    {
        if (JustClosed) return;
        MenuPopup.IsOpen = true;
        RefreshMenu();
        FocusRow(AppMenu, _appRows, 0);
    }

    /// <summary>O menu fica aberto depois de escolher, para dar para ver o resultado e mudar de ideia.</summary>
    void RefreshMenu()
    {
        ChoiceRow Look(string name, string? value) => new(name, value == null ? T("igual ao Windows") : null, _s.Theme == value, new ThemeChoice(value));
        ChoiceRow Speak(string name, string? code) => new(name, code == null ? T("igual ao Windows") : null, _s.Language == code, new LanguageChoice(code));
        Update(AppMenu, _appRows, [
            new SectionRow(T("Tema")), Look(T("Automático"), null), Look(T("Claro"), "light"), Look(T("Escuro"), "dark"),
            new SectionRow(T("Idioma")), Speak(T("Automático"), null), .. Lang.All.Select(l => Speak(l.Name, l.Code)),
            new SectionRow(T("Audição")), new ChoiceRow(T("Meus limites"), HearingRange, false, new MenuChoice(OpenHearing))]);
    }

    /// <summary>Refaz o que foi escrito pelo código; o que está no XAML se traduz sozinho.</summary>
    void Translate()
    {
        // As linhas guardam o texto de quando foram feitas: começam de novo.
        foreach (var rows in new[] { _mine, _options, _found, _goalRows, _deviceRows, _targetRows, _menuRows, _outputRows, _inputRows }) rows.Clear();
        _tray.Translate();
        ResultsHint.Text = "";
        RefreshSetupBanner();
        Apply();
        RefreshMine();
        RefreshFound();
        if (OnHearing) SayHearing();
        if (!OnDac) return;
        if (!Adding) { RefreshDac(); return; }
        SayStep();
        if (_step == Step.Choose) RefreshChoices();
    }

    // ---------- Aplicar no EqualizerAPO ----------

    Sound _sound;

    Sound Playing
    {
        get => _sound;
        set
        {
            if (_sound == value) return;
            _gliding = value == Sound.Off || _sound == Sound.Off; // entre com e sem equalização a troca é seca, para comparar
            if (_gliding) PhoneResult.Chart.Glide();
            _sound = value;
            Apply();
            _gliding = false;
            if (OnDac) RefreshDac();
        }
    }

    bool _gliding; // ligando ou desligando agora

    const double Resting = 0.16; // o quanto a tela se apaga com a equalização desligada

    /// <summary>Medir com a equalização desligada é comum: durante a medição, o que fala dela continua aceso.</summary>
    void DimBottom()
    {
        var off = Playing == Sound.Off;
        Motion.Fade(HomePage, off && !HomePage.IsMouseOver ? Resting : 1, _gliding); // voltam sob o mouse, para dar para ler e escolher
        Motion.Fade(PhoneResult.Note, off && _meter == null && LastCheck == null ? Resting : 1, _gliding); // a data da medição vale para a curva acesa
        Motion.Fade(PhoneLive, off && _meter == null && !PhoneLive.IsMouseOver ? Resting : 1, _gliding);
    }

    void Power_Click(object sender, RoutedEventArgs e) => Playing = Playing == Sound.Off ? Sound.On : Sound.Off;

    /// <summary>Mostra na tela o que toca: a curva forte, a legenda e o ícone de ligar.</summary>
    void ShowSound()
    {
        var off = Playing == Sound.Off;
        Power.IsChecked = !off;
        PhoneResult.Chart.Resting = off;
        PhoneResult.TargetLine.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, off ? "Ink" : "Soft");
        PhoneResult.TargetKey.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, off ? "Ink" : "Soft");
        DimBottom();
        Power.ToolTip = off ? T("Ligar a equalização") : T("Desligar a equalização");
        System.Windows.Automation.AutomationProperties.SetName(Power, T("Equalização"));
    }

    /// <summary>Sem equalização é só para comparar, com o gráfico à vista. Depois volta o som equalizado.</summary>
    void LeaveSame()
    {
        if (Playing == Sound.Same) Playing = Sound.On;
    }

    /// <summary>No gráfico a barra de espaço compara; no botão de ligar ela desligaria.</summary>
    void FocusSound() => PhoneResult.Chart.Focus();

    /// <summary>A barra de espaço alterna entre com e sem equalização, menos onde ela já tem outra função.</summary>
    bool SpaceCompares(object source) => !OnDac && !OnHearing && Playing != Sound.Off && _profile != null && !PickingTarget && !MenuPopup.IsOpen && !Searching
        && source is not (System.Windows.Controls.Primitives.TextBoxBase or Button) && source != Power
        && !(source is RadioButton { IsChecked: not true });

    string? _written; // o que foi gravado por último no EqualizerAPO

    void Apply()
    {
        var enabled = Playing != Sound.Off;
        _s.Enabled = enabled;
        _s.Save();

        var profile = _profile;
        var r = Eq.Build(profile, _s.ProfileName);
        var before = Playing == Sound.Same;
        _tray.Update(enabled, _s.ProfileName);
        ShowSound();
        Led.Set(enabled, !_bypass && (before ? r.MatchedGain : r.Preamp) <= -0.5);
        RefreshResult();
        if (_profile != profile) return; // a automática refez os filtros aqui dentro e já aplicou os novos

        if (!ApoConfig.IsInstalled) { Status.Text = T("EqualizerAPO não encontrado."); return; }
        try
        {
            var text = !enabled || _bypass ? Eq.DisabledText : before ? Eq.BeforeText(r.MatchedGain) : r.ConfigText;
            if (text != _written) SwitchLive();
            ApoConfig.Write(text);
            _written = text;
            Status.Text = ApoConfig.IsIncluded ? "" : T("Gravado, mas o EqualizerAPO ainda não lê este arquivo. Clique em Configurar.");
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            Status.Text = T("Sem permissão para gravar na pasta do EqualizerAPO. Clique em Configurar.");
            RefreshSetupBanner();
        }
    }

    void RefreshSetupBanner()
    {
        if (!ApoConfig.IsInstalled)
        {
            SetupText.Text = T("EqualizerAPO não está instalado neste computador.");
            SetupButton.Visibility = Visibility.Collapsed;
            SetupBanner.Visibility = Visibility.Visible;
            return;
        }
        if (ApoConfig.IsReady) { SetupBanner.Visibility = Visibility.Collapsed; return; }

        SetupText.Text = T("O EqualizerAPO ainda não está lendo este app. Configurar adiciona uma linha no config.txt.");
        SetupButton.Visibility = Visibility.Visible;
        SetupBanner.Visibility = Visibility.Visible;
    }

    async void SetupButton_Click(object sender, RoutedEventArgs e)
    {
        SetupButton.IsEnabled = false;
        Status.Text = T("Configurando…");
        var ok = await Task.Run(ApoConfig.RunSetup);
        SetupButton.IsEnabled = true;
        RefreshSetupBanner();
        if (ok) Apply();
        else Status.Text = T("Configuração não concluída.");
    }
}
