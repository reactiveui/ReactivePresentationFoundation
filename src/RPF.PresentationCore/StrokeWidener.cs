// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Clipper2Lib;

namespace System.Windows.Media;

/// <summary>
/// Turns the polylines of a flattened path into the polygons of their stroke: a rectangle for each line, a wedge for each join, a cap
/// at each open end, and the dashes of the pen. The polygons overlap and are united by the caller.
/// </summary>
internal static class StrokeWidener
{
    /// <summary>The largest distance between a round cap or join and the circle it approximates.</summary>
    private const double MaximumDeviation = 0.005;

    /// <summary>The smallest angle in radians between the points of a round cap or join.</summary>
    private const double MinimumArcStep = 0.02;

    /// <summary>The largest angle in radians between the points of a round cap or join.</summary>
    private const double MaximumArcStep = Math.PI / 6;

    /// <summary>The largest distance in each coordinate at which two points are the same point.</summary>
    private const double SamePoint = 1e-9;

    /// <summary>The smallest length of a dash or a gap that the dasher still advances over.</summary>
    private const double DashEpsilon = 1e-9;

    /// <summary>The sine below which two lines are one line.</summary>
    private const double CollinearSine = 1e-12;

    /// <summary>The value of one plus the cosine below which a join reverses the direction of the line.</summary>
    private const double ReversalLimit = 1e-9;

    /// <summary>The smallest number of points of a disc.</summary>
    private const int MinimumDiscPoints = 3;

    /// <summary>The number of entries a dash pattern repeats with.</summary>
    private const int PatternPair = 2;

    /// <summary>The offset from the last point of a polyline to the point before it.</summary>
    private const int PenultimateOffset = 2;

    /// <summary>The number of radii in a diameter, which is the factor between the angle of a chord and the angle at the center.</summary>
    private const double ArcStepFactor = 2;

    /// <summary>One half.</summary>
    private const double Half = 0.5;

    /// <summary>Builds the polygons of the stroke of a path.</summary>
    /// <param name="path">The flattened path of line figures.</param>
    /// <param name="pen">The pen; its thickness is not zero.</param>
    /// <returns>The overlapping polygons, all of the same orientation.</returns>
    internal static PathsD Build(PathGeometry path, Pen pen)
    {
        var stroke = new StrokeSettings(pen);
        var polygons = new PathsD();
        foreach (var figure in path.Figures)
        {
            var runs = GetStrokeRuns(figure, out var allStroked);
            var closed = figure.IsClosed && allStroked;
            foreach (var run in runs)
            {
                AddRun(polygons, Clean(run, closed), closed, stroke);
            }
        }

        return polygons;
    }

    /// <summary>Collects contiguous stroked runs from a line figure.</summary>
    /// <param name="figure">The line figure.</param>
    /// <param name="allStroked">Whether every explicit segment is stroked.</param>
    /// <returns>The stroke runs.</returns>
    private static PathsD GetStrokeRuns(PathFigure figure, out bool allStroked)
    {
        var runs = new PathsD();
        var run = new PathD { new(figure.StartPoint.X, figure.StartPoint.Y) };
        var current = figure.StartPoint;
        allStroked = true;
        foreach (var segment in figure.Segments)
        {
            var line = (LineSegment)segment;
            if (line.IsStroked)
            {
                AppendStrokePoint(run, current, line.Point);
            }
            else
            {
                CompleteStrokeRun(runs, run);
                run = [];
                allStroked = false;
            }

            current = line.Point;
        }

        if (figure.IsClosed && !allStroked)
        {
            AppendStrokePoint(run, current, figure.StartPoint);
        }

        CompleteStrokeRun(runs, run);
        return runs;
    }

    /// <summary>Starts a run when necessary and appends its next endpoint.</summary>
    /// <param name="run">The run.</param>
    /// <param name="start">The preceding endpoint.</param>
    /// <param name="end">The next endpoint.</param>
    private static void AppendStrokePoint(PathD run, Point start, Point end)
    {
        if (run.Count == 0)
        {
            run.Add(new(start.X, start.Y));
        }

        run.Add(new(end.X, end.Y));
    }

    /// <summary>Retains runs with at least one complete line segment.</summary>
    /// <param name="runs">The collected runs.</param>
    /// <param name="run">The candidate run.</param>
    private static void CompleteStrokeRun(PathsD runs, PathD run)
    {
        if (run.Count <= 1)
        {
            return;
        }

        runs.Add(run);
    }

