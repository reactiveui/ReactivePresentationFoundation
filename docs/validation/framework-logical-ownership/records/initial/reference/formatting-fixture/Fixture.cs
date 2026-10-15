using System.Collections;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

public static class LogicalFormattingReferenceFixture
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int Verify()
    {
        var owner = new FormattingOwner();
        owner.SetValue(TextElement.ForegroundProperty, Brushes.Red);
        owner.SetValue(TextElement.FontSizeProperty, 21d);
        var child = new Run("actual logical formatting");
        owner.Attach(child);
        if (!ReferenceEquals(child.Parent, owner) || !ReferenceEquals(child.Foreground, Brushes.Red) || child.FontSize != 21) return 1;
        owner.SetValue(TextElement.ForegroundProperty, Brushes.Blue);
        owner.SetValue(TextElement.FontSizeProperty, 27d);
        if (!ReferenceEquals(child.Foreground, Brushes.Blue) || child.FontSize != 27) return 2;
        child.Foreground = Brushes.Green;
        owner.SetValue(TextElement.ForegroundProperty, Brushes.Red);
        if (!ReferenceEquals(child.Foreground, Brushes.Green)) return 3;
        child.ClearValue(TextElement.ForegroundProperty);
        if (!ReferenceEquals(child.Foreground, Brushes.Red)) return 4;
        owner.Detach(child);
        return child.Parent is null && ReferenceEquals(child.Foreground, Brushes.Black) && child.FontSize == 12 ? 31 : 5;
    }
}

public sealed class FormattingOwner : FrameworkElement
{
    private readonly List<object> _children = new();
    protected override IEnumerator LogicalChildren => _children.GetEnumerator();
    public void Attach(object child) { _children.Add(child); AddLogicalChild(child); }
    public void Detach(object child) { _children.Remove(child); RemoveLogicalChild(child); }
}
