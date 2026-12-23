using System.Threading;
using System.Windows;

namespace OverOverlay;

public partial class App : Application
{
    private EventWaitHandle? reopen;
    private RegisteredWaitHandle? listener;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // Relaunching from a shortcut should recover the minimized window, not stack two markers.
        reopen = new EventWaitHandle(false, EventResetMode.AutoReset,
            @"Local\OverOverlay.Reopen", out bool first);
        if (!first)
        {
            reopen.Set();
            Shutdown();
            return;
        }

        var controls = new ControlWindow();
        MainWindow = controls;
        controls.Show();
        listener = ThreadPool.RegisterWaitForSingleObject(reopen,
            (_, _) => Dispatcher.InvokeAsync(controls.Restore), null, Timeout.Infinite, false);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        listener?.Unregister(null);
        reopen?.Dispose();
        base.OnExit(e);
    }
}
