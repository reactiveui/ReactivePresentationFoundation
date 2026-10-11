namespace OperationsDashboard.App;
public partial class AlertsWindow : System.Windows.Window
{
    public AlertsWindow()
    {
        InitializeComponent();
        Closed += (_, _) => LiveStreamStatus.StopHeartbeatPreview();
    }
}