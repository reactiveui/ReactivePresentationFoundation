// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Tests that stroke hit testing and widening follow the caps, joins, miter limit and dashes of the pen.</summary>
public sealed class StrokeWideningTests
{
    /// <summary>The thickness of the test pens.</summary>
    private const double Thickness = 4;

    /// <summary>The length of the test line.</summary>
    private const double Length = 10;

    /// <summary>The half thickness of the test pens.</summary>
    private const double Radius = 2;

    /// <summary>The length of the long test line that is dashed.</summary>
    private const double LongLength = 20;

    /// <summary>The length of a dash or a gap in units of the thickness.</summary>
    private const double DashUnits = 2;

    /// <summary>The thickness of the dashed test pens.</summary>
    private const double DashThickness = 2;

    /// <summary>A distance that is just inside the half thickness.</summary>
    private const double AlmostRadius = 1.9;

    /// <summary>A distance from the end of the line that lies within the cap.</summary>
    private const double WithinCap = 1;

    /// <summary>A distance from the corner on the diagonal that lies inside a round join and outside a bevel.</summary>
    private const double OnTheArc = 1.4;

    /// <summary>A distance from the end of the line at which a triangle cap is nearly as wide as the line is thick.</summary>
    private const double Narrow = 0.9;

    /// <summary>A distance from the end of the line at which a triangle cap is narrower than this.</summary>
    private const double TooWide = 1.1;

    /// <summary>A distance that just passes the end of a triangle cap.</summary>
    private const double PastTheTip = 0.1;

    /// <summary>The tolerance of the render bounds.</summary>
    private const double BoundsTolerance = 0.05;

    /// <summary>A position in the first dash of the dashed line.</summary>
    private const double FirstDash = 2;

    /// <summary>A position in the first gap of the dashed line.</summary>
    private const double FirstGap = 6;

    /// <summary>A position in the second dash of the dashed line.</summary>
    private const double SecondDash = 10;

    /// <summary>A position in the second gap of the dashed line.</summary>
    private const double SecondGap = 14;

    /// <summary>A position in the third dash of the dashed line.</summary>
    private const double ThirdDash = 18;

    /// <summary>The length of a short dash in units of the thickness.</summary>
    private const double ShortDash = 1;

    /// <summary>The length of a long gap in units of the thickness.</summary>
    private const double LongGap = 3;

    /// <summary>A position just behind the end of a short dash, within its round cap.</summary>
    private const double BehindShortDash = DashThickness + 0.5;

    /// <summary>The thickness of the thick test pen.</summary>
    private const double ThickThickness = 10;

    /// <summary>The row of the thick test line.</summary>
    private const double ThickRow = 50;

    /// <summary>The start of the thick test line.</summary>
    private const double ThickStart = 30;

    /// <summary>The end of the thick test line.</summary>
    private const double ThickEnd = 70;

    /// <summary>A position in the first dash of the thick test line.</summary>
    private const double ThickDashPoint = 35;

    /// <summary>A position in the first gap of the thick test line.</summary>
    private const double ThickGapPoint = 45;

    /// <summary>The number of dashes of the thick test line.</summary>
    private const int ThickDashCount = 2;

    /// <summary>The low miter limit that cuts the miter of a right angle.</summary>
    private const double LowLimit = 1.2;

    /// <summary>The high miter limit that keeps the miter of a right angle.</summary>
    private const double HighLimit = 2;

    /// <summary>Verifies a flat cap stops at the end of the line, a square cap extends it by half the thickness.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SquareCapExtendsTheLineAndFlatCapDoesNot()
    {
        var line = new LineGeometry(new(0, 0), new(Length, 0));
        var flat = new Pen(Brushes.Black, Thickness);
        var square = new Pen(Brushes.Black, Thickness) { StartLineCap = PenLineCap.Square, EndLineCap = PenLineCap.Square };

        await Assert.That(line.StrokeContains(flat, new(-WithinCap, 0))).IsFalse();
        await Assert.That(line.StrokeContains(flat, new(Length + WithinCap, 0))).IsFalse();
        await Assert.That(line.StrokeContains(square, new(-AlmostRadius, AlmostRadius))).IsTrue();
        await Assert.That(line.StrokeContains(square, new(Length + AlmostRadius, -AlmostRadius))).IsTrue();
        await Assert.That(line.StrokeContains(square, new(-Radius - WithinCap, 0))).IsFalse();
    }

