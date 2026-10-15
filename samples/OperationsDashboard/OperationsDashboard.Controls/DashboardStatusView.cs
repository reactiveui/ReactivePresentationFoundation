namespace OperationsDashboard.Controls;

// Reuses the inherited UserControl markup contract without an interface shim.
public sealed class DashboardStatusView : System.Windows.Controls.UserControl
{
    public const string AccentResourceKey = "StatusAccent";

    public DashboardStatusView() => Resources[AccentResourceKey] = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(140, 168, 232));

    public bool HasOnlyLogicalContent()
    {
        var content = Content;
        var children = LogicalChildren;
        try
        {
            if (content is null)
            {
                return children is null || !children.MoveNext();
            }

            return children is not null && children.MoveNext() && ReferenceEquals(children.Current, content) && !children.MoveNext();
        }
        finally
        {
            (children as IDisposable)?.Dispose();
        }
    }
}
