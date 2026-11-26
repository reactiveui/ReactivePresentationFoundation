namespace OperationsDashboard.App;

public sealed partial class MainWindow
{
    private void OpenDragDrop(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new DragDropWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }
}