    /// <summary>Adds the stroke of one run, dashed or whole.</summary>
    /// <param name="polygons">Receives the polygons.</param>
    /// <param name="points">The cleaned points of the run.</param>
    /// <param name="closed">Whether the run is a closed figure.</param>
    /// <param name="stroke">The stroke settings.</param>
    private static void AddRun(PathsD polygons, PathD points, bool closed, StrokeSettings stroke)
    {
        if (points.Count == 0)
        {
            return;
        }

        if (stroke.HasDashes && TryDash(points, closed, stroke, out var dashes))
        {
            foreach (var dash in dashes)
            {
                AddStroke(polygons, dash.Points, false, stroke.DashCap, stroke.DashCap, stroke, dash.Direction);
            }

            return;
        }

        var defaultDirection = points.Count > 1 ? Direction(points[0], points[1]) : new PointD(1, 0);
        AddStroke(polygons, points, closed, stroke.StartCap, stroke.EndCap, stroke, defaultDirection);
    }

    /// <summary>Adds the stroke of a polyline.</summary>
    /// <param name="polygons">Receives the polygons.</param>
    /// <param name="points">The cleaned points; no two neighbors are the same point.</param>
    /// <param name="closed">Whether the last point joins back to the first.</param>
    /// <param name="startCap">The cap at the first point of an open polyline.</param>
    /// <param name="endCap">The cap at the last point of an open polyline.</param>
    /// <param name="stroke">The stroke settings.</param>
    /// <param name="direction">The direction of a polyline of one point, which has no line to take it from.</param>
    private static void AddStroke(PathsD polygons, PathD points, bool closed, PenLineCap startCap, PenLineCap endCap, StrokeSettings stroke, PointD direction)
    {
        var count = points.Count;
        if (count == 1)
        {
            AddDot(polygons, points[0], direction, stroke.Radius, startCap == PenLineCap.Round || endCap == PenLineCap.Round, startCap == PenLineCap.Square || endCap == PenLineCap.Square);
            return;
        }

        var lines = closed ? count : count - 1;
        for (var i = 0; i < lines; i++)
        {
            AddLine(polygons, points[i], points[(i + 1) % count], stroke.Radius);
        }

        var first = closed ? 0 : 1;
        var last = closed ? count : count - 1;
        for (var i = first; i < last; i++)
        {
            var previous = points[(i + count - 1) % count];
            var next = points[(i + 1) % count];
            AddJoin(polygons, points[i], Direction(previous, points[i]), Direction(points[i], next), stroke);
        }

        if (closed)
        {
            return;
        }

        AddCap(polygons, points[0], Direction(points[1], points[0]), stroke, startCap);
        AddCap(polygons, points[count - 1], Direction(points[count - PenultimateOffset], points[count - 1]), stroke, endCap);
    }

    /// <summary>Adds the rectangle of one line.</summary>
    /// <param name="polygons">Receives the polygon.</param>
    /// <param name="start">The start of the line.</param>
    /// <param name="end">The end of the line.</param>
    /// <param name="radius">The half thickness.</param>
    private static void AddLine(PathsD polygons, PointD start, PointD end, double radius)
    {
        var direction = Direction(start, end);
        var dx = -direction.y * radius;
        var dy = direction.x * radius;
        AddPolygon(
            polygons,
            [new(start.x + dx, start.y + dy), new(end.x + dx, end.y + dy), new(end.x - dx, end.y - dy), new(start.x - dx, start.y - dy)]);
    }

