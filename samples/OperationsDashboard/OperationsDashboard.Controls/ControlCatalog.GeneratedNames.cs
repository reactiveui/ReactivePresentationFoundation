namespace OperationsDashboard.Controls;

public sealed partial class ControlCatalog
{
    public bool VerifyGeneratedNamesBeforeMeasure()
    {
        var owner = FindName("CatalogUserControl") as DashboardStatusView;
        var frame = FindName("CatalogUserControlFrame") as System.Windows.Controls.Border;
        var source = FindName("CatalogUserControlContext") as System.Windows.Controls.TextBlock;
        var target = FindName("CatalogDecoratorContext") as System.Windows.Controls.TextBlock;
        if (!ReferenceEquals(FindName("CatalogRoot"), this) || owner is null || frame is null || source is null || target is null ||
            !ReferenceEquals(owner.Content, frame) || !ReferenceEquals(frame.Child, source) ||
            System.Windows.Media.VisualTreeHelper.GetParent(frame) is not null || source.Text != target.Text)
        {
            return false;
        }

        var rootName = Name;
        var frameName = frame.Name;
        var sourceName = source.Name;
        try
        {
            Name = "RenamedCatalogRoot";
            frame.Name = "RenamedCatalogFrame";
            source.Name = "RenamedCatalogContext";
            return ReferenceEquals(FindName("CatalogRoot"), this) && ReferenceEquals(FindName("CatalogUserControlFrame"), frame) &&
                ReferenceEquals(FindName("CatalogUserControlContext"), source) && source.Text == target.Text;
        }
        finally
        {
            Name = rootName;
            frame.Name = frameName;
            source.Name = sourceName;
        }
    }
}
