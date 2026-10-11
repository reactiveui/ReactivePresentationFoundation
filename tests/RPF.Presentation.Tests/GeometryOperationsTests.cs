// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises managed geometry operations and retained drawing integration.</summary>
public sealed class GeometryOperationsTests
{
    /// <summary>Boolean operations preserve holes and distinct fill rules.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BooleanDifferencePreservesHole()
    {
        const double OuterSize = 10;
        const double InnerOffset = 2;
        const double InnerSize = 6;
        const double ExpectedArea = 64;
        const double CenterScale = 2;
        var outer = new RectangleGeometry(new(0, 0, OuterSize, OuterSize));
        var inner = new RectangleGeometry(new(InnerOffset, InnerOffset, InnerSize, InnerSize));
        var difference = Geometry.Combine(outer, inner, GeometryCombineMode.Exclude, null);
        await Assert.That(difference.GetArea()).IsEqualTo(ExpectedArea);
        await Assert.That(difference.FillContains(new Point(1, 1))).IsTrue();
        await Assert.That(difference.FillContains(new Point(OuterSize / CenterScale, OuterSize / CenterScale))).IsFalse();
        await Assert.That(outer.FillContainsWithDetail(inner)).IsEqualTo(IntersectionDetail.FullyContains);
    }

    /// <summary>Path hit testing uses contours rather than their bounding rectangles.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RetainedPathHitsRespectFillAndClipContours()
    {
        const double OutsideCoordinate = 9;
        var triangle = Geometry.Parse("M0,0 L10,0 L0,10 Z");
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawGeometry(Brushes.Red, null, triangle);
        }

        await Assert.That(VisualTreeHelper.HitTest(visual, new(1, 1))).IsNotNull();
        await Assert.That(VisualTreeHelper.HitTest(visual, new(OutsideCoordinate, OutsideCoordinate))).IsNull();
    }

    /// <summary>Retained line bounds follow changes to a mutable pen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RetainedLineFollowsPenChanges()
    {
        const double LineLength = 10;
        const double InitialThickness = 2;
        const double ChangedThickness = 4;
        var pen = new Pen(Brushes.Black, InitialThickness);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawGeometry(null, pen, new LineGeometry(default, new(LineLength, 0)));
        }

        await Assert.That(visual.ContentBounds.Height).IsEqualTo(InitialThickness);
        pen.Thickness = ChangedThickness;
        await Assert.That(visual.ContentBounds.Height).IsEqualTo(ChangedThickness);
    }
}
