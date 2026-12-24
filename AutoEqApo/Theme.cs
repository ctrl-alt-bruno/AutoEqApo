using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace AutoEqApo;

/// <summary>Cores do app. Seguem o tema de aplicativos do Windows, claro ou escuro, e mudam na hora com ele.</summary>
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
        ("Hover", 0x1B1B1E, 0xEFEFF1),
        ("Thumb", 0x3A3A40, 0xC6C6CC), // barra de rolagem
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

    public static void Start()
    {
        Apply(WindowsIsLight());
        // O aviso do Windows chega em outra thread e para qualquer ajuste, não só o tema.
        SystemEvents.UserPreferenceChanged += (_, _) => Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            var light = WindowsIsLight();
            if (light != IsLight) Apply(light);
        });
    }

    static void Apply(bool light)
    {
        IsLight = light;
        foreach (var (name, dark, bright) in Colors)
        {
            var c = light ? bright : dark;
            var brush = new SolidColorBrush(Color.FromRgb((byte)(c >> 16), (byte)(c >> 8), (byte)c));
            brush.Freeze();
            Application.Current.Resources[name] = brush;
        }
        Changed?.Invoke();
    }

    public static SolidColorBrush Brush(string name) => (SolidColorBrush)Application.Current.Resources[name];
}
