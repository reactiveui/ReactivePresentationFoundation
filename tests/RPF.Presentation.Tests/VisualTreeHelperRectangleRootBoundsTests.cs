// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks root-local bounds for rectangular visual trees.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class VisualTreeHelperRectangleRootBoundsTests
{
    /// <summary>A query outside all retained ink never reaches the root filter.</summary>
    /// <param name="nested">Whether the rectangle is below an empty container.</param>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task MissSkipsRootFilter(bool nested, bool geometry)
    {
        const int MissCoordinate = 20;
        var drawing = CreateDrawing(Brushes.Red);
        ContainerVisual root = drawing;
        if (nested)
        {
            root = new();
            _ = root.Children.Add(drawing);
        }

        var (filters, hits) = Query(root, geometry, new(MissCoordinate, MissCoordinate));
        await Assert.That(filters.Count).IsEqualTo(0);
        await Assert.That(hits.Count).IsEqualTo(0);
    }

    /// <summary>The entry visual's offset is outside the root-local query space.</summary>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EntryOffsetDoesNotMoveRootLocalBounds(bool geometry)
    {
        const int OffsetX = 30;
        const int OffsetY = -20;
        var root = CreateDrawing(Brushes.Red);
        root.Offset = new(OffsetX, OffsetY);

        var (filters, hits) = Query(root, geometry, new(1, 1));
        await Assert.That(filters.Count).IsEqualTo(1);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(root);

        var (missFilters, missHits) = Query(root, geometry, new(OffsetX + 1, OffsetY + 1));
        await Assert.That(missFilters.Count).IsEqualTo(0);
        await Assert.That(missHits.Count).IsEqualTo(0);
    }

    /// <summary>Child offsets place descendant bounds into root-local coordinates.</summary>
    /// <param name="offsetX">The child's horizontal offset.</param>
    /// <param name="offsetY">The child's vertical offset.</param>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(20, 10, false)]
    [Arguments(20, 10, true)]
    [Arguments(-20, -10, false)]
    [Arguments(-20, -10, true)]
    public async Task DescendantOffsetMovesRootBounds(int offsetX, int offsetY, bool geometry)
    {
        const int ExpectedFilters = 2;
        var root = new ContainerVisual();
        var child = CreateDrawing(Brushes.Red);
        child.Offset = new(offsetX, offsetY);
        _ = root.Children.Add(child);

        var (filters, hits) = Query(root, geometry, new(offsetX + 1, offsetY + 1));
        await Assert.That(filters.Count).IsEqualTo(ExpectedFilters);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(filters[1]).IsSameReferenceAs(child);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(child);

        var (missFilters, missHits) = Query(root, geometry, new(1, 1));
        await Assert.That(missFilters.Count).IsEqualTo(0);
        await Assert.That(missHits.Count).IsEqualTo(0);
    }

    /// <summary>The root's rectangular union includes the gap between separate descendants.</summary>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GapBetweenChildrenStillReachesRootFilter(bool geometry)
    {
        const int RightOffset = 20;
        const int GapX = 10;
        var root = new ContainerVisual();
        var left = CreateDrawing(Brushes.Red);
        var right = CreateDrawing(Brushes.Blue);
        right.Offset = new(RightOffset, 0);
        _ = root.Children.Add(left);
        _ = root.Children.Add(right);

        var (filters, hits) = Query(root, geometry, new(GapX, 1), HitTestFilterBehavior.ContinueSkipChildren);
        await Assert.That(filters.Count).IsEqualTo(1);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(hits.Count).IsEqualTo(0);
    }

    /// <summary>Transparent rectangle ink still contributes to bounds and hit tests.</summary>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TransparentBrushStillContributes(bool geometry)
    {
        var root = CreateDrawing(Brushes.Transparent);
        var (filters, hits) = Query(root, geometry, new(1, 1));
        await Assert.That(filters.Count).IsEqualTo(1);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(root);
    }

    /// <summary>Touching a retained rectangle's edge reaches the filter.</summary>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EdgeContactReachesFilter(bool geometry)
    {
        const int EdgeX = 5;
        var root = CreateDrawing(Brushes.Red);
        var (filters, hits) = Query(root, geometry, new(EdgeX, 1), HitTestFilterBehavior.ContinueSkipSelfAndChildren);
        await Assert.That(filters.Count).IsEqualTo(1);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(hits.Count).IsEqualTo(0);
    }

    /// <summary>A clip, transform, or derived visual with matching ink remains reachable.</summary>
    /// <param name="kind">The unsupported root feature.</param>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(0, false)]
    [Arguments(0, true)]
    [Arguments(1, false)]
    [Arguments(1, true)]
    [Arguments(2, false)]
    [Arguments(2, true)]
    public async Task UnrecognizedRootFeaturesRemainReachable(int kind, bool geometry)
    {
        const int CustomKind = 2;
        const int Extent = 5;
        const int Scale = 2;
        var root = kind == CustomKind ? new CustomDrawingVisual() : new DrawingVisual();
        Draw(root, Brushes.Red);
        if (kind == 0)
        {
            root.Clip = new RectangleGeometry(new(0, 0, Extent, Extent));
        }
        else if (kind == 1)
        {
            root.Transform = new ScaleTransform(Scale, Scale);
        }

        var (filters, hits) = Query(root, geometry, new(1, 1));
        await Assert.That(filters.Count).IsEqualTo(1);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(root);
    }

    /// <summary>A transformed child can be hit outside its untransformed rectangle.</summary>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TransformedChildOutsideUntransformedBoundsRemainsReachable(bool geometry)
    {
        const int ExpectedFilters = 2;
        const int Scale = 2;
        const int QueryCoordinate = 7;
        var root = new ContainerVisual();
        var child = CreateDrawing(Brushes.Red);
        child.Transform = new ScaleTransform(Scale, Scale);
        _ = root.Children.Add(child);

        var (filters, hits) = Query(root, geometry, new(QueryCoordinate, QueryCoordinate));
        await Assert.That(filters.Count).IsEqualTo(ExpectedFilters);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(filters[1]).IsSameReferenceAs(child);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(child);
    }

    /// <summary>A pen-bearing command cannot be ignored when determining root bounds.</summary>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PenBearingRectangleOutsideSimpleInkRemainsReachable(bool geometry)
    {
        const int FarX = 20;
        const int Extent = 5;
        var root = new DrawingVisual();
        using (var context = root.RenderOpen())
        {
            context.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
            context.DrawRectangle(Brushes.Blue, new(Brushes.Blue, 1), new(FarX, 0, Extent, Extent));
        }

        var (filters, hits) = Query(root, geometry, new(FarX + 1, 1));
        await Assert.That(filters.Count).IsEqualTo(1);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(root);
    }

    /// <summary>Large offsets can round the root's bounding edge differently for point and geometry queries.</summary>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LargeOffsetEdgeUsesNativeBoundsComparison(bool geometry)
    {
        const double Offset = 1e16;
        const double LocalEdge = 2;
        const double QueryX = Offset + LocalEdge;
        const double QueryY = 0.25;
        const double QueryHeight = 0.5;
        const int ExpectedPointFilters = 2;
        var child = new DrawingVisual { Offset = new(Offset, 0) };
        using (var context = child.RenderOpen())
        {
            context.DrawRectangle(Brushes.Red, null, new(1, 0, 1, 1));
        }

        var root = new ContainerVisual();
        _ = root.Children.Add(child);
        List<DependencyObject> filters = [];
        List<HitTestResult> hits = [];
        HitTestParameters parameters = geometry
            ? new GeometryHitTestParameters(new RectangleGeometry(new Rect(QueryX, QueryY, LocalEdge, QueryHeight)))
            : new PointHitTestParameters(new Point(QueryX, QueryY));
        VisualTreeHelper.HitTest(
            root,
            visual =>
            {
                filters.Add(visual);
                return HitTestFilterBehavior.Continue;
            },
            hit =>
            {
                hits.Add(hit);
                return HitTestResultBehavior.Continue;
            },
            parameters);

        var (localFilters, localHits) = Query(child, geometry, new(LocalEdge, QueryY));
        await Assert.That(child.Offset.X + 1).IsEqualTo(Offset);
        await Assert.That(QueryX - child.Offset.X).IsEqualTo(LocalEdge);
        await Assert.That(localFilters.Count).IsEqualTo(1);
        await Assert.That(filters.Count).IsEqualTo(geometry ? 0 : ExpectedPointFilters);
        await Assert.That(hits.Count).IsEqualTo(geometry ? 0 : 1);
        if (geometry)
        {
            return;
        }

        await Assert.That(localHits.Count).IsEqualTo(1);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(filters[1]).IsSameReferenceAs(child);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(child);
    }

    /// <summary>Rectangle union rounding affects the far point edge of a single visual.</summary>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RectangleUnionRoundingPrunesRootAtFarEdge(bool geometry)
    {
        const double FirstX = 47487.5;
        const double FirstWidth = 96233.4;
        const double SecondX = -42432.4;
        const double SecondWidth = 13283.2;
        const double QueryX = 143720.9;
        const double QueryY = 0.25;
        var single = new DrawingVisual();
        var union = new DrawingVisual();
        using (var context = single.RenderOpen())
        {
            context.DrawRectangle(Brushes.Red, null, new(FirstX, 0, FirstWidth, 1));
        }

        using (var context = union.RenderOpen())
        {
            context.DrawRectangle(Brushes.Red, null, new(FirstX, 0, FirstWidth, 1));
            context.DrawRectangle(Brushes.Red, null, new(SecondX, 0, SecondWidth, 1));
        }

        var (unionFilters, unionHits) = Query(union, geometry, new(QueryX, QueryY));
        (List<DependencyObject> singleFilters, List<HitTestResult> singleHits) = geometry ? ([], []) : Query(single, false, new(QueryX, QueryY));
        await Assert.That(unionFilters.Count).IsEqualTo(0);
        await Assert.That(unionHits.Count).IsEqualTo(0);
        if (geometry)
        {
            return;
        }

        await Assert.That(singleFilters.Count).IsEqualTo(1);
        await Assert.That(singleHits.Count).IsEqualTo(1);
        await Assert.That(singleHits[0].VisualHit).IsSameReferenceAs(single);
    }

    /// <summary>Creates a visual with a filled rectangle.</summary>
    /// <param name="brush">The rectangle brush.</param>
    /// <returns>The populated visual.</returns>
    private static DrawingVisual CreateDrawing(Brush brush)
    {
        var visual = new DrawingVisual();
        Draw(visual, brush);
        return visual;
    }

    /// <summary>Publishes the rectangle into a visual.</summary>
    /// <param name="visual">The target visual.</param>
    /// <param name="brush">The fill brush.</param>
    private static void Draw(DrawingVisual visual, Brush brush)
    {
        const int Extent = 5;
        using var context = visual.RenderOpen();
        context.DrawRectangle(brush, null, new(0, 0, Extent, Extent));
    }

    /// <summary>Records hit-test callbacks for one root-local query.</summary>
    /// <param name="root">The query root.</param>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <param name="point">The query point or rectangle origin.</param>
    /// <param name="behavior">The decision returned by the filter.</param>
    /// <returns>The filtered visuals and results.</returns>
    private static (List<DependencyObject> Filters, List<HitTestResult> Hits) Query(
        Visual root,
        bool geometry,
        Point point,
        HitTestFilterBehavior behavior = HitTestFilterBehavior.Continue)
    {
        List<DependencyObject> filters = [];
        List<HitTestResult> hits = [];
        HitTestParameters parameters = geometry
            ? new GeometryHitTestParameters(new RectangleGeometry(new(point, new Size(1, 1))))
            : new PointHitTestParameters(point);
        VisualTreeHelper.HitTest(
            root,
            visual =>
            {
                filters.Add(visual);
                return behavior;
            },
            hit =>
            {
                hits.Add(hit);
                return HitTestResultBehavior.Continue;
            },
            parameters);
        return (filters, hits);
    }

    /// <summary>Proves derived visuals remain on the ordinary traversal path.</summary>
    private sealed class CustomDrawingVisual : DrawingVisual;
}
