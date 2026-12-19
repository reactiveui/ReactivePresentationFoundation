// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using RPF.Presentation;

namespace RPF.Wpf.Skia;

/// <summary>Provides skia visual renderer behavior.</summary>
public sealed partial class SkiaVisualRenderer
{
    /// <summary>The diameter-to-radius ratio used to clamp rectangle corners.</summary>
    private const int CornerDiameterRatio = 2;

    /// <summary>The number of radii spanning an ellipse diameter.</summary>
    private const float EllipseDiameterScale = 2;

    /// <summary>Caches native image handles for the lifetime of each frozen bitmap snapshot.</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<System.Windows.Media.Imaging.BitmapSource, SKImage> Images = new();

    /// <summary>Caches native image handles for the lifetime of each raw pixel snapshot.</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<RgbaBitmapSource, SKImage> RgbaImages = new();

    /// <summary>The empty traversal path retained between frames, when no other render is borrowing it.</summary>
    private HashSet<Visual>? _spareVisualPath;

    /// <summary>Performs the render operation.</summary>
    /// <param name = "visual">The visual value.</param>
    /// <param name = "canvas">The canvas value.</param>
    public void Render(Visual visual, SKCanvas canvas)
    {
        ArgumentNullException.ThrowIfNull(visual);
        ArgumentNullException.ThrowIfNull(canvas);
        visual.VerifyAccess();
        var previousPath = _activeVisuals;
        var previousRenderer = _activeRenderer;
        _activeRenderer = this;
        var previousScale = _rootScale;
        var rootMatrix = canvas.TotalMatrix;
        _rootScale = (MathF.Sqrt((rootMatrix.ScaleX * rootMatrix.ScaleX) + (rootMatrix.SkewY * rootMatrix.SkewY)),
            MathF.Sqrt((rootMatrix.SkewX * rootMatrix.SkewX) + (rootMatrix.ScaleY * rootMatrix.ScaleY)));
        var ownsPath = _visualBrushDepth == 0;
        if (ownsPath)
        {
            _activeVisuals = Interlocked.Exchange(ref _spareVisualPath, null);
        }

        try
        {
            RenderRootVisual(visual, canvas);
        }
        finally
        {
            var usedPath = _activeVisuals;
            _activeVisuals = previousPath;
            _activeRenderer = previousRenderer;
            _rootScale = previousScale;
            if (ownsPath && usedPath is { Count: 0 })
            {
                _ = Interlocked.CompareExchange(ref _spareVisualPath, usedPath, null);
            }
        }
    }