    /// <summary>Adds the wedge that fills the outer side of a corner between two lines.</summary>
    /// <param name="polygons">Receives the polygon.</param>
    /// <param name="point">The corner.</param>
    /// <param name="incoming">The unit direction of the line that ends at the corner.</param>
    /// <param name="outgoing">The unit direction of the line that starts at the corner.</param>
    /// <param name="stroke">The stroke settings.</param>
    private static void AddJoin(PathsD polygons, PointD point, PointD incoming, PointD outgoing, StrokeSettings stroke)
    {
        var cross = (incoming.x * outgoing.y) - (incoming.y * outgoing.x);
        var dot = (incoming.x * outgoing.x) + (incoming.y * outgoing.y);
        if (Math.Abs(cross) < CollinearSine && dot > 0)
        {
            return;
        }

        var radius = stroke.Radius;
        if (1 + dot < ReversalLimit)
        {
            if (stroke.Join == PenLineJoin.Round)
            {
                AddDot(polygons, point, incoming, radius, true, false);
            }

            return;
        }

        // The outer side of a left turn is its right side, and the other way round.
        var side = cross > 0 ? -1.0 : 1.0;
        PointD first = new(-incoming.y * side, incoming.x * side);
        PointD second = new(-outgoing.y * side, outgoing.x * side);
        PointD a = new(point.x + (first.x * radius), point.y + (first.y * radius));
        PointD b = new(point.x + (second.x * radius), point.y + (second.y * radius));
        if (stroke.Join == PenLineJoin.Round)
        {
            AddRoundJoin(polygons, point, first, second, radius);
            return;
        }

        if (stroke.Join != PenLineJoin.Miter || MiterRatio(dot) > stroke.MiterLimit)
        {
            AddPolygon(polygons, [point, a, b]);
            return;
        }

        var scale = radius / (1 + dot);
        AddPolygon(polygons, [point, a, new(point.x + ((first.x + second.x) * scale), point.y + ((first.y + second.y) * scale)), b]);
    }

    /// <summary>Adds the pie slice of a round join.</summary>
    /// <param name="polygons">Receives the polygon.</param>
    /// <param name="point">The corner.</param>
    /// <param name="first">The unit outer normal of the incoming line.</param>
    /// <param name="second">The unit outer normal of the outgoing line.</param>
    /// <param name="radius">The half thickness.</param>
    private static void AddRoundJoin(PathsD polygons, PointD point, PointD first, PointD second, double radius)
    {
        var start = Math.Atan2(first.y, first.x);
        var sweep = Math.Atan2((first.x * second.y) - (first.y * second.x), (first.x * second.x) + (first.y * second.y));
        var steps = Math.Max(1, (int)Math.Ceiling(Math.Abs(sweep) / ArcStep(radius)));
        var slice = new PathD { point };
        for (var i = 0; i <= steps; i++)
        {
            var angle = start + (sweep * i / steps);
            slice.Add(new(point.x + (Math.Cos(angle) * radius), point.y + (Math.Sin(angle) * radius)));
        }

        AddPolygon(polygons, slice);
    }

    /// <summary>Adds the cap at an open end.</summary>
    /// <param name="polygons">Receives the polygon.</param>
    /// <param name="end">The end point.</param>
    /// <param name="direction">The unit direction that points away from the line.</param>
    /// <param name="stroke">The stroke settings.</param>
    /// <param name="cap">The cap.</param>
    private static void AddCap(PathsD polygons, PointD end, PointD direction, StrokeSettings stroke, PenLineCap cap)
    {
        var radius = stroke.Radius;
        var nx = -direction.y * radius;
        var ny = direction.x * radius;
        var tx = direction.x * radius;
        var ty = direction.y * radius;
        if (cap == PenLineCap.Square)
        {
            AddPolygon(polygons, [new(end.x + nx, end.y + ny), new(end.x + nx + tx, end.y + ny + ty), new(end.x - nx + tx, end.y - ny + ty), new(end.x - nx, end.y - ny)]);
        }
        else if (cap == PenLineCap.Triangle)
        {
            AddPolygon(polygons, [new(end.x + nx, end.y + ny), new(end.x + tx, end.y + ty), new(end.x - nx, end.y - ny)]);
        }
        else if (cap == PenLineCap.Round)
        {
            AddHalfDisc(polygons, end, direction, radius);
        }
    }

    /// <summary>Adds the half disc of a round cap.</summary>
    /// <param name="polygons">Receives the polygon.</param>
    /// <param name="end">The end point, the center of the disc.</param>
    /// <param name="direction">The unit direction that points away from the line.</param>
    /// <param name="radius">The half thickness.</param>
    private static void AddHalfDisc(PathsD polygons, PointD end, PointD direction, double radius)
    {
        // The half disc runs from the left normal through the direction to the right normal.
        var start = Math.Atan2(direction.x, -direction.y);
        var steps = Math.Max(1, (int)Math.Ceiling(Math.PI / ArcStep(radius)));
        var half = new PathD();
        for (var i = 0; i <= steps; i++)
        {
            var angle = start - (Math.PI * i / steps);
            half.Add(new(end.x + (Math.Cos(angle) * radius), end.y + (Math.Sin(angle) * radius)));
        }

        AddPolygon(polygons, half);
    }

