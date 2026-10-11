namespace OperationsDashboard.Controls;

// Reuses the inherited UserControl markup contract without an interface shim.
public sealed class DashboardStatusView : System.Windows.Controls.UserControl
{
    public const string AccentResourceKey = "StatusAccent";

    static DashboardStatusView() => DataContextProperty.OverrideMetadata(
        typeof(DashboardStatusView),
        new System.Windows.FrameworkPropertyMetadata { CoerceValueCallback = CoerceContext });

    public DashboardStatusView() => Resources[AccentResourceKey] = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(140, 168, 232));

    public int ContextCoercions { get; private set; }

    public int ContentChanges { get; private set; }

    public object? LastCoercedContext { get; private set; }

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

    public bool VerifyInheritedContextMetadata(object? expectedContext) =>
        DataContextProperty.GetMetadata(typeof(DashboardStatusView)) is System.Windows.FrameworkPropertyMetadata { Inherits: true } &&
        ReferenceEquals(DataContext, expectedContext) && ContextCoercions > 0 && ReferenceEquals(LastCoercedContext, expectedContext);

    protected override void OnContentChanged(object? oldContent, object? newContent)
    {
        base.OnContentChanged(oldContent, newContent);
        ContentChanges++;
    }

    private static object? CoerceContext(System.Windows.DependencyObject target, object? baseValue)
    {
        var view = (DashboardStatusView)target;
        view.ContextCoercions++;
        view.LastCoercedContext = baseValue;
        return baseValue;
    }
}
