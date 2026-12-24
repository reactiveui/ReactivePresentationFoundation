// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
// Adapted from dotnet/wpf v10.0.13 geometry/utils.cpp and geometry_api.cpp.

namespace System.Windows.Media;

/// <summary>Converts transformed elliptical arcs using the WPF native arc construction.</summary>
internal static class ArcBezierConversion
{
    /// <summary>Maximum number of control and end points in the converted arc.</summary>
    internal const int MaxPointCount = MaxPieces * PointsPerPiece;

    /// <summary>The native relative zero threshold.</summary>
    private const double Fuzz = 1e-6;

    /// <summary>The midpoint factor used by the native routine.</summary>
    private const float Half = 0.5F;

    /// <summary>The omitted-arc result.</summary>
    private const int OmittedPieceCount = -1;

    /// <summary>The two-piece arc count.</summary>
    private const int TwoPieces = 2;

    /// <summary>The cubic tangent multiplier.</summary>
    private const double FourThirds = 1.33333333333333333;

    /// <summary>Degrees to radians, as used by the native routine.</summary>
    private const double PiOver180 = 0.0174532925199432957692;

    /// <summary>Radians in a full turn.</summary>
    private const double TwoPi = 6.28318530717958647692;

    /// <summary>Maximum number of cubic pieces.</summary>
    private const int MaxPieces = 4;

    /// <summary>Points in one cubic piece.</summary>
    private const int PointsPerPiece = 3;

    /// <summary>Adds an independent arc copy or its transformed cubic approximation.</summary>
    /// <param name="arc">The source arc.</param>
    /// <param name="current">The untransformed start point.</param>
    /// <param name="matrix">The transform to apply.</param>
    /// <param name="figure">The destination figure.</param>
    internal static void AddToFigure(ArcSegment arc, Point current, Matrix matrix, PathFigure figure)
    {
        if (matrix.IsIdentity)
        {
            figure.Segments.Add(arc.CloneCurrentValue());
            return;
        }

        Span<FloatPoint> points = stackalloc FloatPoint[MaxPointCount];
        var count = ConvertArc(arc, current, arc.Size, points);
        if (count < 0)
        {
            return;
        }

        if (count == 0)
        {
            // Native ArcToBezier leaves points[0] unwritten in this branch. Its
            // wrapper reads that storage; use the defined float endpoint here.
            var endpoint = new FloatPoint((float)arc.Point.X, (float)arc.Point.Y);
            figure.Segments.Add(new LineSegment(Transform(endpoint, matrix), arc.IsStroked, arc.IsSmoothJoin));
            return;
        }

        for (var index = 0; index < count; index++)
        {
            var offset = index * PointsPerPiece;
            figure.Segments.Add(new BezierSegment(
                Transform(points[offset], matrix),
                Transform(points[offset + 1], matrix),
                Transform(points[offset + PointsPerPiece - 1], matrix),
                arc.IsStroked,
                index < count - 1 || arc.IsSmoothJoin));
        }
    }

    /// <summary>Writes the untransformed cubic points used for path bounds.</summary>
    /// <param name="arc">The source arc.</param>
    /// <param name="current">The untransformed start point.</param>
    /// <param name="points">The destination with capacity for <see cref="MaxPointCount"/> points.</param>
    /// <returns>The number of points written, or zero when the arc is a line.</returns>
    internal static int GetBoundsPoints(ArcSegment arc, Point current, Span<Point> points)
    {
        Span<FloatPoint> nativePoints = stackalloc FloatPoint[MaxPointCount];
        var size = arc.Size;
        var count = ConvertArc(arc, current, size.IsEmpty ? default : size, nativePoints) * PointsPerPiece;
        for (var index = 0; index < count; index++)
        {
            points[index] = new(nativePoints[index].X, nativePoints[index].Y);
        }

        return Math.Max(count, 0);
    }

