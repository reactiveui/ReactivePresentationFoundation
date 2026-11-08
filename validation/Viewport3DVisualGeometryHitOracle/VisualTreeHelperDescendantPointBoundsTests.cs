// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks point-hit traversal of individual descendant bounds.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class VisualTreeHelperDescendantPointBoundsTests
{
    /// <summary>Two related callbacks, or the scale factor.</summary>
    private const int Two = 2;

    /// <summary>Three related callbacks, or the child extent.</summary>
    private const int Three = 3;

    /// <summary>The clip extent.</summary>
    private const int Four = 4;

    /// <summary>The rectangle extent.</summary>
    private const int Five = 5;

    /// <summary>The gap coordinate and group offset.</summary>
    private const int Ten = 10;

    /// <summary>The transformed query coordinate.</summary>
    private const int Fourteen = 14;

    /// <summary>A query beyond the transformed clip.</summary>
    private const int Nineteen = 19;

    /// <summary>The second rectangle's coordinate.</summary>
    private const int Twenty = 20;

#if !NATIVE_WPF
    /// <summary>Stores the callback resource on a retained transform.</summary>
    private static readonly DependencyProperty ProbeProperty = DependencyProperty.RegisterAttached(
        "Probe",
        typeof(ProbeFreezable),
        typeof(VisualTreeHelperDescendantPointBoundsTests),
        new(null));

#endif
    /// <summary>Only the child whose bounds contain the point receives a filter callback.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PointPrunesNonoverlappingSiblingAndPreservesCallbackOrder()
    {
        var root = new ContainerVisual();
        var left = Drawing(new(0, 0, Five, Five));
        var right = Drawing(new(Twenty, 0, Five, Five));
        _ = root.Children.Add(left);
        _ = root.Children.Add(right);

        var (filters, hits) = Query(root, new(1, 1));
        await Assert.That(filters.Count).IsEqualTo(Two);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(filters[1]).IsSameReferenceAs(left);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0]).IsSameReferenceAs(left);
    }

#if !NATIVE_WPF
    /// <summary>Skipping the root drawing still tests its child drawing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PointFilterSkipSelfStillReportsChildHit()
    {
        var root = Drawing(new(0, 0, Five, Five));
        var child = Drawing(new(0, 0, Five, Five));
        _ = root.Children.Add(child);

        var (filters, hits) = QueryWithParameters(
            root,
            new PointHitTestParameters(new(1, 1)),
            visual => ReferenceEquals(visual, root) ? HitTestFilterBehavior.ContinueSkipSelf : HitTestFilterBehavior.Continue);

        await Assert.That(filters.Count).IsEqualTo(Two);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(filters[1]).IsSameReferenceAs(child);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0]).IsSameReferenceAs(child);
    }

#endif
    /// <summary>The union of separated children includes their gap at the parent only.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PointInUnionGapFiltersParentWithoutVisitingChildren()
    {
        var root = new ContainerVisual();
        _ = root.Children.Add(Drawing(new(0, 0, Five, Five)));
        _ = root.Children.Add(Drawing(new(Twenty, 0, Five, Five)));

        var (filters, hits) = Query(root, new(Ten, 1));
        await Assert.That(filters.Count).IsEqualTo(1);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(hits.Count).IsEqualTo(0);
    }

    /// <summary>Frozen transforms, clips and offsets are considered at each level.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PointUsesNestedFrozenTransformClipAndOffsets()
    {
        var root = new ContainerVisual();
        var group = new ContainerVisual { Offset = new(Ten, 0) };
        var transform = new MatrixTransform(new Matrix(Two, 0, 0, Two, 0, 0));
        transform.Freeze();
        group.Transform = transform;
        var clip = new RectangleGeometry(new(0, 0, Four, Four));
        clip.Freeze();
        group.Clip = clip;
        var inside = Drawing(new(0, 0, Three, Three));
        inside.Offset = new(1, 0);
        var outside = Drawing(new(0, 0, Three, Three));
        outside.Offset = new(Ten, 0);
        _ = group.Children.Add(inside);
        _ = group.Children.Add(outside);
        _ = root.Children.Add(group);

        var (filters, hits) = Query(root, new(Fourteen, Two));
        var (clippedFilters, clippedHits) = Query(root, new(Nineteen, Two));
        await Assert.That(filters.Count).IsEqualTo(Three);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(filters[1]).IsSameReferenceAs(group);
        await Assert.That(filters[Two]).IsSameReferenceAs(inside);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0]).IsSameReferenceAs(inside);
        await Assert.That(clippedFilters.Count).IsEqualTo(0);
        await Assert.That(clippedHits.Count).IsEqualTo(0);
    }

    /// <summary>A direct child query refreshes its bounds for the suspended traversal.</summary>
    /// <param name="geometry">Whether the nested query uses geometry.</param>
    /// <param name="ellipse">Whether the new drawing uses an unsupported bounds command.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, false)]
