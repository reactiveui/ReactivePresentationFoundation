// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Rust.Software;

/// <summary>A clipped triangle projected to pixel coordinates, with the coverage test for pixel centres.</summary>
internal readonly ref struct ScreenTriangle
{
    /// <summary>The half factor that maps normalized device coordinates to the zero-to-one range and finds pixel centres.</summary>
    private const double Half = 0.5;

    /// <summary>Whether a pixel centre exactly on the first edge belongs to this triangle.</summary>
    private readonly bool _owns0;

    /// <summary>Whether a pixel centre exactly on the second edge belongs to this triangle.</summary>
    private readonly bool _owns1;

    /// <summary>Whether a pixel centre exactly on the third edge belongs to this triangle.</summary>
    private readonly bool _owns2;

    /// <summary>The sign that makes edge values positive inside, which depends on the winding.</summary>
    private readonly double _sign;

    /// <summary>Initializes a new instance of the <see cref="ScreenTriangle"/> struct.</summary>
    /// <param name="a">The first vertex.</param>
    /// <param name="b">The second vertex.</param>
    /// <param name="c">The third vertex.</param>
    /// <param name="width">The viewport width in pixels.</param>
    /// <param name="height">The viewport height in pixels.</param>
    internal ScreenTriangle(in ClipVertex a, in ClipVertex b, in ClipVertex c, int width, int height)
    {
        A = a;
        B = b;
        C = c;
        InverseW0 = 1 / (double)a.Clip.W;
        InverseW1 = 1 / (double)b.Clip.W;
        InverseW2 = 1 / (double)c.Clip.W;
        X0 = ((a.Clip.X * InverseW0 * Half) + Half) * width;
        Y0 = (Half - (a.Clip.Y * InverseW0 * Half)) * height;
        X1 = ((b.Clip.X * InverseW1 * Half) + Half) * width;
        Y1 = (Half - (b.Clip.Y * InverseW1 * Half)) * height;
        X2 = ((c.Clip.X * InverseW2 * Half) + Half) * width;
        Y2 = (Half - (c.Clip.Y * InverseW2 * Half)) * height;
        Z0 = a.Clip.Z * InverseW0;
        Z1 = b.Clip.Z * InverseW1;
        Z2 = c.Clip.Z * InverseW2;
        Area = Edge(X0, Y0, X1, Y1, X2, Y2);
        var reversed = Area < 0;
        _sign = reversed ? -1 : 1;
        _owns0 = OwnsEdge(X1, Y1, X2, Y2, reversed);
        _owns1 = OwnsEdge(X2, Y2, X0, Y0, reversed);
        _owns2 = OwnsEdge(X0, Y0, X1, Y1, reversed);
    }

    /// <summary>Gets the first vertex.</summary>
    internal ClipVertex A { get; }

    /// <summary>Gets the second vertex.</summary>
    internal ClipVertex B { get; }

    /// <summary>Gets the third vertex.</summary>
    internal ClipVertex C { get; }

    /// <summary>Gets one over the clip w of the first vertex.</summary>
    internal double InverseW0 { get; }

    /// <summary>Gets one over the clip w of the second vertex.</summary>
    internal double InverseW1 { get; }

    /// <summary>Gets one over the clip w of the third vertex.</summary>
    internal double InverseW2 { get; }

    /// <summary>Gets the pixel x of the first vertex.</summary>
    internal double X0 { get; }

    /// <summary>Gets the pixel y of the first vertex.</summary>
    internal double Y0 { get; }

    /// <summary>Gets the pixel x of the second vertex.</summary>
    internal double X1 { get; }

    /// <summary>Gets the pixel y of the second vertex.</summary>
    internal double Y1 { get; }

    /// <summary>Gets the pixel x of the third vertex.</summary>
    internal double X2 { get; }

    /// <summary>Gets the pixel y of the third vertex.</summary>
    internal double Y2 { get; }

    /// <summary>Gets the depth of the first vertex, zero at the near plane and one at the far plane.</summary>
    internal double Z0 { get; }

    /// <summary>Gets the depth of the second vertex.</summary>
    internal double Z1 { get; }

    /// <summary>Gets the depth of the third vertex.</summary>
    internal double Z2 { get; }

    /// <summary>Gets twice the signed area in pixels; the sign encodes the winding and zero means a degenerate triangle.</summary>
    internal double Area { get; }

    /// <summary>Gets a value indicating whether the triangle can cover pixels.</summary>
    internal bool IsDrawable => double.IsFinite(Area) && Area is not 0;

    /// <summary>Gets a value indicating whether the triangle winds counter-clockwise with y up, which is the front face.</summary>
    internal bool IsFrontWinding => Area < 0;

    /// <summary>Evaluates the edge function: twice the signed area of the triangle (a, b, p).</summary>
    /// <param name="ax">The x of a.</param>
    /// <param name="ay">The y of a.</param>
    /// <param name="bx">The x of b.</param>
    /// <param name="by">The y of b.</param>
    /// <param name="px">The x of p.</param>
    /// <param name="py">The y of p.</param>
    /// <returns>The edge value.</returns>
    internal static double Edge(double ax, double ay, double bx, double by, double px, double py) =>
        ((bx - ax) * (py - ay)) - ((by - ay) * (px - ax));

    /// <summary>Finds the pixel rectangle that can contain the triangle.</summary>
    /// <param name="width">The viewport width.</param>
    /// <param name="height">The viewport height.</param>
    /// <returns>The inclusive pixel bounds.</returns>
    internal (int MinX, int MaxX, int MinY, int MaxY) Bounds(int width, int height) => (
        Math.Max(0, (int)Math.Floor(Math.Min(X0, Math.Min(X1, X2)))),
        Math.Min(width - 1, (int)Math.Ceiling(Math.Max(X0, Math.Max(X1, X2)))),
        Math.Max(0, (int)Math.Floor(Math.Min(Y0, Math.Min(Y1, Y2)))),
        Math.Min(height - 1, (int)Math.Ceiling(Math.Max(Y0, Math.Max(Y1, Y2)))));

    /// <summary>Tests whether the centre of a pixel is inside the triangle and computes its barycentric weights.</summary>
    /// <param name="x">The pixel column.</param>
    /// <param name="y">The pixel row.</param>
    /// <param name="weights">Receives the normalized weights of the three vertices.</param>
    /// <returns>Whether the pixel centre is covered.</returns>
    internal bool TryCover(int x, int y, out (double W0, double W1, double W2) weights)
    {
        var px = x + Half;
        var py = y + Half;
        var w0 = _sign * Edge(X1, Y1, X2, Y2, px, py);
        var w1 = _sign * Edge(X2, Y2, X0, Y0, px, py);
        var w2 = _sign * Edge(X0, Y0, X1, Y1, px, py);
        var total = Math.Abs(Area);
        weights = (w0 / total, w1 / total, w2 / total);
        return Covers(w0, _owns0) && Covers(w1, _owns1) && Covers(w2, _owns2);
    }

    /// <summary>Tests one edge value; a value of exactly zero is inside only on the edge this triangle owns.</summary>
    /// <param name="value">The signed edge value.</param>
    /// <param name="owns">Whether the triangle owns the edge.</param>
    /// <returns>Whether the point is inside this edge.</returns>
    private static bool Covers(double value, bool owns) => value > 0 || (value is 0 && owns);

    /// <summary>Decides which of the two triangles sharing an edge draws the pixels exactly on it.</summary>
    /// <param name="ax">The x of the edge start.</param>
    /// <param name="ay">The y of the edge start.</param>
    /// <param name="bx">The x of the edge end.</param>
    /// <param name="by">The y of the edge end.</param>
    /// <param name="reversed">Whether the triangle's winding reverses the edge direction.</param>
    /// <returns>Whether this triangle owns the edge.</returns>
    private static bool OwnsEdge(double ax, double ay, double bx, double by, bool reversed)
    {
        var dy = reversed ? ay - by : by - ay;
        var dx = reversed ? ax - bx : bx - ax;
        return dy > 0 || (dy is 0 && dx < 0);
    }
}
