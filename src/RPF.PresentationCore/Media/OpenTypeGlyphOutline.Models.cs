// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Defines immutable unhinted contour commands and explicit expansion limits.</summary>
internal sealed partial class OpenTypeGlyphOutline
{
    /// <summary>Identifies the exact mathematical segment represented by a contour command.</summary>
    internal enum SegmentKind
    {
        /// <summary>A straight line to the endpoint; the control field is unused.</summary>
        Line,

        /// <summary>A quadratic Bezier curve through the control point to the endpoint.</summary>
        Quadratic,
    }

    /// <summary>Limits actual intermediate storage, emitted commands and assembly work.</summary>
    /// <param name="MaximumStoredPoints">The nonnegative sum of point slots in all cached assembled glyphs.</param>
    /// <param name="MaximumStoredContours">The nonnegative sum of contour endpoint slots in all cached assembled glyphs.</param>
    /// <param name="MaximumSegments">The nonnegative emitted line/quadratic segment budget.</param>
    /// <param name="MaximumComponentOperations">The nonnegative number of component records processed during memoized assembly.</param>
    /// <param name="MaximumDepth">The nonnegative maximum component-edge path length.</param>
    internal readonly record struct ExpansionLimits(int MaximumStoredPoints, int MaximumStoredContours, int MaximumSegments, int MaximumComponentOperations, int MaximumDepth);

    /// <summary>Stores an unhinted design-space position, with positive y pointing upwards.</summary>
    /// <param name="X">The finite design-unit x coordinate.</param>
    /// <param name="Y">The finite design-unit y coordinate.</param>
    internal readonly record struct OutlinePoint(double X, double Y);

    /// <summary>Stores an exact line or quadratic contour command.</summary>
    /// <param name="Kind">The mathematical segment kind.</param>
    /// <param name="Control">The quadratic control point; unused for lines.</param>
    /// <param name="End">The endpoint.</param>
    internal readonly record struct OutlineSegment(SegmentKind Kind, OutlinePoint Control, OutlinePoint End);

    /// <summary>Stores one assembled real point without manufacturing phantom points.</summary>
    /// <param name="Position">The finite design-space coordinate.</param>
    /// <param name="OnCurve">Whether the point is on the quadratic outline.</param>
    private readonly record struct RealPoint(OutlinePoint Position, bool OnCurve);

    /// <summary>Stores one closed, filled contour for nonzero-winding interpretation.</summary>
    internal sealed class Contour
    {
        /// <summary>Initializes a new instance of the <see cref="Contour"/> class.</summary>
        /// <param name="start">The starting position.</param>
        /// <param name="segments">The exclusively owned contour commands.</param>
        /// <param name="rawPointCount">The real input point count before implied-point insertion.</param>
        internal Contour(OutlinePoint start, OutlineSegment[] segments, int rawPointCount)
        {
            Start = start;
            Segments = Array.AsReadOnly(segments);
            RawPointCount = rawPointCount;
        }

        /// <summary>Gets the starting position.</summary>
        internal OutlinePoint Start { get; }

        /// <summary>Gets exact commands in contour order; the contour is implicitly closed.</summary>
        internal IReadOnlyList<OutlineSegment> Segments { get; }

        /// <summary>Gets the real input point count before implied-point insertion.</summary>
        internal int RawPointCount { get; }
    }

    /// <summary>Stores one cached assembled glyph before implied-point contour conversion.</summary>
    private sealed class Shape
    {
        /// <summary>Initializes a new instance of the <see cref="Shape"/> class.</summary>
        /// <param name="points">The exclusively owned assembled real points.</param>
        /// <param name="ends">The exclusively owned contour endpoint indices.</param>
        internal Shape(RealPoint[] points, int[] ends)
        {
            Points = points;
            Ends = ends;
        }

        /// <summary>Gets the assembled real points.</summary>
        internal RealPoint[] Points { get; }

        /// <summary>Gets the assembled contour endpoints.</summary>
        internal int[] Ends { get; }
    }
}
