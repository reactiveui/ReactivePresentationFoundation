// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media.Effects;

namespace RPF.Presentation.Tests;

/// <summary>Checks how visual effects affect hit-test bounds.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class VisualTreeHelperEffectBoundsTests
{
    /// <summary>Blur and shadow pixels outside local drawing ink do not reach the filter.</summary>
    /// <param name="shadow">Whether to use a shadow rather than a blur.</param>
    /// <param name="geometry">Whether to use a geometry rather than a point.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task EffectExpansionDoesNotExpandHitBounds(bool shadow, bool geometry)
    {
        const int Extent = 10;
        const int BlurRadius = 20;
        const int ShadowDepth = 8;
        const int OutsideX = 12;
        const int InsideCoordinate = 5;
        var visual = new DrawingVisual
        {
            Effect = shadow
                ? new DropShadowEffect { BlurRadius = BlurRadius, ShadowDepth = ShadowDepth, Direction = 0 }
                : new BlurEffect { Radius = BlurRadius },
        };
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
        }

        var (outsideFilters, outsideHits) = Query(visual, geometry, new(OutsideX, InsideCoordinate));
        await Assert.That(outsideFilters.Count).IsEqualTo(0);
        await Assert.That(outsideHits.Count).IsEqualTo(0);

        var (insideFilters, insideHits) = Query(visual, geometry, new(InsideCoordinate, InsideCoordinate));
        await Assert.That(insideFilters.Count).IsEqualTo(1);
        await Assert.That(insideFilters[0]).IsSameReferenceAs(visual);
        await Assert.That(insideHits.Count).IsEqualTo(1);
        await Assert.That(insideHits[0].VisualHit).IsSameReferenceAs(visual);
    }

    /// <summary>Records filter and hit callbacks for a local query.</summary>
    /// <param name="visual">The drawing to query.</param>
    /// <param name="geometry">Whether to query a geometry.</param>
    /// <param name="point">The query location.</param>
    /// <returns>The callback lists.</returns>
    private static (List<DependencyObject> Filters, List<HitTestResult> Hits) Query(Visual visual, bool geometry, Point point)
    {
        List<DependencyObject> filters = [];
        List<HitTestResult> hits = [];
        HitTestParameters parameters = geometry
            ? new GeometryHitTestParameters(new RectangleGeometry(new Rect(point, new Size(1, 1))))
            : new PointHitTestParameters(point);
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
            parameters);
        return (filters, hits);
    }
}
