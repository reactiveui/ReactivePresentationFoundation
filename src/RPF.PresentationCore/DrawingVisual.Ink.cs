// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Computes retained ink bounds and shape-aware point hits for a drawing visual.</summary>
public partial class DrawingVisual
{
    /// <summary>The multiplier used to calculate half extents.</summary>
    private const double Half = 0.5;

    /// <summary>The normalized squared radius of an ellipse.</summary>
    private const double NormalizedRadius = 1;

    /// <summary>Measures commands without publishing a retained drawing or subscribing to resources.</summary>
    /// <param name="commands">The transient drawing commands.</param>
    /// <param name="start">The first command.</param>
    /// <param name="count">The command count, or negative for all remaining commands.</param>
    /// <param name="projectViewport">Whether to measure projected 3D ink instead of the retained surface.</param>
    /// <returns>The local geometric ink bounds.</returns>
    internal static Rect MeasureCommandBounds(IReadOnlyList<DrawCommand> commands, int start = 0, int count = -1, bool projectViewport = false) =>
        BuildInkRegions(commands, start, count, projectViewport).Bounds;

    /// <summary>Tests the published drawing at a point expressed in local coordinates.</summary>
    /// <param name="point">The local point.</param>
    /// <returns>Whether retained ink contains the point.</returns>
    internal bool HitTestDrawing(Point point)
    {
        VerifyAccess();
        for (var index = _inkRegions.Count - 1; index >= 0; index--)
        {
            if (DrawingInkRegion.Contains(_inkRegions[index], point))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Builds the immutable ink description published with one retained drawing.</summary>
    /// <param name="commands">The proposed retained drawing commands.</param>
    /// <param name="start">The first command.</param>
    /// <param name="count">The command count, or negative for all remaining commands.</param>
    /// <param name="projectViewport">Whether to measure projected 3D ink instead of the retained surface.</param>
    /// <returns>The drawing bounds and hit-test regions.</returns>
    private static (Rect Bounds, IReadOnlyList<DrawingInkRegion> Regions) BuildInkRegions(IReadOnlyList<DrawCommand> commands, int start = 0, int count = -1, bool projectViewport = false)
    {
        List<DrawingInkRegion> regions = [];
        List<DrawingClip> clips = [];
        Stack<(Matrix Matrix, int ClipCount)> states = new();
        var matrix = Matrix.Identity;
        var bounds = Rect.Empty;
        var end = count < 0 ? commands.Count : start + count;
        for (var index = start; index < end; index++)
        {
            var command = commands[index];
            if (TryApplyInkState(command, clips, states, ref matrix))
            {
                continue;
            }

            if (TryCreateInkRegion(command, [], projectViewport, out var localRegion) &&
                TryClipRegion(localRegion with { Bounds = TransformInkBounds(localRegion.Bounds, matrix), Matrix = matrix, Clips = SnapshotClips(clips) }, out var region))
            {
                regions.Add(region);
                bounds.Union(region.Bounds);
            }
        }

        return (bounds, regions);
    }

    /// <summary>Applies a typed scope transition before creating leaf ink.</summary>
    /// <param name="command">The retained command.</param>
    /// <param name="clips">The active fixed-coordinate clips.</param>
    /// <param name="states">The saved coordinate systems and clip depths.</param>
    /// <param name="matrix">The cumulative matrix.</param>
    /// <returns>Whether the command changed state.</returns>
    private static bool TryApplyInkState(DrawCommand command, List<DrawingClip> clips, Stack<(Matrix Matrix, int ClipCount)> states, ref Matrix matrix)
    {
        if (command is ClipDrawCommand clip)
        {
            states.Push((matrix, clips.Count));
            var shape = clip.CurrentRect;
            clips.Add(new(TransformInkBounds(shape, matrix), clip.CurrentRadiusX, clip.CurrentRadiusY, clip.IsEllipse, clip.Geometry, matrix, shape));
            return true;
        }

        if (command is RPF.Presentation.TransformDrawCommand transform)
        {
            states.Push((matrix, clips.Count));
            matrix = (transform.Transform?.Value ?? Matrix.Identity) * matrix;
            return true;
        }

        if (command is PopDrawCommand)
        {
            if (states.Count == 0)
            {
                throw new InvalidOperationException("The drawing context has no pushed state to restore.");
            }

            var previous = states.Pop();
            matrix = previous.Matrix;
            clips.RemoveRange(previous.ClipCount, clips.Count - previous.ClipCount);
            return true;
        }

        if (command is not (RPF.Presentation.OpacityDrawCommand or RPF.Presentation.EffectDrawCommand or RPF.Presentation.OpacityMaskDrawCommand))
        {
            return false;
        }

        states.Push((matrix, clips.Count));
        return true;
    }

    /// <summary>Maps local ink to the containing visual, rejecting singular area.</summary>
    /// <param name="bounds">The local ink bounds.</param>
    /// <param name="matrix">The cumulative drawing matrix.</param>
    /// <returns>The transformed bounds, or empty for collapsed ink.</returns>
    private static Rect TransformInkBounds(Rect bounds, Matrix matrix)
    {
        if (bounds.IsEmpty || !matrix.HasInverse || !double.IsFinite(matrix.Determinant))
        {
            return Rect.Empty;
        }

        if (matrix.IsIdentity)
        {
            return bounds;
        }

        var first = matrix.Transform(bounds.TopLeft);
        var second = matrix.Transform(bounds.TopRight);
        var third = matrix.Transform(bounds.BottomLeft);
        var fourth = matrix.Transform(bounds.BottomRight);
        var left = Math.Min(Math.Min(first.X, second.X), Math.Min(third.X, fourth.X));
        var top = Math.Min(Math.Min(first.Y, second.Y), Math.Min(third.Y, fourth.Y));
        var right = Math.Max(Math.Max(first.X, second.X), Math.Max(third.X, fourth.X));
        var bottom = Math.Max(Math.Max(first.Y, second.Y), Math.Max(third.Y, fourth.Y));
        return new(left, top, right - left, bottom - top);
    }

    /// <summary>Creates a clipped ink region for one drawing command.</summary>
    /// <param name="command">The retained command.</param>
    /// <param name="clips">The active drawing clips.</param>
    /// <param name="projectViewport">Whether to measure projected 3D ink instead of the retained surface.</param>
    /// <param name="region">The resulting region.</param>
    /// <returns>Whether the command contributes visible ink.</returns>
    private static bool TryCreateInkRegion(DrawCommand command, IReadOnlyList<DrawingClip> clips, bool projectViewport, out DrawingInkRegion region)
    {
        if (command is RectangleDrawCommand rectangle)
        {
            return TryCreateRectangleInkRegion(rectangle, clips, out region);
        }

        if (command is GeometryDrawCommand { GlyphRun: { } run })
        {
            return TryCreateGlyphRunInkRegion(run, clips, out region);
        }

        if (command is GeometryDrawCommand geometry)
        {
            return TryCreateGeometryInkRegion(geometry, clips, out region);
        }

        switch (command)
        {
            case FormattedTextDrawCommand formatted:
                return TryClipRegion(
                    DrawingInkRegion.CreateRectangle(
                        MeasureTextInk(
                            formatted.Text.Text,
                            formatted.Text.FontSize,
                            formatted.Text.Typeface,
                            formatted.Origin),
                        SnapshotClips(clips)),
                    out region);

            case TextDrawCommand text:
                return TryClipRegion(
                    DrawingInkRegion.CreateRectangle(
                        MeasureTextInk(text.Text, text.FontSize, null, text.Origin),
                        SnapshotClips(clips)),
                    out region);

            case RPF.Presentation.DrawingResourceDrawCommand resource:
            {
                DrawingResourceGraph.Validate(resource.Drawing);
                return resource.Drawing is GeometryDrawing { Geometry: { } shape } drawing
                    ? TryCreateGeometryInkRegion(new(drawing.Brush, drawing.Pen, shape), clips, out region)
                    : TryClipRegion(DrawingInkRegion.CreateRectangle(resource.Drawing.Bounds, SnapshotClips(clips)), out region);
            }

            case ImageDrawCommand image:
                return TryClipRegion(DrawingInkRegion.CreateRectangle(image.GetRectangle(), SnapshotClips(clips)), out region);

            case VideoDrawCommand video:
                return TryClipRegion(DrawingInkRegion.CreateRectangle(video.GetRectangle(), SnapshotClips(clips)), out region);

            case ViewportDrawCommand viewport:
            {
                var bounds = projectViewport ? viewport.Source.GetProjectedBounds() : viewport.Rect;
                return TryClipRegion(DrawingInkRegion.CreateRectangle(bounds, SnapshotClips(clips)), out region);
            }

            case VisualDrawCommand embedded:
            {
                var embeddedBounds = VisualInkBounds.GetOuterBounds(embedded.Visual, projectViewport);

                return TryClipRegion(DrawingInkRegion.CreateRectangle(embeddedBounds, SnapshotClips(clips)), out region);
            }

            default:
                return RejectRegion(out region);
        }
    }

    /// <summary>Creates retained ink for an ordinary rectangle command.</summary>
    /// <param name="rectangle">The rectangle command.</param>
    /// <param name="clips">The active clips.</param>
    /// <param name="region">The resulting ink region.</param>
    /// <returns>Whether the rectangle contributes visible ink.</returns>
    private static bool TryCreateRectangleInkRegion(
        RectangleDrawCommand rectangle,
        IReadOnlyList<DrawingClip> clips,
        out DrawingInkRegion region)
    {
        if (rectangle.Rect.IsEmpty || (rectangle.Brush is null && rectangle.Pen is null))
        {
            return RejectRegion(out region);
        }

        var thickness = Math.Max(0, rectangle.Pen?.Thickness ?? 0);
        var bounds = thickness > 0 ? Rect.Inflate(rectangle.Rect, thickness * Half, thickness * Half) : rectangle.Rect;
        return TryClipRegion(
            new(bounds, SnapshotClips(clips), rectangle.Rect, rectangle.RadiusX, rectangle.RadiusY, rectangle.Brush is not null, thickness, false, Pen: rectangle.Pen),
            out region);
    }

    /// <summary>Creates retained ink for a live primitive geometry.</summary>
    /// <param name="command">The geometry command.</param>
    /// <param name="clips">The active clips.</param>
    /// <param name="region">The resulting ink region.</param>
    /// <returns>Whether the geometry contributes visible ink.</returns>
    private static bool TryCreateGeometryInkRegion(
        GeometryDrawCommand command,
        IReadOnlyList<DrawingClip> clips,
        out DrawingInkRegion region)
    {
        var shape = command.Geometry.Bounds;
        if (!CanDrawGeometry(command, shape))
        {
            return RejectRegion(out region);
        }

        var thickness = GetPenThickness(command.Pen);
        var bounds = command.Pen is { Brush: not null } pen ? command.Geometry.GetRenderBounds(pen) : shape;
        var (radiusX, radiusY, isEllipse) = GetGeometryShape(command.Geometry);
        return TryClipRegion(
            new(
                bounds,
                SnapshotClips(clips),
                shape,
                radiusX,
                radiusY,
                command.Brush is not null,
                thickness,
                isEllipse,
                command.Geometry,
                command.Pen),
            out region);
    }

    /// <summary>Creates the ink region of a glyph run: its ink box at its baseline origin, not its outlines, as the hit testing and bounds
    /// walkers of WPF take it.</summary>
    /// <param name="run">The glyph run.</param>
    /// <param name="clips">The active drawing clips.</param>
    /// <param name="region">The resulting region.</param>
    /// <returns>Whether the run has ink.</returns>
    private static bool TryCreateGlyphRunInkRegion(GlyphRun run, IReadOnlyList<DrawingClip> clips, out DrawingInkRegion region)
    {
        var ink = run.ComputeInkBoundingBox();
        if (ink.IsEmpty)
        {
            return RejectRegion(out region);
        }

        ink.Offset((Vector)run.BaselineOrigin);
        return TryClipRegion(DrawingInkRegion.CreateRectangle(ink, SnapshotClips(clips)), out region);
    }

    /// <summary>Checks whether a geometry command has paint and nondegenerate bounds.</summary>
    /// <param name="command">The command.</param>
    /// <param name="shape">The current geometry bounds.</param>
    /// <returns>Whether the command can contribute ink.</returns>
    private static bool CanDrawGeometry(GeometryDrawCommand command, Rect shape) =>
        (command.Brush is not null || command.Pen is { Brush: not null }) &&
        !shape.IsEmpty &&
        ((shape.Width > 0 && shape.Height > 0) || command.Pen is { Brush: not null, Thickness: not 0 });

    /// <summary>Returns a nonnegative stroke thickness.</summary>
    /// <param name="pen">The optional pen.</param>
    /// <returns>The effective thickness.</returns>
    private static double GetPenThickness(Pen? pen) => pen?.Brush is null ? 0 : Math.Abs(pen.Thickness);

    /// <summary>Extracts the shape-specific data required by point hit testing.</summary>
    /// <param name="geometry">The live geometry.</param>
    /// <returns>The corner radii and ellipse discriminator.</returns>
    private static (double RadiusX, double RadiusY, bool IsEllipse) GetGeometryShape(Geometry geometry) => geometry switch
    {
        RectangleGeometry rectangle => (rectangle.RadiusX, rectangle.RadiusY, false),
        EllipseGeometry => (0, 0, true),
        _ => (0, 0, false),
    };

    /// <summary>Copies the active clip stack into an immutable command snapshot.</summary>
    /// <param name="clips">The active clips.</param>
    /// <returns>The independent clip snapshot.</returns>
    private static DrawingClip[] SnapshotClips(IReadOnlyList<DrawingClip> clips)
    {
        if (clips.Count == 0)
        {
            return [];
        }

        var snapshot = new DrawingClip[clips.Count];
        for (var index = 0; index < clips.Count; index++)
        {
            snapshot[index] = clips[index];
        }

        return snapshot;
    }

    /// <summary>Measures retained text without making drawing publication depend on backend registration.</summary>
    /// <param name="text">The text.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="typeface">The optional font face.</param>
    /// <returns>The measured or conservative fallback size.</returns>
    private static Size MeasureText(string text, double fontSize, Typeface? typeface)
    {
        if (TextServices.Measurer is not null)
        {
            return typeface is null
                ? TextServices.Measure(text, fontSize)
                : TextServices.MeasureFormatted(text, fontSize, typeface);
        }

        return new(text.Length * fontSize, fontSize);
    }

    /// <summary>Measures visible text ink and positions it at the retained origin.</summary>
    /// <param name="text">The text.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="typeface">The optional font face.</param>
    /// <param name="origin">The drawing origin.</param>
    /// <returns>The visible ink bounds, or empty for a run without glyph ink.</returns>
    private static Rect MeasureTextInk(string text, double fontSize, Typeface? typeface, Point origin)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Rect.Empty;
        }

        var bounds = TextServices.Measurer is ITextInkMeasurer ink
            ? MeasureTextInk(ink, text, fontSize, typeface)
            : new Rect(new(0, 0), MeasureText(text, fontSize, typeface));

        if (!bounds.IsEmpty)
        {
            bounds.Offset(origin.X, origin.Y);
        }

        return bounds;
    }

