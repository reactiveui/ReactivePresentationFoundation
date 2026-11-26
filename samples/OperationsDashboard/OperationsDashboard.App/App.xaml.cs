namespace OperationsDashboard.App;
public partial class App : System.Windows.Application
{
    /// <summary>Runs an isolated chooser experiment only when explicitly launched by its showcase workspace.</summary>
    /// <param name="e">The ordinary application startup arguments.</param>
    protected override void OnStartup(System.Windows.StartupEventArgs e)
    {
        if (FolderDialogShutdownProtocol.TryRead(Environment.GetCommandLineArgs(), out var owned, out var receipt))
        {
            ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown;
            _ = Dispatcher.BeginInvoke(new Action(() => new FolderDialogShutdownChild(this, receipt).Run(owned)));
        }
        else
        {
            StartupUri = new Uri("MainWindow.xaml", UriKind.Relative);
        }

        base.OnStartup(e);
    }
}
