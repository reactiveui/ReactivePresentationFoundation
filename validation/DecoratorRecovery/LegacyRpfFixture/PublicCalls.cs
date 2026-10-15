using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DecoratorLegacyRpfFixture;

/// <summary>Preserves real pre-Decorator RPF MemberRefs and protected Core extension dispatch.</summary>
public static class Entry
{
    /// <summary>Uses old Border.Child getter/setter calls without naming the future Decorator base.</summary>
    /// <returns>Marker31 for actual visual attachment and removal.</returns>
    public static int ProbeLegacyBorderChildMemberRefs()
    {
        var owner = new Border();
        var child = new FrameworkElement();
        owner.Child = child;
        var attached = ReferenceEquals(owner.Child, child) && ReferenceEquals(VisualTreeHelper.GetParent(child), owner);
        owner.Child = null;
        return attached && owner.Child is null && VisualTreeHelper.GetParent(child) is null ? 31 : 1;
    }

    /// <summary>Uses old protected Core overrides and their real base calls on both products unchanged.</summary>
    /// <returns>Marker31 only for exactly one real child layout through the retained legacy hooks.</returns>
    public static int ProbeLegacyCoreBaseDispatch()
    {
        var child = new LegacyChild();
        var owner = new LegacyBorder { Child = child, Padding = new Thickness(2) };
        owner.Measure(new(80, 60));
        owner.Arrange(new(0, 0, 80, 60));
        return owner.Measures == 1 && owner.Arranges == 1 && child.Measures == 1 && child.Arranges == 1 &&
            owner.DesiredSize == new Size(7, 9) && ReferenceEquals(owner.Child, child) ? 31 : 1;
    }

    private sealed class LegacyBorder : Border
    {
        internal int Measures { get; private set; }

        internal int Arranges { get; private set; }

        protected override Size MeasureCore(Size availableSize)
        {
            Measures++;
            return base.MeasureCore(availableSize);
        }

        protected override void ArrangeCore(Size finalSize)
        {
            Arranges++;
            base.ArrangeCore(finalSize);
        }
    }

    private sealed class LegacyChild : UIElement
    {
        internal int Measures { get; private set; }

        internal int Arranges { get; private set; }

        protected override Size MeasureCore(Size availableSize)
        {
            Measures++;
            return new(3, 5);
        }

        protected override void ArrangeCore(Size finalSize) => Arranges++;
    }
}
