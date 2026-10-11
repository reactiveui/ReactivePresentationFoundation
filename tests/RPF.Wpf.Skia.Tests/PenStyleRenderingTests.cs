// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies the renderer draws the caps, joins and dashes of a pen, which is what stroke hit testing assumes.</summary>
public sealed class PenStyleRenderingTests
{
    /// <summary>The test raster extent.</summary>
    private const int Extent = 100;

    /// <summary>The thickness of the test pens.</summary>
    private const double Thickness = 10;

    /// <summary>The row of the horizontal test lines.</summary>
    private const int Row = 50;

    /// <summary>The first x coordinate of the horizontal test lines.</summary>
    private const double LineStart = 30;

    /// <summary>The last x coordinate of the horizontal test lines.</summary>
    private const double LineEnd = 70;

    /// <summary>A column in the first dash of the dashed line.</summary>
    private const int FirstDash = 35;

    /// <summary>A column in the gap of the dashed line.</summary>
    private const int Gap = 45;

    /// <summary>A column in the second dash of the dashed line.</summary>
    private const int SecondDash = 55;

    /// <summary>The length of a dash or a gap in units of the thickness.</summary>
    private const double DashUnits = 1;

    /// <summary>A column inside the start cap and outside the line.</summary>
    private const int InsideCap = 27;

    /// <summary>A column of the outer corner of the test polyline.</summary>
    private const int Corner = 74;

    /// <summary>Verifies a dash array leaves gaps in the stroke.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DashesLeaveGaps()
    {
        var pen = new Pen(Brushes.Blue, Thickness) { DashStyle = new([DashUnits, DashUnits], 0), DashCap = PenLineCap.Flat };
        using var bitmap = Render(new LineGeometry(new(LineStart, Row), new(LineEnd, Row)), pen);

        await Assert.That(bitmap.GetPixel(FirstDash, Row)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(Gap, Row)).IsEqualTo(SKColors.White);
        await Assert.That(bitmap.GetPixel(SecondDash, Row)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Verifies a round cap extends the line beyond its end.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RoundCapExtendsTheLine()
    {
        var flat = new Pen(Brushes.Blue, Thickness);
        var round = new Pen(Brushes.Blue, Thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        using var flatBitmap = Render(new LineGeometry(new(LineStart, Row), new(LineEnd, Row)), flat);
        using var roundBitmap = Render(new LineGeometry(new(LineStart, Row), new(LineEnd, Row)), round);

        await Assert.That(flatBitmap.GetPixel(InsideCap, Row)).IsEqualTo(SKColors.White);
        await Assert.That(roundBitmap.GetPixel(InsideCap, Row)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Verifies a bevel join cuts the outer corner that a miter join reaches.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BevelJoinCutsTheCorner()
    {
        var miter = new Pen(Brushes.Blue, Thickness) { LineJoin = PenLineJoin.Miter };
        var bevel = new Pen(Brushes.Blue, Thickness) { LineJoin = PenLineJoin.Bevel };
        var corner = Geometry.Parse("M20,70 L70,70 L70,20");
        using var miterBitmap = Render(corner, miter);
        using var bevelBitmap = Render(corner, bevel);

        await Assert.That(miterBitmap.GetPixel(Corner, Corner)).IsEqualTo(SKColors.Blue);
        await Assert.That(bevelBitmap.GetPixel(Corner, Corner)).IsEqualTo(SKColors.White);
    }

    /// <summary>Draws a geometry stroked with a pen on white.</summary>
    /// <param name="geometry">The geometry.</param>
    /// <param name="pen">The pen.</param>
    /// <returns>The bitmap.</returns>
    private static SKBitmap Render(Geometry geometry, Pen pen)
    {
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawGeometry(null, pen, geometry);
        }

        var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(visual, canvas);
        return bitmap;
    }
}
