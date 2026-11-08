// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks rectangular tree bounds for empty children and finite overflow.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class VisualTreeHelperRectangleOverflowTests
{
    /// <summary>A populated sibling supplies bounds even when an earlier child is empty.</summary>
    /// <param name="geometry">Whether to test a geometry instead of a point.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmptyChildDoesNotHidePopulatedSibling(bool geometry)
    {
        const int Extent = 5;
        const int Miss = 20;
        const int ExpectedFilters = 2;
        var root = new ContainerVisual();
        var empty = new DrawingVisual();
        var populated = new DrawingVisual();
        using (var drawing = populated.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
        }

        _ = root.Children.Add(empty);
        _ = root.Children.Add(populated);
        var (missFilters, missHits) = Query(root, geometry, Miss);
        var (hitFilters, hits) = Query(root, geometry, 1);

        await Assert.That(missFilters.Count).IsEqualTo(0);
        await Assert.That(missHits.Count).IsEqualTo(0);
        await Assert.That(hitFilters.Count).IsEqualTo(ExpectedFilters);
        await Assert.That(hitFilters[0]).IsSameReferenceAs(root);
        await Assert.That(hitFilters[1]).IsSameReferenceAs(populated);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(populated);
    }

    /// <summary>An overflowing span preserves rejection on the finite axis.</summary>
    /// <param name="geometry">Whether to test a geometry instead of a point.</param>
    /// <param name="y">The query's vertical position.</param>
    /// <param name="expectedFilters">The expected number of filter callbacks.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false, 1, 1)]
    [Arguments(true, 1, 1)]
    [Arguments(false, 20, 0)]
    [Arguments(true, 20, 0)]
    public async Task FiniteRectangleUnionOverflowRetainsVerticalBounds(bool geometry, int y, int expectedFilters)
    {
        const double Outer = 1e308;
        const double Width = 1e307;
        const int Extent = 10;
        var root = new DrawingVisual();
        using (var drawing = root.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.Red, null, new(-Outer, 0, Width, Extent));
            drawing.DrawRectangle(Brushes.Blue, null, new(Outer, 0, Width, Extent));
        }

        var bounds = VisualTreeHelper.GetContentBounds(root);
        var filters = 0;
        VisualTreeHelper.HitTest(
            root,
            _ =>
            {
                filters++;
                return HitTestFilterBehavior.Stop;
            },
            static _ => HitTestResultBehavior.Continue,
            Parameters(geometry, 0, y));

        await Assert.That(double.IsFinite(Outer)).IsTrue();
        await Assert.That(double.IsFinite(Width)).IsTrue();
        await Assert.That(double.IsPositiveInfinity(bounds.Width)).IsTrue();
        await Assert.That(filters).IsEqualTo(expectedFilters);
    }

    /// <summary>Records filter and result callbacks and stops after the first hit.</summary>
    /// <param name="root">The visual where testing starts.</param>
    /// <param name="geometry">Whether to use a geometry query.</param>
    /// <param name="x">The query's horizontal position.</param>
    /// <returns>The callbacks in traversal order.</returns>
    private static (List<DependencyObject> Filters, List<HitTestResult> Hits) Query(Visual root, bool geometry, int x)
    {
        List<DependencyObject> filters = [];
        List<HitTestResult> hits = [];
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
                return HitTestResultBehavior.Stop;
            },
            Parameters(geometry, x));
        return (filters, hits);
    }

    /// <summary>Creates equivalent point or rectangle query parameters.</summary>
    /// <param name="geometry">Whether to use geometry.</param>
    /// <param name="x">The query's horizontal position.</param>
    /// <param name="y">The query's vertical position.</param>
    /// <returns>The query parameters.</returns>
    private static HitTestParameters Parameters(bool geometry, int x, int y = 1) => geometry
        ? new GeometryHitTestParameters(new RectangleGeometry(new Rect(x, y, 1, 1)))
        : new PointHitTestParameters(new Point(x, y));
}
