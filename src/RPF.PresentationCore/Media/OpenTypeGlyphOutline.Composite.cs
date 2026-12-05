// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Applies unhinted affine placement and ordinary-point component attachments.</summary>
internal sealed partial class OpenTypeGlyphOutline
{
    /// <summary>Allocates one exact-sized composite shape after checking its complete storage cost.</summary>
    /// <param name="node">The raw composite node.</param>
    /// <param name="state">The completed child shapes and remaining budgets.</param>
    /// <returns>The assembled composite.</returns>
    private static Shape AssembleComposite(OpenTypeGlyphGraph.Glyph node, AssemblyState state)
    {
        var pointCount = 0;
        var contourCount = 0;
        foreach (var component in node.Components)
        {
            var child = state.Shapes[component.GlyphId];
            Require(child.Points.Length <= state.Budget.RemainingPoints - pointCount);
            Require(child.Ends.Length <= state.Budget.RemainingContours - contourCount);
            pointCount += child.Points.Length;
            contourCount += child.Ends.Length;
        }

        state.Budget.ChargeStorage(pointCount, contourCount);
        var target = new Shape(new RealPoint[pointCount], new int[contourCount]);
        var pointOffset = 0;
        var contourOffset = 0;
        foreach (var component in node.Components)
        {
            var child = state.Shapes[component.GlyphId];
            var offset = ComponentOffset(component, child, target.Points, pointOffset, state.Policy);
            if (state.SignedWordRange)
            {
                ValidateSignedWordPoint(offset);
            }

            CopyComponent(component.Transform, child, offset, target, pointOffset, contourOffset, state.Policy);
            pointOffset += child.Points.Length;
            contourOffset += child.Ends.Length;
        }

        return target;
    }

    /// <summary>Computes an unhinted offset or validates and aligns two ordinary real points.</summary>
    /// <param name="component">The raw placement record.</param>
    /// <param name="child">The child's locally assembled real points.</param>
    /// <param name="parentPoints">The parent's partially assembled real points.</param>
    /// <param name="parentPointCount">The number of previously appended points.</param>
    /// <param name="policy">The coordinate domain for transform products and attachment indices.</param>
    /// <returns>The finite translation in parent design space.</returns>
    private static OutlinePoint ComponentOffset(in OpenTypeGlyphGraph.Component component, Shape child, RealPoint[] parentPoints, int parentPointCount, CoordinatePolicy policy)
    {
        if ((component.Flags & XyArgumentsMask) != 0)
        {
            var offset = new OutlinePoint(component.Argument1, component.Argument2);
            var scaled = (component.Flags & ScaledOffsetMask) != 0;
            var unscaled = (component.Flags & UnscaledOffsetMask) != 0;
            return scaled && !unscaled ? TransformPoint(offset, component.Transform, policy) : offset;
        }

        var parentIndex = (int)component.Argument1;
        var childIndex = (int)component.Argument2;
        Require(parentIndex >= 0 && childIndex >= 0);
        if (policy is CoordinatePolicy.SignedWordRange or CoordinatePolicy.SignedWordRangeWithIntegralProducts)
        {
            ValidateOrdinaryAttachment(parentIndex, parentPointCount, childIndex, child.Points.Length);
        }

        Require(parentIndex < (long)parentPointCount + PhantomPointCount && childIndex < (long)child.Points.Length + PhantomPointCount);
        if (parentIndex >= parentPointCount || childIndex >= child.Points.Length)
        {
            throw new InvalidDataException("A component is attached to a phantom point, which only exist in a hinted outline.");
        }

        var parentPoint = parentPoints[parentIndex].Position;
        var childPoint = TransformPoint(child.Points[childIndex].Position, component.Transform, policy);
        return FinitePoint(parentPoint.X - childPoint.X, parentPoint.Y - childPoint.Y);
    }

