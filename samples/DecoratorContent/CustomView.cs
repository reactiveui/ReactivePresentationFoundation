using System.Windows.Controls;
using System.Windows.Media;

namespace DecoratorContent;

// Uses the inherited content designation and markup interface unchanged.
public sealed class CustomView : UserControl
{
    public const string AccentResourceKey = "ViewAccent";

    public CustomView() => Resources[AccentResourceKey] = new SolidColorBrush(Color.FromRgb(140, 168, 232));

    public int ContentChanges { get; private set; }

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

    protected override void OnContentChanged(object? oldContent, object? newContent)
    {
        base.OnContentChanged(oldContent, newContent);
        ContentChanges++;
    }
}
