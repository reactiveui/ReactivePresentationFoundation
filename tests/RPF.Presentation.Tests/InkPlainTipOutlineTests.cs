// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies the outline of a stroke whose tip is not turned by a transform, which follows the sides of the stroke instead of drawing a figure for every node, as the WPF ink engine does.
/// The number of figures is the number of closed paths of the flattened geometry.
/// </summary>
public sealed class InkPlainTipOutlineTests
{
    /// <summary>The length of the long stroke.</summary>
    private const double StrokeLength = 100;

    /// <summary>The middle of the long stroke.</summary>
    private const double MiddleX = 50;

    /// <summary>The width and height of the small tip.</summary>
    private const double SmallTip = 2;

    /// <summary>The width and height of the large tip.</summary>
    private const double LargeTip = 10;

    /// <summary>A distance from the outline of the stroke that lies inside the outline of a tip that reaches 1.</summary>
    private const double NearEdge = 0.5;

    /// <summary>A distance from the outline of the stroke that lies outside the outline of a tip that reaches 1.</summary>
    private const double FarEdge = 1.5;

    /// <summary>The X coordinate of the last point of the stroke whose nodes overlap.</summary>
    private const double LastX = 2;

    /// <summary>Half the width of the large tip.</summary>
    private const double HalfLargeTip = 5;

    /// <summary>The width of the stroke of 100 whose tip of 2 was scaled by 2 horizontally: it reaches 2 on each side.</summary>
    private const double ScaledWidth = 104;

    /// <summary>The distance between the points of the stroke whose nodes overlap.</summary>
    private const double CloseStep = 1;

    /// <summary>The end of the first segment of the stroke that turns back.</summary>
    private const double TurnX = 20;

    /// <summary>The end of the second segment of the stroke that turns back, which lies up and to the left of the turn.</summary>
    private const double TurnBackX = 5;

    /// <summary>The Y coordinate of the end of the second segment of the stroke that turns back.</summary>
    private const double TurnBackY = 15;

    /// <summary>The tolerance of the comparisons of coordinates.</summary>
    private const double Tolerance = 0.001;

    /// <summary>The area of the outline of the stroke of 100 with a square tip of 2: its length plus the tip by the width of the tip.</summary>
    private const double TwoNodeArea = 204;

    /// <summary>The factor of the horizontal scale of the tip.</summary>
    private const double TipScaleX = 2;

    /// <summary>The number of figures of a stroke with three overlapping nodes: the first node, the outline, and the last node.</summary>
    private const int ThreeFigures = 3;

    /// <summary>The number of figures of a stroke that turns back: the outline of each segment.</summary>
    private const int TwoFigures = 2;

    /// <summary>
    /// A stroke of two nodes with a square tip is one outline that follows both sides, which is the rectangle from the left of the first tip to the right of the last.
    /// The tips do not overlap, so the nodes are joined by the quad between them and the whole stroke is one figure of 102 by 2, which is an area of 204.
    /// The outline that draws every node as its own figure would be three figures.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SquareTipOfTwoNodesIsOneRectangle()
    {
        var stroke = CreateStroke(StylusTip.Rectangle, SmallTip, [new(0, 0), new(StrokeLength, 0)]);
        var geometry = stroke.GetGeometry();

        await Assert.That(geometry.GetFlattenedPathGeometry().Figures.Count).IsEqualTo(1);
        await Assert.That(geometry.Bounds.Left).IsEqualTo(-1).Within(Tolerance);
        await Assert.That(geometry.Bounds.Width).IsEqualTo(StrokeLength + SmallTip).Within(Tolerance);
        await Assert.That(geometry.Bounds.Height).IsEqualTo(SmallTip).Within(Tolerance);
        await Assert.That(geometry.GetArea()).IsEqualTo(TwoNodeArea).Within(Tolerance);
    }

    /// <summary>A stroke of two nodes with a round tip is one outline of two arcs and two lines, which covers the middle and both ends and not the space beside it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RoundTipOfTwoNodesIsOneOutline()
    {
        var stroke = CreateStroke(StylusTip.Ellipse, SmallTip, [new(0, 0), new(StrokeLength, 0)]);
        var geometry = stroke.GetGeometry();

        await Assert.That(geometry.GetFlattenedPathGeometry().Figures.Count).IsEqualTo(1);
        await Assert.That(geometry.FillContains(new Point(MiddleX, 0))).IsTrue();
        await Assert.That(geometry.FillContains(new Point(-NearEdge, 0))).IsTrue();
        await Assert.That(geometry.FillContains(new Point(StrokeLength + NearEdge, 0))).IsTrue();
        await Assert.That(geometry.FillContains(new Point(MiddleX, FarEdge))).IsFalse();
        await Assert.That(geometry.FillContains(new Point(-FarEdge, 0))).IsFalse();
    }