    /// <summary>Builds the native float arc points and returns its piece count.</summary>
    /// <param name="arc">The source arc.</param>
    /// <param name="current">The untransformed start point.</param>
    /// <param name="size">The radii of the ellipse.</param>
    /// <param name="points">Storage for at most twelve output points.</param>
    /// <returns>Minus one for a point, zero for a line, or the cubic count.</returns>
    private static int ConvertArc(ArcSegment arc, Point current, Size size, Span<FloatPoint> points)
    {
        var start = new FloatPoint((float)current.X, (float)current.Y);
        var end = new FloatPoint((float)arc.Point.X, (float)arc.Point.Y);
        var radiusX = (float)size.Width;
        var radiusY = (float)size.Height;
        var half = new FloatPoint(Half * (end.X - start.X), Half * (end.Y - start.Y));
        var halfChordSquared = Dot(half, half);
        const float fuzzSquared = (float)(Fuzz * Fuzz);
        if (halfChordSquared < fuzzSquared)
        {
            return OmittedPieceCount;
        }

        if (!AcceptRadius(halfChordSquared, fuzzSquared, ref radiusX) ||
            !AcceptRadius(halfChordSquared, fuzzSquared, ref radiusY))
        {
            return 0;
        }

        var rotation = (float)arc.RotationAngle;
        var cosine = 1F;
        var sine = 0F;
        if (!(MathF.Abs(rotation) < Fuzz))
        {
            rotation = -rotation * (float)PiOver180;
            cosine = MathF.Cos(rotation);
            sine = MathF.Sin(rotation);
            half = new((half.X * cosine) - (half.Y * sine), (half.X * sine) + (half.Y * cosine));
        }

        half = new(half.X / radiusX, half.Y / radiusY);
        ArcState state = new()
        {
            Start = start,
            End = end,
            HalfChord = half,
            RadiusX = radiusX,
            RadiusY = radiusY,
            Cosine = cosine,
            Sine = sine,
        };
        return BuildCircleArc(arc, state, points);
    }

    /// <summary>Finds the unit-circle center and writes its cubic pieces.</summary>
    /// <param name="arc">The source arc.</param>
    /// <param name="state">The narrowed input and scaled half chord.</param>
    /// <param name="points">The output buffer.</param>
    /// <returns>The number of cubic pieces.</returns>
    private static int BuildCircleArc(ArcSegment arc, in ArcState state, Span<FloatPoint> points)
    {
        var half = state.HalfChord;
        var radiusX = state.RadiusX;
        var radiusY = state.RadiusY;
        var halfChordSquared = Dot(half, half);
        FloatPoint center;
        var zeroCenter = halfChordSquared > 1F;
        if (zeroCenter)
        {
            var scale = MathF.Sqrt(halfChordSquared);
            radiusX *= scale;
            radiusY *= scale;
            half = new(half.X / scale, half.Y / scale);
            center = default;
        }
        else
        {
            var scale = MathF.Sqrt((1F - halfChordSquared) / halfChordSquared);
            var sign = arc.IsLargeArc != (arc.SweepDirection == SweepDirection.Clockwise) ? 1F : -1F;
            center = new(-sign * scale * half.Y, sign * scale * half.X);
        }

        var circleStart = new FloatPoint(-half.X - center.X, -half.Y - center.Y);
        var circleEnd = new FloatPoint(half.X - center.X, half.Y - center.Y);
        FloatMatrix ellipse = new(
            state.Cosine * radiusX,
            -state.Sine * radiusX,
            state.Sine * radiusY,
            state.Cosine * radiusY,
            Half * (state.End.X + state.Start.X),
            Half * (state.End.Y + state.Start.Y));
        if (!zeroCenter)
        {
            ellipse.X += (ellipse.M11 * center.X) + (ellipse.M21 * center.Y);
            ellipse.Y += (ellipse.M12 * center.X) + (ellipse.M22 * center.Y);
        }

        return WritePieces(arc, circleStart, circleEnd, state.End, ellipse, points);
    }