    /// <summary>Checks whether the visual was already rendered by an embedded command.</summary>
    /// <param name="commands">The drawing commands.</param>
    /// <param name="visual">The child visual.</param>
    /// <returns>Whether the child was rendered.</returns>
    private static bool IsEmbeddedVisual(IReadOnlyList<DrawCommand> commands, Visual visual)
    {
        for (var index = 0; index < commands.Count; index++)
        {
            if (commands[index] is VisualDrawCommand embedded && ReferenceEquals(embedded.Visual, visual))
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
        var radiusX = GetCornerRadius(command.RadiusX, command.Rect.Width);
        var radiusY = GetCornerRadius(command.RadiusY, command.Rect.Height);
        if (command.Brush is not null)
        {
            using var fill = SkiaBrushPaintFactory.Acquire(command.Brush, command.Rect);
            canvas.DrawRoundRect(rect, radiusX, radiusY, fill.Paint);
        }

        if (command.Pen is not { Brush: { } } pen)
        {
            return;
        }

        // Only a widened stroke needs the geometry; building it for every frame would allocate a freezable per rectangle.
        if (SkiaPenStyle.RequiresWidening(pen) && TryDrawWidenedStroke(canvas, new RectangleGeometry(command.Rect, command.RadiusX, command.RadiusY), pen, command.Rect))
        {
            return;
        }

        using var stroke = SkiaBrushPaintFactory.Create(pen.Brush, command.Rect);
        stroke.Style = SKPaintStyle.Stroke;
        SkiaPenStyle.Apply(stroke, pen);
        canvas.DrawRoundRect(rect, radiusX, radiusY, stroke);
    }

    /// <summary>Clamps the absolute corner radius independently along each rectangle dimension.</summary>
    /// <param name="radius">The signed radius.</param>
    /// <param name="extent">The corresponding rectangle dimension.</param>
    /// <returns>The effective backend radius.</returns>
    private static float GetCornerRadius(double radius, double extent) => (float)Math.Min(Math.Abs(radius), extent / CornerDiameterRatio);

    /// <summary>Draws a retained geometry using its current dependency-property values.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="command">The live geometry command.</param>
    private static void DrawGeometry(SKCanvas canvas, GeometryDrawCommand command)
    {
        if (command is { GlyphRun: { } run, Pen: null })
        {
            // A glyph run is drawn as text of its font file, or filled from its glyph outlines, so its recorded
            // geometry, which outlines the run when read, is not read.
            if (command.Brush is { } brush && !TryDrawGlyphRunText(canvas, brush, run))
            {
                DrawGlyphRun(canvas, brush, run);
            }

            return;
        }

        var geometry = command.Geometry;
        if (!IsSupportedGeometry(geometry))
        {
            throw new NotSupportedException($"Geometry type '{geometry.GetType().FullName}' cannot be rendered.");
        }

        if (geometry.Transform?.Value.IsIdentity != false && geometry is EllipseGeometry or RectangleGeometry)
        {
            DrawPrimitiveGeometry(canvas, command);
            return;
        }

        DrawPathGeometry(canvas, command, GetRenderingPathGeometry(geometry));
    }

    /// <summary>Identifies the geometry families supported by the portable renderer.</summary>
    /// <param name="geometry">The retained geometry.</param>
    /// <returns>Whether the renderer understands this geometry's contours.</returns>
    private static bool IsSupportedGeometry(Geometry geometry) =>
        geometry is LineGeometry or RectangleGeometry or EllipseGeometry or PathGeometry or StreamGeometry or GeometryGroup or CombinedGeometry;

    /// <summary>Draws an axis-aligned primitive without curve approximation.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="command">The live primitive command.</param>
    private static void DrawPrimitiveGeometry(SKCanvas canvas, GeometryDrawCommand command)
    {
        var bounds = command.Geometry.Bounds;
        if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        var rectangle = new SKRect((float)bounds.X, (float)bounds.Y, (float)bounds.Right, (float)bounds.Bottom);
        if (command.Brush is not null)
        {
            using var fill = SkiaBrushPaintFactory.Acquire(command.Brush, bounds);
            DrawGeometryShape(canvas, command.Geometry, rectangle, fill.Paint);
        }

        if (command.Pen is not { Brush: { } } pen)
        {
            return;
        }

        if (TryDrawWidenedStroke(canvas, command.Geometry, pen, bounds))
        {
            return;
        }

        using var stroke = SkiaBrushPaintFactory.Create(pen.Brush, bounds);
        stroke.Style = SKPaintStyle.Stroke;
        SkiaPenStyle.Apply(stroke, pen);
        DrawGeometryShape(canvas, command.Geometry, rectangle, stroke);
    }

    /// <summary>Draws a geometry's independent fill and stroke paths.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="command">The live geometry command.</param>
    /// <param name="geometry">The retained contours and their transform.</param>
    private static void DrawPathGeometry(SKCanvas canvas, GeometryDrawCommand command, PathGeometry geometry)
    {
        var bounds = geometry.Bounds;
        if (bounds.IsEmpty)
        {
            return;
        }

        if (command.Brush is not null && bounds.Width > 0 && bounds.Height > 0)
        {
            using var fill = SkiaBrushPaintFactory.Acquire(command.Brush, bounds);
            using var fillPath = CreateGeometryPath(geometry, filledFiguresOnly: true);
            canvas.DrawPath(fillPath, fill.Paint);
        }

        if (command.Pen is not { Brush: { } } pen)
        {
            return;
        }

        if (TryDrawWidenedStroke(canvas, geometry, pen, bounds))
        {
            return;
        }

        using var stroke = SkiaBrushPaintFactory.Create(pen.Brush, bounds);
        stroke.Style = SKPaintStyle.Stroke;
        SkiaPenStyle.Apply(stroke, pen);
        using var strokePath = CreateGeometryPath(geometry, filledFiguresOnly: false);
        canvas.DrawPath(strokePath, stroke);
    }

    /// <summary>Builds a Skia path while preserving supported curve control points.</summary>
    /// <param name="geometry">The retained geometry.</param>
    /// <param name="filledFiguresOnly">Whether only filled figures contribute.</param>
    /// <returns>The owned path.</returns>
    private static SKPath CreateGeometryPath(PathGeometry geometry, bool filledFiguresOnly)
    {
        using var path = new SKPathBuilder
        {
            FillType = geometry.FillRule == FillRule.Nonzero ? SKPathFillType.Winding : SKPathFillType.EvenOdd,
        };
        if (geometry.Figures is null)
        {
            return path.Detach();
        }

        var transform = geometry.Transform?.Value ?? Matrix.Identity;
        foreach (var figure in geometry.Figures)
        {
            if (!filledFiguresOnly || figure.IsFilled)
            {
                AppendGeometryFigure(path, figure, filledFiguresOnly, transform);
            }
        }

        return path.Detach();
    }

    /// <summary>Appends one transformed contour.</summary>
    /// <param name="path">The path builder.</param>
    /// <param name="figure">The source figure.</param>
    /// <param name="fill">Whether all segments contribute to fill.</param>
    /// <param name="transform">The geometry transform applied before rasterization.</param>
    private static void AppendGeometryFigure(SKPathBuilder path, PathFigure figure, bool fill, Matrix transform)
    {
        var start = transform.Transform(figure.StartPoint);
        path.MoveTo((float)start.X, (float)start.Y);
        var current = start;
        if (figure.Segments is { } segments)
        {
            foreach (var segment in segments)
            {
                current = AppendGeometrySegment(path, segment, current, fill, transform);
            }
        }

        CloseGeometryFigure(path, figure, start, current, fill);
    }

    /// <summary>Closes filled contours and strokes the closing edge.</summary>
    /// <param name="path">The path builder.</param>
    /// <param name="figure">The source figure.</param>
    /// <param name="start">The transformed start point.</param>
    /// <param name="current">The last point.</param>
    /// <param name="fill">Whether to close a fill contour.</param>
    private static void CloseGeometryFigure(SKPathBuilder path, PathFigure figure, Point start, Point current, bool fill)
    {
        if (!figure.IsClosed)
        {
            return;
        }

        if (fill)
        {
            path.Close();
        }
        else if (current != start)
        {
            path.MoveTo((float)current.X, (float)current.Y);
            path.LineTo((float)start.X, (float)start.Y);
        }
    }

    /// <summary>Applies a retained state transition to the backend canvas.</summary>
    /// <param name="canvas">The current canvas.</param>
    /// <param name="command">The state command.</param>
    private static void ApplyDrawingState(SKCanvas canvas, DrawCommand command)
    {
        if (command is ClipDrawCommand clip)
        {
            PushClip(canvas, clip);
        }
        else if (command is TransformDrawCommand transform)
        {
            PushDrawingTransform(canvas, transform);
        }
        else if (command is OpacityDrawCommand opacity)
        {
            PushDrawingOpacity(canvas, opacity);
        }
        else if (command is EffectDrawCommand or OpacityMaskDrawCommand { OpacityMask: null })
        {
            _ = canvas.Save();
        }
        else if (command is PopDrawCommand)
        {
            canvas.Restore();
        }
        else
        {
            throw new NotSupportedException($"Drawing command '{command.GetType().FullName}' is not supported by this backend.");
        }
    }

    /// <summary>Saves a logical scope and applies its current transformation.</summary>
    /// <param name="canvas">The current canvas.</param>
    /// <param name="command">The transformation command.</param>
    private static void PushDrawingTransform(SKCanvas canvas, TransformDrawCommand command)
    {
        _ = canvas.Save();
        var value = command.Transform?.Value ?? Matrix.Identity;
        if (value.IsIdentity)
        {
            return;
        }

        SKMatrix matrix = new((float)value.M11, (float)value.M21, (float)value.OffsetX, (float)value.M12, (float)value.M22, (float)value.OffsetY, 0, 0, 1);
        canvas.Concat(in matrix);
    }

    /// <summary>Composites enclosed commands once, retaining a save-only fast path for full opacity.</summary>
    /// <param name="canvas">The current canvas.</param>
    /// <param name="command">The opacity command.</param>
    private static void PushDrawingOpacity(SKCanvas canvas, OpacityDrawCommand command)
    {
        var value = command.GetOpacity();
        if (value >= 1)
        {
            _ = canvas.Save();
            return;
        }

        using var paint = new SKPaint { Color = SKColors.White.WithAlpha((byte)Math.Round((value > 0 ? value : 0) * byte.MaxValue)) };
        _ = canvas.SaveLayer(paint);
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
            canvas.DrawRoundRect(bounds, GetCornerRadius(rectangle.RadiusX, rectangle.Rect.Width), GetCornerRadius(rectangle.RadiusY, rectangle.Rect.Height), paint);
            return;
        }

        throw new NotSupportedException($"Geometry type '{geometry.GetType().FullName}' cannot be rendered.");
    }