    /// <summary>
    /// Three nodes that overlap are one outline between the first and the last node, and the first and the last node are drawn as whole figures, which are three figures.
    /// The tip is 10 and the points are 1 apart, so the first and the last node overlap each other and the outline starts and ends in a whole node.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OverlappingNodesAreDrawnAsAnOutlineBetweenTwoWholeNodes()
    {
        var stroke = CreateStroke(StylusTip.Rectangle, LargeTip, [new(0, 0), new(CloseStep, 0), new(LastX, 0)]);
        var geometry = stroke.GetGeometry();

        await Assert.That(geometry.GetFlattenedPathGeometry().Figures.Count).IsEqualTo(ThreeFigures);
        await Assert.That(geometry.Bounds.Left).IsEqualTo(-HalfLargeTip).Within(Tolerance);
        await Assert.That(geometry.Bounds.Width).IsEqualTo(LargeTip + LastX).Within(Tolerance);
        await Assert.That(geometry.FillContains(new Point(CloseStep, 0))).IsTrue();
        await Assert.That(geometry.FillContains(new Point(LastX + HalfLargeTip + NearEdge, 0))).IsFalse();
    }

    /// <summary>
    /// A stroke that turns by more than 90 degrees ends the outline at the turn and starts another, which are two figures, and its bounds are the union of the tips.
    /// The second segment runs from (20, 0) to (5, 15), which is a turn of 135 degrees.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SharpTurnEndsTheOutline()
    {
        var stroke = CreateStroke(StylusTip.Rectangle, SmallTip, [new(0, 0), new(TurnX, 0), new(TurnBackX, TurnBackY)]);
        var geometry = stroke.GetGeometry();

        await Assert.That(geometry.GetFlattenedPathGeometry().Figures.Count).IsEqualTo(TwoFigures);
        await Assert.That(geometry.Bounds.Left).IsEqualTo(-1).Within(Tolerance);
        await Assert.That(geometry.Bounds.Right).IsEqualTo(TurnX + 1).Within(Tolerance);
        await Assert.That(geometry.Bounds.Bottom).IsEqualTo(TurnBackY + 1).Within(Tolerance);
    }

    /// <summary>
    /// A tip that is only scaled keeps the plain outline, so the scaled square tip is again one rectangle.
    /// A horizontal scale of 2 makes the tip 4 by 2, so the rectangle runs from -2 to 102.
    /// Only a tip that is turned or sheared is drawn from the contours of its nodes.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScaledTipKeepsThePlainOutline()
    {
        var stroke = CreateStroke(StylusTip.Rectangle, SmallTip, [new(0, 0), new(StrokeLength, 0)]);
        stroke.DrawingAttributes.StylusTipTransform = new(TipScaleX, 0, 0, 1, 0, 0);
        var geometry = stroke.GetGeometry();

        await Assert.That(geometry.GetFlattenedPathGeometry().Figures.Count).IsEqualTo(1);
        await Assert.That(geometry.Bounds.Left).IsEqualTo(-TipScaleX).Within(Tolerance);
        await Assert.That(geometry.Bounds.Width).IsEqualTo(ScaledWidth).Within(Tolerance);
    }

    /// <summary>A stroke of one point is the whole tip as one figure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SinglePointIsOneFigure()
    {
        var stroke = CreateStroke(StylusTip.Rectangle, SmallTip, [new(MiddleX, 0)]);
        var geometry = stroke.GetGeometry();

        await Assert.That(geometry.GetFlattenedPathGeometry().Figures.Count).IsEqualTo(1);
        await Assert.That(geometry.Bounds.Width).IsEqualTo(SmallTip).Within(Tolerance);
        await Assert.That(geometry.Bounds.Height).IsEqualTo(SmallTip).Within(Tolerance);
    }

    /// <summary>Creates a stroke without pressure and with a tip of one size.</summary>
    /// <param name="tip">The shape of the tip.</param>
    /// <param name="size">The width and height of the tip.</param>
    /// <param name="points">The points of the stroke.</param>
    /// <returns>The stroke.</returns>
    private static Stroke CreateStroke(StylusTip tip, double size, Point[] points)
    {
        var attributes = new DrawingAttributes { StylusTip = tip, Width = size, Height = size, IgnorePressure = true };
        return new(new StylusPointCollection(points), attributes);
    }
}