    /// <summary>Verifies a round cap is a half disc.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RoundCapIsAHalfDisc()
    {
        var line = new LineGeometry(new(0, 0), new(Length, 0));
        var round = new Pen(Brushes.Black, Thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };

        await Assert.That(line.StrokeContains(round, new(-WithinCap, 0))).IsTrue();
        await Assert.That(line.StrokeContains(round, new(-AlmostRadius, AlmostRadius))).IsFalse();
        await Assert.That(line.StrokeContains(round, new(Length + WithinCap, WithinCap))).IsTrue();
        await Assert.That(line.StrokeContains(round, new(Length + AlmostRadius, -AlmostRadius))).IsFalse();
    }

    /// <summary>Verifies a triangle cap narrows to a point at half the thickness from the end.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TriangleCapNarrowsToAPoint()
    {
        var line = new LineGeometry(new(0, 0), new(Length, 0));
        var triangle = new Pen(Brushes.Black, Thickness) { StartLineCap = PenLineCap.Triangle, EndLineCap = PenLineCap.Triangle };

        await Assert.That(line.StrokeContains(triangle, new(-WithinCap, Narrow))).IsTrue();
        await Assert.That(line.StrokeContains(triangle, new(-WithinCap, TooWide))).IsFalse();
        await Assert.That(line.StrokeContains(triangle, new(-Radius - PastTheTip, 0))).IsFalse();
    }

    /// <summary>Verifies the start and the end of a line take their own caps.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StartAndEndCapsAreIndependent()
    {
        var line = new LineGeometry(new(0, 0), new(Length, 0));
        var pen = new Pen(Brushes.Black, Thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Flat };

        await Assert.That(line.StrokeContains(pen, new(-WithinCap, 0))).IsTrue();
        await Assert.That(line.StrokeContains(pen, new(Length + WithinCap, 0))).IsFalse();
    }

    /// <summary>Verifies a round cap grows the render bounds of the stroke.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CapsGrowTheRenderBounds()
    {
        var line = new LineGeometry(new(0, 0), new(Length, 0));
        var flat = new Pen(Brushes.Black, Thickness);
        var square = new Pen(Brushes.Black, Thickness) { StartLineCap = PenLineCap.Square, EndLineCap = PenLineCap.Square };

        var flatBounds = line.GetRenderBounds(flat);
        var squareBounds = line.GetRenderBounds(square);

        await Assert.That(flatBounds.Width).IsEqualTo(Length).Within(BoundsTolerance);
        await Assert.That(squareBounds.X).IsEqualTo(-Radius).Within(BoundsTolerance);
        await Assert.That(squareBounds.Width).IsEqualTo(Length + Thickness).Within(BoundsTolerance);
    }

    /// <summary>Verifies the join of a corner: miter reaches the outer corner, bevel cuts it, round is an arc.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JoinsShapeTheOuterCorner()
    {
        var corner = Geometry.Parse("M0,0 L10,0 L10,10");
        var miter = new Pen(Brushes.Black, Thickness) { LineJoin = PenLineJoin.Miter };
        var bevel = new Pen(Brushes.Black, Thickness) { LineJoin = PenLineJoin.Bevel };
        var round = new Pen(Brushes.Black, Thickness) { LineJoin = PenLineJoin.Round };
        Point outerCorner = new(Length + AlmostRadius, -AlmostRadius);
        Point nearArc = new(Length + OnTheArc, -OnTheArc);
        Point insideBevel = new(Length + WithinCap, -Narrow);

        await Assert.That(corner.StrokeContains(miter, outerCorner)).IsTrue();
        await Assert.That(corner.StrokeContains(bevel, outerCorner)).IsFalse();
        await Assert.That(corner.StrokeContains(round, outerCorner)).IsFalse();
        await Assert.That(corner.StrokeContains(round, nearArc)).IsTrue();
        await Assert.That(corner.StrokeContains(bevel, nearArc)).IsFalse();
        await Assert.That(corner.StrokeContains(bevel, insideBevel)).IsTrue();
    }

