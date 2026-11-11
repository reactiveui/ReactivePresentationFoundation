namespace OperationsDashboard.App;
public partial class ResourcesWindow : System.Windows.Window
{
    public ResourcesWindow()
    {
        InitializeComponent();
        Closed += (_, _) => LiveStreamStatus.StopHeartbeatPreview();
    }
}