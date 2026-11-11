namespace OperationsDashboard.Controls;
public partial class StreamStatus : System.Windows.Controls.UserControl
{
    private readonly HeartbeatPreview _heartbeat;

    public StreamStatus()
    {
        InitializeComponent();
        _heartbeat = new(this, "HeartbeatIndicator");
        Resources["HeartbeatPreviewStoryboard"] = _heartbeat.Animation;
        Unloaded += StopHeartbeat;
    }

    private void PreviewHeartbeat(object sender, System.Windows.RoutedEventArgs e)
    {
        if (_heartbeat.IsRunning)
        {
            StopHeartbeat(sender, e);
            return;
        }

        _heartbeat.Start();
        HeartbeatButton.Content = "Stop heartbeat";
    }

    private void StopHeartbeat(object sender, System.Windows.RoutedEventArgs e)
        => StopHeartbeatPreview();

    /// <summary>Stops the optional preview when its owner is disposed or the control unloads.</summary>
    public void StopHeartbeatPreview()
    {
        _heartbeat.Stop();
        HeartbeatButton.Content = "Preview heartbeat";
    }
}
