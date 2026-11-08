// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides the WPF layout override contract for custom elements.</summary>
public partial class FrameworkElement
{
    /// <summary>Calls the custom element's measurement hook.</summary>
    /// <param name="availableSize">The available content space.</param>
    /// <returns>The desired content size.</returns>
    protected override Size MeasureCore(Size availableSize) => MeasureOverride(availableSize);

    /// <summary>Measures the custom element's content.</summary>
    /// <param name="availableSize">The available content space.</param>
    /// <returns>The desired content size.</returns>
    protected virtual Size MeasureOverride(Size availableSize) => base.MeasureCore(availableSize);

    /// <summary>Calls the custom element's arrangement hook and aligns its returned size.</summary>
    /// <param name="finalSize">The allocated content size.</param>
    protected override void ArrangeCore(Size finalSize)
    {
        var slot = ArrangingSlot;
        var margin = Margin;
        var arrangedSize = ArrangeOverride(finalSize);
        RenderSize = arrangedSize;
        if (arrangedSize.Equals(finalSize))
        {
            return;
        }

        var ink = new Size(Math.Min(arrangedSize.Width, _arrangeMaximumSize.Width), Math.Min(arrangedSize.Height, _arrangeMaximumSize.Height));
        var offset = GetLayoutAlignmentOffset(GetLayoutClippingSize(slot.Size, margin), ink);
        Bounds = new(slot.X + margin.Left + offset.X, slot.Y + margin.Top + offset.Y, arrangedSize.Width, arrangedSize.Height);
    }

    /// <summary>Arranges the custom element's content.</summary>
    /// <param name="finalSize">The allocated content size.</param>
    /// <returns>The actual content size.</returns>
    protected virtual Size ArrangeOverride(Size finalSize)
    {
        base.ArrangeCore(finalSize);
        return finalSize;
    }
}
