// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks sideways glyph-run bounds against controlled native WPF observations.</summary>
public sealed class GlyphRunSidewaysGeometryContractTests
{
    /// <summary>The tolerance for float-rounded native coordinates.</summary>
    private const double Tolerance = 0.00002;

    /// <summary>A blank glyph advances the curved glyph, and vertical metrics change the sideways origins.</summary>
    /// <param name="verticalMetrics">Whether the face has explicit vertical metrics.</param>
    /// <param name="polygonX">The observed polygon start X.</param>
    /// <param name="curveX">The observed curve start X.</param>
    /// <param name="curveLeft">The observed curve bounds X.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 40.25, 53.5, 50.994998931884766)]
    [Arguments(true, 39D, -277.17999267578125, -279.68499755859375)]
    public async Task SidewaysPathsUseVerticalMetricsOffsetsAndRunAdvances(bool verticalMetrics, double polygonX, double curveX, double curveLeft)
    {
        const double firstAdvance = 9;
        const double blankAdvance = 7;
        const double lastAdvance = 2;
        const double originX = 31;
        const double originY = -17;
        const double size = 10;
        const double offsetX = 1.25;
        const double offsetY = 2.5;
        const double lastOffsetX = -1.5;
        const double lastOffsetY = -0.75;
        const ushort blank = 5;
        const ushort curveGlyph = 2;
        const int expectedChildren = 2;
        const double polygonWidth = 6;
        const double polygonHeight = 4;
        const double polygonTop = -21.700000762939453;
        const double curveTop = -17.760000228881836;
        const double curveHeight = 4.010000228881836;
        var bytes = verticalMetrics
            ? ControlledTrueTypeFont.CreateVerticalMetrics()
            : ControlledTrueTypeFont.Create(curve: new(Guid.NewGuid().ToString("N"), null, null));
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);
        var run = new GlyphRun(1);
        var init = (ISupportInitialize)run;
        init.BeginInit();
        run.GlyphTypeface = face;
        run.FontRenderingEmSize = size;
        run.GlyphIndices = [1, blank, curveGlyph];
        run.AdvanceWidths = [firstAdvance, blankAdvance, lastAdvance];
        run.GlyphOffsets = [new(offsetX, offsetY), default, new(lastOffsetX, lastOffsetY)];
        run.BaselineOrigin = new(originX, originY);
        run.IsSideways = true;
        init.EndInit();

        var group = await Assert.That(run.BuildGeometry()).IsTypeOf<GeometryGroup>();
        await Assert.That(group!.Children.Count).IsEqualTo(expectedChildren);
        await AssertBounds(group.Children[0].Bounds, polygonX - polygonWidth, polygonTop, polygonWidth, polygonHeight);
        await AssertBounds(group.Children[1].Bounds, curveLeft, curveTop, curveX - curveLeft, curveHeight);
    }

    /// <summary>Compares the coordinates of a float-rounded native point.</summary>
    /// <param name="actual">The observed point.</param>
    /// <param name="x">The expected horizontal coordinate.</param>
    /// <param name="y">The expected vertical coordinate.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertPoint(Point actual, double x, double y)
    {
        await Assert.That(Math.Abs(actual.X - x)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(actual.Y - y)).IsLessThan(Tolerance);
    }

    /// <summary>Compares a native geometry's float-rounded bounds.</summary>
    /// <param name="actual">The observed bounds.</param>
    /// <param name="x">The expected left edge.</param>
    /// <param name="y">The expected top edge.</param>
    /// <param name="width">The expected width.</param>
    /// <param name="height">The expected height.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertBounds(Rect actual, double x, double y, double width, double height)
    {
        await AssertPoint(actual.TopLeft, x, y);
        await Assert.That(Math.Abs(actual.Width - width)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(actual.Height - height)).IsLessThan(Tolerance);
    }
}