    /// <summary>Draws an immutable raw or encoded image snapshot.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="command">The image drawing command.</param>
    private static void DrawImage(SKCanvas canvas, ImageDrawCommand command)
    {
        if (command.ImageSource is DrawingImage drawing)
        {
            DrawDrawingImage(canvas, drawing, command.GetCurrentRectangle());
            return;
        }

        using var ownedBitmap = command.ImageSource is System.Windows.Media.Imaging.BitmapSource source && !SkiaBitmapSourceFactory.CanCache(source)
            ? CreateBitmapImage(source)
            : null;
        SKImage cached;
        if (command.ImageSource is RgbaBitmapSource rgba)
        {
            cached = RgbaImages.GetValue(rgba, CreateRgbaImage);
        }
        else if (command.ImageSource is System.Windows.Media.Imaging.BitmapSource bitmap)
        {
            cached = ownedBitmap ?? Images.GetValue(bitmap, CreateBitmapImage);
        }
        else
        {
            throw new NotSupportedException("Only raw RGBA and encoded bitmap image sources can be rendered.");
        }

        var rect = command.GetCurrentRectangle();
        var destination = new SKRect((float)rect.X, (float)rect.Y, (float)rect.Right, (float)rect.Bottom);
        canvas.DrawImage(cached, destination, SkiaHintState.ImageSampling);
    }

