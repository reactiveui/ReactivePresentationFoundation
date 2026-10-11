namespace OperationsDashboard.App;

public sealed partial class MainWindow
{
    private void OpenMaintenancePlanner(object sender, RoutedEventArgs e)
    {
        var window = new MaintenancePlannerWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }
}
