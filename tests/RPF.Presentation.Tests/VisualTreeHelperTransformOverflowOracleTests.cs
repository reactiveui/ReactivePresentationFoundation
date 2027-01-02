// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if NATIVE_WPF
namespace RPF.Presentation.Tests;

/// <summary>Checks WPF filtering when finite transform arithmetic overflows.</summary>
[TUnit.Core.Executors.STAThreadExecutor]
public sealed class VisualTreeHelperTransformOverflowOracleTests
{
    /// <summary>An overflowing transformed child does not expand finite root ink to these queries.</summary>
    /// <param name="geometry">Whether the query uses geometry.</param>
    /// <param name="outsideX">Whether the query is outside the horizontal rather than vertical extent.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task FiniteScaleOverflowOutsideRootBounds(bool geometry, bool outsideX)
    {
        const int Extent = 4;
        const int ChildX = 2;
        const int OutsideY = 10;
        const double Scale = 1e308;
        const double QueryExtent = 0.1;
        var root = CreateDrawing(new(0, 0, Extent, Extent));
        var child = CreateDrawing(new(ChildX, 0, Extent, Extent));
        var transform = new MatrixTransform(new Matrix(Scale, 0, 0, 1, 0, 0));
        transform.Freeze();
        child.Transform = transform;
        _ = root.Children.Add(child);
        Point point = outsideX ? new(-1, 1) : new(1, OutsideY);
        HitTestParameters parameters = geometry
            ? new GeometryHitTestParameters(new RectangleGeometry(new Rect(point.X, point.Y, QueryExtent, QueryExtent)))
            : new PointHitTestParameters(point);
        var filters = 0;
        VisualTreeHelper.HitTest(
            root,
            _ =>
            {
                filters++;
                return HitTestFilterBehavior.Stop;
            },
            static _ => HitTestResultBehavior.Continue,
            parameters);

        await Assert.That(filters).IsEqualTo(0);
    }

    /// <summary>Creates one retained filled rectangle.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <returns>The visual.</returns>
    private static DrawingVisual CreateDrawing(Rect rect)
    {
        var visual = new DrawingVisual();
        using var context = visual.RenderOpen();
        context.DrawRectangle(Brushes.Red, null, rect);
        return visual;
    }
}
#endif
