namespace RPF.Wpf.Skia;

/// <summary>Renders the portable WPF visual tree into a caller-owned Skia canvas.</summary>
public sealed class SkiaVisualRenderer
{
    /// <summary>Draws retained WPF geometry and glyph content at its arranged position.</summary>
    public void Render(Visual root, SKCanvas canvas)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(canvas);
        DrawVisual(root, canvas);
    }

    private static void DrawVisual(Visual visual, SKCanvas canvas)
    {
        if (visual is UIElement { Visibility: not Visibility.Visible })
        {
            return;
        }

        int saved = canvas.Save();
        try
        {
            if (VisualTreeHelper.GetOpacityMask(visual) is not null || VisualTreeHelper.GetEffect(visual) is not null)
            {
                throw new NotSupportedException("WPF visual opacity masks and effects are not implemented.");
            }

            Vector offset = VisualTreeHelper.GetOffset(visual);
            canvas.Translate((float)offset.X, (float)offset.Y);
            ApplyTransform(canvas, VisualTreeHelper.GetTransform(visual));
            if (VisualTreeHelper.GetClip(visual) is { } clip)
            {
                using SKPath path = CreatePath(clip);
                canvas.ClipPath(path, SKClipOperation.Intersect, true);
            }

            double opacity = VisualTreeHelper.GetOpacity(visual);
            if (opacity < 1)
            {
                using SKPaint layer = new() { Color = SKColors.White.WithAlpha((byte)Math.Clamp(opacity * 255, 0, 255)) };
                canvas.SaveLayer(layer);
            }

            if (VisualTreeHelper.GetDrawing(visual) is { } drawing)
            {
                DrawDrawing(drawing, canvas);
            }

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(visual); i++)
            {
                if (VisualTreeHelper.GetChild(visual, i) is Visual child)
                {
                    DrawVisual(child, canvas);
                }
            }
        }
        finally
        {
            canvas.RestoreToCount(saved);
        }
    }

    private static void DrawDrawing(Drawing drawing, SKCanvas canvas)
    {
        switch (drawing)
        {
            case DrawingGroup group:
                int saved = canvas.Save();
                try
                {
                    ApplyTransform(canvas, group.Transform);
                    if (group.ClipGeometry is { } clip)
                    {
                        using SKPath path = CreatePath(clip);
                        canvas.ClipPath(path, SKClipOperation.Intersect, true);
                    }

                    if (group.OpacityMask is not null)
                    {
                        throw new NotSupportedException("WPF opacity mask rendering is not implemented.");
                    }

                    if (group.Opacity < 1)
                    {
                        using SKPaint layer = new() { Color = SKColors.White.WithAlpha((byte)Math.Clamp(group.Opacity * 255, 0, 255)) };
                        canvas.SaveLayer(layer);
                    }

                    foreach (Drawing child in group.Children)
                    {
                        DrawDrawing(child, canvas);
                    }
                }
                finally
                {
                    canvas.RestoreToCount(saved);
                }

                break;
            case GeometryDrawing geometry:
                DrawGeometry(geometry, canvas);
                break;
            case GlyphRunDrawing glyphs:
                DrawGlyphRun(glyphs, canvas);
                break;
            default:
                throw new NotSupportedException($"WPF drawing {drawing.GetType().Name} is not implemented.");
        }
    }

    private static void DrawGeometry(GeometryDrawing drawing, SKCanvas canvas)
    {
        if (drawing.Geometry is null)
        {
            return;
        }

        using SKPath path = CreatePath(drawing.Geometry);
        if (drawing.Brush is { } brush)
        {
            using SKPaint paint = CreatePaint(brush, ToRect(path.Bounds));
            canvas.DrawPath(path, paint);
        }

        if (drawing.Pen is { Brush: not null } pen && pen.Thickness > 0)
        {
            using SKPaint paint = CreatePaint(pen.Brush, ToRect(path.Bounds));
            paint.Style = SKPaintStyle.Stroke;
            paint.StrokeWidth = (float)pen.Thickness;
            paint.StrokeMiter = (float)pen.MiterLimit;
            if (pen.StartLineCap != pen.EndLineCap || pen.StartLineCap == PenLineCap.Triangle)
            {
                throw new NotSupportedException("Asymmetric and triangle WPF stroke caps are not implemented.");
            }

            paint.StrokeCap = pen.StartLineCap switch
            {
                PenLineCap.Round => SKStrokeCap.Round,
                PenLineCap.Square => SKStrokeCap.Square,
                _ => SKStrokeCap.Butt,
            };
            paint.StrokeJoin = pen.LineJoin switch
            {
                PenLineJoin.Bevel => SKStrokeJoin.Bevel,
                PenLineJoin.Round => SKStrokeJoin.Round,
                _ => SKStrokeJoin.Miter,
            };
            if (pen.DashStyle.Dashes.Count > 0)
            {
                throw new NotSupportedException("WPF dashed strokes are not implemented.");
            }

            canvas.DrawPath(path, paint);
        }
    }

    private static void DrawGlyphRun(GlyphRunDrawing drawing, SKCanvas canvas)
    {
        GlyphRun run = drawing.GlyphRun;
        if (((IPortableNativeGlyphRunSource)run).TryGetPortableNativeGlyphRun(out PortableNativeGlyphRun native)
            && native.NativeFont is PortableTextFont sourceFont)
        {
            using SKTypeface sourceFace = SkiaTextFormatting.LoadFont(sourceFont);
            using SKFont sourceSkiaFont = new(sourceFace, (float)native.FontRenderingEmSize);
            SKPoint[] points = new SKPoint[native.GlyphPositions.Length];
            for (int i = 0; i < points.Length; i++)
                points[i] = new(native.BaselineOrigin.X + native.GlyphPositions[i].X, native.BaselineOrigin.Y + native.GlyphPositions[i].Y);
            using SKTextBlobBuilder nativeBuilder = new();
            nativeBuilder.AddPositionedRun(native.GlyphIndices, sourceSkiaFont, points);
            using SKTextBlob nativeBlob = nativeBuilder.Build() ?? throw new InvalidOperationException("Skia could not construct the portable glyph run.");
            using SKPaint nativePaint = CreatePaint(drawing.ForegroundBrush, new Rect(run.BaselineOrigin.X, run.BaselineOrigin.Y - run.FontRenderingEmSize, run.AdvanceWidths.Sum(), run.FontRenderingEmSize));
            canvas.DrawText(nativeBlob, 0, 0, nativePaint);
            return;
        }

        if (run.IsSideways)
        {
            throw new NotSupportedException("Sideways WPF glyph runs are not implemented.");
        }

        Uri fontUri = run.GlyphTypeface.FontUri;
        if (!fontUri.IsFile)
        {
            throw new NotSupportedException($"WPF font URI {fontUri.Scheme} requires a font stream resolver.");
        }

        using SKTypeface typeface = SKTypeface.FromFile(fontUri.LocalPath)
            ?? throw new InvalidOperationException($"Skia could not load font {fontUri.LocalPath}.");
        using SKFont font = new(typeface, (float)run.FontRenderingEmSize);
        using SKPaint paint = CreatePaint(drawing.ForegroundBrush,
            new Rect(run.BaselineOrigin.X, run.BaselineOrigin.Y - run.FontRenderingEmSize,
                run.AdvanceWidths.Sum(), run.FontRenderingEmSize));
        ushort[] glyphs = new ushort[run.GlyphIndices.Count];
        SKPoint[] positions = new SKPoint[glyphs.Length];
        double advance = 0;
        bool rtl = (run.BidiLevel & 1) != 0;
        for (int i = 0; i < glyphs.Length; i++)
        {
            glyphs[i] = run.GlyphIndices[i];
            Point offset = run.GlyphOffsets is { Count: > 0 } ? run.GlyphOffsets[i] : default;
            double width = run.AdvanceWidths[i];
            positions[i] = new SKPoint(
                (float)(run.BaselineOrigin.X + (rtl ? -advance - width - offset.X : advance + offset.X)),
                (float)(run.BaselineOrigin.Y - offset.Y));
            advance += width;
        }

        using SKTextBlobBuilder builder = new();
        builder.AddPositionedRun(glyphs, font, positions);
        using SKTextBlob blob = builder.Build() ?? throw new InvalidOperationException("Skia could not construct the WPF glyph run.");
        canvas.DrawText(blob, 0, 0, paint);
    }

    private static SKPaint CreatePaint(Brush brush, Rect bounds)
    {
        if (!brush.Transform.Value.IsIdentity || !brush.RelativeTransform.Value.IsIdentity)
        {
            throw new NotSupportedException("WPF brush transforms are not implemented.");
        }

        SKPaint paint = new() { IsAntialias = true };
        if (brush is SolidColorBrush solid)
        {
            paint.Color = ToColor(solid.Color, brush.Opacity);
            return paint;
        }

        if (brush is LinearGradientBrush gradient)
        {
            SKColor[] colors = new SKColor[gradient.GradientStops.Count];
            float[] offsets = new float[colors.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                colors[i] = ToColor(gradient.GradientStops[i].Color, brush.Opacity);
                offsets[i] = (float)gradient.GradientStops[i].Offset;
            }

            Point start = gradient.StartPoint;
            Point end = gradient.EndPoint;
            if (gradient.MappingMode == BrushMappingMode.RelativeToBoundingBox)
            {
                start = new Point(bounds.X + start.X * bounds.Width, bounds.Y + start.Y * bounds.Height);
                end = new Point(bounds.X + end.X * bounds.Width, bounds.Y + end.Y * bounds.Height);
            }

            SKShaderTileMode spread = gradient.SpreadMethod switch
            {
                GradientSpreadMethod.Repeat => SKShaderTileMode.Repeat,
                GradientSpreadMethod.Reflect => SKShaderTileMode.Mirror,
                _ => SKShaderTileMode.Clamp,
            };
            using SKShader shader = SKShader.CreateLinearGradient(ToPoint(start), ToPoint(end), colors, offsets, spread);
            paint.Shader = shader;
            return paint;
        }

        paint.Dispose();
        throw new NotSupportedException($"WPF brush {brush.GetType().Name} is not implemented.");
    }

    private static SKPath CreatePath(Geometry geometry)
    {
        PathGeometry flattened = PathGeometry.CreateFromGeometry(geometry);
        using SKPathBuilder builder = new() { FillType = flattened.FillRule == FillRule.EvenOdd ? SKPathFillType.EvenOdd : SKPathFillType.Winding };
        foreach (PathFigure figure in flattened.Figures)
        {
            builder.MoveTo(ToPoint(figure.StartPoint));
            foreach (PathSegment segment in figure.Segments)
            {
                switch (segment)
                {
                    case LineSegment line:
                        builder.LineTo(ToPoint(line.Point));
                        break;
                    case PolyLineSegment lines:
                        foreach (Point point in lines.Points)
                        {
                            builder.LineTo(ToPoint(point));
                        }

                        break;
                    case BezierSegment cubic:
                        builder.CubicTo(ToPoint(cubic.Point1), ToPoint(cubic.Point2), ToPoint(cubic.Point3));
                        break;
                    case QuadraticBezierSegment quadratic:
                        builder.QuadTo(ToPoint(quadratic.Point1), ToPoint(quadratic.Point2));
                        break;
                    case PolyBezierSegment cubics:
                        for (int i = 0; i < cubics.Points.Count; i += 3)
                        {
                            builder.CubicTo(ToPoint(cubics.Points[i]), ToPoint(cubics.Points[i + 1]), ToPoint(cubics.Points[i + 2]));
                        }

                        break;
                    case PolyQuadraticBezierSegment quadratics:
                        for (int i = 0; i < quadratics.Points.Count; i += 2)
                        {
                            builder.QuadTo(ToPoint(quadratics.Points[i]), ToPoint(quadratics.Points[i + 1]));
                        }

                        break;
                    case ArcSegment arc:
                        builder.ArcTo((float)arc.Size.Width, (float)arc.Size.Height, (float)arc.RotationAngle,
                            arc.IsLargeArc ? SKPathArcSize.Large : SKPathArcSize.Small,
                            arc.SweepDirection == SweepDirection.Clockwise ? SKPathDirection.Clockwise : SKPathDirection.CounterClockwise,
                            (float)arc.Point.X, (float)arc.Point.Y);
                        break;
                    default:
                        throw new NotSupportedException($"Flattened WPF segment {segment.GetType().Name} is not implemented.");
                }
            }

            if (figure.IsClosed)
            {
                builder.Close();
            }
        }

        SKPath path = builder.Detach();
        if (flattened.Transform is { } transform && !transform.Value.IsIdentity)
        {
            path.Transform(ToMatrix(transform.Value));
        }

        return path;
    }

    private static void ApplyTransform(SKCanvas canvas, Transform? transform)
    {
        if (transform is not null && !transform.Value.IsIdentity)
        {
            canvas.Concat(ToMatrix(transform.Value));
        }
    }

    private static SKMatrix ToMatrix(Matrix matrix) => new(
        (float)matrix.M11, (float)matrix.M21, (float)matrix.OffsetX,
        (float)matrix.M12, (float)matrix.M22, (float)matrix.OffsetY,
        0, 0, 1);

    private static SKPoint ToPoint(Point point) => new((float)point.X, (float)point.Y);

    private static Rect ToRect(SKRect rect) => new(rect.Left, rect.Top, rect.Width, rect.Height);

    private static SKColor ToColor(Color color, double opacity) => new(color.R, color.G, color.B, (byte)Math.Clamp(color.A * opacity, 0, 255));
}
