// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks rectangle bounds used to filter hit-test traversal.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class VisualTreeHelperRectangleBoundsTests
{
    /// <summary>The extent of each solid rectangle.</summary>
    private const int Extent = 5;

    /// <summary>The x coordinate of the right rectangle.</summary>
    private const int FarX = 20;

    /// <summary>A query between the rectangles.</summary>
    private const int GapX = 10;

    /// <summary>A pair of expected callbacks.</summary>
    private const int Pair = 2;

    /// <summary>Subtree bounds span the empty gap between separate child rectangles.</summary>
    /// <param name="geometry">Whether to query geometry rather than a point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ChildBoundsUnionReachesParentFilterInGap(bool geometry)
    {
        var root = new ContainerVisual();
        var left = CreateDrawing(new(0, 0, Extent, Extent));
        var right = CreateDrawing(new(FarX, 0, Extent, Extent));
        _ = root.Children.Add(left);
        _ = root.Children.Add(right);

        var (filters, hits) = Query(root, geometry, GapX);

        await Assert.That(filters.Count).IsEqualTo(1);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(hits.Count).IsEqualTo(0);
    }

    /// <summary>Bounds are retained for the current traversal while hit content remains live.</summary>
    /// <param name="geometry">Whether to query geometry rather than a point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MovingLaterDrawingOutOfQueryRetainsFilterButNotHit(bool geometry)
    {
        const int ExpectedFilters = 3;
        var root = new ContainerVisual();
        var later = CreateDrawing(new(0, 0, Extent, Extent));
        var foreground = CreateDrawing(new(0, 0, Extent, Extent));
        _ = root.Children.Add(later);
        _ = root.Children.Add(foreground);
        List<DependencyObject> filters = [];
        List<HitTestResult> hits = [];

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
                Draw(later, new(FarX, 0, Extent, Extent));
                return HitTestResultBehavior.Continue;
            },
            MakeParameters(geometry, 1));

        await Assert.That(filters.Count).IsEqualTo(ExpectedFilters);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(filters[1]).IsSameReferenceAs(foreground);
        await Assert.That(filters[2]).IsSameReferenceAs(later);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(foreground);

        var (freshFilters, freshHits) = Query(root, geometry, 1);
        await Assert.That(freshFilters.Count).IsEqualTo(Pair);
        await Assert.That(freshHits.Count).IsEqualTo(1);
        await Assert.That(freshHits[0].VisualHit).IsSameReferenceAs(foreground);
    }

    /// <summary>A nested hit test recomputes bounds before the outer traversal resumes.</summary>
    /// <param name="geometry">Whether to query geometry rather than a point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NestedQueryRefreshesBoundsObservedByOuterTraversal(bool geometry)
    {
        const int ExpectedFilters = 3;
        const int ExpectedHits = 2;
        var root = new ContainerVisual();
        var later = new DrawingVisual();
        var foreground = CreateDrawing(new(0, 0, Extent, Extent));
        _ = root.Children.Add(later);
        _ = root.Children.Add(foreground);
        List<DependencyObject> filters = [];
        List<HitTestResult> hits = [];
        List<DependencyObject> nestedFilters = [];
        List<HitTestResult> nestedHits = [];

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
                if (ReferenceEquals(hit.VisualHit, foreground))
                {
                    Draw(later, new(0, 0, Extent, Extent));
                    (nestedFilters, nestedHits) = Query(root, geometry, 1);
                }

                return HitTestResultBehavior.Continue;
            },
            MakeParameters(geometry, 1));

        await Assert.That(nestedFilters.Count).IsEqualTo(ExpectedFilters);
        await Assert.That(nestedHits.Count).IsEqualTo(ExpectedHits);
        await Assert.That(filters.Count).IsEqualTo(ExpectedFilters);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(filters[1]).IsSameReferenceAs(foreground);
        await Assert.That(filters[2]).IsSameReferenceAs(later);
        await Assert.That(hits.Count).IsEqualTo(ExpectedHits);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(foreground);
        await Assert.That(hits[1].VisualHit).IsSameReferenceAs(later);
    }

    /// <summary>Rectangle bounds include their edge for traversal before hit classification.</summary>
    /// <param name="geometry">Whether to query geometry rather than a point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TouchingRectangleEdgeInvokesFilter(bool geometry)
    {
        var drawing = CreateDrawing(new(0, 0, Extent, Extent));
        var (filters, hits) = Query(drawing, geometry, Extent);
        await Assert.That(filters.Count).IsEqualTo(1);
        await Assert.That(filters[0]).IsSameReferenceAs(drawing);
        await Assert.That(hits.Count).IsEqualTo(geometry ? 0 : 1);
    }

    /// <summary>Transparent and zero-opacity brushes retain the rectangle's hit-test bounds.</summary>
    /// <param name="geometry">Whether to query geometry rather than a point.</param>
    /// <param name="transparent">Whether to use a transparent brush instead of zero opacity.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task InvisibleBrushRetainsBoundsAndHits(bool geometry, bool transparent)
    {
        var visual = new DrawingVisual();
        var brush = transparent ? Brushes.Transparent : new SolidColorBrush(Colors.Red) { Opacity = 0 };
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawRectangle(brush, null, new(0, 0, Extent, Extent));
        }

        var (filters, hits) = Query(visual, geometry, 1);
        await Assert.That(filters.Count).IsEqualTo(1);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(visual);
    }

    /// <summary>A zero-size rectangle is tested at its degenerate bounding point.</summary>
    /// <param name="geometry">Whether to query geometry rather than a point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DegenerateRectangleRetainsBoundsAtItsLocation(bool geometry)
    {
        var visual = CreateDrawing(new(1, 1, 0, 0));
        var (filters, hits) = Query(visual, geometry, 1);
        await Assert.That(filters.Count).IsEqualTo(1);
        await Assert.That(hits.Count).IsEqualTo(geometry ? 0 : 1);
    }

    /// <summary>Creates one visual with a solid rectangle.</summary>
    /// <param name="rectangle">The retained rectangle.</param>
    /// <returns>The drawing visual.</returns>
    private static DrawingVisual CreateDrawing(Rect rectangle)
    {
        var visual = new DrawingVisual();
        Draw(visual, rectangle);
        return visual;
    }

    /// <summary>Replaces a visual's drawing with one solid rectangle.</summary>
    /// <param name="visual">The visual to update.</param>
    /// <param name="rectangle">The retained rectangle.</param>
    private static void Draw(DrawingVisual visual, Rect rectangle)
    {
        using var context = visual.RenderOpen();
        context.DrawRectangle(Brushes.Red, null, rectangle);
    }

    /// <summary>Records callbacks for a query.</summary>
    /// <param name="root">The root visual.</param>
    /// <param name="geometry">Whether to query a geometry.</param>
    /// <param name="x">The query's horizontal coordinate.</param>
    /// <returns>The filter and result callbacks.</returns>
    private static (List<DependencyObject> Filters, List<HitTestResult> Hits) Query(Visual root, bool geometry, int x)
    {
        List<DependencyObject> filters = [];
        List<HitTestResult> hits = [];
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
            MakeParameters(geometry, x));
        return (filters, hits);
    }

    /// <summary>Constructs a point or rectangle query at the same location.</summary>
    /// <param name="geometry">Whether to query a geometry.</param>
    /// <param name="x">The query's horizontal coordinate.</param>
    /// <returns>The hit-test parameters.</returns>
    private static HitTestParameters MakeParameters(bool geometry, int x) => geometry
        ? new GeometryHitTestParameters(new RectangleGeometry(new Rect(x, 1, 1, 1)))
        : new PointHitTestParameters(new Point(x, 1));
}
