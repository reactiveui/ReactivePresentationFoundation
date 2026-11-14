// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides the default tree surface.</summary>
public partial class TreeView
{
    /// <summary>The default tree boundary brush.</summary>
    private static readonly Brush DefaultBorderBrush = RPF.Presentation.FrozenBrushes.Create(Color.FromRgb(171, 173, 179));

    /// <inheritdoc/>
    internal override Size MeasureControlContent(Size availableSize)
    {
        if (Template is not null)
        {
            return base.MeasureControlContent(availableSize);
        }

        var horizontal = BorderThickness.Left + BorderThickness.Right + Padding.Left + Padding.Right;
        var vertical = BorderThickness.Top + BorderThickness.Bottom + Padding.Top + Padding.Bottom;
        var items = MeasureItemPresentation(new(Math.Max(0, availableSize.Width - horizontal), Math.Max(0, availableSize.Height - vertical)));
        return new(items.Width + horizontal, items.Height + vertical);
    }

    /// <inheritdoc/>
    internal override Size ArrangeControlContent(Size finalSize)
    {
        if (Template is not null)
        {
            return base.ArrangeControlContent(finalSize);
        }

        var left = BorderThickness.Left + Padding.Left;
        var top = BorderThickness.Top + Padding.Top;
        var right = BorderThickness.Right + Padding.Right;
        var bottom = BorderThickness.Bottom + Padding.Bottom;
        ItemPresentation.Arrange(new(left, top, Math.Max(0, finalSize.Width - left - right), Math.Max(0, finalSize.Height - top - bottom)));
        return finalSize;
    }

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (Template is not null)
        {
            return;
        }

        var width = RenderSize.Width;
        var height = RenderSize.Height;
        var thickness = BorderThickness;
        drawingContext.DrawRectangle(Background, null, new(0, 0, width, height));
        drawingContext.DrawRectangle(BorderBrush, null, new(0, 0, Math.Min(width, thickness.Left), height));
        drawingContext.DrawRectangle(BorderBrush, null, new(Math.Max(0, width - thickness.Right), 0, Math.Min(width, thickness.Right), height));
        drawingContext.DrawRectangle(BorderBrush, null, new(0, 0, width, Math.Min(height, thickness.Top)));
        drawingContext.DrawRectangle(BorderBrush, null, new(0, Math.Max(0, height - thickness.Bottom), width, Math.Min(height, thickness.Bottom)));
    }
}
