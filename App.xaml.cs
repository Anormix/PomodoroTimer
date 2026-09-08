using System.Windows;
using Application = System.Windows.Application;

namespace PomodoroTimer;

public partial class App : Application
{
    private static Mutex? _singleInstanceMutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        _singleInstanceMutex = new Mutex(true, "PomodoroTimer_SingleInstance", out bool isNew);
        if (!isNew)
        {
            // another instance is running — just quit
            Shutdown();
            return;
        }

        base.OnStartup(e);

        var window = new MainWindow();
        MainWindow = window;
        if (!window.Settings.StartMinimized)
            window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _singleInstanceMutex?.ReleaseMutex();
        base.OnExit(e);
    }
}
