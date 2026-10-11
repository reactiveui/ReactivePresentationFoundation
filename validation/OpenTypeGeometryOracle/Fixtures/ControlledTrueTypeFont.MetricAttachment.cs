// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.FontOracle;

/// <summary>Builds a nested metric graph with explicit real-point attachments and its independent XY control.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Gets the horizontal bearing from the root's own metric record.</summary>
    internal const short MetricAttachmentRootBearing = 39;

    /// <summary>Gets the number of visible figures in the nested attachment graph.</summary>
    internal const int MetricAttachmentFigureCount = 5;

    /// <summary>Authors equivalent attached and XY-placed graphs.</summary>
    /// <param name="rootFlags">The root declarations selecting metrics.</param>
    /// <param name="innerSelectsMetrics">Whether the middle glyph selects its attached child.</param>
    /// <param name="deepSelectsAttached">Whether the deepest composite selects its attached curve.</param>
    /// <param name="rotateSibling">Whether the final unflagged curve is rotated.</param>
    /// <param name="wordIndices">Whether the real point indices use words.</param>
    /// <param name="origin">The independently expected raw origin used by the XY control.</param>
    /// <returns>The attached test font and its explicit placement control.</returns>
    internal static (CompositeFixture Attached, CompositeFixture Control) MetricAttachmentFixtures(
        int rootFlags,
        bool innerSelectsMetrics,
        bool deepSelectsAttached,
        bool rotateSibling,
        bool wordIndices,
        int origin)
    {
        const ushort xy = 3;
        const ushort metric = 0x0200;
        const ushort polygon = 1;
        const ushort curve = 2;
        const ushort root = 3;
        const ushort inner = 4;
        const ushort deep = 6;
        const short extent = 2_048;
        const int rootAnchorPoint = 11;
        const int innerAnchorPoint = 4;
        const int innerAttachedPoint = 3;
        const int deepAnchorPoint = 2;
        const int curveControlPoint = 1;
        const int firstX = -42;
        const int firstY = 79;
        const int innerX = 153;
        const int innerY = -79;
        const short rootMinimum = -250;
        const short innerMinimum = -175;
        CompositeBounds rootBounds = new(rootMinimum, -extent, extent, extent);
        CompositeBounds innerBounds = rootBounds with { MinimumX = innerMinimum };
        var indexFlags = wordIndices ? (ushort)1 : (ushort)0;
        short[] siblingMatrix = rotateSibling ? [0, 0x4000, -0x4000, 0] : [];
        CompositeComponent firstInner = new(xy, inner, firstX, firstY, []);
        CompositeComponent firstDeep = new(xy, deep, innerX, innerY, []);
        CompositeComponent firstPolygon = new(xy, polygon, firstX, firstY, []);
        CompositeComponent attachedCurve = new(indexFlags, curve, rootAnchorPoint, curveControlPoint, siblingMatrix);
        CompositeComponent attachedDeep = new(indexFlags, deep, innerAnchorPoint, innerAttachedPoint, []);
        CompositeComponent attachedDeepCurve = new(indexFlags, curve, deepAnchorPoint, curveControlPoint, []);
        var rootFirst = (rootFlags & 1) != 0 ? WithMetrics(firstInner) : firstInner;
        var rootSecond = (rootFlags & 0x02) != 0 ? WithMetrics(attachedCurve) : attachedCurve;

        // The root uses the last point from the second curve of its first child. The inner
        // glyph attaches two copies of the same composite using points from both curves.
        var attached = new Dictionary<int, CompositeGlyph>
        {
            [root] = new(rootBounds, [rootFirst, rootSecond]),
            [inner] = new(innerBounds, [firstDeep, innerSelectsMetrics ? WithMetrics(attachedDeep) : attachedDeep]),
            [deep] = new(rootBounds, [WithMetrics(firstPolygon), deepSelectsAttached ? WithMetrics(attachedDeepCurve) : attachedDeepCurve]),
        };
        var curvePlacement = MetricAttachmentCurvePlacement(rotateSibling);
        var control = new Dictionary<int, CompositeGlyph>
        {
            [root] = new(rootBounds, [firstInner, new(xy, curve, curvePlacement.X, curvePlacement.Y, siblingMatrix)]),
            [inner] = new(innerBounds, [firstDeep, new(xy, deep, 0x162, 0x1A6, [])]),
            [deep] = new(rootBounds, [firstPolygon, new(xy, curve, -0xF3, 0xB2, [])]),
        };
        var fixture = WithMetricAttachmentMetrics(attached, MetricAttachmentRootBearing);
        return (fixture, WithMetricAttachmentMetrics(control, checked((short)(rootMinimum - origin))));

        static CompositeComponent WithMetrics(CompositeComponent component)
            => component with { Flags = (ushort)(component.Flags | metric) };
    }

    /// <summary>Supplies the independently computed XY translation of the final curve.</summary>
    /// <param name="rotate">Whether the final curve is rotated before attachment.</param>
    /// <returns>The equivalent placement in design units.</returns>
    private static (int X, int Y) MetricAttachmentCurvePlacement(bool rotate)
    {
        const int curveX = 269;
        const int curveY = 178;
        const int rotatedCurveX = 1_021;
        const int rotatedCurveY = 428;
        return rotate ? (rotatedCurveX, rotatedCurveY) : (curveX, curveY);
    }

    /// <summary>Authors independent header minima and a bearing-only horizontal metrics tail.</summary>
    /// <param name="glyphs">The independently placed graph.</param>
    /// <param name="rootBearing">The bearing on the root glyph's own record.</param>
    /// <returns>The fixture with compressed metrics.</returns>
    private static CompositeFixture WithMetricAttachmentMetrics(Dictionary<int, CompositeGlyph> glyphs, short rootBearing)
    {
        const short innerBearing = 23;
        const short polygonBearing = 117;
        const short curveBearing = -20;
        const short polygonMinimum = 41;
        const short curveMinimum = -12;
        const ushort inheritedAdvance = 777;
        var bearings = new Dictionary<int, short>
        {
            [1] = polygonBearing,
            [0x02] = curveBearing,
            [0x03] = rootBearing,
            [0x04] = innerBearing,
        };
        return new(glyphs, Bearings: bearings)
        {
            Advances = new Dictionary<int, ushort> { [0] = inheritedAdvance },
            LeafHeaderMinimumX = polygonMinimum,
            CurveHeaderMinimumX = curveMinimum,
            LongHorizontalMetricCount = 1,
        };
    }
}
