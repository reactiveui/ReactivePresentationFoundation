// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks retained descendant bounds and live clip handling during geometry hit testing.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class VisualTreeHelperGeometryDescendantOracleTests
{
    /// <summary>The dimensions of an ordinary retained drawing.</summary>
    private const int DrawingExtent = 8;

    /// <summary>The horizontal origin of a disjoint drawing.</summary>
    private const int DisjointX = 20;

    /// <summary>The origin of the usual query inside the near drawing.</summary>
    private const int QueryOrigin = 3;

    /// <summary>The drawing rectangle that intersects the usual query.</summary>
    private static readonly Rect NearDrawing = new(0, 0, DrawingExtent, DrawingExtent);

    /// <summary>The drawing rectangle that lies outside the usual query.</summary>
    private static readonly Rect FarDrawing = new(DisjointX, 0, DrawingExtent, DrawingExtent);

    /// <summary>The geometry query in the untransformed cases.</summary>
    private static readonly Rect NearQuery = new(QueryOrigin, QueryOrigin, 1, 1);

    /// <summary>The query before any placement in the cancellation cases.</summary>
    private static readonly Rect CancellationQuery = new(0, 0, 1, 1);

    /// <summary>The drawing reached only when placement is composed in traversal order.</summary>
    private static readonly Rect CancellationDrawing = new(1.25, 0, 0.5, 1);

    /// <summary>An overlapping root drawing still prunes a disjoint child before filtering.</summary>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    public async Task GeometryPrunesDisjointChildOfOverlappingDrawingRoot()
    {
        var root = Drawing(NearDrawing);
        var near = Drawing(NearDrawing);
        _ = root.Children.Add(near);
        _ = root.Children.Add(Drawing(FarDrawing));

        var (filters, hits) = Query(root, NearQuery);

        await AssertOrder(filters, root, near);
        await AssertOrder(hits, near, root);
    }

    /// <summary>The later child's current clip determines whether traversal reaches its retained bounds.</summary>
    /// <param name="openClip">Whether the callback makes the clip admit the query.</param>
    /// <param name="frozen">Whether the callback replaces a frozen clip or edits a mutable clip.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task GeometryUsesClipChangedByEarlierSibling(bool openClip, bool frozen)
    {
        var root = new ContainerVisual();
        var later = Drawing(NearDrawing);
        var foreground = Drawing(NearDrawing);
        var clip = new RectangleGeometry(openClip ? FarDrawing : NearDrawing);
        if (frozen)
        {
            clip.Freeze();
        }

        later.Clip = clip;
        _ = root.Children.Add(later);
        _ = root.Children.Add(foreground);

        var (filters, hits) = Query(root, NearQuery, visual =>
        {
            if (!ReferenceEquals(visual, foreground))
            {
                return;
            }

            var updated = openClip ? NearDrawing : FarDrawing;
            if (frozen)
            {
                var replacement = new RectangleGeometry(updated);
                replacement.Freeze();
                later.Clip = replacement;
            }
            else
            {
                clip.Rect = updated;
            }
        });

        DependencyObject[] expectedFilters = openClip ? [root, foreground, later] : [root, foreground];
        DependencyObject[] expectedHits = openClip ? [foreground, later] : [foreground];
        await AssertOrder(filters, expectedFilters);
        await AssertOrder(hits, expectedHits);
    }

    /// <summary>A partially overlapping clip admits the original geometry for each descendant.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GeometryClipOverlapPreservesQueryForDescendants()
    {
        const int ClipExtent = 2;
        const int FarChildX = 6;
        var clipRect = new Rect(0, 0, ClipExtent, DrawingExtent);
        var root = new ContainerVisual();
        var clip = new RectangleGeometry(clipRect);
        clip.Freeze();
        var group = new ContainerVisual { Clip = clip };
        var insideClip = Drawing(clipRect);
        var outsideClip = Drawing(new(FarChildX, 0, ClipExtent, DrawingExtent));
        _ = group.Children.Add(insideClip);
        _ = group.Children.Add(outsideClip);
        _ = root.Children.Add(group);

        var (filters, hits) = Query(root, new(1, 1, FarChildX, 1));

        await AssertOrder(filters, root, group, outsideClip, insideClip);
        await AssertOrder(hits, outsideClip, insideClip);
    }

    /// <summary>Traversal subtracts the visual offset before applying the inverse local transform.</summary>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    public async Task GeometryMapsQueryToNestedChildBounds()
    {
        const int GroupOffsetX = 12;
        const int GroupOffsetY = 20;
        const int ScaleX = 2;
        const int ScaleY = 3;
        const int TransformOffsetX = 4;
        const int TransformOffsetY = 6;
        const int InsideChildOffsetX = 2;
        const int OutsideChildOffsetX = 10;
        const int ChildExtent = 3;
        const int LocalQueryX = 3;
        const int LocalQueryY = 3;
        var root = new ContainerVisual();
        var group = new ContainerVisual { Offset = new(GroupOffsetX, GroupOffsetY) };
        var transform = new MatrixTransform(new Matrix(ScaleX, 0, 0, ScaleY, TransformOffsetX, TransformOffsetY));
        transform.Freeze();
        group.Transform = transform;
        var inside = Drawing(new(0, 0, ChildExtent, ChildExtent));
        inside.Offset = new(InsideChildOffsetX, 1);
        var outside = Drawing(new(0, 0, ChildExtent, ChildExtent));
        outside.Offset = new(OutsideChildOffsetX, 0);
        _ = group.Children.Add(inside);
        _ = group.Children.Add(outside);
        _ = root.Children.Add(group);
        var query = new Rect(
            (LocalQueryX * ScaleX) + TransformOffsetX + GroupOffsetX,
            (LocalQueryY * ScaleY) + TransformOffsetY + GroupOffsetY,
            1,
            1);

        var (filters, hits) = Query(root, query);

        await AssertOrder(filters, root, group, inside);
        await AssertOrder(hits, inside);
    }

    /// <summary>Two cancelling shears keep the innermost query bounds as tight as the original rectangle.</summary>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    public async Task GeometryMapsOriginalBoundsThroughCancellingTransforms()
    {
        const double DisjointLeft = 4.5;
        const double DisjointWidth = 0.25;
        var root = new ContainerVisual();
        var shear = new MatrixTransform(new Matrix(1, 0, 1, 1, 0, 0));
        shear.Freeze();
        var inverse = new MatrixTransform(new Matrix(1, 0, -1, 1, 0, 0));
        inverse.Freeze();
        var outer = new ContainerVisual { Transform = shear };
        var inner = new ContainerVisual { Transform = inverse };
        var near = Drawing(NearDrawing);
        var disjoint = Drawing(new(DisjointLeft, QueryOrigin, DisjointWidth, 1));
        _ = inner.Children.Add(near);
        _ = inner.Children.Add(disjoint);
        _ = outer.Children.Add(inner);
        _ = root.Children.Add(outer);

        var (filters, hits) = Query(root, NearQuery);

        await AssertOrder(filters, root, outer, inner, near);
        await AssertOrder(hits, near);
    }

    /// <summary>The drawing test uses the same cumulative placement as the descendant bounds test.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GeometryUsesCumulativePlacementForDrawingHit()
    {
        var (root, leaf) = CreateCancellationTree(CancellationDrawing);

        var (_, hits) = Query(root, CancellationQuery);

        await AssertOrder(hits, leaf);
    }

    /// <summary>A clip replaced by an earlier callback sees the cumulative query in leaf coordinates.</summary>
    /// <param name="admitsQuery">Whether the replacement clip intersects the cumulatively placed query.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task GeometryUsesCumulativePlacementForLiveClip(bool admitsQuery)
    {
        const double ExcludedClipX = 0.25;
        const double LeafWidth = 2;
        var (root, leaf) = CreateCancellationTree(new(0, 0, LeafWidth, 1));
        var initialClip = new RectangleGeometry(CancellationDrawing);
        initialClip.Freeze();
        leaf.Clip = initialClip;
        var foreground = Drawing(CancellationQuery);
        _ = root.Children.Add(foreground);

        var (filters, hits) = Query(root, CancellationQuery, visual =>
        {
            if (!ReferenceEquals(visual, foreground))
            {
                return;
            }

            var replacement = admitsQuery ? CancellationDrawing : new Rect(ExcludedClipX, 0, CancellationDrawing.Width, CancellationDrawing.Height);
            leaf.Clip = new RectangleGeometry(replacement);
        });

        await Assert.That(filters.Contains(leaf)).IsEqualTo(admitsQuery);
        await AssertOrder(hits, admitsQuery ? [foreground, leaf] : [foreground]);
    }

    /// <summary>A nested query and a throwing result callback leave the outer query reusable in root coordinates.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GeometryCumulativePlacementSurvivesReentryAndCallbackException()
    {
        var (root, leaf) = CreateCancellationTree(CancellationDrawing);
        var backing = Drawing(NearDrawing);
        _ = root.Children.Add(backing);
        var source = new RectangleGeometry(CancellationQuery);
        var parameters = new GeometryHitTestParameters(source);
        source.Rect = FarDrawing;
        List<DependencyObject> nestedHits = [];
        HitTestFilterCallback filter = visual => ReferenceEquals(visual, backing)
            ? HitTestFilterBehavior.ContinueSkipSelfAndChildren
            : HitTestFilterBehavior.Continue;
        HitTestResultCallback fail = _ =>
        {
            nestedHits = Query(leaf, CancellationDrawing).Hits;
            throw new InvalidOperationException("Result callback failed.");
        };

        await Assert.That(() => VisualTreeHelper.HitTest(root, filter, fail, parameters)).Throws<InvalidOperationException>();

        List<DependencyObject> hits = [];
        VisualTreeHelper.HitTest(
            root,
            filter,
            result =>
            {
                hits.Add(result.VisualHit);
                return HitTestResultBehavior.Continue;
            },
            parameters);

        await AssertOrder(nestedHits, leaf);
        await AssertOrder(hits, leaf);
        await Assert.That(parameters.HitGeometry.Bounds).IsEqualTo(CancellationQuery);
        await Assert.That(parameters.HitGeometry.IsFrozen).IsTrue();
        await Assert.That(source.Rect).IsEqualTo(FarDrawing);
    }

    /// <summary>A non-rectangle source still reaches retained ink through ordinary nested offsets.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GeometryMapsEllipseQueryThroughOrdinaryOffsets()
    {
        var root = new ContainerVisual();
        var group = new ContainerVisual { Offset = new(DisjointX, QueryOrigin) };
        var leaf = Drawing(NearDrawing);
        leaf.Offset = new(QueryOrigin, QueryOrigin);
        _ = group.Children.Add(leaf);
        _ = root.Children.Add(group);
        List<DependencyObject> hits = [];

        var center = new Point(group.Offset.X + leaf.Offset.X + QueryOrigin, group.Offset.Y + leaf.Offset.Y + QueryOrigin);
        var source = new EllipseGeometry(center, 1, 1);
        VisualTreeHelper.HitTest(
            root,
            null,
            result =>
            {
                hits.Add(result.VisualHit);
                return HitTestResultBehavior.Continue;
            },
            new GeometryHitTestParameters(source));

        await AssertOrder(hits, leaf);
    }

    /// <summary>A nested query refreshes the redrawn child's bounds for the suspended traversal.</summary>
    /// <param name="refresh">Whether to issue a nested query after redrawing.</param>
    /// <param name="queryChild">Whether the nested query starts directly at the redrawn child.</param>
    /// <param name="point">Whether the nested query is a point query.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(true, false, false)]
    [Arguments(true, true, false)]
    [Arguments(true, false, true)]
    public async Task GeometryRedrawUsesRetainedBoundsUntilQueried(bool refresh, bool queryChild, bool point)
    {
        var root = new ContainerVisual();
        var later = Drawing(FarDrawing);
        var foreground = Drawing(NearDrawing);
        _ = root.Children.Add(later);
        _ = root.Children.Add(foreground);
        List<DependencyObject> nestedFilters = [];
        List<DependencyObject> nestedHits = [];

        var (filters, hits) = Query(root, NearQuery, visual =>
        {
            if (!ReferenceEquals(visual, foreground))
            {
                return;
            }

            Draw(later, NearDrawing);
            if (!refresh)
            {
                return;
            }

            (nestedFilters, nestedHits) = Query(queryChild ? later : root, NearQuery, point: point);
        });

        DependencyObject[] expectedFilters = refresh ? [root, foreground, later] : [root, foreground];
        DependencyObject[] expectedHits = refresh ? [foreground, later] : [foreground];
        await AssertOrder(filters, expectedFilters);
        await AssertOrder(hits, expectedHits);
        if (refresh)
        {
            DependencyObject[] expectedNestedFilters = queryChild ? [later] : [root, foreground, later];
            DependencyObject[] expectedNestedHits = queryChild ? [later] : [foreground, later];
            await AssertOrder(nestedFilters, expectedNestedFilters);
            await AssertOrder(nestedHits, expectedNestedHits);
        }

        var (freshFilters, freshHits) = Query(root, NearQuery);
        await AssertOrder(freshFilters, root, foreground, later);
        await AssertOrder(freshHits, foreground, later);
    }

    /// <summary>Stale overlapping bounds admit a filter while hit testing the current drawing content.</summary>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    public async Task GeometryTestsLiveDrawingAfterRetainedBoundsAdmitFilter()
    {
        var root = new ContainerVisual();
        var later = Drawing(NearDrawing);
        var foreground = Drawing(NearDrawing);
        _ = root.Children.Add(later);
        _ = root.Children.Add(foreground);

        var (filters, hits) = Query(root, NearQuery, visual =>
        {
            if (!ReferenceEquals(visual, foreground))
            {
                return;
            }

            Draw(later, FarDrawing);
        });

        await AssertOrder(filters, root, foreground, later);
        await AssertOrder(hits, foreground);
    }

    /// <summary>Source-derived WPF 10.0.13 expectation: live infinite placement rejects before filtering.</summary>
    /// <param name="offset">The live horizontal placement.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(double.PositiveInfinity)]
    [Arguments(double.NegativeInfinity)]
    [Arguments(double.NaN)]
    public async Task GeometryRejectsLiveNonfinitePlacement(double offset)
    {
        var root = new ContainerVisual();
        var later = Drawing(NearDrawing);
        var foreground = Drawing(NearDrawing);
        _ = root.Children.Add(later);
        _ = root.Children.Add(foreground);

        var (filters, hits) = Query(root, NearQuery, visual =>
        {
            if (!ReferenceEquals(visual, foreground))
            {
                return;
            }

            later.Offset = new(offset, 0);
        });

        await AssertOrder(filters, root, foreground);
        await AssertOrder(hits, foreground);
    }

    /// <summary>Source-derived WPF 10.0.13 bounds comparisons retain both overflow outcomes.</summary>
    /// <param name="startsAtZero">Whether overflow spans the finite drawing or starts beyond it.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GeometryComparesLiveFinitePlacementOverflow(bool startsAtZero)
    {
        const double TinyScale = 1e-308;
        const double LargeScale = 1e308;
        const int OverflowQueryWidth = 4;
        var root = new ContainerVisual();
        var later = Drawing(NearDrawing);
        var foreground = Drawing(NearDrawing);
        _ = root.Children.Add(later);
        _ = root.Children.Add(foreground);
        List<DependencyObject> filters = [];
        var query = startsAtZero ? new Rect(0, 0, OverflowQueryWidth, 1) : NearQuery;
        VisualTreeHelper.HitTest(
            root,
            visual =>
            {
                filters.Add(visual);
                return ReferenceEquals(visual, later) ? HitTestFilterBehavior.ContinueSkipSelfAndChildren : HitTestFilterBehavior.Continue;
            },
            result =>
            {
                if (ReferenceEquals(result.VisualHit, foreground))
                {
                    later.Transform = new MatrixTransform(new Matrix(TinyScale, 0, 0, LargeScale, 0, 0));
                }

                return HitTestResultBehavior.Continue;
            },
            new GeometryHitTestParameters(new RectangleGeometry(query)));

        await AssertOrder(filters, startsAtZero ? [root, foreground, later] : [root, foreground]);
    }

    /// <summary>Source-derived WPF 10.0.13 expectations include refreshed infinite retained inner bounds.</summary>
    /// <param name="refresh">Whether a nested point query refreshes the pending branch.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GeometryUsesLiveNonfiniteBoundsAfterNestedRefresh(bool refresh)
    {
        var root = new ContainerVisual();
        var branch = new ContainerVisual();
        var leaf = Drawing(NearDrawing);
        var foreground = Drawing(NearDrawing);
        _ = branch.Children.Add(leaf);
        _ = root.Children.Add(branch);
        _ = root.Children.Add(foreground);
        var (filters, hits) = Query(root, NearQuery, visual =>
        {
            if (!ReferenceEquals(visual, foreground))
            {
                return;
            }

            leaf.Offset = new(double.PositiveInfinity, 0);
            if (!refresh)
            {
                return;
            }

            _ = Query(branch, NearQuery, point: true);
        });

        await AssertOrder(filters, refresh ? [root, foreground] : [root, foreground, branch]);
        await AssertOrder(hits, foreground);
    }

    /// <summary>A nested local query and callback exception do not retain nonfinite query placement.</summary>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    public async Task GeometryNonfinitePlacementSurvivesNestedQueryAndException()
    {
        var root = new ContainerVisual();
        var later = Drawing(NearDrawing);
        var foreground = Drawing(NearDrawing);
        _ = root.Children.Add(later);
        _ = root.Children.Add(foreground);
        var parameters = new GeometryHitTestParameters(new RectangleGeometry(NearQuery));
        List<DependencyObject> nestedHits = [];
        HitTestResultCallback fail = _ =>
        {
            later.Offset = new(double.PositiveInfinity, 0);
            nestedHits = Query(later, NearQuery).Hits;
            throw new InvalidOperationException("Result callback failed.");
        };

        await Assert.That(() => VisualTreeHelper.HitTest(root, null, fail, parameters)).Throws<InvalidOperationException>();

        later.Offset = new(0, 0);
        List<DependencyObject> hits = [];
        VisualTreeHelper.HitTest(
            root,
            null,
            result =>
            {
                hits.Add(result.VisualHit);
                return HitTestResultBehavior.Continue;
            },
            parameters);

        await AssertOrder(nestedHits, later);
        await AssertOrder(hits, foreground, later);
        await Assert.That(parameters.HitGeometry.Bounds).IsEqualTo(NearQuery);
    }

    /// <summary>Checks which visuals triggered callbacks and in what order.</summary>
    /// <param name="actual">The visual sequence recorded by the callback.</param>
    /// <param name="expected">The visuals expected in callback order.</param>
    /// <returns>A task representing the ordered comparison.</returns>
    private static async Task AssertOrder(List<DependencyObject> actual, params DependencyObject[] expected)
    {
        await Assert.That(actual.Count).IsEqualTo(expected.Length);
        for (var index = 0; index < expected.Length; index++)
        {
            await Assert.That(actual[index]).IsSameReferenceAs(expected[index]);
        }
    }

    /// <summary>Creates a drawing visual that retains a filled rectangle.</summary>
    /// <param name="rectangle">The rectangle to retain.</param>
    /// <returns>The populated drawing visual.</returns>
    private static DrawingVisual Drawing(Rect rectangle)
    {
        var visual = new DrawingVisual();
        Draw(visual, rectangle);
        return visual;
    }

    /// <summary>Creates a chain whose inverse offsets cancel before the final one is appended.</summary>
    /// <param name="rectangle">The leaf drawing in its local coordinates.</param>
    /// <returns>The root and the leaf reached through three placements.</returns>
    private static (ContainerVisual Root, DrawingVisual Leaf) CreateCancellationTree(Rect rectangle)
    {
        const double LargeOffset = 1e16;
        var root = new ContainerVisual();
        var outer = new ContainerVisual { Offset = new(-LargeOffset, 0) };
        var inner = new ContainerVisual { Offset = new(LargeOffset, 0) };
        var leaf = Drawing(rectangle);
        leaf.Offset = new(-1, 0);
        _ = inner.Children.Add(leaf);
        _ = outer.Children.Add(inner);
        _ = root.Children.Add(outer);
        return (root, leaf);
    }

    /// <summary>Replaces a drawing visual's content with a filled rectangle.</summary>
    /// <param name="visual">The visual receiving the drawing.</param>
    /// <param name="rectangle">The rectangle to draw.</param>
    private static void Draw(DrawingVisual visual, Rect rectangle)
    {
        using var context = visual.RenderOpen();
        context.DrawRectangle(Brushes.Red, null, rectangle);
    }

    /// <summary>Collects filter and result callbacks for a rectangular geometry query.</summary>
    /// <param name="root">The visual in whose coordinates the query starts.</param>
    /// <param name="rectangle">The query geometry in root coordinates.</param>
    /// <param name="onHit">The optional action to take when a hit is reported.</param>
    /// <param name="point">Whether to query just the top-left point of the rectangle.</param>
    /// <returns>The ordered list of filtered visuals and the ordered list of hits.</returns>
    private static (List<DependencyObject> Filters, List<DependencyObject> Hits) Query(
        Visual root,
        Rect rectangle,
        Action<DependencyObject>? onHit = null,
        bool point = false)
    {
        List<DependencyObject> filters = [];
        List<DependencyObject> hits = [];
        VisualTreeHelper.HitTest(
            root,
            visual =>
            {
                filters.Add(visual);
                return HitTestFilterBehavior.Continue;
            },
            result =>
            {
                hits.Add(result.VisualHit);
                onHit?.Invoke(result.VisualHit);
                return HitTestResultBehavior.Continue;
            },
            point ? new PointHitTestParameters(rectangle.TopLeft) : new GeometryHitTestParameters(new RectangleGeometry(rectangle)));
        return (filters, hits);
    }
}
