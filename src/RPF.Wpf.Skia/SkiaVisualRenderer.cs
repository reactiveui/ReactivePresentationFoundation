// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;

namespace RPF.Wpf.Skia;

/// <summary>Provides skia visual renderer behavior.</summary>
public sealed partial class SkiaVisualRenderer
{
    /// <summary>The number of radii spanning an ellipse diameter.</summary>
    private const float EllipseDiameterScale = 2;

    /// <summary>Caches native image handles for the lifetime of each bitmap snapshot.</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<System.Windows.Media.Imaging.BitmapSource, SKImage> Images = new();

    /// <summary>Caches native image handles for the lifetime of each raw pixel snapshot.</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<RPF.Presentation.RgbaBitmapSource, SKImage> RgbaImages = new();

    /// <summary>Performs the render operation.</summary>
    /// <param name = "visual">The visual value.</param>
    /// <param name = "canvas">The canvas value.</param>
    public void Render(Visual visual, SKCanvas canvas)
    {
        ArgumentNullException.ThrowIfNull(visual);
        ArgumentNullException.ThrowIfNull(canvas);
        visual.VerifyAccess();
        var scope = BeginViewportRender(visual);
        ExceptionDispatchInfo? failure = null;
        try
        {
            RenderVisual(visual, canvas);
            RenderFocusVisual(this, visual, canvas);
        }
        catch (Exception error)
        {
            failure = ExceptionDispatchInfo.Capture(error);
        }
        finally
        {
            try
            {
                CompleteViewportRender(scope);
            }
            catch (Exception error)
            {
                failure ??= ExceptionDispatchInfo.Capture(error);
            }
        }

        failure?.Throw();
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
            using var fill = SkiaBrushPaintFactory.Create(command.Brush, command.Rect);
            canvas.DrawRoundRect(rect, (float)command.RadiusX, (float)command.RadiusY, fill);
        }

        if (command.Pen is not { Brush: { } } pen)
        {
            return;
        }