    /// <summary>Writes successive cubic controls in native float arithmetic.</summary>
    /// <param name="arc">The source arc.</param>
    /// <param name="start">The start radius vector.</param>
    /// <param name="end">The end radius vector.</param>
    /// <param name="endpoint">The narrowed final endpoint.</param>
    /// <param name="ellipse">The return transform from the unit circle.</param>
    /// <param name="points">The output buffer.</param>
    /// <returns>The number of pieces.</returns>
    private static int WritePieces(
        ArcSegment arc,
        FloatPoint start,
        FloatPoint end,
        FloatPoint endpoint,
        FloatMatrix ellipse,
        Span<FloatPoint> points)
    {
        var sweepUp = arc.SweepDirection == SweepDirection.Clockwise;
        GetArcAngle(start, end, arc.IsLargeArc, sweepUp, out var cosine, out var sine, out var count);
        var distance = (float)GetBezierDistance(cosine);
        if (!sweepUp)
        {
            distance = -distance;
        }

        var firstVector = Tangent(start, distance);
        var offset = 0;
        for (var index = 1; index < count; index++)
        {
            FloatPoint pieceEnd = new(
                (start.X * cosine) - (start.Y * sine),
                (start.X * sine) + (start.Y * cosine));
            var secondVector = Tangent(pieceEnd, distance);
            points[offset] = ellipse.Transform(start + firstVector);
            offset++;
            points[offset] = ellipse.Transform(pieceEnd - secondVector);
            offset++;
            points[offset] = ellipse.Transform(pieceEnd);
            offset++;
            start = pieceEnd;
            firstVector = secondVector;
        }

        var finalVector = Tangent(end, distance);
        points[offset] = ellipse.Transform(start + firstVector);
        offset++;
        points[offset] = ellipse.Transform(end - finalVector);
        offset++;
        points[offset] = endpoint;
        return count;
    }

    /// <summary>Computes the equal-piece sweep of the native unit-circle arc.</summary>
    /// <param name="start">The start radius vector.</param>
    /// <param name="end">The end radius vector.</param>
    /// <param name="large">Whether to select the large arc.</param>
    /// <param name="sweepUp">Whether the sweep increases the angle.</param>
    /// <param name="cosine">The piece cosine.</param>
    /// <param name="sine">The piece sine.</param>
    /// <param name="count">The piece count.</param>
    private static void GetArcAngle(
        FloatPoint start,
        FloatPoint end,
        bool large,
        bool sweepUp,
        out float cosine,
        out float sine,
        out int count)
    {
        cosine = Dot(start, end);
        sine = (start.X * end.Y) - (start.Y * end.X);
        var positiveCount = large ? MaxPieces : 1;
        var negativeCount = large ? PointsPerPiece : TwoPieces;
        count = cosine >= 0F ? positiveCount : negativeCount;

        if (count == 1)
        {
            return;
        }

        var angle = GetSignedAngle(sine, cosine);
        if (sweepUp && angle < 0F)
        {
            angle += (float)TwoPi;
        }
        else if (!sweepUp && angle > 0F)
        {
            angle -= (float)TwoPi;
        }

        angle /= count;
        cosine = MathF.Cos(angle);
        sine = MathF.Sin(angle);
    }

    /// <summary>Computes the principal angle with WPF's single-precision half turn.</summary>
    /// <param name="sine">The radius cross product.</param>
    /// <param name="cosine">The radius dot product.</param>
    /// <returns>The signed angle in radians.</returns>
    private static float GetSignedAngle(float sine, float cosine) =>
        // Intel macOS atan2f rounds pi toward zero, displacing the join between cubic pieces.
        sine == 0F && cosine < 0F ? MathF.CopySign(MathF.PI, sine) : MathF.Atan2(sine, cosine);

    /// <summary>Applies the native relative-radius cutoff and absolute value.</summary>
    /// <param name="halfChordSquared">The squared half chord.</param>
    /// <param name="fuzzSquared">The squared native fuzz.</param>
    /// <param name="radius">The radius to accept.</param>
    /// <returns>Whether the radius can describe an arc.</returns>
    private static bool AcceptRadius(float halfChordSquared, float fuzzSquared, ref float radius)
    {
        if (radius * radius <= halfChordSquared * fuzzSquared)
        {
            return false;
        }

        radius = radius < 0F ? -radius : radius;

        return true;
    }

    /// <summary>Computes the cubic tangent distance in native double precision.</summary>
    /// <param name="dot">The dot product of unit radius vectors.</param>
    /// <returns>The cubic tangent distance.</returns>
    private static double GetBezierDistance(float dot)
    {
        var a = Half * (1.0 + dot);
        if (a < 0.0)
        {
            return 0.0;
        }

        var denominatorSquared = 1.0 - a;
        if (denominatorSquared <= 0.0)
        {
            return 0.0;
        }

        var denominator = Math.Sqrt(denominatorSquared);
        var numerator = FourThirds * (1.0 - Math.Sqrt(a));
        return numerator <= denominator * Fuzz ? 0.0 : numerator / denominator;
    }