    /// <summary>Adds what a line of no length draws: a disc for a round cap, a square for a square cap, nothing otherwise.</summary>
    /// <param name="polygons">Receives the polygon.</param>
    /// <param name="center">The point.</param>
    /// <param name="direction">The unit direction a square is turned to.</param>
    /// <param name="radius">The half thickness.</param>
    /// <param name="round">Whether the caps are round.</param>
    /// <param name="square">Whether the caps are square.</param>
    private static void AddDot(PathsD polygons, PointD center, PointD direction, double radius, bool round, bool square)
    {
        if (round)
        {
            var steps = Math.Max(MinimumDiscPoints, (int)Math.Ceiling(Math.Tau / ArcStep(radius)));
            var disc = new PathD();
            for (var i = 0; i < steps; i++)
            {
                var angle = Math.Tau * i / steps;
                disc.Add(new(center.x + (Math.Cos(angle) * radius), center.y + (Math.Sin(angle) * radius)));
            }

            AddPolygon(polygons, disc);
            return;
        }

        if (!square)
        {
            return;
        }

        var tx = direction.x * radius;
        var ty = direction.y * radius;
        AddPolygon(
            polygons,
            [new(center.x - tx - ty, center.y - ty + tx), new(center.x + tx - ty, center.y + ty + tx), new(center.x + tx + ty, center.y + ty - tx), new(center.x - tx + ty, center.y - ty - tx)]);
    }

    /// <summary>Adds a polygon turned to the positive orientation, so that the union of overlapping polygons never cancels.</summary>
    /// <param name="polygons">Receives the polygon.</param>
    /// <param name="polygon">The polygon.</param>
    private static void AddPolygon(PathsD polygons, PathD polygon)
    {
        var area = 0.0;
        for (var i = 0; i < polygon.Count; i++)
        {
            var next = polygon[(i + 1) % polygon.Count];
            area += (polygon[i].x * next.y) - (next.x * polygon[i].y);
        }

        if (area < 0)
        {
            polygon.Reverse();
        }

        polygons.Add(polygon);
    }

    /// <summary>Gets the ratio of the length of a miter to the half thickness for the cosine between two lines.</summary>
    /// <param name="dot">The cosine of the angle between the direction of the two lines.</param>
    /// <returns>The ratio, which is the miter length divided by the thickness.</returns>
    private static double MiterRatio(double dot) => 1 / Math.Sqrt((1 + dot) * Half);

    /// <summary>Gets the angle between two points of a round cap or join that keeps it within the allowed deviation of the circle.</summary>
    /// <param name="radius">The radius.</param>
    /// <returns>The angle in radians.</returns>
    private static double ArcStep(double radius) =>
        Math.Clamp(ArcStepFactor * Math.Acos(1 - Math.Min(Half, MaximumDeviation / Math.Max(radius, MaximumDeviation))), MinimumArcStep, MaximumArcStep);

    /// <summary>Gets the unit direction from one point to another.</summary>
    /// <param name="from">The start.</param>
    /// <param name="to">The end.</param>
    /// <returns>The direction; the x direction when the points are one point.</returns>
    private static PointD Direction(PointD from, PointD to)
    {
        var dx = to.x - from.x;
        var dy = to.y - from.y;
        var length = Math.Sqrt((dx * dx) + (dy * dy));
        return length <= 0 ? new(1, 0) : new(dx / length, dy / length);
    }

    /// <summary>Removes the points that repeat their neighbor, and the last point of a closed run that repeats the first.</summary>
    /// <param name="run">The run.</param>
    /// <param name="closed">Whether the run is a closed figure.</param>
    /// <returns>The cleaned points.</returns>
    private static PathD Clean(PathD run, bool closed)
    {
        var points = new PathD();
        foreach (var point in run)
        {
            if (points.Count == 0 || !IsSamePoint(points[^1], point))
            {
                points.Add(point);
            }
        }

        if (closed && points.Count > 1 && IsSamePoint(points[^1], points[0]))
        {
            points.RemoveAt(points.Count - 1);
        }

        return points;
    }

