// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace System.Windows.Controls;

/// <summary>Draws selected visual content without acquiring its logical or visual ownership.</summary>
/// <param name="source">The selected content visual.</param>
internal sealed class ComboBoxSelectionVisual(UIElement source) : FrameworkElement
{
    /// <summary>Gets the selected visual represented by this retained projection.</summary>
    internal UIElement Source => source;

    /// <summary>Tracks live source invalidation only while the projection belongs to the face.</summary>
    protected override void OnVisualParentChanged()
    {
        source.Invalidated -= HandleSourceInvalidated;
        if (ParentVisual is not null)
        {
            source.Invalidated += HandleSourceInvalidated;
        }

        base.OnVisualParentChanged();
    }

    /// <summary>Measures the source without adding it to a second tree.</summary>
    /// <param name="availableSize">The available face space.</param>
    /// <returns>The selected content's desired size.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        source.Measure(availableSize);
        if (source.RenderSize == default)
        {
            source.Arrange(new(0, 0, source.DesiredSize.Width, source.DesiredSize.Height));
        }

        return source.DesiredSize;
    }

    /// <summary>Draws content in local coordinates while leaving the item container as its parent.</summary>
    /// <param name="drawingContext">The face drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        source.RenderDrawing(drawingContext);
        foreach (var child in source.DrawingChildren)
        {
            drawingContext.DrawVisual(child);
        }
    }

    /// <summary>Refreshes layout and drawing after the underlying selected visual changes.</summary>
    /// <param name="sender">The selected visual.</param>
    /// <param name="args">The invalidation event.</param>
    private void HandleSourceInvalidated(object? sender, EventArgs args) => InvalidateMeasure();
}
