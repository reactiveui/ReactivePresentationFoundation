// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Draws the deferred resize location with a style or control template.</summary>
internal sealed class GridSplitterPreview : Control
{
    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (Template is not null)
        {
            return;
        }

        drawingContext.DrawRectangle(Background ?? Brushes.Gray, null, new(0, 0, RenderSize.Width, RenderSize.Height));
    }
}
