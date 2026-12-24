using System.Threading;
using System.Windows;

namespace AutoEqApo;

public partial class App : Application
{
    static Mutex? _mutex;
    static EventWaitHandle? _showEvent;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Uma instância só: abrir de novo apenas traz a janela da instância que já está rodando.
        _mutex = new Mutex(true, "AutoEqApo.SingleInstance", out var first);
        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, "AutoEqApo.Show");
        if (!first)
        {
            _showEvent.Set();
            Shutdown();
            return;
        }

        Theme.Start();
        var win = new MainWindow();
        MainWindow = win;
        if (!e.Args.Contains("--tray", StringComparer.OrdinalIgnoreCase)) win.ShowFromTray();

        new Thread(() =>
        {
            while (_showEvent.WaitOne())
                win.Dispatcher.Invoke(win.ShowFromTray);
        }) { IsBackground = true }.Start();
    }
}
