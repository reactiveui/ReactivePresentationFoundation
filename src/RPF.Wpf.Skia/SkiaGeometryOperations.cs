namespace RPF.Wpf.Skia;

/// <summary>Provides portable WPF geometry queries through native Skia paths.</summary>
public sealed class SkiaGeometryOperations : IPortableGeometryOperations
{
    public PortableRect GetBounds(PortableGeometryOperand geometry, PortableMatrix3x2 worldTransform, bool skipHollows)
    {
        using SKPath path = CreatePath(geometry, skipHollows);
        path.Transform(ToMatrix(worldTransform));
        return Bounds(path);
    }

    public bool FillContains(PortableGeometryOperand geometry, PortablePoint point, double tolerance, bool relativeTolerance)
    {
        using SKPath path = CreatePath(geometry, true);
        return path.Contains(Number(point.X), Number(point.Y));
    }

    public bool StrokeContains(PortableGeometryOperand geometry, in PortablePenState pen, PortablePoint point, double tolerance, bool relativeTolerance)
    {
        using SKPath path = CreatePath(geometry, false);
        EnsureStrokeSupported(geometry);
        using SKPaint paint = CreatePen(pen);
        using SKPath stroke = paint.GetFillPath(path);
        return stroke.Contains(Number(point.X), Number(point.Y));
    }

    public PortableRect GetRenderBounds(PortableGeometryOperand geometry, in PortablePenState pen, PortableMatrix3x2 worldTransform,
        double tolerance, bool relativeTolerance, bool skipHollows)
    {
        using SKPath fill = CreatePath(geometry, skipHollows);
        using SKPath source = CreatePath(geometry, false);
        EnsureStrokeSupported(geometry);
        using SKPaint paint = CreatePen(pen);
        using SKPath stroke = paint.GetFillPath(source);
        fill.Transform(ToMatrix(worldTransform));
        stroke.Transform(ToMatrix(worldTransform));
        if (fill.IsEmpty)
        {
            return Bounds(stroke);
        }

        if (stroke.IsEmpty)
        {
            return Bounds(fill);
        }

        SKRect first = fill.TightBounds;
        SKRect second = stroke.TightBounds;
        return new PortableRect(Math.Min(first.Left, second.Left), Math.Min(first.Top, second.Top),
            Math.Max(first.Right, second.Right) - Math.Min(first.Left, second.Left),
            Math.Max(first.Bottom, second.Bottom) - Math.Min(first.Top, second.Top));
    }

    public PortableGeometryRelation CompareFill(PortableGeometryOperand first, PortableGeometryOperand second, double tolerance, bool relativeTolerance)
    {
        using SKPath a = CreatePath(first, true);
        using SKPath b = CreatePath(second, true);
        using SKPath intersection = Boolean(a, b, SKPathOp.Intersect);
        if (intersection.IsEmpty)
        {
            return PortableGeometryRelation.Disjoint;
        }

        using SKPath outsideFirst = Boolean(a, b, SKPathOp.Difference);
        if (outsideFirst.IsEmpty)
        {
            return PortableGeometryRelation.IsContained;
        }

        using SKPath outsideSecond = Boolean(b, a, SKPathOp.Difference);
        return outsideSecond.IsEmpty ? PortableGeometryRelation.Contains : PortableGeometryRelation.Overlap;
    }

    public PortableGeometryPath Combine(PortableGeometryOperand first, PortableGeometryOperand second, PortableGeometryCombineMode mode,
        PortableMatrix3x2 resultTransform, double tolerance, bool relativeTolerance)
    {
        using SKPath a = CreatePath(first, true);
        using SKPath b = CreatePath(second, true);
        using SKPath result = Boolean(a, b, ToOperation(mode));
        result.Transform(ToMatrix(resultTransform));
        return Export(result);
    }

