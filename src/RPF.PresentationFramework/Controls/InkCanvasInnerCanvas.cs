// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
namespace System.Windows.Controls;

/// <summary>Hosts the child elements of an <see cref="InkCanvas"/> and lays them out using its attached offsets.</summary>
internal sealed class InkCanvasInnerCanvas : Panel
{
    /// <summary>The ink canvas that logically owns the children.</summary>
    private readonly InkCanvas _owner;

    /// <summary>Initializes a new instance of the <see cref="InkCanvasInnerCanvas"/> class.</summary>
    /// <param name="owner">The owning ink canvas.</param>
    internal InkCanvasInnerCanvas(InkCanvas owner) => _owner = owner;

    /// <summary>Measures the children without contributing to the desired size.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>An empty size.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        var infinite = new Size(double.PositiveInfinity, double.PositiveInfinity);
        foreach (UIElement child in InternalChildren)
        {
            child?.Measure(infinite);
        }

        return default;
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

    /// <inheritdoc/>
    protected override UIElementCollection CreateUIElementCollection(FrameworkElement logicalParent) => base.CreateUIElementCollection(_owner);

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
