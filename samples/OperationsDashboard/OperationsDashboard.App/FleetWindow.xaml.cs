namespace OperationsDashboard.App;
public partial class FleetWindow : System.Windows.Window
{
    public FleetWindow()
    {
        InitializeComponent();
        Closed += (_, _) => LiveStreamStatus.StopHeartbeatPreview();
    }
}