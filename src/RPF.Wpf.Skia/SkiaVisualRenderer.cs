// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Provides skia visual renderer behavior.</summary>
public sealed class SkiaVisualRenderer
{
    /// <summary>Caches native image handles for the lifetime of each bitmap snapshot.</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<System.Windows.Media.Imaging.BitmapSource, SKImage> Images = new();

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
            if (visual is RPF.Presentation.IVisualLayoutClipProvider { LayoutClip: { } layoutClip })
            {
                canvas.ClipRect(new((float)layoutClip.X, (float)layoutClip.Y, (float)layoutClip.Right, (float)layoutClip.Bottom));
            }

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
                RenderCommand(canvas, command);
            }

            foreach (var child in visual.VisualChildren)
            {
                if (!IsEmbeddedVisual(drawing.Commands, child))
                {
                    Render(child, canvas);
                }
            }
        }
        finally
        {
            canvas.RestoreToCount(savedState);
        }
    }

    /// <summary>Checks whether the visual was already rendered by an embedded command.</summary>
    /// <param name="commands">The drawing commands.</param>
    /// <param name="visual">The child visual.</param>
    /// <returns>Whether the child was rendered.</returns>
    private static bool IsEmbeddedVisual(IReadOnlyList<DrawCommand> commands, Visual visual)
    {
        foreach (var command in commands)
        {
            if (command is VisualDrawCommand embedded && ReferenceEquals(embedded.Visual, visual))
            {
                return true;
            }
        }

        return false;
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

    /// <summary>Draws one retained command within the current canvas state.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="command">The drawing command.</param>
    private void RenderCommand(SKCanvas canvas, DrawCommand command)
    {
        if (command is RectangleDrawCommand rectangle)
        {
            DrawRectangle(canvas, rectangle);
        }
        else if (command is TextDrawCommand text)
        {
            using var paint = CreatePaint(text.Foreground);
            using var font = new SKFont(SkiaFontProvider.Default, (float)text.FontSize);
            if (SkiaFontProvider.Covers(font, text.Text))
            {
                canvas.DrawText(text.Text, (float)text.Origin.X, (float)text.Origin.Y + font.Metrics.CapHeight, SKTextAlign.Left, font, paint);
            }
            else
            {
                using var layout = SkiaTextLayout.Create(text.Text, text.FontSize, SkiaFontProvider.DefaultTypeface);
                layout.Draw(canvas, (float)text.Origin.X, (float)text.Origin.Y, (float)text.FontSize, paint);
            }
        }
        else if (command is FormattedTextDrawCommand formatted)
        {
            using var paint = CreatePaint(formatted.Text.Foreground);
            using var layout = SkiaTextLayout.Create(formatted.Text.Text, formatted.Text.FontSize, formatted.Text.Typeface);
            layout.Draw(canvas, (float)formatted.Origin.X, (float)formatted.Origin.Y, (float)formatted.Text.FontSize, paint);
        }
        else if (command is VisualDrawCommand embedded)
        {
            Render(embedded.Visual, canvas);
        }
        else if (command is ImageDrawCommand image)
        {
            if (image.ImageSource is not System.Windows.Media.Imaging.BitmapSource bitmap)
            {
                throw new NotSupportedException("Only bitmap image sources can be rendered.");
            }

            var cached = Images.GetValue(bitmap, static source => SKImage.FromEncodedData(source.GetEncodedBytes()) ?? throw new FormatException("The bitmap pixels cannot be decoded."));
            var destination = new SKRect((float)image.Rect.X, (float)image.Rect.Y, (float)(image.Rect.X + image.Rect.Width), (float)(image.Rect.Y + image.Rect.Height));
            canvas.DrawImage(cached, destination, new SKSamplingOptions(SKFilterMode.Linear));
        }
        else if (command is ClipDrawCommand clip)
        {
            _ = canvas.Save();
            canvas.ClipRect(new((float)clip.Rect.X, (float)clip.Rect.Y, (float)(clip.Rect.X + clip.Rect.Width), (float)(clip.Rect.Y + clip.Rect.Height)));
        }
        else if (command is PopDrawCommand)
        {
            canvas.Restore();
        }
    }
}
