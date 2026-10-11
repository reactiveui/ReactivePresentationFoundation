namespace OperationsDashboard.App;

public sealed partial class ControlCatalogWindow : System.Windows.Window
{
    public ControlCatalogWindow()
    {
        InitializeComponent();
        Catalog.AcknowledgeRequested += Acknowledge;
    }

    private void Acknowledge(object? sender, EventArgs e)
    {
        if (DataContext is DashboardViewModel viewModel) viewModel.Acknowledge();
    }
}
