namespace OperationsDashboard.App;
public partial class App : System.Windows.Application
{
    /// <summary>Runs an isolated chooser experiment only when explicitly launched by its showcase workspace.</summary>
    /// <param name="e">The ordinary application startup arguments.</param>
    protected override void OnStartup(System.Windows.StartupEventArgs e)
    {
        if (FolderDialogShutdownProtocol.TryReadScenario(Environment.GetCommandLineArgs(), out var scenario, out var receipt))
        {
            ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown;
            _ = Dispatcher.BeginInvoke(new Action(() => FolderDialogShutdownChild.Start(this, scenario, receipt)));
        }
        else
        {
            StartupUri = new Uri("MainWindow.xaml", UriKind.Relative);
        }

        base.OnStartup(e);
    }
}