    /// <summary>Creates an owned native image from the current bitmap snapshot.</summary>
    /// <param name="source">The bitmap to render.</param>
    /// <returns>The native image.</returns>
    private static SKImage CreateBitmapImage(System.Windows.Media.Imaging.BitmapSource source) =>
        ((IBgraBitmapPixels)source).HasBgra32Pixels
            ? SkiaBitmapSourceFactory.CreateBgraImage(source)
            : SKImage.FromEncodedData(source.GetEncodedBytes()) ?? throw new FormatException("The bitmap pixels cannot be decoded.");

    /// <summary>Copies a raw snapshot into Skia-owned pixel memory.</summary>
    /// <param name="source">The immutable RGBA8888 snapshot with unpremultiplied alpha.</param>
    /// <returns>The native image retained by the source cache.</returns>
    private static SKImage CreateRgbaImage(RgbaBitmapSource source)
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
        canvas.DrawImage(image, new SKRect((float)rectangle.X, (float)rectangle.Y, (float)rectangle.Right, (float)rectangle.Bottom), SkiaHintState.ImageSampling);
    }

    /// <summary>Creates the existing opacity layer paint for one visual.</summary>
    /// <param name="visual">The visual whose opacity applies to its commands and descendants.</param>
    /// <returns>The opacity paint, or null when no opacity layer is needed.</returns>
    private static SKPaint? CreateVisualOpacity(Visual visual)
    {
        var opacity = visual switch
        {
            UIElement element => element.Opacity,
            ContainerVisual container => container.Opacity,
            _ => 1,
        };
        return opacity < 1
            ? new SKPaint { Color = SKColors.White.WithAlpha((byte)Math.Round(Math.Clamp(opacity, 0, 1) * byte.MaxValue)) }
            : null;
    }

    /// <summary>Draws retained plain text using the direct or shaped path.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="text">The retained text command.</param>
    private static void DrawText(SKCanvas canvas, TextDrawCommand text)
    {
        using var font = SkiaFontProvider.CreateDefaultFont((float)text.FontSize);
        SkiaHintState.ApplyToFont(font);
        if (text.IsRightToLeft != true && SkiaFontProvider.Covers(font, text.Text))
        {
            var bounds = new Rect(text.Origin.X, text.Origin.Y, font.MeasureText(text.Text), font.Spacing);
            using var paint = SkiaBrushPaintFactory.Acquire(text.Foreground, bounds);
            canvas.DrawText(text.Text, (float)text.Origin.X, (float)text.Origin.Y + font.Metrics.CapHeight, SKTextAlign.Left, font, paint.Paint);
        }
        else
        {
            using var layout = SkiaTextLayout.Create(text.Text, text.FontSize, SkiaFontProvider.DefaultTypeface, new(text.IsRightToLeft, null));
            var bounds = new Rect(text.Origin.X, text.Origin.Y, layout.Width, layout.Height);
            using var paint = SkiaBrushPaintFactory.Acquire(text.Foreground, bounds);

            // A right-to-left run shares the baseline of the direct path, which the left-to-right runs of its line use.
            var top = text.IsRightToLeft == true ? (float)text.Origin.Y + font.Metrics.CapHeight - layout.Ascent : (float)text.Origin.Y;
            layout.Draw(canvas, (float)text.Origin.X, top, (float)text.FontSize, paint.Paint);
        }
    }

    /// <summary>Pushes a live rectangular or rounded-rectangular drawing clip.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="clip">The retained clip command.</param>
    private static void PushClip(SKCanvas canvas, ClipDrawCommand clip)
    {
        var clipBounds = clip.CurrentRect;
        _ = canvas.Save();
        if (clipBounds.IsEmpty)
        {
            canvas.ClipRect(SKRect.Empty);
            return;
        }

        var clipRect = new SKRect(
            (float)clipBounds.X,
            (float)clipBounds.Y,
            (float)(clipBounds.X + clipBounds.Width),
            (float)(clipBounds.Y + clipBounds.Height));
        if (clip.Geometry is { } geometry &&
            (geometry.Transform?.Value.IsIdentity == false || geometry is not RectangleGeometry and not EllipseGeometry))
        {
            using var path = CreateGeometryPath(GetRenderingPathGeometry(geometry), filledFiguresOnly: true);
            canvas.ClipPath(path, antialias: SkiaHintState.Antialias);
            return;
        }

        if (clip.IsEllipse)
        {
            using var ellipseClip = new SKRoundRect(
                clipRect,
                clipRect.Width / EllipseDiameterScale,
                clipRect.Height / EllipseDiameterScale);
            canvas.ClipRoundRect(ellipseClip, antialias: SkiaHintState.Antialias);
        }
        else if (clip.CurrentRadiusX > 0 && clip.CurrentRadiusY > 0)
        {
            using var roundedClip = new SKRoundRect(
                clipRect,
                (float)clip.CurrentRadiusX,
                (float)clip.CurrentRadiusY);
            canvas.ClipRoundRect(roundedClip, antialias: SkiaHintState.Antialias);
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
        for (var current = descendant; current is not null; current = VisualTreeHelper.GetParent(current) as Visual)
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
            focused is not IFocusVisualProvider provider ||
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

    /// <summary>Maintains native viewport ownership for one independent root render.</summary>
    /// <param name="visual">The root visual.</param>
    /// <param name="canvas">The target canvas.</param>
    private void RenderRootVisual(Visual visual, SKCanvas canvas)
    {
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

    /// <summary>Walks one root without creating nested lifetime scopes for ordinary child commands.</summary>
    /// <param name="visual">The owner-thread visual.</param>
    /// <param name="canvas">The target canvas.</param>
    private void RenderVisual(Visual visual, SKCanvas canvas)
    {
        if (IsUnpaintedVisual(visual))
        {
            return;
        }

        var active = EnterBrushVisualPath(visual);
        var savedState = canvas.Save();
        var inheritedHints = SkiaHintState.Current;
        try
        {
            SkiaHintState.Current = SkiaRenderHints.Resolve(visual, inheritedHints);
            canvas.Translate((float)visual.Bounds.X, (float)visual.Bounds.Y);
            ApplyRetainedVisualTransform(visual, canvas);
            RenderGuidedVisual(visual, canvas);
        }
        finally
        {
            SkiaHintState.Current = inheritedHints;
            canvas.RestoreToCount(savedState);
            _ = active.Remove(visual);
        }
    }

    /// <summary>Draws a visual's clip, layers and content after its offset, transform and guidelines are applied.</summary>
    /// <param name="visual">The source visual.</param>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="prepared">The already recorded drawing, when present.</param>
    private void RenderVisualBody(Visual visual, SKCanvas canvas, IReadOnlyList<DrawCommand>? prepared)
    {
        var savedState = canvas.Save();
        try
        {
            ApplyRetainedVisualClip(visual, canvas);
            if (IVisualLayoutClipProvider.GetSupplementalLayoutClip(visual) is { } layoutClip)
            {
                canvas.ClipRect(new((float)layoutClip.X, (float)layoutClip.Y, (float)layoutClip.Right, (float)layoutClip.Bottom));
            }

            using var opacity = CreateVisualOpacity(visual);
            var mask = VisualTreeHelper.GetOpacityMask(visual);
            if (opacity is not null || mask is not null)
            {
                _ = canvas.SaveLayer(opacity);
            }

            RenderVisualLayer(visual, canvas, prepared);
            if (mask is not null)
            {
                var bounds = mask is SolidColorBrush ? default : DrawingCommandBounds.MeasureOpacityMask(visual);
                ApplyOpacityMask(canvas, mask, bounds.IsEmpty ? default : bounds);
            }
        }
        finally
        {
            canvas.RestoreToCount(savedState);
        }
    }

    /// <summary>Plays root content and ordinary descendants after root state has been established.</summary>
    /// <param name="visual">The source visual.</param>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="prepared">The already recorded drawing, when present.</param>
    private void RenderVisualContent(Visual visual, SKCanvas canvas, IReadOnlyList<DrawCommand>? prepared = null)
    {
        if (prepared is not null)
        {
            RenderRecordedContent(visual, canvas, prepared);
            return;
        }

        if (visual.GetType() == typeof(ContainerVisual) && visual.DrawingChildren is List<Visual> children)
        {
            // A plain group has no local drawing. Keep the list's versioned traversal without boxing its enumerator.
            foreach (var child in children)
            {
                RenderVisual(child, canvas);
            }

            return;
        }

        using var drawing = new DrawingRecorder();
        visual.RenderDrawing(drawing);
        drawing.Close();
        RenderRecordedContent(visual, canvas, drawing.Commands);
    }

    /// <summary>Replays a visual's recorded content and draws any remaining children.</summary>
    /// <param name="visual">The source visual.</param>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="commands">The recorded drawing commands.</param>
    private void RenderRecordedContent(Visual visual, SKCanvas canvas, IReadOnlyList<DrawCommand> commands)
    {
        RenderCommands(canvas, commands, 0, commands.Count);

        // A list keeps its versioned traversal without boxing its enumerator once per visual and frame.
        var children = visual.DrawingChildren;
        if (children is List<Visual> list)
        {
            foreach (var child in list)
            {
                RenderRemainingChild(canvas, commands, child);
            }

            return;
        }

        foreach (var child in children)
        {
            RenderRemainingChild(canvas, commands, child);
        }
    }

    /// <summary>Draws a child that the recorded commands do not already embed.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="commands">The recorded drawing commands of the parent.</param>
    /// <param name="child">The child visual.</param>
    private void RenderRemainingChild(SKCanvas canvas, IReadOnlyList<DrawCommand> commands, Visual child)
    {
        if (!IsEmbeddedVisual(commands, child))
        {
            RenderVisual(child, canvas);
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
            using var layout = SkiaTextLayout.Create(formatted.DrawnText, formatted.Text.FontSize, formatted.Text.Typeface, formatted.Shaping);
            var bounds = new Rect(formatted.Origin.X, formatted.Origin.Y, layout.Width, layout.Height);
            using var paint = SkiaBrushPaintFactory.Acquire(formatted.Text.Foreground, bounds);
            layout.Draw(canvas, (float)formatted.Origin.X, (float)formatted.Origin.Y, (float)formatted.Text.FontSize, paint.Paint);
        }
        else if (command is VisualDrawCommand embedded)
        {
            RenderVisual(embedded.Visual, canvas);
        }
        else if (!TryDrawContentResource(canvas, command))
        {
            ApplyDrawingState(canvas, command);
        }
    }

    /// <summary>Dispatches retained resources without duplicating the outer drawing-state walker.</summary>
    /// <param name="canvas">The current canvas.</param>
    /// <param name="command">The retained command.</param>
    /// <returns>Whether resource content was dispatched.</returns>
    private bool TryDrawContentResource(SKCanvas canvas, DrawCommand command)
    {
        if (TryDrawNativeFrame(canvas, command))
        {
            return true;
        }

        if (command is DrawingResourceDrawCommand resource)
        {
            ValidateBrushDrawing(resource.Drawing);
            PaintDrawing(canvas, resource.Drawing);
            return true;
        }

        if (command is not ImageDrawCommand image)
        {
            return false;
        }

        DrawImage(canvas, image);
        return true;
    }

    /// <summary>Dispatches viewport and media frames at their existing position in drawing order.</summary>
    /// <param name="canvas">The current target canvas.</param>
    /// <param name="command">The retained command to inspect.</param>
    /// <returns>Whether a viewport or video command was dispatched.</returns>
    private bool TryDrawNativeFrame(SKCanvas canvas, DrawCommand command)
    {
        if (command is ViewportDrawCommand viewport)
        {
            NoteLiveContent();
            DrawViewport(canvas, viewport);
            return true;
        }

        if (command is not VideoDrawCommand video)
        {
            return false;
        }

        NoteLiveContent();
        DrawVideo(canvas, video);
        return true;
    }
}
