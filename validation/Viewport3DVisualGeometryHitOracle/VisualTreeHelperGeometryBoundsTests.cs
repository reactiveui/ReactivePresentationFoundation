// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks how retained drawing bounds gate geometry hit-test traversal.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class VisualTreeHelperGeometryBoundsTests
{
    /// <summary>Empty or disjoint drawing bounds prune a visual before its filter is called.</summary>
    /// <param name="hasInk">Whether the drawing retains a rectangle.</param>
    /// <param name="queryX">The query's x coordinate.</param>
    /// <param name="expectedCount">The expected number of filter calls and hits.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, 1, 0)]
    [Arguments(true, 20, 0)]
    [Arguments(true, 1, 1)]
    public async Task GeometryTraversalPrunesEmptyAndDisjointDrawing(bool hasInk, int queryX, int expectedCount)
    {
        var visual = new DrawingVisual();
        if (hasInk)
        {
            DrawRectangle(visual);
        }

        var (filtered, hits) = Query(visual, new RectangleGeometry(new Rect(queryX, 1, 1, 1)));
        await Assert.That(filtered.Count).IsEqualTo(expectedCount);
        await Assert.That(hits.Count).IsEqualTo(expectedCount);
    }

    /// <summary>A custom hit override is constrained by retained subtree bounds before it is called.</summary>
    /// <param name="hasInk">Whether the override visual retains a rectangle.</param>
    /// <param name="queryX">The query's x coordinate.</param>
    /// <param name="expectedCount">The expected number of filter calls, override calls and hits.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, 1, 0)]
    [Arguments(true, 20, 0)]
    [Arguments(true, 1, 1)]
    public async Task GeometryTraversalPrunesBeforeCustomOverride(bool hasInk, int queryX, int expectedCount)
    {
        var visual = new OverrideDrawingVisual();
        if (hasInk)
        {
            DrawRectangle(visual);
        }

        var (filtered, hits) = Query(visual, new RectangleGeometry(new Rect(queryX, 1, 1, 1)));
        await Assert.That(filtered.Count).IsEqualTo(expectedCount);
        await Assert.That(visual.Calls).IsEqualTo(expectedCount);
        await Assert.That(hits.Count).IsEqualTo(expectedCount);
    }

    /// <summary>Point testing also checks retained bounds before dispatching a custom override.</summary>
    /// <param name="hasInk">Whether the override visual retains a rectangle.</param>
    /// <param name="queryX">The query's x coordinate.</param>
    /// <param name="expectedCount">The expected number of filter calls, override calls and hits.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, 1, 0)]
    [Arguments(true, 20, 0)]
    [Arguments(true, 1, 1)]
    public async Task PointTraversalPrunesBeforeCustomOverride(bool hasInk, int queryX, int expectedCount)
    {
        var visual = new OverrideDrawingVisual();
        if (hasInk)
        {
            DrawRectangle(visual);
        }

        var filters = new List<DependencyObject>();
        var hits = new List<HitTestResult>();
        VisualTreeHelper.HitTest(
            visual,
            node =>
            {
                filters.Add(node);
                return HitTestFilterBehavior.Continue;
            },
            hit =>
            {
                hits.Add(hit);
                return HitTestResultBehavior.Continue;
            },
            new PointHitTestParameters(new Point(queryX, 1)));
        await Assert.That(filters.Count).IsEqualTo(expectedCount);
        await Assert.That(visual.PointCalls).IsEqualTo(expectedCount);
        await Assert.That(hits.Count).IsEqualTo(expectedCount);
    }

    /// <summary>Traversal uses query bounding boxes before dispatching custom hit testing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GeometryTraversalUsesQueryBoundsRatherThanQueryFill()
    {
        const int Left = -10;
        const int Right = 20;
        var visual = new OverrideDrawingVisual();
        DrawRectangle(visual);
        var query = new GeometryGroup
        {
            Children = new GeometryCollection
            {
                new RectangleGeometry(new Rect(Left, 1, 1, 1)),
                new RectangleGeometry(new Rect(Right, 1, 1, 1)),
            },
        };

        var (filtered, hits) = Query(visual, query);
        await Assert.That(filtered.Count).IsEqualTo(1);
        await Assert.That(visual.Calls).IsEqualTo(1);
        await Assert.That(hits.Count).IsEqualTo(1);
    }

    /// <summary>Empty drawing and container subtrees are filtered out for point and geometry queries.</summary>
    /// <param name="drawing">Whether the empty visual is a drawing visual.</param>
    /// <param name="geometry">Whether the query is geometry rather than a point.</param>
    /// <param name="nested">Whether to add an empty container and drawing below the root.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(false, true, false)]
    [Arguments(true, false, false)]
    [Arguments(true, true, false)]
    [Arguments(false, false, true)]
    [Arguments(false, true, true)]
    [Arguments(true, false, true)]
    [Arguments(true, true, true)]
    public async Task EmptySubtreeSkipsFilter(bool drawing, bool geometry, bool nested)
    {
        ContainerVisual root = drawing ? new DrawingVisual() : new ContainerVisual();
        if (nested)
        {
            var child = new ContainerVisual();
            _ = child.Children.Add(new DrawingVisual());
            _ = root.Children.Add(child);
        }

        var filters = new List<DependencyObject>();
        var hits = new List<HitTestResult>();
        VisualTreeHelper.HitTest(
            root,
            node =>
            {
                filters.Add(node);
                return HitTestFilterBehavior.Continue;
            },
            hit =>
            {
                hits.Add(hit);
                return HitTestResultBehavior.Continue;
            },
            MakeParameters(geometry));

        await Assert.That(filters.Count).IsEqualTo(0);
        await Assert.That(hits.Count).IsEqualTo(0);
    }

    /// <summary>Records traversal after a result callback adds ink to a later sibling.</summary>
    /// <param name="geometry">Whether the query is geometry rather than a point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LaterSiblingInkAddedDuringResultCallbackUsesPrecomputedBounds(bool geometry)
    {
        const int ExpectedFilters = 2;
        const int FreshFilters = 3;
        const int FreshHits = 2;
        var root = new ContainerVisual();
        var later = new DrawingVisual();
        var foreground = new DrawingVisual();
        DrawRectangle(foreground);
        _ = root.Children.Add(later);
        _ = root.Children.Add(foreground);
        var filters = new List<DependencyObject>();
        var hits = new List<HitTestResult>();
        VisualTreeHelper.HitTest(
            root,
            node =>
            {
                filters.Add(node);
                return HitTestFilterBehavior.Continue;
            },
            hit =>
            {
                hits.Add(hit);
                DrawRectangle(later);
                return HitTestResultBehavior.Continue;
            },
            MakeParameters(geometry));

        await Assert.That(filters.Count).IsEqualTo(ExpectedFilters);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(filters[1]).IsSameReferenceAs(foreground);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(foreground);

        filters.Clear();
        hits.Clear();
        VisualTreeHelper.HitTest(
            root,
            node =>
            {
                filters.Add(node);
                return HitTestFilterBehavior.Continue;
            },
            hit =>
            {
                hits.Add(hit);
                return HitTestResultBehavior.Continue;
            },
            MakeParameters(geometry));

        await Assert.That(filters.Count).IsEqualTo(FreshFilters);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(filters[1]).IsSameReferenceAs(foreground);
        await Assert.That(filters[2]).IsSameReferenceAs(later);
        await Assert.That(hits.Count).IsEqualTo(FreshHits);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(foreground);
        await Assert.That(hits[1].VisualHit).IsSameReferenceAs(later);
    }

    /// <summary>Creates an intersecting point or geometry query.</summary>
    /// <param name="geometry">Whether to use a geometry query.</param>
    /// <returns>The hit-test parameters.</returns>
    private static HitTestParameters MakeParameters(bool geometry) => geometry
        ? new GeometryHitTestParameters(new RectangleGeometry(new Rect(1, 1, 1, 1)))
        : new PointHitTestParameters(new Point(1, 1));

    /// <summary>Draws retained local content.</summary>
    /// <param name="visual">The visual to populate.</param>
    private static void DrawRectangle(DrawingVisual visual)
    {
        const int Extent = 10;
        using var drawing = visual.RenderOpen();
        drawing.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
    }

    /// <summary>Records geometry traversal callbacks.</summary>
    /// <param name="visual">The root visual.</param>
    /// <param name="geometry">The root-local query.</param>
    /// <returns>Filter and result callbacks in traversal order.</returns>
    private static (List<DependencyObject> Filtered, List<HitTestResult> Hits) Query(Visual visual, Geometry geometry)
    {
        var filtered = new List<DependencyObject>();
        var hits = new List<HitTestResult>();
        VisualTreeHelper.HitTest(
            visual,
            candidate =>
            {
                filtered.Add(candidate);
                return HitTestFilterBehavior.Continue;
            },
            hit =>
            {
                hits.Add(hit);
                return HitTestResultBehavior.Continue;
            },
            new GeometryHitTestParameters(geometry));
        return (filtered, hits);
    }

    /// <summary>Returns a hit regardless of the query to expose pre-dispatch pruning.</summary>
    private sealed class OverrideDrawingVisual : DrawingVisual
    {
        /// <summary>Gets the override call count.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets the point override call count.</summary>
        internal int PointCalls { get; private set; }

        /// <inheritdoc/>
        protected override HitTestResult HitTestCore(PointHitTestParameters hitTestParameters)
        {
            PointCalls++;
            return new PointHitTestResult(this, hitTestParameters.HitPoint);
        }

        /// <inheritdoc/>
        protected override GeometryHitTestResult HitTestCore(GeometryHitTestParameters hitTestParameters)
        {
            Calls++;
            return new(this, IntersectionDetail.Intersects);
        }
    }
}