    /// <summary>Routes ink measurement through the default or requested typeface overload.</summary>
    /// <param name="ink">The registered ink measurer.</param>
    /// <param name="text">The text.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="typeface">The optional font face.</param>
    /// <returns>The visible glyph ink.</returns>
    private static Rect MeasureTextInk(ITextInkMeasurer ink, string text, double fontSize, Typeface? typeface) =>
        typeface is null ? ink.MeasureInk(text, fontSize) : ink.MeasureInk(text, fontSize, typeface);

    /// <summary>Rejects empty or wholly clipped ink.</summary>
    /// <param name="candidate">The proposed region.</param>
    /// <param name="region">The accepted region.</param>
    /// <returns>Whether the region has nonempty clipped bounds.</returns>
    private static bool TryClipRegion(DrawingInkRegion candidate, out DrawingInkRegion region)
    {
        var clipped = candidate.Bounds;
        foreach (var clip in candidate.Clips)
        {
            clipped = Rect.Intersect(clipped, clip.Bounds);
        }

        if (clipped.IsEmpty)
        {
            return RejectRegion(out region);
        }

        region = candidate with { Bounds = clipped };
        return true;
    }

    /// <summary>Returns the non-null empty sentinel for an absent ink region.</summary>
    /// <param name="region">The empty region.</param>
    /// <returns>Always false.</returns>
    private static bool RejectRegion(out DrawingInkRegion region)
    {
        region = DrawingInkRegion.Empty;
        return false;
    }

