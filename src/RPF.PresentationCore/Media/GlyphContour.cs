// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Normalizes simple convex glyphs without approximating their cubic segments with lines.</summary>
internal static class GlyphContour
{
    /// <summary>Maximum control polygon size on the stack, including the repeated start point.</summary>
    private const int Capacity = 64;

    /// <summary>Number of additional points needed to split a cubic.</summary>
    private const int Cubic = 3;

    /// <summary>Number of control points before a cubic endpoint.</summary>
    private const int Controls = 2;

    /// <summary>Retains the original curves when the control polygon proves there are no crossings or counters.</summary>
    /// <param name="geometry">The positioned glyph.</param>
    /// <returns>The normalized path or null when general winding resolution is needed.</returns>
    internal static PathGeometry? Normalize(Geometry geometry)
    {
        if (geometry is not PathGeometry { Figures.Count: 1 } path || path.Figures[0] is not { IsClosed: true, IsFilled: true } figure)
        {
            return null;
        }

        Span<Node> nodes = stackalloc Node[Capacity + Cubic];
        var count = Read(figure, path.Transform?.Value ?? Matrix.Identity, nodes[..Capacity]);
        if (count < Cubic || !IsConvex(nodes[..count], out var reverse))
        {
            return null;
        }

        if (reverse)
        {
            nodes[..(count + 1)].Reverse();
        }

        var first = FindTop(nodes, ref count);
        var normalized = new PathFigure { StartPoint = nodes[first].Point, IsClosed = true, IsFilled = true };
        Write(nodes[..count], first, normalized);
        var result = new PathGeometry { FillRule = FillRule.Nonzero };
        result.Figures.Add(normalized);
        return result;
    }

    /// <summary>Copies a closed control polygon and appends its initial point for the closing edge.</summary>
    /// <param name="figure">The source contour.</param>
    /// <param name="matrix">The glyph placement.</param>
    /// <param name="nodes">The bounded buffer.</param>
    /// <returns>The number of points before closure, or zero for an unsupported path.</returns>
    private static int Read(PathFigure figure, Matrix matrix, Span<Node> nodes)
    {
        nodes[0] = new(matrix.Transform(figure.StartPoint), false);
        var count = 1;
        var segments = figure.Segments;
        for (var i = 0; i < segments.Count; i++)
        {
            var segment = segments[i];
            if (segment is LineSegment line && count < nodes.Length)
            {
                nodes[count] = new(matrix.Transform(line.Point), false);
                count++;
            }
            else if (segment is BezierSegment curve && count <= nodes.Length - Cubic)
            {
                nodes[count] = new(matrix.Transform(curve.Point1), true);
                count++;
                nodes[count] = new(matrix.Transform(curve.Point2), true);
                count++;
                nodes[count] = new(matrix.Transform(curve.Point3), false);
                count++;
            }
            else if (!ReadPoints(segment, nodes, matrix, ref count))
            {
                return 0;
            }
        }

        if (nodes[count - 1].Point == nodes[0].Point)
        {
            return count - 1;
        }

        if (count == nodes.Length)
        {
            return 0;
        }

        nodes[count] = nodes[0];
        return count;
    }

    /// <summary>Reads a packed sequence of line or cubic points.</summary>
    /// <param name="segment">The packed sequence.</param>
    /// <param name="nodes">The point buffer.</param>
    /// <param name="matrix">The glyph placement.</param>
    /// <param name="count">The next free position.</param>
    /// <returns>Whether the full sequence fits.</returns>
    private static bool ReadPoints(PathSegment segment, Span<Node> nodes, Matrix matrix, ref int count)
    {
        if (segment is not (PolyLineSegment or PolyBezierSegment))
        {
            return false;
        }

        var lines = segment as PolyLineSegment;
        var points = lines?.Points ?? ((PolyBezierSegment)segment).Points;
        if (points.Count > nodes.Length - count || (lines is null && points.Count % Cubic != 0))
        {
            return false;
        }

        for (var i = 0; i < points.Count; i++)
        {
            nodes[count] = new(matrix.Transform(points[i]), lines is null && (i + 1) % Cubic != 0);
            count++;
        }

        return true;
    }

