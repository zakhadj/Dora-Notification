using System.IO;
using System.Windows;
using System.Windows.Threading;
using DoraIncidentNotification.ViewModels;
using DoraIncidentNotification.Views;

namespace DoraIncidentNotification;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) => LogCrash(args.ExceptionObject as Exception);

        var window = new MainWindow
        {
            DataContext = new AppShellViewModel(),
        };
        window.Show();
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        LogCrash(e.Exception);
        MessageBox.Show(
            "Une erreur inattendue est survenue et a été enregistrée. L'application va se fermer.\n\n" + e.Exception.Message,
            "DORA Incident Notification",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
        Shutdown();
    }

    private static void LogCrash(Exception? ex)
    {
        try
        {
            var path = Path.Combine(Path.GetTempPath(), "DoraIncidentNotification_crash.log");
            File.AppendAllText(path, $"--- {DateTime.Now:O} ---\n{ex}\n\n");
        }
        catch (IOException)
        {
            // Logging is best-effort; never let it mask the original crash.
        }
    }
}
