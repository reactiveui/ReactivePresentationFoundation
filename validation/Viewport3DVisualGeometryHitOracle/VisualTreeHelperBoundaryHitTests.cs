// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Records native geometry classification at a rectangle edge.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class VisualTreeHelperBoundaryHitTests
{
    /// <summary>A geometry touching the edge of the retained rectangle produces a native hit.</summary>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    public async Task GeometryTouchingRectangleEdgeProducesHit()
    {
        const double QueryY = 0.25;
        const int QueryX = 2;
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(Brushes.Red, null, new(1, 0, 1, 1));
        }

        List<DependencyObject> filters = [];
        List<HitTestResult> hits = [];
        VisualTreeHelper.HitTest(
            visual,
            candidate =>
            {
                filters.Add(candidate);
                return HitTestFilterBehavior.Continue;
            },
            hit =>
            {
                hits.Add(hit);
                return HitTestResultBehavior.Continue;
            },
            new GeometryHitTestParameters(new RectangleGeometry(new Rect(QueryX, QueryY, 1, 1))));

        await Assert.That(filters.Count).IsEqualTo(1);
        await Assert.That(filters[0]).IsSameReferenceAs(visual);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(visual);
    }
}