    /// <summary>Checks consistent turns and a single rise and fall so a star cannot pass the convexity test.</summary>
    /// <param name="nodes">The control polygon.</param>
    /// <param name="reverse">Whether the path needs clockwise screen winding.</param>
    /// <returns>Whether the contour can be emitted directly.</returns>
    private static bool IsConvex(ReadOnlySpan<Node> nodes, out bool reverse)
    {
        reverse = false;
        var previous = nodes[^1].Point;
        var edge = previous - nodes[^Controls].Point;
        var direction = 0;
        var rises = 0;
        var sign = 0;
        for (var i = 0; i < nodes.Length; i++)
        {
            var next = nodes[i].Point - previous;
            var cross = Vector.CrossProduct(edge, next);
            if (!ValidTurn(edge, next, cross))
            {
                return false;
            }

            if (cross != 0)
            {
                if (direction != 0 && direction != Math.Sign(cross))
                {
                    return false;
                }

                direction = Math.Sign(cross);
            }

            if (next.Y != 0 && Math.Sign(next.Y) != sign)
            {
                sign = Math.Sign(next.Y);
                rises++;
            }

            edge = next;
            previous = nodes[i].Point;
        }

        reverse = direction < 0;
        return direction != 0 && rises <= Cubic;
    }

    /// <summary>Rejects invalid coordinates, zero-length edges and reversals.</summary>
    /// <param name="previous">The incoming edge.</param>
    /// <param name="next">The outgoing edge.</param>
    /// <param name="cross">Their signed cross product.</param>
    /// <returns>Whether the turn is well defined.</returns>
    private static bool ValidTurn(Vector previous, Vector next, double cross) =>
        double.IsFinite(cross) && (cross != 0 || previous * next > 0);

    /// <summary>Locates the uppermost vertex, splitting the cubic there if necessary.</summary>
    /// <param name="nodes">A clockwise polygon with a closing vertex and room for a split.</param>
    /// <param name="count">The vertex and control count excluding the repeated start.</param>
    /// <returns>The index of the new start point.</returns>
    private static int FindTop(Span<Node> nodes, ref int count)
    {
        var top = 0;
        var length = count;
        for (var i = 0; i < length; i++)
        {
            if (!nodes[i].Control && nodes[i].Point.Y < nodes[top].Point.Y)
            {
                top = i;
            }

            if (!nodes[i + 1].Control || nodes[i].Control)
            {
                continue;
            }

            var start = nodes[i].Point;
            var a = nodes[i + 1].Point;
            var b = nodes[i + Controls].Point;
            var end = nodes[i + Cubic].Point;
            if (a.Y >= start.Y || b.Y >= end.Y)
            {
                continue;
            }

            // Solve the derivative with s = t / (1 - t), using the positive root.
            var left = start.Y - a.Y;
            var middle = b.Y - a.Y;
            var right = end.Y - b.Y;
            var root = Math.Sqrt((middle * middle) + (left * right));
            var s = middle >= 0 ? left / (root + middle) : (root - middle) / right;
            var t = s / (1 + s);
            var first = start + ((a - start) * t);
            var second = a + ((b - a) * t);
            var third = b + ((end - b) * t);
            var before = first + ((second - first) * t);
            var after = second + ((third - second) * t);
            var apex = before + ((after - before) * t);
            nodes[(i + Cubic)..(count + 1)].CopyTo(nodes[(i + Cubic + Cubic)..]);
            nodes[i + 1] = new(first, true);
            nodes[i + Controls] = new(before, true);
            nodes[i + Cubic] = new(apex, false);
            nodes[i + Cubic + 1] = new(after, true);
            nodes[i + Cubic + Controls] = new(third, true);
            count += Cubic;
            return i + Cubic;
        }

        return top;
    }

    /// <summary>Groups adjacent lines and cubics, including the explicit closing segment.</summary>
    /// <param name="nodes">Control polygon in screen order.</param>
    /// <param name="first">The uppermost on-curve point.</param>
    /// <param name="figure">Destination figure.</param>
    private static void Write(ReadOnlySpan<Node> nodes, int first, PathFigure figure)
    {
        var end = first + nodes.Length;
        for (var i = first + 1; i <= end;)
        {
            var curve = nodes[i % nodes.Length].Control;
            var step = curve ? Cubic : 1;
            var start = i;
            do
            {
                i += step;
            }
            while (i <= end && nodes[i % nodes.Length].Control == curve);

            if (i - start == step)
            {
                var point = nodes[start % nodes.Length].Point;
                figure.Segments.Add(curve
                    ? new BezierSegment(point, nodes[(start + 1) % nodes.Length].Point, nodes[(start + Controls) % nodes.Length].Point, true)
                    : new LineSegment(point, true));
                continue;
            }

            var points = new PointCollection(i - start);
            for (var j = start; j < i; j++)
            {
                points.Add(nodes[j % nodes.Length].Point);
            }

            figure.Segments.Add(curve ? new PolyBezierSegment { Points = points } : new PolyLineSegment { Points = points });
        }
    }

    /// <summary>A transformed endpoint or cubic control.</summary>
    /// <param name="Point">The screen coordinate.</param>
    /// <param name="Control">Whether this is an off-curve control.</param>
    private readonly record struct Node(Point Point, bool Control);
}
