// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks traversal decisions returned by hit-test filters.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class VisualTreeHelperFilterBehaviorTests
{
    /// <summary>Unknown filter decisions visit both children and the filtered visual for point and geometry queries.</summary>
    /// <param name="value">An undefined filter decision.</param>
    /// <param name="geometryQuery">Whether to query a region rather than a point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(-1, false)]
    [Arguments(-1, true)]
    [Arguments(int.MaxValue, false)]
    [Arguments(int.MaxValue, true)]
    public async Task UnknownFilterDecisionContinuesTraversal(int value, bool geometryQuery)
    {
        const int Extent = 10;
        const int QueryOrigin = 4;
        const int QueryExtent = 2;
        const int QueryPoint = 5;
        const int ExpectedFilters = 2;
        const int ExpectedHits = 2;
        var root = new DrawingVisual();
        var child = new DrawingVisual();
        using (var drawing = root.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
        }

        using (var drawing = child.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.Blue, null, new(0, 0, Extent, Extent));
        }

        _ = root.Children.Add(child);
        var filtered = new List<DependencyObject>();
        var hits = new List<HitTestResult>();
        HitTestParameters parameters = geometryQuery
            ? new GeometryHitTestParameters(new RectangleGeometry(new Rect(QueryOrigin, QueryOrigin, QueryExtent, QueryExtent)))
            : new PointHitTestParameters(new Point(QueryPoint, QueryPoint));

        VisualTreeHelper.HitTest(
            root,
            visual =>
            {
                filtered.Add(visual);
                return (HitTestFilterBehavior)value;
            },
            hit =>
            {
                hits.Add(hit);
                return HitTestResultBehavior.Continue;
            },
            parameters);

        await Assert.That(filtered.Count).IsEqualTo(ExpectedFilters);
        await Assert.That(filtered[0]).IsSameReferenceAs(root);
        await Assert.That(filtered[1]).IsSameReferenceAs(child);
        await Assert.That(hits.Count).IsEqualTo(ExpectedHits);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(child);
        await Assert.That(hits[1].VisualHit).IsSameReferenceAs(root);
    }
}
