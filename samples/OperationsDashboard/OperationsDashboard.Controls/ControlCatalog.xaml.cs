namespace OperationsDashboard.Controls;

public sealed partial class ControlCatalog : System.Windows.Controls.UserControl
{
    public ControlCatalog() => InitializeComponent();

    public event EventHandler? AcknowledgeRequested;

    private void Acknowledge(object sender, System.Windows.RoutedEventArgs e) => AcknowledgeRequested?.Invoke(this, EventArgs.Empty);
}
