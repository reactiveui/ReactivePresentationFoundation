using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace DecoratorRecoveryFixture;

/// <summary>Uses genuine public reference declarations without importing Microsoft implementation.</summary>
public static class Entry
{
    /// <summary>Links the exact newly reconstructed nullable-enabled override used by the SDK regression.</summary>
    /// <returns>Marker31 after actual virtual assignment and null clearing.</returns>
    public static int ProbeStrictOrdinaryOverride()
    {
        var owner = new DecoratorContentFixture.StrictCard();
        var child = new Border();
        owner.Child = child;
        var attached = ReferenceEquals(child.Parent, owner) && ReferenceEquals(VisualTreeHelper.GetParent(child), owner);
        ((Decorator)owner).Child = null!;
        return attached && owner.Child is null && child.Parent is null && VisualTreeHelper.GetParent(child) is null ? 31 : 1;
    }

    /// <summary>Checks canonical base types and ordinary virtual property shape.</summary>
    /// <returns>Marker31 for the bounded observation.</returns>
    public static int ProbeCanonicalShape()
    {
        var property = typeof(Decorator).GetProperty(nameof(Decorator.Child))!;
        return typeof(Decorator).BaseType == typeof(FrameworkElement) && typeof(Border).BaseType == typeof(Decorator) &&
            property.PropertyType == typeof(UIElement) && property.GetMethod?.IsVirtual == true &&
            property.SetMethod?.IsVirtual == true && typeof(IAddChild).IsAssignableFrom(typeof(Decorator)) ? 31 : 1;
    }

    /// <summary>Invokes the canonical virtual setter through the real markup interface.</summary>
    /// <returns>Marker31 after actual ownership and null clearing.</returns>
    public static int ProbeVirtualMarkupAndNullClear()
    {
        var owner = new VirtualDecorator();
        var child = new Border();
        ((IAddChild)owner).AddText(" \t\n");
        ((IAddChild)owner).AddChild(child);
        var attached = owner.Assignments == 1 && ReferenceEquals(owner.Child, child) &&
            ReferenceEquals(child.Parent, owner) && ReferenceEquals(VisualTreeHelper.GetParent(child), owner) && owner.SoleLogicalChildIs(child);
        ((Decorator)owner).Child = null!;
        return attached && owner.Assignments == 2 && owner.Child is null && child.Parent is null &&
            VisualTreeHelper.GetParent(child) is null ? 31 : 1;
    }

    /// <summary>Uses canonical derived Border layout overrides with a deliberately smaller return size.</summary>
    /// <returns>Marker31 if the real public layout honors both overrides and their return.</returns>
    public static int ProbeCanonicalBorderReturnedSize()
    {
        var border = new LayoutBorder { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom };
        border.Measure(new(80, 60));
        border.Arrange(new(0, 0, 80, 60));
        return border.Measures == 1 && border.Arranges == 1 && border.DesiredSize == LayoutBorder.Measured &&
            border.RenderSize == LayoutBorder.Arranged && border.ActualWidth == LayoutBorder.Arranged.Width &&
            border.ActualHeight == LayoutBorder.Arranged.Height ? 31 : 1;
    }

    /// <summary>A canonical derived logical model can adopt a child before the matching visual slot.</summary>
    /// <returns>Marker31 after both public parent routes agree.</returns>
    public static int ProbeSameOwnerLogicalPreparation()
    {
        var owner = new VirtualDecorator();
        var child = new Border();
        owner.PrepareLogical(child);
        var prepared = ReferenceEquals(child.Parent, owner) && VisualTreeHelper.GetParent(child) is null;
        owner.Child = child;
        return prepared && ReferenceEquals(child.Parent, owner) && ReferenceEquals(VisualTreeHelper.GetParent(child), owner) &&
            owner.SoleLogicalChildIs(child) ? 31 : 1;
    }

    /// <summary>Exposes only canonical protected APIs and an ordinary nonnullable override.</summary>
    private sealed class VirtualDecorator : Decorator
    {
        /// <summary>Gets the actual virtual assignment count.</summary>
        internal int Assignments { get; private set; }

        /// <inheritdoc/>
        public override UIElement Child
        {
            get => base.Child!;
            set
            {
                Assignments++;
                base.Child = value;
            }
        }

        /// <summary>Calls the real canonical protected logical helper.</summary>
        /// <param name="child">The proposed content.</param>
        internal void PrepareLogical(UIElement child) => AddLogicalChild(child);

        /// <summary>Consumes the real protected logical iterator.</summary>
        /// <param name="child">The expected actual member.</param>
        /// <returns>Whether exactly that member is present.</returns>
        internal bool SoleLogicalChildIs(UIElement child)
        {
            var iterator = LogicalChildren;
            try
            {
                return iterator.MoveNext() && ReferenceEquals(iterator.Current, child) && !iterator.MoveNext();
            }
            finally
            {
                (iterator as IDisposable)?.Dispose();
            }
        }
    }

    /// <summary>Uses genuine WPF override names without RPF legacy Core extension signatures.</summary>
    private sealed class LayoutBorder : Border
    {
        /// <summary>The independent measured result.</summary>
        internal static readonly Size Measured = new(13, 17);

        /// <summary>The independent smaller arranged result.</summary>
        internal static readonly Size Arranged = new(9, 11);

        /// <summary>Gets actual canonical measure dispatches.</summary>
        internal int Measures { get; private set; }

        /// <summary>Gets actual canonical arrange dispatches.</summary>
        internal int Arranges { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            Measures++;
            return Measured;
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            Arranges++;
            return Arranged;
        }
    }
}