    /// <summary>Tells whether two points are one point.</summary>
    /// <param name="a">The first point.</param>
    /// <param name="b">The second point.</param>
    /// <returns>True when they are.</returns>
    private static bool IsSamePoint(PointD a, PointD b) => Math.Abs(a.x - b.x) <= SamePoint && Math.Abs(a.y - b.y) <= SamePoint;

    /// <summary>Splits a run into its dashes.</summary>
    /// <param name="points">The cleaned points of the run.</param>
    /// <param name="closed">Whether the run is a closed figure, which is dashed round its whole outline from its first point.</param>
    /// <param name="stroke">The stroke settings.</param>
    /// <param name="dashes">Receives the dashes.</param>
    /// <returns>False when the pattern makes too many dashes, and the run is stroked whole instead.</returns>
    private static bool TryDash(PathD points, bool closed, StrokeSettings stroke, out List<Dash> dashes)
    {
        dashes = [];
        var line = new PathD(points);
        if (closed)
        {
            line.Add(points[0]);
        }

        if (line.Count < PatternPair)
        {
            return false;
        }

        var walker = new DashWalker(stroke.Pattern, stroke.Offset, dashes);
        for (var i = 0; i + 1 < line.Count; i++)
        {
            if (!walker.Walk(line[i], line[i + 1]))
            {
                return false;
            }
        }

        walker.Finish();
        return true;
    }

    /// <summary>A dash of a dashed run.</summary>
    /// <param name="Points">The points of the dash; one point for a dash of no length.</param>
    /// <param name="Direction">The direction of the line the dash lies on.</param>
    private readonly record struct Dash(PathD Points, PointD Direction);

    /// <summary>Holds what the stroke needs from the pen.</summary>
    private sealed class StrokeSettings
    {
        /// <summary>Initializes a new instance of the <see cref="StrokeSettings"/> class.</summary>
        /// <param name="pen">The pen.</param>
        internal StrokeSettings(Pen pen)
        {
            var thickness = Math.Abs(pen.Thickness);
            Radius = thickness * Half;
            Join = pen.LineJoin;
            MiterLimit = Math.Max(1, pen.MiterLimit);
            StartCap = pen.StartLineCap;
            EndCap = pen.EndLineCap;
            DashCap = pen.DashCap;
            var style = pen.DashStyle;
            if (style is null || style.Dashes.Count == 0)
            {
                Pattern = [];
                return;
            }

            var pattern = new List<double>(style.Dashes.Count * PatternPair);
            var repeats = style.Dashes.Count % PatternPair == 0 ? 1 : PatternPair;
            var total = 0.0;
            for (var repeat = 0; repeat < repeats; repeat++)
            {
                foreach (var length in style.Dashes)
                {
                    var scaled = double.IsFinite(length) ? Math.Max(0, length) * thickness : 0;
                    pattern.Add(scaled);
                    total += scaled;
                }
            }

            if (total <= DashEpsilon)
            {
                Pattern = [];
                return;
            }

            Pattern = pattern;
            var offset = double.IsFinite(style.Offset) ? style.Offset * thickness : 0;
            Offset = offset - (Math.Floor(offset / total) * total);
        }

        /// <summary>Gets the half thickness.</summary>
        internal double Radius { get; }

        /// <summary>Gets the join between two lines.</summary>
        internal PenLineJoin Join { get; }

        /// <summary>Gets the miter limit, which is at least one.</summary>
        internal double MiterLimit { get; }

        /// <summary>Gets the cap at the start of a line.</summary>
        internal PenLineCap StartCap { get; }

        /// <summary>Gets the cap at the end of a line.</summary>
        internal PenLineCap EndCap { get; }

        /// <summary>Gets the cap at both ends of each dash.</summary>
        internal PenLineCap DashCap { get; }

        /// <summary>Gets the lengths of the dashes and gaps in turn; empty for a solid line. Its length is even.</summary>
        internal List<double> Pattern { get; }

        /// <summary>Gets how far into the pattern the line starts, within one repeat of the pattern.</summary>
        internal double Offset { get; }

        /// <summary>Gets a value indicating whether the line is dashed.</summary>
        internal bool HasDashes => Pattern.Count > 0;
    }