        using var stroke = SkiaBrushPaintFactory.Create(pen.Brush, command.Rect);
        stroke.Style = SKPaintStyle.Stroke;
        stroke.StrokeWidth = (float)pen.Thickness;
        canvas.DrawRoundRect(rect, (float)command.RadiusX, (float)command.RadiusY, stroke);
    }

    /// <summary>Draws one retained rectangle or ellipse geometry using its live values.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="command">The live geometry command.</param>
    private static void DrawGeometry(SKCanvas canvas, GeometryDrawCommand command)
    {
        var bounds = command.Geometry.Bounds;
        if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        var rectangle = new SKRect((float)bounds.X, (float)bounds.Y, (float)bounds.Right, (float)bounds.Bottom);
        if (command.Brush is not null)
        {
            using var fill = SkiaBrushPaintFactory.Create(command.Brush, bounds);
            DrawGeometryShape(canvas, command.Geometry, rectangle, fill);
        }

        if (command.Pen is not { Brush: { } } pen)
        {
            return;
        }

        using var stroke = SkiaBrushPaintFactory.Create(pen.Brush, bounds);
        stroke.Style = SKPaintStyle.Stroke;
        stroke.StrokeWidth = (float)pen.Thickness;
        DrawGeometryShape(canvas, command.Geometry, rectangle, stroke);
    }

    /// <summary>Dispatches a supported geometry shape to Skia.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="geometry">The live geometry.</param>
    /// <param name="bounds">The current bounds.</param>
    /// <param name="paint">The fill or stroke paint.</param>
    private static void DrawGeometryShape(SKCanvas canvas, Geometry geometry, SKRect bounds, SKPaint paint)
    {
        if (geometry is EllipseGeometry)
        {
            canvas.DrawOval(bounds, paint);
            return;
        }

        if (geometry is RectangleGeometry rectangle)
        {
            canvas.DrawRoundRect(bounds, (float)rectangle.RadiusX, (float)rectangle.RadiusY, paint);
            return;
        }

        throw new NotSupportedException($"Geometry type '{geometry.GetType().FullName}' cannot be rendered.");
    }

    /// <summary>Draws an immutable raw or encoded image snapshot.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="command">The image drawing command.</param>
    private static void DrawImage(SKCanvas canvas, ImageDrawCommand command)
    {
        SKImage cached;
        if (command.ImageSource is RPF.Presentation.RgbaBitmapSource rgba)
        {
            cached = RgbaImages.GetValue(rgba, CreateRgbaImage);
        }
        else if (command.ImageSource is System.Windows.Media.Imaging.BitmapSource bitmap)
        {
            cached = Images.GetValue(bitmap, static source => SKImage.FromEncodedData(source.GetEncodedBytes())
                ?? throw new FormatException("The bitmap pixels cannot be decoded."));
        }
        else
        {
            throw new NotSupportedException("Only raw RGBA and encoded bitmap image sources can be rendered.");
        }

        var rect = command.Rect;
        var destination = new SKRect((float)rect.X, (float)rect.Y, (float)rect.Right, (float)rect.Bottom);
        canvas.DrawImage(cached, destination, new SKSamplingOptions(SKFilterMode.Linear));
    }

    /// <summary>Copies a raw snapshot into Skia-owned pixel memory.</summary>
    /// <param name="source">The immutable RGBA8888 snapshot with unpremultiplied alpha.</param>
    /// <returns>The native image retained by the source cache.</returns>
    private static SKImage CreateRgbaImage(RPF.Presentation.RgbaBitmapSource source)
    {
        var info = new SKImageInfo(source.PixelWidth, source.PixelHeight, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        using var bitmap = new SKBitmap(info, source.RowBytes);
        source.CopyPixels(bitmap.GetPixelSpan());
        bitmap.SetImmutable();
        return SKImage.FromBitmap(bitmap) ?? throw new InvalidOperationException("The RGBA pixels cannot be uploaded.");
    }

    /// <summary>Copies one leased native frame into a scoped Skia image, then releases both deterministically.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="command">The live playback source.</param>
    private static void DrawVideo(SKCanvas canvas, VideoDrawCommand command)
    {
        using var lease = command.AcquireFrame();
        if (lease is null)
        {
            return;
        }

        var frame = lease.Descriptor;
        frame.Validate(RPF.Media.MediaResourceBudget.Default.VideoBytes);
        if (frame.RowBytes > int.MaxValue || lease.PixelAddress == 0)
        {
            throw new InvalidDataException("The media frame stride/address cannot be represented by Skia.");
        }

        var info = new SKImageInfo(frame.Width, frame.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        using var image = SKImage.FromPixelCopy(info, lease.PixelAddress, (int)frame.RowBytes)
            ?? throw new InvalidOperationException("The media frame could not be uploaded to Skia.");
        var rectangle = command.GetRectangle();
        canvas.DrawImage(image, new SKRect((float)rectangle.X, (float)rectangle.Y, (float)rectangle.Right, (float)rectangle.Bottom), new SKSamplingOptions(SKFilterMode.Linear));
    }

    /// <summary>Creates the existing opacity layer paint for one visual.</summary>
    /// <param name="visual">The visual whose opacity applies to its commands and descendants.</param>
    /// <returns>The opacity paint, or null when no opacity layer is needed.</returns>
    private static SKPaint? CreateVisualOpacity(Visual visual) => visual is UIElement element && element.Opacity < 1
        ? new SKPaint { Color = SKColors.White.WithAlpha((byte)Math.Round(Math.Clamp(element.Opacity, 0, 1) * byte.MaxValue)) }
        : null;

    /// <summary>Draws retained plain text using the direct or shaped path.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="text">The retained text command.</param>
    private static void DrawText(SKCanvas canvas, TextDrawCommand text)
    {
        using var font = new SKFont(SkiaFontProvider.Default, (float)text.FontSize);
        if (SkiaFontProvider.Covers(font, text.Text))
        {
            var bounds = new Rect(text.Origin.X, text.Origin.Y, font.MeasureText(text.Text), font.Spacing);
            using var paint = SkiaBrushPaintFactory.Create(text.Foreground, bounds);
            canvas.DrawText(text.Text, (float)text.Origin.X, (float)text.Origin.Y + font.Metrics.CapHeight, SKTextAlign.Left, font, paint);
        }
        else
        {
            using var layout = SkiaTextLayout.Create(text.Text, text.FontSize, SkiaFontProvider.DefaultTypeface);
            var bounds = new Rect(text.Origin.X, text.Origin.Y, layout.Width, layout.Height);
            using var paint = SkiaBrushPaintFactory.Create(text.Foreground, bounds);
            layout.Draw(canvas, (float)text.Origin.X, (float)text.Origin.Y, (float)text.FontSize, paint);
        }
    }

    /// <summary>Pushes a live rectangular or rounded-rectangular drawing clip.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="clip">The retained clip command.</param>
    private static void PushClip(SKCanvas canvas, ClipDrawCommand clip)
    {
        var clipBounds = clip.CurrentRect;
        var clipRect = new SKRect(
            (float)clipBounds.X,
            (float)clipBounds.Y,
            (float)(clipBounds.X + clipBounds.Width),
            (float)(clipBounds.Y + clipBounds.Height));
        _ = canvas.Save();
        if (clip.IsEllipse)
        {
            using var ellipseClip = new SKRoundRect(
                clipRect,
                clipRect.Width / EllipseDiameterScale,
                clipRect.Height / EllipseDiameterScale);
            canvas.ClipRoundRect(ellipseClip, antialias: true);
        }
        else if (clip.CurrentRadiusX > 0 && clip.CurrentRadiusY > 0)
        {
            using var roundedClip = new SKRoundRect(
                clipRect,
                (float)clip.CurrentRadiusX,
                (float)clip.CurrentRadiusY);
            canvas.ClipRoundRect(roundedClip, antialias: true);
        }
        else
        {
            canvas.ClipRect(clipRect);
        }
    }

    /// <summary>Computes a descendant's origin in the root's containing canvas.</summary>
    /// <param name="root">The render root.</param>
    /// <param name="descendant">The candidate descendant.</param>
    /// <param name="offset">The resulting position.</param>
    /// <returns>Whether the candidate belongs to the render root.</returns>
    private static bool TryGetRootOffset(Visual root, Visual descendant, out Point offset)
    {
        var x = 0D;
        var y = 0D;
        for (var current = descendant; current is not null; current = current.VisualParent)
        {
            x += current.Bounds.X;
            y += current.Bounds.Y;
            if (ReferenceEquals(current, root))
            {
                offset = new(x, y);
                return true;
            }
        }

        offset = default;
        return false;
    }

    /// <summary>Draws the detached focus cue above the completed visual tree.</summary>
    /// <param name="renderer">The renderer used for the composed cue.</param>
    /// <param name="root">The rendered root.</param>
    /// <param name="canvas">The target canvas.</param>
    private static void RenderFocusVisual(SkiaVisualRenderer renderer, Visual root, SKCanvas canvas)
    {
        if (System.Windows.Input.Keyboard.FocusedElement is not Visual focused ||
            focused is not RPF.Presentation.IFocusVisualProvider provider ||
            provider.CreateFocusVisual() is not { } cue ||
            !TryGetRootOffset(root, focused, out var offset))
        {
            return;
        }

        var savedState = canvas.Save();
        try
        {
            canvas.Translate((float)offset.X, (float)offset.Y);
            renderer.RenderVisual(cue, canvas);
        }
        finally
        {
            canvas.RestoreToCount(savedState);
        }
    }

    /// <summary>Walks one root without creating nested lifetime scopes for ordinary child commands.</summary>
    /// <param name="visual">The owner-thread visual.</param>
    /// <param name="canvas">The target canvas.</param>
    private void RenderVisual(Visual visual, SKCanvas canvas)
    {
        if (visual is UIElement { Visibility: not Visibility.Visible } or UIElement { Opacity: <= 0 })
        {
            return;
        }

        var savedState = canvas.Save();
        try
        {
            canvas.Translate((float)visual.Bounds.X, (float)visual.Bounds.Y);
            if (visual is UIElement { ClipToBounds: true } clipped)
            {
                canvas.ClipRect(new(0, 0, (float)clipped.RenderSize.Width, (float)clipped.RenderSize.Height));
            }

            if (visual is RPF.Presentation.IVisualLayoutClipProvider { LayoutClip: { } layoutClip })
            {
                canvas.ClipRect(new((float)layoutClip.X, (float)layoutClip.Y, (float)layoutClip.Right, (float)layoutClip.Bottom));
            }

            using var opacity = CreateVisualOpacity(visual);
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

            foreach (var child in visual.DrawingChildren)
            {
                if (!IsEmbeddedVisual(drawing.Commands, child))
                {
                    RenderVisual(child, canvas);
                }
            }
        }
        finally
        {
            canvas.RestoreToCount(savedState);
        }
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
        else if (command is GeometryDrawCommand geometry)
        {
            DrawGeometry(canvas, geometry);
        }
        else if (command is TextDrawCommand text)
        {
            DrawText(canvas, text);
        }
        else if (command is FormattedTextDrawCommand formatted)
        {
            using var layout = SkiaTextLayout.Create(formatted.Text.Text, formatted.Text.FontSize, formatted.Text.Typeface);
            var bounds = new Rect(formatted.Origin.X, formatted.Origin.Y, layout.Width, layout.Height);
            using var paint = SkiaBrushPaintFactory.Create(formatted.Text.Foreground, bounds);
            layout.Draw(canvas, (float)formatted.Origin.X, (float)formatted.Origin.Y, (float)formatted.Text.FontSize, paint);
        }
        else if (command is VisualDrawCommand embedded)
        {
            RenderVisual(embedded.Visual, canvas);
        }
        else if (TryDrawNativeFrame(canvas, command))
        {
            return;
        }
        else if (command is ImageDrawCommand image)
        {
            DrawImage(canvas, image);
        }
        else if (command is ClipDrawCommand clip)
        {
            PushClip(canvas, clip);
        }
        else if (command is PopDrawCommand)
        {
            canvas.Restore();
        }
    }

    /// <summary>Dispatches viewport and media frames at their existing position in drawing order.</summary>
    /// <param name="canvas">The current target canvas.</param>
    /// <param name="command">The retained command to inspect.</param>
    /// <returns>Whether a viewport or video command was dispatched.</returns>
    private bool TryDrawNativeFrame(SKCanvas canvas, DrawCommand command)
    {
        if (command is ViewportDrawCommand viewport)
        {
            DrawViewport(canvas, viewport);
            return true;
        }

        if (command is not VideoDrawCommand video)
        {
            return false;
        }

        DrawVideo(canvas, video);
        return true;
    }
}
