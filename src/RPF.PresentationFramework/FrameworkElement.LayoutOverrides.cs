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
        var arrangedSize = ArrangeOverride(finalSize);
        RenderSize = arrangedSize;
        if (arrangedSize.Equals(finalSize))
        {
            return;
        }

        const double CenterDivisor = 2;
        var horizontal = finalSize.Width - arrangedSize.Width;
        var vertical = finalSize.Height - arrangedSize.Height;
        var offsetX = HorizontalAlignment switch
        {
            HorizontalAlignment.Left => 0,
            HorizontalAlignment.Right => horizontal,
            HorizontalAlignment.Stretch when horizontal < 0 => 0,
            _ => horizontal / CenterDivisor,
        };
        var offsetY = VerticalAlignment switch
        {
            VerticalAlignment.Top => 0,
            VerticalAlignment.Bottom => vertical,
            VerticalAlignment.Stretch when vertical < 0 => 0,
            _ => vertical / CenterDivisor,
        };
        Bounds = new(Bounds.X + offsetX, Bounds.Y + offsetY, arrangedSize.Width, arrangedSize.Height);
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