    /// <summary>Refreshes geometry-dependent ink metadata and requests repaint.</summary>
    private void RefreshInkAndInvalidate()
    {
        var (contentBounds, inkRegions) = BuildInkRegions(_drawing);
        _contentBounds = contentBounds;
        _inkRegions = inkRegions;
        InvalidateVisual();
    }

    /// <summary>Describes one active rectangle-geometry clip.</summary>
    /// <param name="Bounds">The clip bounds.</param>
    /// <param name="RadiusX">The horizontal corner radius.</param>
    /// <param name="RadiusY">The vertical corner radius.</param>
    /// <param name="IsEllipse">Whether the clip is elliptical.</param>
    /// <param name="Geometry">The live path clip, when supplied.</param>
    /// <param name="Matrix">The coordinate system captured when the clip was pushed.</param>
    /// <param name="Shape">The untransformed clip bounds.</param>
    private readonly record struct DrawingClip(Rect Bounds, double RadiusX, double RadiusY, bool IsEllipse, Geometry? Geometry = null, Matrix Matrix = default, Rect Shape = default);

    /// <summary>Describes a retained rectangular or rounded-rectangular ink contribution.</summary>
    /// <param name="Bounds">The clipped enclosing bounds.</param>
    /// <param name="Clips">The active drawing clips.</param>
    /// <param name="Shape">The uninflated geometry bounds.</param>
    /// <param name="RadiusX">The horizontal corner radius.</param>
    /// <param name="RadiusY">The vertical corner radius.</param>
    /// <param name="HasFill">Whether the geometry has a fill.</param>
    /// <param name="PenThickness">The stroke thickness.</param>
    /// <param name="IsEllipse">Whether the shape is elliptical.</param>
    /// <param name="Geometry">The live geometry, when supplied.</param>
    /// <param name="Pen">The live stroke settings, when supplied.</param>
    /// <param name="Matrix">The cumulative local-to-visual transformation.</param>
    private sealed record DrawingInkRegion(
        Rect Bounds,
        IReadOnlyList<DrawingClip> Clips,
        Rect Shape,
        double RadiusX,
        double RadiusY,
        bool HasFill,
        double PenThickness,
        bool IsEllipse,
        Geometry? Geometry = null,
        Pen? Pen = null,
        Matrix Matrix = default)
    {
        /// <summary>Gets the empty sentinel used by failed creation paths.</summary>
        internal static DrawingInkRegion Empty { get; } = CreateRectangle(Rect.Empty, []);

        /// <summary>Creates an ordinary filled rectangular region.</summary>
        /// <param name="bounds">The rectangle.</param>
        /// <param name="clips">The active clips.</param>
        /// <returns>The retained region.</returns>
        internal static DrawingInkRegion CreateRectangle(Rect bounds, IReadOnlyList<DrawingClip> clips) =>
            new(bounds, clips, bounds, 0, 0, true, 0, false);

        /// <summary>Tests a retained ink region from its containing visual.</summary>
        /// <param name="region">The retained region.</param>
        /// <param name="point">The local point.</param>
        /// <returns>Whether the region paints the point.</returns>
        internal static bool Contains(DrawingInkRegion region, Point point) => region.ContainsCore(point);

        /// <summary>Tests an axis-aligned rounded rectangle.</summary>
        /// <param name="rectangle">The rectangle.</param>
        /// <param name="radiusX">The horizontal corner radius.</param>
        /// <param name="radiusY">The vertical corner radius.</param>
        /// <param name="point">The point.</param>
        /// <returns>Whether the point lies in the rounded rectangle.</returns>
        private static bool ContainsRoundedRectangle(Rect rectangle, double radiusX, double radiusY, Point point)
        {
            if (!rectangle.Contains(point))
            {
                return false;
            }

            var horizontalRadius = Math.Min(Math.Abs(radiusX), rectangle.Width * Half);
            var verticalRadius = Math.Min(Math.Abs(radiusY), rectangle.Height * Half);
            if (horizontalRadius <= 0 || verticalRadius <= 0 ||
                (point.X >= rectangle.Left + horizontalRadius && point.X <= rectangle.Right - horizontalRadius) ||
                (point.Y >= rectangle.Top + verticalRadius && point.Y <= rectangle.Bottom - verticalRadius))
            {
                return true;
            }

            var centerX = point.X < rectangle.Left + horizontalRadius
                ? rectangle.Left + horizontalRadius
                : rectangle.Right - horizontalRadius;
            var centerY = point.Y < rectangle.Top + verticalRadius
                ? rectangle.Top + verticalRadius
                : rectangle.Bottom - verticalRadius;
            var normalizedX = (point.X - centerX) / horizontalRadius;
            var normalizedY = (point.Y - centerY) / verticalRadius;
            return (normalizedX * normalizedX) + (normalizedY * normalizedY) <= NormalizedRadius;
        }

        /// <summary>Tests an axis-aligned ellipse.</summary>
        /// <param name="ellipse">The ellipse bounds.</param>
        /// <param name="point">The point.</param>
        /// <returns>Whether the point lies in the ellipse.</returns>
        private static bool ContainsEllipse(Rect ellipse, Point point)
        {
            if (ellipse.IsEmpty || ellipse.Width <= 0 || ellipse.Height <= 0)
            {
                return false;
            }

            var radiusX = ellipse.Width * Half;
            var radiusY = ellipse.Height * Half;
            var normalizedX = (point.X - (ellipse.X + radiusX)) / radiusX;
            var normalizedY = (point.Y - (ellipse.Y + radiusY)) / radiusY;
            return (normalizedX * normalizedX) + (normalizedY * normalizedY) <= NormalizedRadius;
        }

        /// <summary>Maps a visual-space point into a nonsingular local coordinate system.</summary>
        /// <param name="matrix">The local-to-visual matrix.</param>
        /// <param name="point">The visual point.</param>
        /// <param name="local">The local point.</param>
        /// <returns>Whether the inverse exists.</returns>
        private static bool TryMapToLocal(Matrix matrix, Point point, out Point local)
        {
            local = point;
            if (!matrix.HasInverse || !double.IsFinite(matrix.Determinant))
            {
                return false;
            }

            if (matrix.IsIdentity)
            {
                return true;
            }

            matrix.Invert();
            local = matrix.Transform(point);
            return true;
        }

        /// <summary>Tests clipped fill and stroke geometry.</summary>
        /// <param name="point">The local point.</param>
        /// <returns>Whether this ink contains the point.</returns>
        private bool ContainsCore(Point point)
        {
            if (!Bounds.Contains(point) || !ContainsAllClips(point))
            {
                return false;
            }

            if (!TryMapToLocal(Matrix, point, out point))
            {
                return false;
            }

            if (Geometry is { } geometry)
            {
                return ContainsGeometry(geometry, point);
            }

            if (HasFill && ContainsShape(Shape, point))
            {
                return true;
            }

            return PenThickness > 0 && ContainsStroke(point);
        }

        /// <summary>Tests the original geometry and stroke in its unscaled coordinates.</summary>
        /// <param name="geometry">The retained geometry.</param>
        /// <param name="point">The local point.</param>
        /// <returns>Whether fill or stroke contains the point.</returns>
        private bool ContainsGeometry(Geometry geometry, Point point) =>
            (HasFill && geometry.FillContains(point)) || (Pen is { Brush: not null } pen && geometry.StrokeContains(pen, point));

        /// <summary>Tests every active drawing clip.</summary>
        /// <param name="point">The local point.</param>
        /// <returns>Whether every clip retains the point.</returns>
        private bool ContainsAllClips(Point point)
        {
            foreach (var clip in Clips)
            {
                if (!TryMapToLocal(clip.Matrix, point, out var localPoint))
                {
                    return false;
                }

                var contains = clip.IsEllipse
                    ? ContainsEllipse(clip.Shape, localPoint)
                    : ContainsRoundedRectangle(clip.Shape, clip.RadiusX, clip.RadiusY, localPoint);
                if (clip.Geometry is { } geometry)
                {
                    contains = geometry.FillContains(localPoint);
                }

                if (!contains)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Tests the stroked outline, preserving square corners for ordinary rectangles.</summary>
        /// <param name="point">The local point.</param>
        /// <returns>Whether the stroke paints the point.</returns>
        private bool ContainsStroke(Point point)
        {
            var half = PenThickness * Half;
            if (IsEllipse)
            {
                return ContainsEllipseStroke(point, half);
            }

            var outer = Rect.Inflate(Shape, half, half);
            var hasRoundedCorners = RadiusX > 0 && RadiusY > 0;
            var outerRadiusX = hasRoundedCorners ? RadiusX + half : 0;
            var outerRadiusY = hasRoundedCorners ? RadiusY + half : 0;
            if (!ContainsRoundedRectangle(outer, outerRadiusX, outerRadiusY, point))
            {
                return false;
            }

            var inner = Rect.Inflate(Shape, -half, -half);
            return inner.IsEmpty || !ContainsRoundedRectangle(
                inner,
                hasRoundedCorners ? Math.Max(0, RadiusX - half) : 0,
                hasRoundedCorners ? Math.Max(0, RadiusY - half) : 0,
                point);
        }

        /// <summary>Tests the stroked band of an ellipse.</summary>
        /// <param name="point">The point.</param>
        /// <param name="halfThickness">Half the stroke thickness.</param>
        /// <returns>Whether the point lies in the elliptical stroke.</returns>
        private bool ContainsEllipseStroke(Point point, double halfThickness)
        {
            if (!ContainsEllipse(Rect.Inflate(Shape, halfThickness, halfThickness), point))
            {
                return false;
            }

            var inner = Rect.Inflate(Shape, -halfThickness, -halfThickness);
            return inner.IsEmpty || inner.Width <= 0 || inner.Height <= 0 || !ContainsEllipse(inner, point);
        }

        /// <summary>Tests the region's uninflated fill shape.</summary>
        /// <param name="shape">The shape bounds.</param>
        /// <param name="point">The point.</param>
        /// <returns>Whether the point lies within the shape.</returns>
        private bool ContainsShape(Rect shape, Point point) => IsEllipse
            ? ContainsEllipse(shape, point)
            : ContainsRoundedRectangle(shape, RadiusX, RadiusY, point);
    }
}
