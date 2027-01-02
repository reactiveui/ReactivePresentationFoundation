// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Tests geometry traversal through transformed and clipped descendants.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class VisualTreeHelperTransformedBoundsTests
{
    /// <summary>The local child drawing extent.</summary>
    private const int ChildExtent = 10;

    /// <summary>The child horizontal offset.</summary>
    private const int OffsetX = 20;

    /// <summary>The child vertical offset.</summary>
    private const int OffsetY = 30;

    /// <summary>The child scale factor.</summary>
    private const int Scale = 2;

    /// <summary>The horizontal coordinate in the transformed child.</summary>
    private const int QueryX = 35;

    /// <summary>The vertical coordinate in the transformed child.</summary>
    private const int QueryY = 45;

    /// <summary>A coordinate outside the transformed child.</summary>
    private const int MissCoordinate = 5;

    /// <summary>The initial child clip extent.</summary>
    private const int ClipExtent = 3;

    /// <summary>The expected count of filters for the matching tree.</summary>
    private const int FilterCount = 2;

    /// <summary>Descendant ink is mapped by its transform and offset before testing the ancestor bounds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GeometryTraversalUsesTransformedAndOffsetDescendantBounds()
    {
        var (root, child) = CreateTree();
        var (filters, hits) = Query(root, new(QueryX, QueryY, 1, 1));
        await Assert.That(filters.Count).IsEqualTo(FilterCount);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(filters[1]).IsSameReferenceAs(child);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(child);

        var (missFilters, missHits) = Query(root, new(MissCoordinate, MissCoordinate, 1, 1));
        await Assert.That(missFilters.Count).IsEqualTo(0);
        await Assert.That(missHits.Count).IsEqualTo(0);
    }

    /// <summary>A descendant clip changes ancestor traversal bounds and mutations refresh those bounds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GeometryTraversalReflectsDescendantClipMutation()
    {
        var (root, child) = CreateTree();
        var clip = new RectangleGeometry(new(0, 0, ClipExtent, ClipExtent));
        child.Clip = clip;
        var (excludedFilters, excludedHits) = Query(root, new(QueryX, QueryY, 1, 1));
        await Assert.That(excludedFilters.Count).IsEqualTo(0);
        await Assert.That(excludedHits.Count).IsEqualTo(0);

        clip.Rect = new(0, 0, ChildExtent, ChildExtent);
        var (includedFilters, includedHits) = Query(root, new(QueryX, QueryY, 1, 1));
        await Assert.That(includedFilters.Count).IsEqualTo(FilterCount);
        await Assert.That(includedFilters[0]).IsSameReferenceAs(root);
        await Assert.That(includedFilters[1]).IsSameReferenceAs(child);
        await Assert.That(includedHits.Count).IsEqualTo(1);
        await Assert.That(includedHits[0].VisualHit).IsSameReferenceAs(child);
    }

    /// <summary>Zero opacity and a transparent opacity mask do not suppress geometry hits.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GeometryTraversalIgnoresOpacityAndOpacityMask()
    {
        var (root, child) = CreateTree();
        root.Opacity = 0;
        child.OpacityMask = Brushes.Transparent;
        var (filters, hits) = Query(root, new(QueryX, QueryY, 1, 1));
        await Assert.That(filters.Count).IsEqualTo(FilterCount);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(filters[1]).IsSameReferenceAs(child);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(child);
    }

    /// <summary>The point and geometry walks share a snapshot until the mutable scale changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScaleMutationRefreshesBothQueries()
    {
        var (root, child) = CreateTree();
        var scale = (ScaleTransform)child.Transform;
        scale.ScaleX = 1;
        var point = new Point(QueryX, QueryY);
        var miss = VisualTreeHelper.HitTest(root, point);
        scale.ScaleX = Scale;
        var (_, hits) = Query(root, new(QueryX, QueryY, 1, 1));
        scale.ScaleY = 1;
        var secondMiss = VisualTreeHelper.HitTest(root, point);
        await Assert.That(miss).IsNull();
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(secondMiss).IsNull();
    }

    /// <summary>Repeated misses outside the clipped subtree reuse the precomputed bounds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WarmedClippedMissDoesNotAllocate()
    {
        const int Iterations = 256;
        var (root, child) = CreateTree();
        child.Clip = new RectangleGeometry(new(0, 0, ClipExtent, ClipExtent));
        var point = new PointHitTestParameters(new(QueryX, QueryY));
        var geometry = new GeometryHitTestParameters(new RectangleGeometry(new(QueryX, QueryY, 1, 1)));
        HitTestResultCallback hit = static _ => throw new InvalidOperationException();
        HitTestFilterCallback filter = static _ => throw new InvalidOperationException();
        for (var i = 0; i < Iterations; i++)
        {
            VisualTreeHelper.HitTest(root, filter, hit, point);
            VisualTreeHelper.HitTest(root, filter, hit, geometry);
        }

        var start = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < Iterations; i++)
        {
            VisualTreeHelper.HitTest(root, filter, hit, point);
            VisualTreeHelper.HitTest(root, filter, hit, geometry);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - start;
        await Assert.That(allocated).IsEqualTo(0);
    }

    /// <summary>Creates an empty parent with one transformed child.</summary>
    /// <returns>The root and child.</returns>
    private static (ContainerVisual Root, DrawingVisual Child) CreateTree()
    {
        var root = new ContainerVisual();
        var child = new DrawingVisual { Offset = new(OffsetX, OffsetY), Transform = new ScaleTransform(Scale, Scale) };
        using (var drawing = child.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.Blue, null, new(0, 0, ChildExtent, ChildExtent));
        }

        _ = root.Children.Add(child);
        return (root, child);
    }

    /// <summary>Records geometry filter and result callbacks.</summary>
    /// <param name="root">The root visual.</param>
    /// <param name="rectangle">The query region in root coordinates.</param>
    /// <returns>The filtered visuals and hit results.</returns>
    private static (List<DependencyObject> Filters, List<HitTestResult> Hits) Query(Visual root, Rect rectangle)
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
            result =>
            {
                hits.Add(result);
                return HitTestResultBehavior.Continue;
            },
            new GeometryHitTestParameters(new RectangleGeometry(rectangle)));
        return (filters, hits);
    }
}
