// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Arranges children along successive edges of the available space.</summary>
public class DockPanel : Panel
{
    /// <summary>Identifies the dock attached property.</summary>
    public static readonly DependencyProperty DockProperty = DependencyProperty.RegisterAttached(
        nameof(Dock),
        typeof(Dock),
        typeof(DockPanel),
        new FrameworkPropertyMetadata(Dock.Left, FrameworkPropertyMetadataOptions.None) { PropertyChangedCallback = OnDockChanged },
        static value => value is Dock.Left or Dock.Top or Dock.Right or Dock.Bottom);

    /// <summary>Identifies the last child fill dependency property.</summary>
    public static readonly DependencyProperty LastChildFillProperty = DependencyProperty.Register(
        nameof(LastChildFill),
        typeof(bool),
        typeof(DockPanel),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsArrange));

    /// <summary>Gets or sets whether the last child fills the remaining space.</summary>
    public bool LastChildFill { get => (bool)GetValue(LastChildFillProperty)!; set => SetValue(LastChildFillProperty, value); }

    /// <summary>Gets the edge to which an element is docked.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The dock edge.</returns>
    public static Dock GetDock(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (Dock)element.GetValue(DockProperty)!;
    }

    /// <summary>Sets the edge to which an element is docked.</summary>
    /// <param name="element">The element.</param>
    /// <param name="dock">The dock edge.</param>
    public static void SetDock(UIElement element, Dock dock)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(DockProperty, dock);
    }

    /// <summary>Measures children against the space left by preceding children.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The desired panel size.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        double width = 0;
        double height = 0;
        double consumedWidth = 0;
        double consumedHeight = 0;
        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                var child = enumerator.Current;
                child.Measure(new(Math.Max(0, availableSize.Width - consumedWidth), Math.Max(0, availableSize.Height - consumedHeight)));
                var desired = child.DesiredSize;
                switch (GetDock(child))
                {
                    case Dock.Left or Dock.Right:
                        {
                            var childHeight = consumedHeight + desired.Height;
                            height = Math.Max(height, childHeight);
                            consumedWidth += desired.Width;
                            break;
                        }

                    case Dock.Top or Dock.Bottom:
                        {
                            var childWidth = consumedWidth + desired.Width;
                            width = Math.Max(width, childWidth);
                            consumedHeight += desired.Height;
                            break;
                        }
                }
            }
        }
        finally
        {
            enumerator.Dispose();
        }

        return new(Math.Max(width, consumedWidth), Math.Max(height, consumedHeight));
    }

    /// <summary>Arranges children at their dock edges and optionally fills the remainder.</summary>
    /// <param name="finalSize">The final panel size.</param>
    /// <returns>The size the panel used.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        double left = 0;
        double top = 0;
        double right = 0;
        double bottom = 0;
        var dockedCount = Children.Count - (LastChildFill ? 1 : 0);
        var index = 0;
        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                ArrangeChild(enumerator.Current, finalSize, index < dockedCount, ref left, ref top, ref right, ref bottom);
                index++;
            }
        }
        finally
        {
            enumerator.Dispose();
        }

        return finalSize;
    }

    /// <summary>Arranges one child and consumes its dock edge.</summary>
    /// <param name="child">The child.</param>
    /// <param name="finalSize">The panel size.</param>
    /// <param name="isDocked">Whether the child consumes an edge.</param>
    /// <param name="left">The consumed left edge.</param>
    /// <param name="top">The consumed top edge.</param>
    /// <param name="right">The consumed right edge.</param>
    /// <param name="bottom">The consumed bottom edge.</param>
    private static void ArrangeChild(UIElement child, Size finalSize, bool isDocked, ref double left, ref double top, ref double right, ref double bottom)
    {
        var desired = child.DesiredSize;
        var x = left;
        var y = top;
        var width = Math.Max(0, finalSize.Width - left - right);
        var height = Math.Max(0, finalSize.Height - top - bottom);
        if (isDocked)
        {
            switch (GetDock(child))
            {
                case Dock.Left:
                    {
                        var dockedWidth = desired.Width;
                        left += dockedWidth;
                        width = dockedWidth;
                        break;
                    }

                case Dock.Top:
                    {
                        var dockedHeight = desired.Height;
                        top += dockedHeight;
                        height = dockedHeight;
                        break;
                    }

                case Dock.Right:
                    {
                        var dockedWidth = desired.Width;
                        right += dockedWidth;
                        x = Math.Max(0, finalSize.Width - right);
                        width = dockedWidth;
                        break;
                    }

                case Dock.Bottom:
                    {
                        var dockedHeight = desired.Height;
                        bottom += dockedHeight;
                        y = Math.Max(0, finalSize.Height - bottom);
                        height = dockedHeight;
                        break;
                    }
            }
        }

        child.Arrange(new(x, y, width, height));
    }

    /// <summary>Invalidates the owning dock panel when a child's dock changes.</summary>
    /// <param name="element">The changed element.</param>
    /// <param name="args">The property change.</param>
    private static void OnDockChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
    {
        if (element is not UIElement { ParentVisual: DockPanel parent })
        {
            return;
        }

        parent.InvalidateMeasure();
    }
}
