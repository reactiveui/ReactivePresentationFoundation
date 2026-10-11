// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Controls/InkCanvasInnerCanvas.cs.
using System.Collections;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Hosts the child elements of an <see cref="InkCanvas"/> and lays them out using its attached offsets, as the canvas of the ink canvas tree does.</summary>
internal sealed class InkCanvasInnerCanvas : Panel
{
    /// <summary>The ink canvas that logically owns the children.</summary>
    private readonly InkCanvas _owner;

    /// <summary>Initializes a new instance of the <see cref="InkCanvasInnerCanvas"/> class.</summary>
    /// <param name="owner">The owning ink canvas.</param>
    internal InkCanvasInnerCanvas(InkCanvas owner) => _owner = owner;

    /// <summary>Gets the ink canvas that owns the children.</summary>
    internal InkCanvas InkCanvas => _owner;

    /// <summary>Gets the logical children of the panel, which the ink canvas reports as its own.</summary>
    internal IEnumerator PrivateLogicalChildren => base.LogicalChildren;

    /// <summary>Gets the logical children, which are none: the ink canvas is the logical parent of the hosted elements.</summary>
    protected internal override IEnumerator LogicalChildren => EmptyLogicalChildren;

    /// <summary>Finds the child of the panel that is hit at a point.</summary>
    /// <param name="point">The point in the coordinates of the panel.</param>
    /// <returns>The hit child, or <see langword="null"/> when no child is hit.</returns>
    internal UIElement? HitTestOnElements(Point point)
    {
        var hit = VisualTreeHelper.HitTest(this, point);
        DependencyObject? current = hit?.VisualHit;
        while (current is not null)
        {
            var parent = VisualTreeHelper.GetParent(current);
            if (ReferenceEquals(parent, this))
            {
                return current as UIElement;
            }

            current = parent;
        }

        return null;
    }

    /// <summary>Removes an element that leaves the panel from the selection and tells the ink canvas about the change.</summary>
    /// <param name="visualAdded">The added child, if any.</param>
    /// <param name="visualRemoved">The removed child, if any.</param>
    protected internal override void OnVisualChildrenChanged(DependencyObject? visualAdded, DependencyObject? visualRemoved)
    {
        base.OnVisualChildrenChanged(visualAdded, visualRemoved);
        if (visualRemoved is not UIElement removed)
        {
            return;
        }

        _owner.RemoveSelectedElement(removed);
    }

    /// <summary>Measures the children and reports the extent they need, honouring only the left and top offsets.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The size the children need.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        var infinite = new Size(double.PositiveInfinity, double.PositiveInfinity);
        var size = default(Size);
        foreach (UIElement child in InternalChildren)
        {
            if (child is null)
            {
                continue;
            }

            child.Measure(infinite);
            var left = InkCanvas.GetLeft(child);
            var top = InkCanvas.GetTop(child);
            size.Width = Math.Max(size.Width, (double.IsNaN(left) ? 0 : left) + child.DesiredSize.Width);
            size.Height = Math.Max(size.Height, (double.IsNaN(top) ? 0 : top) + child.DesiredSize.Height);
        }

        return size;
    }

    /// <summary>Arranges the children at their attached offsets.</summary>
    /// <param name="finalSize">The final size.</param>
    /// <returns>The size that was used.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (UIElement child in InternalChildren)
        {
            if (child is null)
            {
                continue;
            }

            var desired = child.DesiredSize;
            var x = ResolveOffset(InkCanvas.GetLeft(child), InkCanvas.GetRight(child), finalSize.Width - desired.Width);
            var y = ResolveOffset(InkCanvas.GetTop(child), InkCanvas.GetBottom(child), finalSize.Height - desired.Height);
            child.Arrange(new(x, y, desired.Width, desired.Height));
        }

        return finalSize;
    }

    /// <summary>Invalidates the measure of the panel when the size a child needs changes.</summary>
    /// <param name="child">The child.</param>
    protected override void OnChildDesiredSizeChanged(UIElement child)
    {
        base.OnChildDesiredSizeChanged(child);
        InvalidateMeasure();
    }

    /// <inheritdoc/>
    protected override UIElementCollection CreateUIElementCollection(FrameworkElement logicalParent) => base.CreateUIElementCollection(_owner);

    /// <summary>Clips to the layout slot only when clipping is on, because the panel grows with its ink.</summary>
    /// <param name="layoutSlotSize">The size of the layout slot.</param>
    /// <returns>The clip, or <see langword="null"/>.</returns>
    protected override Geometry? GetLayoutClip(Size layoutSlotSize) => ClipToBounds ? base.GetLayoutClip(layoutSlotSize) : null;

    /// <summary>Resolves a position from the near and far attached offsets.</summary>
    /// <param name="near">The left or top offset.</param>
    /// <param name="far">The right or bottom offset.</param>
    /// <param name="slack">The free space left after the child.</param>
    /// <returns>The resolved position.</returns>
    private static double ResolveOffset(double near, double far, double slack)
    {
        if (!double.IsNaN(near))
        {
            return near;
        }

        return double.IsNaN(far) ? 0 : slack - far;
    }
}