#if !NATIVE_WPF
    [Arguments(true, false)]
    [Arguments(false, true)]
#endif
    public async Task DirectChildNestedQueryRefreshesBoundsForOuterTraversal(bool geometry, bool ellipse)
    {
        var root = new ContainerVisual();
        var later = new DrawingVisual();
        var foreground = Drawing(new(0, 0, Five, Five));
        _ = root.Children.Add(later);
        _ = root.Children.Add(foreground);
        List<DependencyObject> filters = [];
        List<DependencyObject> hits = [];
        List<DependencyObject> nestedFilters = [];
        List<DependencyObject> nestedHits = [];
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
                if (ReferenceEquals(result.VisualHit, foreground))
                {
                    if (ellipse)
                    {
                        using var drawing = later.RenderOpen();
                        drawing.DrawEllipse(Brushes.Red, null, new(1, 1), 1, 1);
                    }
                    else
                    {
                        Draw(later, new(0, 0, Five, Five));
                    }

                    var parameters = geometry
                        ? (HitTestParameters)new GeometryHitTestParameters(new RectangleGeometry(new Rect(1, 1, 1, 1)))
                        : new PointHitTestParameters(new Point(1, 1));
                    (nestedFilters, nestedHits) = QueryWithParameters(later, parameters);
                }

                return HitTestResultBehavior.Continue;
            },
            new PointHitTestParameters(new(1, 1)));

        await Assert.That(nestedFilters.Count).IsEqualTo(1);
        await Assert.That(nestedFilters[0]).IsSameReferenceAs(later);
        await Assert.That(nestedHits.Count).IsEqualTo(1);
        await Assert.That(filters.Count).IsEqualTo(Three);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(filters[1]).IsSameReferenceAs(foreground);
        await Assert.That(filters[Two]).IsSameReferenceAs(later);
        await Assert.That(hits.Count).IsEqualTo(Two);
        await Assert.That(hits[0]).IsSameReferenceAs(foreground);
        await Assert.That(hits[1]).IsSameReferenceAs(later);
    }

    /// <summary>A newly attached drawing retains empty bounds until a hit test precomputes it.</summary>
    /// <param name="refresh">Whether to hit test the replacement while the outer query is suspended.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReplacementInPendingChildSlotUsesItsRetainedBounds(bool refresh)
    {
        var root = new ContainerVisual();
        var foreground = Drawing(new(0, 0, Five, Five));
        var replacement = Drawing(new(0, 0, Five, Five));
        _ = root.Children.Add(new DrawingVisual());
        _ = root.Children.Add(foreground);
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
                if (ReferenceEquals(result.VisualHit, foreground))
                {
                    root.Children.RemoveAt(0);
                    root.Children.Insert(0, replacement);
                    if (refresh)
                    {
                        _ = VisualTreeHelper.HitTest(replacement, new(1, 1));
                    }
                }

                return HitTestResultBehavior.Continue;
            },
            new PointHitTestParameters(new(1, 1)));

        var (nextFilters, nextHits) = Query(root, new(1, 1));
        await Assert.That(filters.Contains(replacement)).IsEqualTo(refresh);
        await Assert.That(hits.Contains(replacement)).IsEqualTo(refresh);
        await Assert.That(nextFilters.Contains(replacement)).IsTrue();
        await Assert.That(nextHits.Contains(replacement)).IsTrue();
    }

    /// <summary>Freezing placement in place permits the next query to determine descendant bounds.</summary>
    /// <param name="useClip">Whether to freeze a clip rather than a transform.</param>
    /// <param name="queryWhileEmpty">Whether to precompute before the tree contains drawing.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task FrozenPlacementMakesPreviouslyUnknownDescendantBoundsAvailable(bool useClip, bool queryWhileEmpty)
    {
        var root = new ContainerVisual();
        var branch = new ContainerVisual();
        var near = new DrawingVisual();
        var far = new DrawingVisual();
        _ = branch.Children.Add(far);
        _ = root.Children.Add(near);
        _ = root.Children.Add(branch);
        if (queryWhileEmpty)
        {
            _ = Query(root, new(1, 1));
        }

        Draw(near, new(0, 0, Five, Five));
        Draw(far, new(Twenty, 0, Five, Five));
        Freezable resource;
        if (useClip)
        {
            var clip = new RectangleGeometry(new(0, 0, Twenty + Five, Five));
            far.Clip = clip;
            resource = clip;
        }
        else
        {
            var transform = new MatrixTransform(Matrix.Identity);
            far.Transform = transform;
            resource = transform;
        }

        _ = Query(root, new(1, 1));
        resource.Freeze();

        var (filters, hits) = Query(root, new(1, 1));
        await Assert.That(filters.Count).IsEqualTo(Two);
        await Assert.That(filters[1]).IsSameReferenceAs(near);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0]).IsSameReferenceAs(near);
    }

