using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace AutoEqApo;

/// <summary>Cores do app. Seguem o tema de aplicativos do Windows e mudam na hora com ele, a menos que a pessoa escolha claro ou escuro.</summary>
public static class Theme
{
    //                                              escuro    claro
    static readonly (string Name, int Dark, int Light)[] Colors =
    [
        ("Paper", 0x111113, 0xFAFAFA), // fundo
        ("Ink",   0xEDEDEF, 0x18181B), // texto principal e curva
        ("Soft",  0x92929A, 0x5C5C64), // texto secundário
        ("Faint", 0x7C7C84, 0x707078), // rótulos
        ("Dim",   0x5C5C64, 0xA2A2AA), // curva desligada ou de referência
        ("Line",  0x2A2A2E, 0xDEDEE2),
        ("Band",  0x19191C, 0xF1F1F3), // pontas do gráfico em que não vale se preocupar
        ("Hover", 0x1B1B1E, 0xEFEFF1),
        ("Thumb", 0x3A3A40, 0xC6C6CC), // barra de rolagem
    ];

    // Só o botão de ligar tem relevo: a cor de cima e a de baixo, em cada tema.
    static readonly (string Name, (int, int) Dark, (int, int) Light)[] Reliefs =
    [
        ("PowerOnFace",  (0xFFFFFF, 0xC9C9CE), (0x48484D, 0x151517)),
        ("PowerOnEdge",  (0xFFFFFF, 0x8E8E94), (0x55555B, 0x242427)),
        ("PowerOffFace", (0x2E2E32, 0x18181A), (0xFFFFFF, 0xE4E4E8)),
        ("PowerOffEdge", (0x55555B, 0x242427), (0xE2E2E6, 0xB9B9BF)),
    ];

    public static bool IsLight { get; private set; }
    public static event Action? Changed;

    /// <summary>Lê a escolha do Windows. Sem ela (versões antigas), o Windows é claro.</summary>
    internal static Func<bool> WindowsIsLight = () =>
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return k?.GetValue("AppsUseLightTheme") is not 0;
        }
        catch { return true; }
    };

    static string? _choice;
    static bool Wanted => _choice switch { "light" => true, "dark" => false, _ => WindowsIsLight() };

    /// <param name="choice">"light" ou "dark"; nulo segue o Windows.</param>
    public static void Use(string? choice)
    {
        _choice = choice;
        if (Wanted != IsLight) Apply(Wanted);
    }

    public static void Start()
    {
        Apply(Wanted);
        // O aviso do Windows chega em outra thread e para qualquer ajuste, não só o tema.
        SystemEvents.UserPreferenceChanged += (_, _) => Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            if (Wanted != IsLight) Apply(Wanted);
        });
    }

    static void Apply(bool light)
    {
        IsLight = light;
        foreach (var (name, dark, bright) in Colors)
        {
            Set(name, new SolidColorBrush(Rgb(light ? bright : dark)));
        }
        foreach (var (name, dark, bright) in Reliefs)
        {
            var (top, bottom) = light ? bright : dark;
            Set(name, new LinearGradientBrush(Rgb(top), Rgb(bottom), 90));
        }
        Set("PowerShadow", new SolidColorBrush(light ? Color.FromArgb(0x26, 0, 0, 0) : Color.FromRgb(0, 0, 0)));
        Changed?.Invoke();
    }

    static Color Rgb(int c) => Color.FromRgb((byte)(c >> 16), (byte)(c >> 8), (byte)c);

    static void Set(string name, Brush brush)
    {
        brush.Freeze();
        Application.Current.Resources[name] = brush;
    }

    public static SolidColorBrush Brush(string name) => (SolidColorBrush)Application.Current.Resources[name];
}
