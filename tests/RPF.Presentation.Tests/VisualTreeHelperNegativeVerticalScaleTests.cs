// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks a frozen vertical reflection with clipping and placement.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class VisualTreeHelperNegativeVerticalScaleTests
{
    /// <summary>The reflected clip determines ancestor filters and descendant hits.</summary>
    /// <param name="geometry">Whether the query is a geometry instead of a point.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FrozenNegativeVerticalScaleUsesClippedBounds(bool geometry)
    {
        const int Extent = 10;
        const int ClipX = 1;
        const int ClipY = 2;
        const int ClipWidth = 3;
        const int ClipHeight = 4;
        const int ScaleX = 2;
        const int ScaleY = -3;
        const int TranslationX = 5;
        const int TranslationY = 7;
        const int OffsetX = 20;
        const int OffsetY = 30;
        const int HitX = 29;
        const int HitY = 25;
        const int MissY = 32;
        const int ExpectedFilters = 2;
        var root = new ContainerVisual();
        var child = new DrawingVisual();
        using (var context = child.RenderOpen())
        {
            context.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
        }

        var clip = new RectangleGeometry(new Rect(ClipX, ClipY, ClipWidth, ClipHeight));
        clip.Freeze();
        var transform = new MatrixTransform(new Matrix(ScaleX, 0, 0, ScaleY, TranslationX, TranslationY));
        transform.Freeze();
        child.Clip = clip;
        child.Transform = transform;
        child.Offset = new(OffsetX, OffsetY);
        _ = root.Children.Add(child);

        var (filters, hits) = Query(root, geometry, new(HitX, HitY));
        var (missFilters, missHits) = Query(root, geometry, new(HitX, MissY));

        await Assert.That(filters.Count).IsEqualTo(ExpectedFilters);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(filters[1]).IsSameReferenceAs(child);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(child);
        await Assert.That(missFilters.Count).IsEqualTo(0);
        await Assert.That(missHits.Count).IsEqualTo(0);
    }

    /// <summary>Records filter and result callbacks for one root-local query.</summary>
    /// <param name="root">The query root.</param>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <param name="point">The query location.</param>
    /// <returns>The recorded filters and hits.</returns>
    private static (List<DependencyObject> Filters, List<HitTestResult> Hits) Query(Visual root, bool geometry, Point point)
    {
        const double QueryExtent = 0.1;
        List<DependencyObject> filters = [];
        List<HitTestResult> hits = [];
        HitTestParameters parameters = geometry
            ? new GeometryHitTestParameters(new RectangleGeometry(new Rect(point.X, point.Y, QueryExtent, QueryExtent)))
            : new PointHitTestParameters(point);
        VisualTreeHelper.HitTest(
            root,
            visual =>
            {
                filters.Add(visual);
                return HitTestFilterBehavior.Continue;
            },
            result =>
            {
                hits.Add(result);
                return HitTestResultBehavior.Stop;
            },
            parameters);
        return (filters, hits);
    }
}
