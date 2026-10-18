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
    /// <returns>The drawing bounds and hit-test regions.</returns>
    private static (Rect Bounds, IReadOnlyList<DrawingInkRegion> Regions) BuildInkRegions(IReadOnlyList<DrawCommand> commands)
    {
        List<DrawingInkRegion> regions = [];
        List<DrawingClip> clips = [];
        var bounds = Rect.Empty;
        foreach (var command in commands)
        {
            if (command is ClipDrawCommand clip)
            {
                clips.Add(new(clip.CurrentRect, clip.CurrentRadiusX, clip.CurrentRadiusY));
            }
            else if (command is PopDrawCommand)
            {
                if (clips.Count > 0)
                {
                    clips.RemoveAt(clips.Count - 1);
                }
            }
            else if (TryCreateInkRegion(command, clips, out var region))
            {
                regions.Add(region);
                bounds.Union(region.Bounds);
            }
        }

        return (bounds, regions);
    }

    /// <summary>Creates a clipped ink region for one drawing command.</summary>
    /// <param name="command">The retained command.</param>
    /// <param name="clips">The active drawing clips.</param>
    /// <param name="region">The resulting region.</param>
    /// <returns>Whether the command contributes visible ink.</returns>
    private static bool TryCreateInkRegion(DrawCommand command, IReadOnlyList<DrawingClip> clips, out DrawingInkRegion region)
    {
        switch (command)
        {
            case RectangleDrawCommand rectangle when !rectangle.Rect.IsEmpty && (rectangle.Brush is not null || rectangle.Pen is not null):
            {
                var thickness = Math.Max(0, rectangle.Pen?.Thickness ?? 0);
                var bounds = thickness > 0
                    ? Rect.Inflate(rectangle.Rect, thickness * Half, thickness * Half)
                    : rectangle.Rect;
                return TryClipRegion(
                    new(bounds, SnapshotClips(clips), rectangle.Rect, rectangle.RadiusX, rectangle.RadiusY, rectangle.Brush is not null, thickness),
                    out region);
            }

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

            case ImageDrawCommand image:
                return TryClipRegion(DrawingInkRegion.CreateRectangle(image.Rect, SnapshotClips(clips)), out region);

            case VideoDrawCommand video:
                return TryClipRegion(DrawingInkRegion.CreateRectangle(video.GetRectangle(), SnapshotClips(clips)), out region);

            case ViewportDrawCommand viewport:
                return TryClipRegion(DrawingInkRegion.CreateRectangle(viewport.Rect, SnapshotClips(clips)), out region);

            case VisualDrawCommand embedded:
            {
                var embeddedBounds = VisualTreeHelper.GetDescendantBounds(embedded.Visual);
                if (!embeddedBounds.IsEmpty)
                {
                    embeddedBounds.Offset(embedded.Visual.Bounds.X, embedded.Visual.Bounds.Y);
                }

                return TryClipRegion(DrawingInkRegion.CreateRectangle(embeddedBounds, SnapshotClips(clips)), out region);
            }

            default:
                return RejectRegion(out region);
        }
    }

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
    private readonly record struct DrawingClip(Rect Bounds, double RadiusX, double RadiusY);

    /// <summary>Describes a retained rectangular or rounded-rectangular ink contribution.</summary>
    /// <param name="Bounds">The clipped enclosing bounds.</param>
    /// <param name="Clips">The active drawing clips.</param>
    /// <param name="Shape">The uninflated geometry bounds.</param>
    /// <param name="RadiusX">The horizontal corner radius.</param>
    /// <param name="RadiusY">The vertical corner radius.</param>
    /// <param name="HasFill">Whether the geometry has a fill.</param>
    /// <param name="PenThickness">The stroke thickness.</param>
    private sealed record DrawingInkRegion(
        Rect Bounds,
        IReadOnlyList<DrawingClip> Clips,
        Rect Shape,
        double RadiusX,
        double RadiusY,
        bool HasFill,
        double PenThickness)
    {
        /// <summary>Gets the empty sentinel used by failed creation paths.</summary>
        internal static DrawingInkRegion Empty { get; } = CreateRectangle(Rect.Empty, []);

        /// <summary>Creates an ordinary filled rectangular region.</summary>
        /// <param name="bounds">The rectangle.</param>
        /// <param name="clips">The active clips.</param>
        /// <returns>The retained region.</returns>
        internal static DrawingInkRegion CreateRectangle(Rect bounds, IReadOnlyList<DrawingClip> clips) =>
            new(bounds, clips, bounds, 0, 0, true, 0);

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

        /// <summary>Tests clipped fill and stroke geometry.</summary>
        /// <param name="point">The local point.</param>
        /// <returns>Whether this ink contains the point.</returns>
        private bool ContainsCore(Point point)
        {
            if (!Bounds.Contains(point) || !ContainsAllClips(point))
            {
                return false;
            }

            if (HasFill && ContainsRoundedRectangle(Shape, RadiusX, RadiusY, point))
            {
                return true;
            }

            return PenThickness > 0 && ContainsStroke(point);
        }

        /// <summary>Tests every active drawing clip.</summary>
        /// <param name="point">The local point.</param>
        /// <returns>Whether every clip retains the point.</returns>
        private bool ContainsAllClips(Point point)
        {
            foreach (var clip in Clips)
            {
                if (!ContainsRoundedRectangle(clip.Bounds, clip.RadiusX, clip.RadiusY, point))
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
    }
}
