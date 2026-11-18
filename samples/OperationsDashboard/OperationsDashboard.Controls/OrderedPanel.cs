using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace OperationsDashboard.Controls;

// WPF's markup compiler needs an object-valued content collection for mixed text.
// Both that collection and the portable IAddChild route use this same consumer policy.
[ContentProperty(nameof(Content))]
public sealed class OrderedPanel : Panel, IAddChild
{
    public OrderedPanel() => Content = new OrderedContent(this);

    public Collection<object> Content { get; }

    void IAddChild.AddChild(object value) => Content.Add(value);

    void IAddChild.AddText(string text) => Content.Add(text);

    public bool VerifyOrder() => Content.Count == 3 && Children.Count == 3 &&
        Content[0] is string start && start.Trim() == "Start" &&
        ReferenceEquals(Content[1], Children[1]) &&
        Content[2] is string end && end.Trim() == "End" &&
        Children[0] is TextBlock { Text: "Start" } &&
        Children[1] is TextBlock { Text: "Center" } &&
        Children[2] is TextBlock { Text: "End" };

    protected override Size MeasureOverride(Size availableSize)
    {
        double width = 0;
        double height = 0;
        foreach (UIElement child in Children)
        {
            child.Measure(availableSize);
            width = Math.Max(width, child.DesiredSize.Width);
            height += child.DesiredSize.Height;
        }

        return new(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        double top = 0;
        foreach (UIElement child in Children)
        {
            child.Arrange(new(0, top, finalSize.Width, child.DesiredSize.Height));
            top += child.DesiredSize.Height;
        }

        return finalSize;
    }

    private void AppendContent(object value)
    {
        if (value is string text)
        {
            if (!string.IsNullOrWhiteSpace(text))
            {
                Children.Add(new TextBlock { Text = text.Trim(), Foreground = Brushes.White });
            }

            return;
        }

        if (value is not UIElement element)
        {
            throw new ArgumentException("OrderedPanel requires text or visual children.", nameof(value));
        }

        Children.Add(element);
    }

    // The sample uses this collection only for initial XAML append operations.
    private sealed class OrderedContent(OrderedPanel owner) : Collection<object>
    {
        protected override void InsertItem(int index, object item)
        {
            owner.AppendContent(item);
            base.InsertItem(index, item);
        }
    }
}