#if !NATIVE_WPF
    /// <summary>Publishing drawing in a separate tree does not invalidate the active tree's bounds snapshot.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnrelatedDrawingPublicationAllowsRetryAfterPlacementFreezes()
    {
        var root = new ContainerVisual();
        var near = new DrawingVisual();
        var far = new DrawingVisual();
        _ = root.Children.Add(near);
        _ = root.Children.Add(far);
        _ = Query(root, new(1, 1));
        Draw(near, new(0, 0, Five, Five));
        Draw(far, new(Twenty, 0, Five, Five));

        var probe = new ProbeFreezable();
        var transform = new MatrixTransform();
        transform.SetValue(ProbeProperty, probe);
        far.Transform = transform;

        var unrelatedRoot = new ContainerVisual();
        var unrelated = new DrawingVisual();
        _ = unrelatedRoot.Children.Add(unrelated);
        using var drawing = unrelated.RenderOpen();
        drawing.DrawRectangle(Brushes.Red, null, new(0, 0, Five, Five));
        probe.Invoke = () =>
        {
            probe.Invoke = null;
            drawing.Close();
        };

        var (beforeFreeze, _) = Query(root, new(1, 1));
        transform.Freeze();
        var (filters, hits) = Query(root, new(1, 1));
        var (_, unrelatedHits) = Query(unrelatedRoot, new(1, 1));
        await Assert.That(unrelatedHits.Contains(unrelated)).IsTrue();
        await Assert.That(beforeFreeze.Contains(far)).IsTrue();
        await Assert.That(filters.Count).IsEqualTo(Two);
        await Assert.That(filters[1]).IsSameReferenceAs(near);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0]).IsSameReferenceAs(near);
    }

#endif
    /// <summary>Drawings in a derived visual still participate in point hit testing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DerivedDrawingVisualRetainsPositiveHit()
    {
        var root = new ContainerVisual();
        var derived = new CustomDrawingVisual();
        Draw(derived, new(0, 0, Five, Five));
        _ = root.Children.Add(derived);
        var (filters, hits) = Query(root, new(1, 1));
        await Assert.That(filters.Count).IsEqualTo(Two);
        await Assert.That(filters[1]).IsSameReferenceAs(derived);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0]).IsSameReferenceAs(derived);
    }

    /// <summary>Creates a visual with a filled rectangle.</summary>
    /// <param name="rectangle">The rectangle to draw.</param>
    /// <returns>The drawing visual.</returns>
    private static DrawingVisual Drawing(Rect rectangle)
    {
        var visual = new DrawingVisual();
        Draw(visual, rectangle);
        return visual;
    }

    /// <summary>Replaces a visual's content.</summary>
    /// <param name="visual">The visual to draw into.</param>
    /// <param name="rectangle">The filled rectangle.</param>
    private static void Draw(DrawingVisual visual, Rect rectangle)
    {
        using var context = visual.RenderOpen();
        context.DrawRectangle(Brushes.Red, null, rectangle);
    }

    /// <summary>Collects callbacks from a point query.</summary>
    /// <param name="root">The query root.</param>
    /// <param name="point">The point in root coordinates.</param>
    /// <returns>The filtered visuals and hit visuals.</returns>
    private static (List<DependencyObject> Filters, List<DependencyObject> Hits) Query(Visual root, Point point) =>
        QueryWithParameters(root, new PointHitTestParameters(point));

    /// <summary>Collects callbacks using the supplied query parameters.</summary>
    /// <param name="root">The query root.</param>
    /// <param name="parameters">The point or geometry query.</param>
    /// <param name="filter">The optional behavior to apply after recording a filter callback.</param>
    /// <returns>The filtered visuals and hit visuals.</returns>
    private static (List<DependencyObject> Filters, List<DependencyObject> Hits) QueryWithParameters(
        Visual root,
        HitTestParameters parameters,
        HitTestFilterCallback? filter = null)
    {
        List<DependencyObject> filters = [];
        List<DependencyObject> hits = [];
        VisualTreeHelper.HitTest(
            root,
            visual =>
            {
                filters.Add(visual);
                return filter?.Invoke(visual) ?? HitTestFilterBehavior.Continue;
            },
            hit =>
            {
                hits.Add(hit.VisualHit);
                return HitTestResultBehavior.Continue;
            },
            parameters);
        return (filters, hits);
    }

    /// <summary>A visual type outside the exact built-in types.</summary>
    private sealed class CustomDrawingVisual : DrawingVisual;

#if !NATIVE_WPF
    /// <summary>Invokes an armed operation during the transform's freeze check.</summary>
    private sealed class ProbeFreezable : Freezable
    {
        /// <summary>Gets or sets the operation to invoke during a check.</summary>
        public Action? Invoke { get; set; }

        /// <inheritdoc/>
        protected override bool FreezeCore(bool isChecking)
        {
            Invoke?.Invoke();
            return base.FreezeCore(isChecking);
        }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new ProbeFreezable();
    }
#endif
}
