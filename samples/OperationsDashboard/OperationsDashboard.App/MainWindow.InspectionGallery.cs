namespace OperationsDashboard.App;

public sealed partial class MainWindow
{
    /// <summary>Opens the offline image inspection gallery.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The routed click event.</param>
    private void OpenInspectionGallery(object sender, RoutedEventArgs e)
    {
        var window = new InspectionGalleryWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }
}
