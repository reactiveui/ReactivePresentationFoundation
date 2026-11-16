// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Maps content between guidelines onto whole device pixels using piecewise affine segments.</summary>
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

    /// <summary>The cells that together cover the plane.</summary>
    private readonly List<Cell> _cells;

    /// <summary>Initializes a new instance of the <see cref="SkiaGuidelinePlan"/> class.</summary>
    /// <param name="cells">The plan cells.</param>
    private SkiaGuidelinePlan(List<Cell> cells) => _cells = cells;

    /// <summary>Gets the number of cells to replay.</summary>
    internal int Count => _cells.Count;

    /// <summary>Creates a plan for the current canvas matrix.</summary>
    /// <param name="matrix">The canvas matrix.</param>
    /// <param name="xs">The sorted vertical guideline positions.</param>
    /// <param name="ys">The sorted horizontal guideline positions.</param>
    /// <returns>The plan, or null when the matrix does not allow snapping.</returns>
    internal static SkiaGuidelinePlan? Create(SKMatrix matrix, double[] xs, double[] ys)
    {
        if (!IsAxisAligned(matrix) || (xs.Length == 0 && ys.Length == 0))
        {
            return null;
        }

        var horizontal = BuildSegments(xs, matrix.ScaleX, matrix.TransX);
        var vertical = BuildSegments(ys, matrix.ScaleY, matrix.TransY);
        if (horizontal.Count * vertical.Count > MaximumCells)
        {
            horizontal = BuildSegments(Ends(xs), matrix.ScaleX, matrix.TransX);
            vertical = BuildSegments(Ends(ys), matrix.ScaleY, matrix.TransY);
        }

        var cells = new List<Cell>(horizontal.Count * vertical.Count);
        foreach (var x in horizontal)
        {
            foreach (var y in vertical)
            {
                cells.Add(new(x, y));
            }
        }

        return new(cells);
    }

    /// <summary>Reads, filters and sorts guideline coordinates.</summary>
    /// <param name="values">The collection, or null.</param>
    /// <param name="dynamic">Whether values are (position, step) pairs.</param>
    /// <returns>The distinct finite positions in ascending order.</returns>
    internal static double[] Read(DoubleCollection? values, bool dynamic)
    {
        if (values is null || values.Count == 0)
        {
            return [];
        }

        var stride = dynamic ? PairStride : 1;
        var list = new List<double>(values.Count);
        for (var index = 0; index < values.Count; index += stride)
        {
            if (double.IsFinite(values[index]))
            {
                list.Add(values[index]);
            }
        }

        list.Sort();
        for (var index = list.Count - 1; index > 0; index--)
        {
            if (Math.Abs(list[index] - list[index - 1]) < Epsilon)
            {
                list.RemoveAt(index);
            }
        }

        return [.. list];
    }

    /// <summary>Rounds a device coordinate to the nearest whole pixel, halves up.</summary>
    /// <param name="value">The device coordinate.</param>
    /// <returns>The pixel boundary.</returns>
    internal static double Snap(double value) => Math.Floor(value + Half);

    /// <summary>Applies one cell to the canvas: the local adjustment and, when needed, the pixel strip clip.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <param name="index">The cell index.</param>
    internal void Enter(SKCanvas canvas, int index)
    {
        var cell = _cells[index];
        var matrix = SKMatrix.CreateScaleTranslation(cell.X.Scale, cell.Y.Scale, cell.X.Offset, cell.Y.Offset);
        canvas.Concat(in matrix);
        if (!cell.X.IsBounded && !cell.Y.IsBounded)
        {
            return;
        }

        canvas.ClipRect(new(cell.X.Low, cell.Y.Low, cell.X.High, cell.Y.High));
    }

    /// <summary>Keeps only the first and last position.</summary>
    /// <param name="values">The sorted positions.</param>
    /// <returns>The reduced positions.</returns>
    private static double[] Ends(double[] values) => values.Length > 2 ? [values[0], values[^1]] : values;

    /// <summary>Checks that the matrix is a scale and translation.</summary>
    /// <param name="matrix">The matrix.</param>
    /// <returns>Whether guidelines can snap through it.</returns>
    private static bool IsAxisAligned(SKMatrix matrix) =>
        MathF.Abs(matrix.SkewX) < FloatEpsilon && MathF.Abs(matrix.SkewY) < FloatEpsilon && MathF.Abs(matrix.Persp0) < FloatEpsilon && MathF.Abs(matrix.Persp1) < FloatEpsilon
        && float.IsFinite(matrix.ScaleX) && float.IsFinite(matrix.ScaleY) && MathF.Abs(matrix.ScaleX) > FloatEpsilon && MathF.Abs(matrix.ScaleY) > FloatEpsilon;

    /// <summary>Builds the affine segments of one axis.</summary>
    /// <param name="guides">The sorted positions.</param>
    /// <param name="scale">The device scale of the axis.</param>
    /// <param name="translate">The device translation of the axis.</param>
    /// <returns>The segments; a single unbounded identity when there are no guidelines.</returns>
    private static List<Segment> BuildSegments(double[] guides, double scale, double translate)
    {
        var result = new List<Segment>();
        if (guides.Length == 0)
        {
            result.Add(new(1, 0, -Unbounded, Unbounded, false));
            return result;
        }

        if (guides.Length == 1)
        {
            var device = (scale * guides[0]) + translate;
            result.Add(new(1, (float)((Snap(device) - device) / scale), -Unbounded, Unbounded, false));
            return result;
        }

        for (var index = 0; index < guides.Length - 1; index++)
        {
            var start = (scale * guides[index]) + translate;
            var end = (scale * guides[index + 1]) + translate;
            var snappedStart = Snap(start);
            var snappedEnd = Snap(end);
            if (Math.Abs(snappedEnd - snappedStart) < Epsilon)
            {
                continue;
            }

            var factor = (snappedEnd - snappedStart) / (end - start);
            var offset = ((snappedStart - translate) / scale) - (factor * guides[index]);
            var low = index == 0 ? -Unbounded : (float)((snappedStart - translate) / scale);
            var high = index == guides.Length - PairStride ? Unbounded : (float)((snappedEnd - translate) / scale);
            result.Add(new((float)factor, (float)offset, low, high, guides.Length > 2));
        }

        if (result.Count == 0)
        {
            result.Add(new(1, 0, -Unbounded, Unbounded, false));
        }

        return result;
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
