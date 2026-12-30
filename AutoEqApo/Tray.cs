using Microsoft.Win32;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace AutoEqApo;

/// <summary>Ícone perto do relógio: clique abre a janela, clique direito mostra o menu.</summary>
public sealed class Tray : IDisposable
{
    readonly Forms.NotifyIcon _icon;
    readonly Forms.ToolStripMenuItem _toggle;
    readonly Forms.ToolStripMenuItem _startup;
    public Drawing.Icon OnIcon { get; } = MakeIcon(true);
    readonly Drawing.Icon _off = MakeIcon(false);

    public event Action? ShowRequested;
    public event Action? ExitRequested;
    public event Action<bool>? ToggleRequested;

    readonly Forms.ToolStripItem _open, _exit;

    /// <summary>Os textos no idioma de agora.</summary>
    public void Translate()
    {
        _toggle.Text = T("Equalização ligada");
        _open.Text = T("Abrir");
        _startup.Text = T("Iniciar com o Windows");
        _exit.Text = T("Sair");
    }

    public Tray()
    {
        _toggle = new Forms.ToolStripMenuItem();
        _toggle.Font = new Drawing.Font(_toggle.Font, Drawing.FontStyle.Bold);
        _toggle.Click += (_, _) => ToggleRequested?.Invoke(!_toggle.Checked);

        _startup = new Forms.ToolStripMenuItem { Checked = Startup.IsEnabled };
        _startup.Click += (_, _) => { Startup.Set(!Startup.IsEnabled); _startup.Checked = Startup.IsEnabled; };

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add(_toggle);
        _open = menu.Items.Add("", null, (_, _) => ShowRequested?.Invoke());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(_startup);
        _exit = menu.Items.Add("", null, (_, _) => ExitRequested?.Invoke());

        _icon = new Forms.NotifyIcon { Icon = _off, ContextMenuStrip = menu, Text = "AutoEQ", Visible = true };
        _icon.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) ShowRequested?.Invoke(); };
    }

    public void Update(bool enabled, string? profile)
    {
        _icon.Icon = enabled ? OnIcon : _off;
        _toggle.Checked = enabled;
        var text = $"AutoEQ · {profile ?? T("sem perfil")} · {T(enabled ? "ligado" : "desligado")}";
        _icon.Text = text.Length > 63 ? text[..63] : text;
    }

    public void Balloon(string title, string text) =>
        _icon.ShowBalloonTip(3000, title, text, Forms.ToolTipIcon.None);

    /// <summary>Desenha o ícone (3 barras de equalizador num círculo): azul ligado, cinza desligado.</summary>
    static Drawing.Icon MakeIcon(bool on)
    {
        using var bmp = new Drawing.Bitmap(32, 32);
        using (var g = Drawing.Graphics.FromImage(bmp))
        {
            g.SmoothingMode = Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var bg = new Drawing.SolidBrush(on ? Drawing.Color.FromArgb(0x4C, 0x9A, 0xFF) : Drawing.Color.FromArgb(0x6B, 0x71, 0x7E));
            g.FillEllipse(bg, 1, 1, 30, 30);
            using var bar = new Drawing.SolidBrush(Drawing.Color.White);
            int[] heights = { 10, 18, 13 };
            for (int i = 0; i < 3; i++)
            {
                var h = heights[i];
                g.FillRectangle(bar, 8 + i * 6, 16 - h / 2, 4, h);
            }
        }
        return Drawing.Icon.FromHandle(bmp.GetHicon());
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }
}

/// <summary>Entrada em HKCU\...\Run para abrir minimizado na bandeja ao entrar no Windows.</summary>
public static class Startup
{
    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Name = "AutoEqApo";

    public static bool IsEnabled
    {
        get
        {
            using var k = Registry.CurrentUser.OpenSubKey(Key);
            return k?.GetValue(Name) is string;
        }
    }

    public static void Set(bool enable)
    {
        using var k = Registry.CurrentUser.CreateSubKey(Key);
        if (enable) k.SetValue(Name, $"\"{Environment.ProcessPath}\" --tray");
        else k.DeleteValue(Name, false);
    }
}
