// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Provides skia visual renderer behavior.</summary>
public sealed class SkiaVisualRenderer
{
    /// <summary>Performs the render operation.</summary>
    /// <param name = "visual">The visual value.</param>
    /// <param name = "canvas">The canvas value.</param>
    public void Render(Visual visual, SKCanvas canvas)
    {
        ArgumentNullException.ThrowIfNull(visual);
        ArgumentNullException.ThrowIfNull(canvas);
        if (visual is UIElement { Visibility: not Visibility.Visible })
        {
            return;
        }

        var savedState = canvas.Save();
        try
        {
            canvas.Translate((float)visual.Bounds.X, (float)visual.Bounds.Y);
            using var opacity = visual is UIElement element && element.Opacity < 1
                ? new SKPaint { Color = SKColors.White.WithAlpha((byte)Math.Round(Math.Clamp(element.Opacity, 0, 1) * byte.MaxValue)) }
                : null;
            if (opacity is not null)
            {
                _ = canvas.SaveLayer(opacity);
            }

            using var drawing = new DrawingContext();
            visual.RenderDrawing(drawing);
            foreach (var command in drawing.Commands)
            {
                if (command is RectangleDrawCommand rectangle)
                {
                    DrawRectangle(canvas, rectangle);
                }
                else if (command is TextDrawCommand text)
                {
                    using var paint = CreatePaint(text.Foreground);
                    using var font = new SKFont(SkiaFontProvider.Default, (float)text.FontSize);
                    canvas.DrawText(text.Text, (float)text.Origin.X, (float)text.Origin.Y + font.Metrics.CapHeight, SKTextAlign.Left, font, paint);
                }
            }

            foreach (var child in visual.VisualChildren)
            {
                Render(child, canvas);
            }
        }
        finally
        {
            canvas.RestoreToCount(savedState);
        }
    }

    /// <summary>Performs the draw rectangle operation.</summary>
    /// <param name = "canvas">The canvas value.</param>
    /// <param name = "command">The command value.</param>
    private static void DrawRectangle(SKCanvas canvas, RectangleDrawCommand command)
    {
        var rect = new SKRect((float)command.Rect.X, (float)command.Rect.Y, (float)(command.Rect.X + command.Rect.Width), (float)(command.Rect.Y + command.Rect.Height));
        if (command.Brush is not null)
        {
            using var fill = CreatePaint(command.Brush);
            canvas.DrawRoundRect(rect, (float)command.RadiusX, (float)command.RadiusY, fill);
        }

        if (command.Pen is not { } pen)
        {
            return;
        }

        using var stroke = CreatePaint(pen.Brush);
        stroke.Style = SKPaintStyle.Stroke;
        stroke.StrokeWidth = (float)pen.Thickness;
        canvas.DrawRoundRect(rect, (float)command.RadiusX, (float)command.RadiusY, stroke);
    }

    /// <summary>Performs the create paint operation.</summary>
    /// <param name = "brush">The brush value.</param>
    /// <returns>The operation result.</returns>
    private static SKPaint CreatePaint(Brush brush)
    {
        var color = brush is SolidColorBrush solid ? solid.Color : throw new NotSupportedException("Only solid color brushes can be rendered.");
        return new SKPaint
        {
            Color = new(color.R, color.G, color.B, (byte)Math.Round(color.A * brush.Opacity)),
            IsAntialias = true
        };
    }
}