    /// <summary>Applies the narrowed native matrix and returns a WPF point.</summary>
    /// <param name="point">The float source point.</param>
    /// <param name="matrix">The double input matrix.</param>
    /// <returns>The float transformed point widened to double.</returns>
    private static Point Transform(FloatPoint point, Matrix matrix)
    {
        FloatMatrix native = new(
            (float)matrix.M11,
            (float)matrix.M12,
            (float)matrix.M21,
            (float)matrix.M22,
            (float)matrix.OffsetX,
            (float)matrix.OffsetY);
        var transformed = native.Transform(point);
        return new(transformed.X, transformed.Y);
    }

    /// <summary>Gets a vector along the circle tangent.</summary>
    /// <param name="point">The radius vector.</param>
    /// <param name="distance">The tangent distance.</param>
    /// <returns>The tangent vector.</returns>
    private static FloatPoint Tangent(FloatPoint point, float distance) =>
        new(-distance * point.Y, distance * point.X);

    /// <summary>Gets the float dot product.</summary>
    /// <param name="first">The first vector.</param>
    /// <param name="second">The second vector.</param>
    /// <returns>The dot product.</returns>
    private static float Dot(FloatPoint first, FloatPoint second) =>
        (first.X * second.X) + (first.Y * second.Y);

    /// <summary>A native float point.</summary>
    /// <param name="X">The horizontal coordinate.</param>
    /// <param name="Y">The vertical coordinate.</param>
    private readonly record struct FloatPoint(float X, float Y)
    {
        /// <summary>Adds two points.</summary>
        /// <param name="first">The first point.</param>
        /// <param name="second">The second point.</param>
        /// <returns>The sum.</returns>
        public static FloatPoint operator +(FloatPoint first, FloatPoint second) =>
            new(first.X + second.X, first.Y + second.Y);

        /// <summary>Subtracts two points.</summary>
        /// <param name="first">The first point.</param>
        /// <param name="second">The second point.</param>
        /// <returns>The difference.</returns>
        public static FloatPoint operator -(FloatPoint first, FloatPoint second) =>
            new(first.X - second.X, first.Y - second.Y);
    }

    /// <summary>The narrowed arc inputs used during circle construction.</summary>
    private readonly struct ArcState
    {
        /// <summary>Gets the narrowed start point.</summary>
        public FloatPoint Start { get; init; }

        /// <summary>Gets the narrowed endpoint.</summary>
        public FloatPoint End { get; init; }

        /// <summary>Gets the scaled and rotated half chord.</summary>
        public FloatPoint HalfChord { get; init; }

        /// <summary>Gets the X radius.</summary>
        public float RadiusX { get; init; }

        /// <summary>Gets the Y radius.</summary>
        public float RadiusY { get; init; }

        /// <summary>Gets the cosine of the ellipse rotation.</summary>
        public float Cosine { get; init; }

        /// <summary>Gets the sine of the ellipse rotation.</summary>
        public float Sine { get; init; }
    }

    /// <summary>The six native float affine coefficients.</summary>
    /// <param name="m11">The first row's first coefficient.</param>
    /// <param name="m12">The first row's second coefficient.</param>
    /// <param name="m21">The second row's first coefficient.</param>
    /// <param name="m22">The second row's second coefficient.</param>
    /// <param name="x">The horizontal translation.</param>
    /// <param name="y">The vertical translation.</param>
    private struct FloatMatrix(float m11, float m12, float m21, float m22, float x, float y)
    {
        /// <summary>Gets the first row's first coefficient.</summary>
        public readonly float M11 { get; } = m11;

        /// <summary>Gets the first row's second coefficient.</summary>
        public readonly float M12 { get; } = m12;

        /// <summary>Gets the second row's first coefficient.</summary>
        public readonly float M21 { get; } = m21;

        /// <summary>Gets the second row's second coefficient.</summary>
        public readonly float M22 { get; } = m22;

        /// <summary>Gets or sets the horizontal translation.</summary>
        public float X { readonly get; set; } = x;

        /// <summary>Gets or sets the vertical translation.</summary>
        public float Y { readonly get; set; } = y;

        /// <summary>Transforms a point using native float arithmetic.</summary>
        /// <param name="point">The source point.</param>
        /// <returns>The transformed point.</returns>
        public readonly FloatPoint Transform(FloatPoint point) =>
            new((M11 * point.X) + (M21 * point.Y) + X, (M12 * point.X) + (M22 * point.Y) + Y);
    }
}
