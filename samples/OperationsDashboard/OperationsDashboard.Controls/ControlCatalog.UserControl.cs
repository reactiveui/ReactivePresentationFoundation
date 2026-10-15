namespace OperationsDashboard.Controls;

public sealed partial class ControlCatalog
{
    public bool VerifyUserControlContent()
    {
        var owner = FindName("CatalogUserControl") as DashboardStatusView;
        var frame = FindName("CatalogUserControlFrame") as System.Windows.Controls.Border;
        var text = FindName("CatalogUserControlContext") as System.Windows.Controls.TextBlock;
        return owner is not null && frame is not null && text is not null &&
            ReferenceEquals(owner.Content, frame) && ReferenceEquals(frame.Child, text) &&
            ReferenceEquals(text.Parent, frame) && IsViewDescendant(frame, owner) &&
            ReferenceEquals(owner.DataContext, DataContext) &&
            ReferenceEquals(frame.DataContext, DataContext) && ReferenceEquals(text.DataContext, DataContext);
    }

    private static bool IsViewDescendant(System.Windows.DependencyObject child, System.Windows.DependencyObject owner)
    {
        System.Windows.DependencyObject? visual = child;
        while (visual is not null)
        {
            if (ReferenceEquals(visual, owner))
            {
                return true;
            }

            visual = System.Windows.Media.VisualTreeHelper.GetParent(visual);
        }

        return false;
    }
}