    private static SKPath CreatePath(PortableGeometryOperand operand, bool skipHollows)
    {
        ArgumentNullException.ThrowIfNull(operand);
        if (operand.Kind == PortableGeometryOperandKind.Combined)
        {
            if (operand.Children.Length != 2)
            {
                throw new ArgumentException("Combined geometry requires two operands.", nameof(operand));
            }

            using SKPath first = CreatePath(operand.Children[0], true);
            using SKPath second = CreatePath(operand.Children[1], true);
            SKPath combined = Boolean(first, second, ToOperation(operand.CombineMode));
            combined.Transform(ToMatrix(operand.Transform));
            return combined;
        }

        using SKPathBuilder builder = new() { FillType = operand.FillRule == PortableFillRule.EvenOdd ? SKPathFillType.EvenOdd : SKPathFillType.Winding };
        if (operand.Kind == PortableGeometryOperandKind.Group)
        {
            foreach (PortableGeometryOperand child in operand.Children)
            {
                using SKPath path = CreatePath(child, skipHollows);
                builder.AddPath(path);
            }
        }
        else if (operand.Path is { } source)
        {
            if (source.Kind != PortableGeometryPathKind.Path)
            {
                throw new NotSupportedException("Deferred portable geometry paths are not implemented.");
            }

            builder.FillType = source.FillRule == PortableFillRule.EvenOdd ? SKPathFillType.EvenOdd : SKPathFillType.Winding;
            foreach (PortablePathFigure figure in source.Figures)
            {
                if (skipHollows && !figure.IsFilled)
                {
                    continue;
                }

                builder.MoveTo(ToPoint(figure.StartPoint));
                foreach (PortablePathSegment segment in figure.Segments)
                {
                    switch (segment.Kind)
                    {
                        case PortablePathSegmentKind.Line:
                            builder.LineTo(ToPoint(segment.Point1));
                            break;
                        case PortablePathSegmentKind.QuadraticBezier:
                            builder.QuadTo(ToPoint(segment.Point1), ToPoint(segment.Point2));
                            break;
                        case PortablePathSegmentKind.CubicBezier:
                            builder.CubicTo(ToPoint(segment.Point1), ToPoint(segment.Point2), ToPoint(segment.Point3));
                            break;
                        case PortablePathSegmentKind.Arc:
                            builder.ArcTo(Number(segment.Size.Width), Number(segment.Size.Height), Number(segment.RotationAngle),
                                segment.IsLargeArc ? SKPathArcSize.Large : SKPathArcSize.Small,
                                segment.SweepDirection == PortableSweepDirection.Clockwise ? SKPathDirection.Clockwise : SKPathDirection.CounterClockwise,
                                Number(segment.Point1.X), Number(segment.Point1.Y));
                            break;
                        default:
                            throw new NotSupportedException($"Unknown portable geometry segment {segment.Kind}.");
                    }
                }

                if (figure.IsClosed)
                {
                    builder.Close();
                }
            }

            SKPath leaf = builder.Detach();
            leaf.Transform(ToMatrix(source.Transform));
            return leaf;
        }

        SKPath result = builder.Detach();
        result.Transform(ToMatrix(operand.Transform));
        return result;
    }