    /// <summary>Copies real points and rebases contour endpoints after affine placement.</summary>
    /// <param name="transform">The raw component matrix.</param>
    /// <param name="child">The locally assembled child.</param>
    /// <param name="offset">The checked parent-space translation.</param>
    /// <param name="target">The exact-sized parent buffers.</param>
    /// <param name="pointOffset">The destination point start.</param>
    /// <param name="contourOffset">The destination contour start.</param>
    /// <param name="policy">The coordinate domain for products and transformed points before translation.</param>
    private static void CopyComponent(OpenTypeGlyphGraph.ComponentTransform transform, Shape child, OutlinePoint offset, Shape target, int pointOffset, int contourOffset, CoordinatePolicy policy)
    {
        for (var i = 0; i < child.Points.Length; i++)
        {
            var source = child.Points[i];
            var transformed = TransformPoint(source.Position, transform, policy);
            var point = FinitePoint(transformed.X + offset.X, transformed.Y + offset.Y);
            target.Points[pointOffset + i] = new(point, source.OnCurve);
        }

        for (var i = 0; i < child.Ends.Length; i++)
        {
            target.Ends[contourOffset + i] = pointOffset + child.Ends[i];
        }
    }

    /// <summary>Applies the OpenType coefficient order without premature matrix transposition.</summary>
    /// <param name="point">The finite child-space point.</param>
    /// <param name="transform">The raw signed F2DOT14 coefficients.</param>
    /// <param name="policy">The coordinate domain for products and transformed points before translation.</param>
    /// <returns>The finite transformed point.</returns>
    private static OutlinePoint TransformPoint(OutlinePoint point, OpenTypeGlyphGraph.ComponentTransform transform, CoordinatePolicy policy)
    {
        var xscale = transform.XScale / FixedPointScale;
        var scale01 = transform.Scale01 / FixedPointScale;
        var scale10 = transform.Scale10 / FixedPointScale;
        var yscale = transform.YScale / FixedPointScale;
        var first = new OutlinePoint(xscale * point.X, scale01 * point.X);
        var second = new OutlinePoint(scale10 * point.Y, yscale * point.Y);
        if (policy == CoordinatePolicy.Geometry)
        {
            // Bounded 1/64 coordinates multiplied by F2DOT14 coefficients are exact in double.
            // Round each product before range checks and summation, including at nested edges.
            first = new(RoundComponentProduct(first.X), RoundComponentProduct(first.Y));
            second = new(RoundComponentProduct(second.X), RoundComponentProduct(second.Y));
        }

        var signedWordRange = policy is CoordinatePolicy.SignedWordRange or CoordinatePolicy.SignedWordRangeWithIntegralProducts;
        if (signedWordRange)
        {
            ValidateSignedWordPoint(first);
            ValidateSignedWordPoint(second);
        }

        // Raw points and offsets are integers, and integral products, sums and differences
        // keep all cached real points integral. These bounded F2DOT14 products are exact in double.
        if (policy == CoordinatePolicy.SignedWordRangeWithIntegralProducts &&
            (!double.IsInteger(first.X) || !double.IsInteger(first.Y) ||
             !double.IsInteger(second.X) || !double.IsInteger(second.Y)))
        {
            throw new NotSupportedException("A component transform product requires fractional rounding.");
        }

        var transformed = FinitePoint(first.X + second.X, first.Y + second.Y);
        if (signedWordRange)
        {
            ValidateSignedWordPoint(transformed);
        }

        return transformed;
    }

    /// <summary>Rounds a component product to the nearest 1/64 design unit with ties away from zero.</summary>
    /// <param name="product">The exact F2DOT14 component product.</param>
    /// <returns>The rounded product.</returns>
    private static double RoundComponentProduct(double product) => Math.Round(product * ComponentProductScale, MidpointRounding.AwayFromZero) / ComponentProductScale;

    /// <summary>Rejects nonfinite coordinates before storing a point or emitting a contour command.</summary>
    /// <param name="x">The resulting x coordinate.</param>
    /// <param name="y">The resulting y coordinate.</param>
    /// <returns>The checked finite point.</returns>
    private static OutlinePoint FinitePoint(double x, double y)
    {
        Require(double.IsFinite(x) && double.IsFinite(y));
        return new(x, y);
    }
}
