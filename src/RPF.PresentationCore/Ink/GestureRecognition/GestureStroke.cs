// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Ink.GestureRecognition;

/// <summary>The path of a stroke as the managed gesture recognizer sees it: the positions without repeats, with their length and bounds.</summary>
internal sealed class GestureStroke
{
    /// <summary>The factor that takes the middle of two values.</summary>
    private const double Half = 0.5;

    /// <summary>Initializes a new instance of the <see cref="GestureStroke"/> class.</summary>
    /// <param name="points">The positions without consecutive repeats, of which there is at least one.</param>
    private GestureStroke(GesturePoint[] points)
    {
        Points = points;
        var first = points[0];
        MinX = first.X;
        MaxX = first.X;
        MinY = first.Y;
        MaxY = first.Y;
        var length = 0.0;
        for (var index = 1; index < points.Length; index++)
        {
            var point = points[index];
            length += GestureGeometry.Distance(points[index - 1], point);
            MinX = Math.Min(MinX, point.X);
            MaxX = Math.Max(MaxX, point.X);
            MinY = Math.Min(MinY, point.Y);
            MaxY = Math.Max(MaxY, point.Y);
        }

        Length = length;
    }

    /// <summary>Gets the positions.</summary>
    internal GesturePoint[] Points { get; }

    /// <summary>Gets the length of the path.</summary>
    internal double Length { get; }

    /// <summary>Gets the smallest horizontal position.</summary>
    internal double MinX { get; }

    /// <summary>Gets the largest horizontal position.</summary>
    internal double MaxX { get; }

    /// <summary>Gets the smallest vertical position.</summary>
    internal double MinY { get; }

    /// <summary>Gets the largest vertical position.</summary>
    internal double MaxY { get; }

    /// <summary>Gets the width of the bounds.</summary>
    internal double Width => MaxX - MinX;

    /// <summary>Gets the height of the bounds.</summary>
    internal double Height => MaxY - MinY;

    /// <summary>Gets the length of the diagonal of the bounds.</summary>
    internal double Diagonal => Math.Sqrt((Width * Width) + (Height * Height));

    /// <summary>Gets the first position.</summary>
    internal GesturePoint Start => Points[0];

    /// <summary>Gets the last position.</summary>
    internal GesturePoint End => Points[^1];

    /// <summary>Gets the centre of the bounds.</summary>
    internal GesturePoint Center => new((MinX + MaxX) * Half, (MinY + MaxY) * Half);

    /// <summary>Creates a stroke from positions, dropping consecutive repeats.</summary>
    /// <param name="source">The positions, of which there is at least one.</param>
    /// <returns>The stroke.</returns>
    internal static GestureStroke Create(ReadOnlySpan<GesturePoint> source)
    {
        var points = new List<GesturePoint>(source.Length) { source[0] };
        for (var index = 1; index < source.Length; index++)
        {
            var previous = points[^1];
            if (source[index] != previous)
            {
                points.Add(source[index]);
            }
        }

        return new(points.ToArray());
    }

    /// <summary>Joins the paths of two strokes into one, which has a jump between the end of the first and the start of the second.</summary>
    /// <param name="first">The stroke that comes first.</param>
    /// <param name="second">The stroke that comes second.</param>
    /// <returns>The joined stroke.</returns>
    internal static GestureStroke Join(GestureStroke first, GestureStroke second)
    {
        var points = new GesturePoint[first.Points.Length + second.Points.Length];
        first.Points.CopyTo(points, 0);
        second.Points.CopyTo(points, first.Points.Length);
        return Create(points);
    }

    /// <summary>Creates the stroke that runs the other way.</summary>
    /// <returns>The reversed stroke.</returns>
    internal GestureStroke Reversed()
    {
        var points = new GesturePoint[Points.Length];
        for (var index = 0; index < points.Length; index++)
        {
            points[index] = Points[points.Length - 1 - index];
        }

        return new(points);
    }

    /// <summary>Creates the positions of equal steps along the path, the first at the start and the last at the end.</summary>
    /// <param name="count">The number of positions, at least two.</param>
    /// <returns>The positions.</returns>
    internal GesturePoint[] Resample(int count)
    {
        var result = new GesturePoint[count];
        result[0] = Points[0];
        var filled = 1;
        var interval = Length / (count - 1);
        var accumulated = 0.0;
        var previous = Points[0];
        var next = 1;
        while (next < Points.Length && filled < count && interval > 0)
        {
            var current = Points[next];
            var step = GestureGeometry.Distance(previous, current);
            if (step > 0 && accumulated + step >= interval)
            {
                var t = (interval - accumulated) / step;
                previous = new(previous.X + (t * (current.X - previous.X)), previous.Y + (t * (current.Y - previous.Y)));
                result[filled] = previous;
                filled++;
                accumulated = 0;
            }
            else
            {
                accumulated += step;
                previous = current;
                next++;
            }
        }

        var last = Points[^1];
        while (filled < count)
        {
            result[filled] = last;
            filled++;
        }

        return result;
    }
}
