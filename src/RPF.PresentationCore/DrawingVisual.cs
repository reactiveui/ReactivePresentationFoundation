// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides drawing visual behavior.</summary>
public sealed partial class DrawingVisual : Visual
{
    /// <summary>Stores the drawing.</summary>
    private IReadOnlyList<DrawCommand> _drawing = [];

    /// <summary>Performs the render open operation.</summary>
    /// <returns>The operation result.</returns>
    public DrawingContext RenderOpen() => new(commands =>
        {
            ObserveRetainedBrushes(commands);
            _drawing = commands;
            InvalidateVisual();
        });

    /// <summary>Performs the render drawing operation.</summary>
    /// <param name = "context">The context value.</param>
    public override void RenderDrawing(DrawingContext context)
    {
        base.RenderDrawing(context);
        foreach (var command in _drawing)
        {
            if (command is RectangleDrawCommand rectangle)
            {
                context.DrawRoundedRectangle(rectangle.Brush, rectangle.Pen, rectangle.Rect, rectangle.RadiusX, rectangle.RadiusY);
            }
            else if (command is TextDrawCommand text)
            {
                context.DrawText(text.Text, text.Foreground, text.FontSize, text.Origin);
            }
            else if (command is FormattedTextDrawCommand formatted)
            {
                context.DrawText(formatted.Text, formatted.Origin);
            }
        }
    }
}
