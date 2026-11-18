namespace OperationsDashboard.Controls;

public sealed partial class ControlCatalog
{
    public bool VerifyDecoratorContent()
    {
        var owner = FindName("CatalogDecorator") as System.Windows.Controls.Decorator;
        var frame = FindName("CatalogDecoratorFrame") as System.Windows.Controls.Border;
        var text = FindName("CatalogDecoratorContext") as System.Windows.Controls.TextBlock;
        return owner is not null && frame is not null && text is not null &&
            ReferenceEquals(owner.Child, frame) && ReferenceEquals(frame.Child, text) &&
            ReferenceEquals(frame.Parent, owner) && ReferenceEquals(text.Parent, frame) &&
            ReferenceEquals(System.Windows.Media.VisualTreeHelper.GetParent(frame), owner) &&
            ReferenceEquals(System.Windows.Media.VisualTreeHelper.GetParent(text), frame) &&
            ReferenceEquals(text.DataContext, DataContext) &&
            FindName("CatalogOrderedPanel") is OrderedPanel ordered && ordered.VerifyOrder();
    }
}
