// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Maps content between guidelines onto whole device pixels using piecewise affine segments.</summary>
/// <remarks>A plan keeps its storage when it is built again, so a renderer that reuses one plans each frame without allocating.</remarks>
internal sealed class SkiaGuidelinePlan
{
    /// <summary>The most replayed cells a single plan may create.</summary>
    private const int MaximumCells = 64;

    /// <summary>The number of values in a dynamic guideline pair.</summary>
    private const int PairStride = 2;

    /// <summary>The tolerance below which two coordinates are the same.</summary>
    private const double Epsilon = 1E-9;

    /// <summary>The tolerance below which a matrix coefficient is zero.</summary>
    private const float FloatEpsilon = 1E-6F;

    /// <summary>One half, used to round to the nearest pixel.</summary>
    private const double Half = 0.5;

    /// <summary>The number of guidelines above which segments are clipped to strips.</summary>
    private const int MinimumGuidesForStrips = 2;

    /// <summary>The coordinate used for strip edges that extend without limit.</summary>
    private const float Unbounded = 1E7F;

    /// <summary>The segment of an axis without guidelines.</summary>
    private static readonly Segment Identity = new(1, 0, -Unbounded, Unbounded, false);

    /// <summary>The cells that together cover the plane; the first <see cref="Count"/> are in use.</summary>
    private Cell[] _cells = new Cell[1];

    /// <summary>The horizontal segments of the latest build.</summary>
    private Segment[] _horizontal = new Segment[1];

    /// <summary>The vertical segments of the latest build.</summary>
    private Segment[] _vertical = new Segment[1];

    /// <summary>The vertical guideline positions read by the latest build.</summary>
    private double[] _xs = [];

    /// <summary>The horizontal guideline positions read by the latest build.</summary>
    private double[] _ys = [];

    /// <summary>Gets the number of cells to replay.</summary>
    internal int Count { get; private set; }

    /// <summary>Creates a plan for the current canvas matrix.</summary>
    /// <param name="matrix">The canvas matrix.</param>
    /// <param name="xs">The sorted vertical guideline positions.</param>
    /// <param name="ys">The sorted horizontal guideline positions.</param>
    /// <returns>The plan, or null when the matrix does not allow snapping.</returns>
    internal static SkiaGuidelinePlan? Create(SKMatrix matrix, double[] xs, double[] ys)
    {
        var plan = new SkiaGuidelinePlan();
        return plan.Build(matrix, xs, xs.Length, ys, ys.Length) ? plan : null;
    }

    /// <summary>Reads, filters and sorts guideline coordinates.</summary>
    /// <param name="values">The collection, or null.</param>
    /// <param name="dynamic">Whether values are (position, step) pairs.</param>
    /// <returns>The distinct finite positions in ascending order.</returns>
    internal static double[] Read(DoubleCollection? values, bool dynamic)
    {
        double[] positions = [];
        var count = Read(values, dynamic, ref positions);
        return count == positions.Length ? positions : positions[..count];
    }

    /// <summary>Rounds a device coordinate to the nearest whole pixel, halves up.</summary>
    /// <param name="value">The device coordinate.</param>
    /// <returns>The pixel boundary.</returns>
    internal static double Snap(double value) => Math.Floor(value + Half);

    /// <summary>Builds the plan again for the current canvas matrix and a visual's or a drawing's guidelines, reusing its storage.</summary>
    /// <param name="matrix">The canvas matrix.</param>
    /// <param name="xs">The vertical guidelines, or null.</param>
    /// <param name="ys">The horizontal guidelines, or null.</param>
    /// <param name="dynamic">Whether the values are (position, step) pairs.</param>
    /// <returns>False when the matrix does not allow snapping or no guideline is usable; the plan then has no cells.</returns>
    internal bool TryBuild(SKMatrix matrix, DoubleCollection? xs, DoubleCollection? ys, bool dynamic)
    {
        var verticalCount = Read(xs, dynamic, ref _xs);
        var horizontalCount = Read(ys, dynamic, ref _ys);
        return Build(matrix, _xs, verticalCount, _ys, horizontalCount);
    }