    /// <summary>Walks the lines of a run and cuts them at the ends of the dashes.</summary>
    private sealed class DashWalker
    {
        /// <summary>The most dashes of one line; a pattern that would make more strokes the line solid.</summary>
        private const int MaximumDashes = 100_000;

        /// <summary>The number of passes over the pattern at the most that the walk steps over without advancing along the line.</summary>
        private const int ZeroAdvanceGuard = 4;

        /// <summary>Stores the lengths of the dashes and gaps in turn.</summary>
        private readonly List<double> _pattern;

        /// <summary>Receives the dashes.</summary>
        private readonly List<Dash> _dashes;

        /// <summary>Stores the index of the entry of the pattern the walk is in.</summary>
        private int _index;

        /// <summary>Stores how much of the current entry is left.</summary>
        private double _remaining;

        /// <summary>Stores the dash in progress, or null in a gap.</summary>
        private PathD? _current;

        /// <summary>Stores the direction of the line the walk is on.</summary>
        private PointD _direction = new(1, 0);

        /// <summary>Initializes a new instance of the <see cref="DashWalker"/> class.</summary>
        /// <param name="pattern">The lengths of the dashes and gaps in turn.</param>
        /// <param name="offset">How far into the pattern the walk starts.</param>
        /// <param name="dashes">Receives the dashes.</param>
        internal DashWalker(List<double> pattern, double offset, List<Dash> dashes)
        {
            _pattern = pattern;
            _dashes = dashes;
            var phase = offset;
            while (phase >= _pattern[_index] && phase > 0)
            {
                phase -= _pattern[_index];
                _index = (_index + 1) % _pattern.Count;
            }

            _remaining = _pattern[_index] - phase;
        }

        /// <summary>Gets a value indicating whether the walk is in a dash.</summary>
        private bool InDash => _index % PatternPair == 0;

        /// <summary>Walks along one line.</summary>
        /// <param name="start">The start of the line.</param>
        /// <param name="end">The end of the line.</param>
        /// <returns>False when the dashes got too many.</returns>
        internal bool Walk(PointD start, PointD end)
        {
            var length = Math.Sqrt(((end.x - start.x) * (end.x - start.x)) + ((end.y - start.y) * (end.y - start.y)));
            _direction = Direction(start, end);
            var travelled = 0.0;
            while (true)
            {
                for (var guard = 0; guard < _pattern.Count * ZeroAdvanceGuard && _remaining <= DashEpsilon; guard++)
                {
                    EnterNextEntry(PointAt(start, travelled));
                }

                if (_dashes.Count > MaximumDashes)
                {
                    return false;
                }

                if (travelled >= length - DashEpsilon)
                {
                    break;
                }

                var take = Math.Min(_remaining, length - travelled);
                if (InDash)
                {
                    _current ??= [PointAt(start, travelled)];
                    _current.Add(PointAt(start, travelled + take));
                }

                travelled += take;
                _remaining -= take;
            }

            SnapDashToEnd(end);
            return true;
        }

        /// <summary>Ends the dash in progress, if the walk is in one.</summary>
        internal void Finish()
        {
            if (_current is null)
            {
                return;
            }

            _dashes.Add(new(_current, _direction));
            _current = null;
        }

        /// <summary>Puts the end of the dash in progress exactly on the end of the line it reaches, so that rounding does not leave a gap.</summary>
        /// <param name="end">The end of the line.</param>
        private void SnapDashToEnd(PointD end)
        {
            if (!InDash || _current is null)
            {
                return;
            }

            _current[^1] = end;
        }

        /// <summary>Gets a point along a line.</summary>
        /// <param name="start">The start of the line.</param>
        /// <param name="distance">The distance from the start.</param>
        /// <returns>The point.</returns>
        private PointD PointAt(PointD start, double distance) => new(start.x + (_direction.x * distance), start.y + (_direction.y * distance));

        /// <summary>Ends the current entry of the pattern and enters the next one at a point.</summary>
        /// <param name="point">The point the entry ends at.</param>
        private void EnterNextEntry(PointD point)
        {
            if (InDash)
            {
                // A dash of no length is a dot at the point.
                _current ??= [point];
                _dashes.Add(new(_current, _direction));
                _current = null;
            }

            _index = (_index + 1) % _pattern.Count;
            _remaining = _pattern[_index];
        }
    }
}