    private static SKPaint CreatePen(in PortablePenState pen)
    {
        if (pen.StartLineCap != pen.EndLineCap || pen.StartLineCap == PortablePenLineCap.Triangle || !pen.Dashes.IsEmpty)
        {
            throw new NotSupportedException("Asymmetric caps, triangle caps and dashed strokes are not implemented.");
        }

        return new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            StrokeWidth = Number(pen.Thickness),
            StrokeMiter = Number(pen.MiterLimit),
            StrokeCap = pen.StartLineCap switch
            {
                PortablePenLineCap.Round => SKStrokeCap.Round,
                PortablePenLineCap.Square => SKStrokeCap.Square,
                _ => SKStrokeCap.Butt,
            },
            StrokeJoin = pen.LineJoin switch
            {
                PortablePenLineJoin.Round => SKStrokeJoin.Round,
                PortablePenLineJoin.Bevel => SKStrokeJoin.Bevel,
                _ => SKStrokeJoin.Miter,
            },
        };
    }

    private static void EnsureStrokeSupported(PortableGeometryOperand operand)
    {
        if (operand.Path is { } path)
        {
            foreach (PortablePathFigure figure in path.Figures)
            {
                foreach (PortablePathSegment segment in figure.Segments)
                {
                    if (!segment.IsStroked)
                    {
                        throw new NotSupportedException("Partially unstroked WPF figures require segmented stroke paths.");
                    }
                }
            }
        }

        foreach (PortableGeometryOperand child in operand.Children)
        {
            EnsureStrokeSupported(child);
        }
    }

    private static PortableGeometryPath Export(SKPath path)
    {
        List<PortablePathFigure> figures = [];
        List<PortablePathSegment> segments = [];
        PortablePathFigure? figure = null;
        using SKPath.RawIterator iterator = path.CreateRawIterator();
        SKPoint[] points = new SKPoint[4];
        while (true)
        {
            SKPathVerb verb = iterator.Next(points);
            if (verb == SKPathVerb.Done)
            {
                break;
            }

            if (verb == SKPathVerb.Move)
            {
                if (figure is not null)
                {
                    figure.Segments = [.. segments];
                }

                segments.Clear();
                figure = new PortablePathFigure { StartPoint = ToPortable(points[0]) };
                figures.Add(figure);
            }
            else if (verb == SKPathVerb.Line)
            {
                segments.Add(PortablePathSegment.Line(ToPortable(points[1]), false, true));
            }
            else if (verb == SKPathVerb.Quad)
            {
                segments.Add(PortablePathSegment.QuadraticBezier(ToPortable(points[1]), ToPortable(points[2]), false, true));
            }
            else if (verb == SKPathVerb.Cubic)
            {
                segments.Add(PortablePathSegment.CubicBezier(ToPortable(points[1]), ToPortable(points[2]), ToPortable(points[3]), false, true));
            }
            else if (verb == SKPathVerb.Close && figure is not null)
            {
                figure.IsClosed = true;
            }
            else
            {
                throw new NotSupportedException("Skia conic geometry export is not implemented.");
            }
        }

        if (figure is not null)
        {
            figure.Segments = [.. segments];
        }

        return new PortableGeometryPath { Figures = [.. figures], Bounds = Bounds(path), FillRule = path.FillType == SKPathFillType.EvenOdd ? PortableFillRule.EvenOdd : PortableFillRule.Nonzero };
    }

    private static SKPath Boolean(SKPath a, SKPath b, SKPathOp operation) => a.Op(b, operation)
        ?? throw new InvalidOperationException("Skia could not evaluate the portable geometry operation.");

    private static SKPathOp ToOperation(PortableGeometryCombineMode mode) => mode switch
    {
        PortableGeometryCombineMode.Union => SKPathOp.Union,
        PortableGeometryCombineMode.Intersect => SKPathOp.Intersect,
        PortableGeometryCombineMode.Xor => SKPathOp.Xor,
        PortableGeometryCombineMode.Exclude => SKPathOp.Difference,
        _ => throw new ArgumentOutOfRangeException(nameof(mode)),
    };

    private static PortableRect Bounds(SKPath path)
    {
        SKRect rect = path.TightBounds;
        return path.IsEmpty ? PortableRect.Empty : new PortableRect(rect.Left, rect.Top, rect.Width, rect.Height);
    }

    private static SKPoint ToPoint(PortablePoint point) => new(Number(point.X), Number(point.Y));

    private static PortablePoint ToPortable(SKPoint point) => new(point.X, point.Y);

    private static SKMatrix ToMatrix(PortableMatrix3x2 matrix) => new(Number(matrix.M11), Number(matrix.M21), Number(matrix.OffsetX),
        Number(matrix.M12), Number(matrix.M22), Number(matrix.OffsetY), 0, 0, 1);

    private static float Number(double value) => double.IsFinite(value) && value is >= -float.MaxValue and <= float.MaxValue
        ? (float)value : throw new ArgumentOutOfRangeException(nameof(value), "Skia geometry requires a finite single precision value.");
}