    /// <summary>Applies one cell to the canvas: the local adjustment and, when needed, the pixel strip clip.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <param name="index">The cell index.</param>
    internal void Enter(SKCanvas canvas, int index)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Count);
        var cell = _cells[index];
        var matrix = SKMatrix.CreateScaleTranslation(cell.X.Scale, cell.Y.Scale, cell.X.Offset, cell.Y.Offset);
        canvas.Concat(in matrix);
        if (!cell.X.IsBounded && !cell.Y.IsBounded)
        {
            return;
        }

        canvas.ClipRect(new(cell.X.Low, cell.Y.Low, cell.X.High, cell.Y.High));
    }

    /// <summary>Reads, filters and sorts guideline coordinates into a reused buffer.</summary>
    /// <param name="values">The collection, or null.</param>
    /// <param name="dynamic">Whether values are (position, step) pairs.</param>
    /// <param name="positions">The buffer, replaced by a larger one when it is too small.</param>
    /// <returns>The number of distinct finite positions, in ascending order at the start of the buffer.</returns>
    private static int Read(DoubleCollection? values, bool dynamic, ref double[] positions)
    {
        if (values is null || values.Count == 0)
        {
            return 0;
        }

        var stride = dynamic ? PairStride : 1;
        var capacity = (values.Count + stride - 1) / stride;
        if (positions.Length < capacity)
        {
            positions = new double[capacity];
        }

        var count = 0;
        for (var index = 0; index < values.Count; index += stride)
        {
            var value = values[index];
            if (double.IsFinite(value))
            {
                positions[count] = value;
                count++;
            }
        }

        Array.Sort(positions, 0, count);

        // A position close to the sorted one before it is dropped, as is each later position of a close run.
        var distinct = Math.Min(count, 1);
        var previous = count > 0 ? positions[0] : 0;
        for (var index = 1; index < count; index++)
        {
            var current = positions[index];
            if (Math.Abs(current - previous) >= Epsilon)
            {
                positions[distinct] = current;
                distinct++;
            }

            previous = current;
        }

        return distinct;
    }

    /// <summary>Checks that the matrix is a scale and translation.</summary>
    /// <param name="matrix">The matrix.</param>
    /// <returns>Whether guidelines can snap through it.</returns>
    private static bool IsAxisAligned(SKMatrix matrix) =>
        MathF.Abs(matrix.SkewX) < FloatEpsilon && MathF.Abs(matrix.SkewY) < FloatEpsilon && MathF.Abs(matrix.Persp0) < FloatEpsilon && MathF.Abs(matrix.Persp1) < FloatEpsilon
        && float.IsFinite(matrix.ScaleX) && float.IsFinite(matrix.ScaleY) && MathF.Abs(matrix.ScaleX) > FloatEpsilon && MathF.Abs(matrix.ScaleY) > FloatEpsilon;

    /// <summary>Builds the affine segments of one axis into a reused buffer.</summary>
    /// <param name="guides">The sorted positions.</param>
    /// <param name="count">The number of positions in use.</param>
    /// <param name="endsOnly">Whether only the first and last position take part.</param>
    /// <param name="scale">The device scale of the axis.</param>
    /// <param name="translate">The device translation of the axis.</param>
    /// <param name="segments">The buffer, replaced by a larger one when it is too small.</param>
    /// <returns>The number of segments; a single unbounded segment when there are no guidelines.</returns>
    private static int BuildSegments(double[] guides, int count, bool endsOnly, double scale, double translate, ref Segment[] segments)
    {
        var used = endsOnly && count > PairStride ? PairStride : count;
        var needed = Math.Max(used - 1, 1);
        if (segments.Length < needed)
        {
            segments = new Segment[needed];
        }

        if (used < PairStride)
        {
            segments[0] = CreateSingleSegment(guides, used, scale, translate);
            return 1;
        }

        var result = 0;
        for (var index = 0; index < used - 1; index++)
        {
            // With only the ends taking part, the first position pairs with the last.
            var next = guides[endsOnly && index + PairStride == used ? count - 1 : index + 1];
            if (TryCreateSegment(guides[index], next, scale, translate, out var segment))
            {
                segments[result] = Extend(segment, index == 0, index == used - PairStride, used > MinimumGuidesForStrips);
                result++;
            }
        }

        if (result == 0)
        {
            segments[0] = Identity;
            result = 1;
        }

        return result;
    }

    /// <summary>Creates the unbounded segment of an axis with at most one guideline, which moves that guideline onto its pixel boundary.</summary>
    /// <param name="guides">The sorted positions.</param>
    /// <param name="used">The number of positions taking part, zero or one.</param>
    /// <param name="scale">The device scale of the axis.</param>
    /// <param name="translate">The device translation of the axis.</param>
    /// <returns>The segment.</returns>
    private static Segment CreateSingleSegment(double[] guides, int used, double scale, double translate)
    {
        if (used == 0)
        {
            return Identity;
        }

        var device = (scale * guides[0]) + translate;
        return new(1, (float)((Snap(device) - device) / scale), -Unbounded, Unbounded, false);
    }

    /// <summary>Lets the outer segments of an axis extend without limit, and clips strips only between more than two guidelines.</summary>
    /// <param name="segment">The segment bounded by its snapped positions.</param>
    /// <param name="first">Whether it is the first segment of the axis.</param>
    /// <param name="last">Whether it is the last segment of the axis.</param>
    /// <param name="clipped">Whether the strips of the axis are clipped.</param>
    /// <returns>The segment with its final bounds.</returns>
    private static Segment Extend(Segment segment, bool first, bool last, bool clipped) => segment with
    {
        Low = first ? -Unbounded : segment.Low,
        High = last ? Unbounded : segment.High,
        IsBounded = clipped,
    };

    /// <summary>Creates the segment that maps the space between two guidelines onto the pixels between their snapped positions.</summary>
    /// <param name="guide">The lower guideline position.</param>
    /// <param name="next">The upper guideline position.</param>
    /// <param name="scale">The device scale of the axis.</param>
    /// <param name="translate">The device translation of the axis.</param>
    /// <param name="segment">The segment, bounded by the snapped positions.</param>
    /// <returns>False when both guidelines snap to the same pixel boundary.</returns>
    private static bool TryCreateSegment(double guide, double next, double scale, double translate, out Segment segment)
    {
        var start = (scale * guide) + translate;
        var end = (scale * next) + translate;
        var snappedStart = Snap(start);
        var snappedEnd = Snap(end);
        if (Math.Abs(snappedEnd - snappedStart) < Epsilon)
        {
            segment = default;
            return false;
        }

        var factor = (snappedEnd - snappedStart) / (end - start);
        var offset = ((snappedStart - translate) / scale) - (factor * guide);
        segment = new((float)factor, (float)offset, (float)((snappedStart - translate) / scale), (float)((snappedEnd - translate) / scale), true);
        return true;
    }

    /// <summary>Builds the cells of the plan from sorted guideline positions.</summary>
    /// <param name="matrix">The canvas matrix.</param>
    /// <param name="xs">The sorted vertical guideline positions.</param>
    /// <param name="verticalCount">The number of vertical positions in use.</param>
    /// <param name="ys">The sorted horizontal guideline positions.</param>
    /// <param name="horizontalCount">The number of horizontal positions in use.</param>
    /// <returns>False when the matrix does not allow snapping or there are no guidelines.</returns>
    private bool Build(SKMatrix matrix, double[] xs, int verticalCount, double[] ys, int horizontalCount)
    {
        Count = 0;
        if (!IsAxisAligned(matrix) || (verticalCount == 0 && horizontalCount == 0))
        {
            return false;
        }

        var horizontal = BuildSegments(xs, verticalCount, false, matrix.ScaleX, matrix.TransX, ref _horizontal);
        var vertical = BuildSegments(ys, horizontalCount, false, matrix.ScaleY, matrix.TransY, ref _vertical);
        if (horizontal * vertical > MaximumCells)
        {
            horizontal = BuildSegments(xs, verticalCount, true, matrix.ScaleX, matrix.TransX, ref _horizontal);
            vertical = BuildSegments(ys, horizontalCount, true, matrix.ScaleY, matrix.TransY, ref _vertical);
        }

        var cells = horizontal * vertical;
        if (_cells.Length < cells)
        {
            _cells = new Cell[cells];
        }

        var cell = 0;
        for (var x = 0; x < horizontal; x++)
        {
            for (var y = 0; y < vertical; y++)
            {
                _cells[cell] = new(_horizontal[x], _vertical[y]);
                cell++;
            }
        }

        Count = cells;
        return true;
    }

    /// <summary>One axis segment.</summary>
    /// <param name="Scale">The local scale.</param>
    /// <param name="Offset">The local offset.</param>
    /// <param name="Low">The lower strip edge in adjusted local space.</param>
    /// <param name="High">The upper strip edge in adjusted local space.</param>
    /// <param name="IsBounded">Whether the strip must be clipped.</param>
    private readonly record struct Segment(float Scale, float Offset, float Low, float High, bool IsBounded);

    /// <summary>One cell of the two-axis plan.</summary>
    /// <param name="X">The horizontal segment.</param>
    /// <param name="Y">The vertical segment.</param>
    private readonly record struct Cell(Segment X, Segment Y);
}