    /// <summary>Verifies a miter that is longer than the miter limit is cut off like a bevel.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MiterLimitCutsLongMiters()
    {
        var corner = Geometry.Parse("M0,0 L10,0 L10,10");
        var cut = new Pen(Brushes.Black, Thickness) { LineJoin = PenLineJoin.Miter, MiterLimit = LowLimit };
        var kept = new Pen(Brushes.Black, Thickness) { LineJoin = PenLineJoin.Miter, MiterLimit = HighLimit };
        Point outerCorner = new(Length + AlmostRadius, -AlmostRadius);

        await Assert.That(corner.StrokeContains(cut, outerCorner)).IsFalse();
        await Assert.That(corner.StrokeContains(kept, outerCorner)).IsTrue();
    }

    /// <summary>Verifies a dash array leaves gaps in the stroke, in units of the thickness.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DashesLeaveGaps()
    {
        var line = new LineGeometry(new(0, 0), new(LongLength, 0));
        var pen = new Pen(Brushes.Black, DashThickness) { DashStyle = new([DashUnits, DashUnits], 0) };

        await Assert.That(line.StrokeContains(pen, new(FirstDash, 0))).IsTrue();
        await Assert.That(line.StrokeContains(pen, new(FirstGap, 0))).IsFalse();
        await Assert.That(line.StrokeContains(pen, new(SecondDash, 0))).IsTrue();
        await Assert.That(line.StrokeContains(pen, new(SecondGap, 0))).IsFalse();
        await Assert.That(line.StrokeContains(pen, new(ThirdDash, 0))).IsTrue();
    }

    /// <summary>Verifies the offset of the dash style moves the pattern along the line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DashOffsetShiftsThePattern()
    {
        var line = new LineGeometry(new(0, 0), new(LongLength, 0));
        var pen = new Pen(Brushes.Black, DashThickness) { DashStyle = new([DashUnits, DashUnits], DashUnits) };

        await Assert.That(line.StrokeContains(pen, new(FirstDash, 0))).IsFalse();
        await Assert.That(line.StrokeContains(pen, new(FirstGap, 0))).IsTrue();
        await Assert.That(line.StrokeContains(pen, new(SecondDash, 0))).IsFalse();
    }

    /// <summary>Verifies the dash cap shapes the ends of each dash.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DashCapShapesTheEndsOfEachDash()
    {
        var line = new LineGeometry(new(0, 0), new(LongLength, 0));
        var flat = new Pen(Brushes.Black, DashThickness) { DashStyle = new([ShortDash, LongGap], 0), DashCap = PenLineCap.Flat };
        var round = new Pen(Brushes.Black, DashThickness) { DashStyle = new([ShortDash, LongGap], 0), DashCap = PenLineCap.Round };

        await Assert.That(line.StrokeContains(flat, new(BehindShortDash, 0))).IsFalse();
        await Assert.That(line.StrokeContains(round, new(BehindShortDash, 0))).IsTrue();
    }

    /// <summary>Verifies the dashes of a thick pen are in units of its thickness, and each dash is a figure of the widened geometry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DashesOfAThickPenAreSeparateFigures()
    {
        var line = new LineGeometry(new(ThickStart, ThickRow), new(ThickEnd, ThickRow));
        var pen = new Pen(Brushes.Black, ThickThickness) { DashStyle = new([1, 1], 0), DashCap = PenLineCap.Flat };

        var widened = line.GetWidenedPathGeometry(pen);

        await Assert.That(widened.Figures.Count).IsEqualTo(ThickDashCount);
        await Assert.That(line.StrokeContains(pen, new(ThickDashPoint, ThickRow))).IsTrue();
        await Assert.That(line.StrokeContains(pen, new(ThickGapPoint, ThickRow))).IsFalse();
    }

    /// <summary>Verifies an empty dash array is a solid stroke.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SolidDashStyleKeepsTheStrokeWhole()
    {
        var line = new LineGeometry(new(0, 0), new(LongLength, 0));
        var pen = new Pen(Brushes.Black, DashThickness) { DashStyle = DashStyles.Solid };

        await Assert.That(line.StrokeContains(pen, new(FirstGap, 0))).IsTrue();
    }

    /// <summary>Verifies the dashes of a closed figure run round the figure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClosedFiguresAreDashedAroundTheirOutline()
    {
        var square = new RectangleGeometry(new(0, 0, Length, Length));
        var pen = new Pen(Brushes.Black, DashThickness) { DashStyle = new([DashUnits, DashUnits], 0) };

        await Assert.That(square.StrokeContains(pen, new(FirstDash, 0))).IsTrue();
        await Assert.That(square.StrokeContains(pen, new(FirstGap, 0))).IsFalse();
    }
}
