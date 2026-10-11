namespace RPF.Wpf.Skia;

public sealed class SkiaVisualRenderer
{
    public void Render(Visual visual, SKCanvas canvas)
    {
        ArgumentNullException.ThrowIfNull(visual);
        ArgumentNullException.ThrowIfNull(canvas);
        canvas.Save();
        try
        {
            canvas.Translate((float)visual.Bounds.X, (float)visual.Bounds.Y);
            using var drawing = new DrawingContext();
            visual.RenderDrawing(drawing);
            foreach (var command in drawing.Commands)
            {
                switch (command)
                {
                    case RectangleDrawCommand rectangle:
                        DrawRectangle(canvas, rectangle);
                        break;
                    case TextDrawCommand text:
                        using (var paint = CreatePaint(text.Foreground))
                        using (var font = new SKFont(SkiaFontProvider.Default, (float)text.FontSize))
                        {
                            canvas.DrawText(text.Text, (float)text.Origin.X, (float)text.Origin.Y + font.Metrics.CapHeight, SKTextAlign.Left, font, paint);
                        }

                        break;
                }
            }

            foreach (var child in visual.VisualChildren)
            {
                Render(child, canvas);
            }
        }
        finally
        {
            canvas.Restore();
        }
    }

    private static void DrawRectangle(SKCanvas canvas, RectangleDrawCommand command)
    {
        var rect = new SKRect((float)command.Rect.X, (float)command.Rect.Y, (float)(command.Rect.X + command.Rect.Width), (float)(command.Rect.Y + command.Rect.Height));
        if (command.Brush is not null)
        {
            using var fill = CreatePaint(command.Brush);
            canvas.DrawRoundRect(rect, (float)command.RadiusX, (float)command.RadiusY, fill);
        }

        if (command.Pen is { } pen)
        {
            using var stroke = CreatePaint(pen.Brush);
            stroke.Style = SKPaintStyle.Stroke;
            stroke.StrokeWidth = (float)pen.Thickness;
            canvas.DrawRoundRect(rect, (float)command.RadiusX, (float)command.RadiusY, stroke);
        }
    }

    private static SKPaint CreatePaint(Brush brush)
    {
        var color = brush is SolidColorBrush solid ? solid.Color : throw new NotSupportedException("Only solid color brushes can be rendered.");
        return new SKPaint { Color = new SKColor(color.R, color.G, color.B, color.A), IsAntialias = true };
    }
}



