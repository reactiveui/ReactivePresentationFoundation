// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks hit-test traversal for empty built-in visual trees and populated trees.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class VisualTreeHelperEmptySubtreeTests
{
    /// <summary>Empty-tree pruning still rejects hit testing from a foreign dispatcher thread.</summary>
    /// <param name="geometry">Whether to test a geometry instead of a point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmptyTreeHitTestRejectsForeignThread(bool geometry)
    {
        const int TimeoutSeconds = 10;
        var root = new ContainerVisual();
        var ownerAccess = root.CheckAccess();
        var foreignAccess = true;
        var enteredHitTest = false;
        var filterCalls = 0;
        var resultCalls = 0;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                foreignAccess = root.CheckAccess();
                HitTestParameters parameters = geometry
                    ? new GeometryHitTestParameters(new RectangleGeometry(new Rect(1, 1, 1, 1)))
                    : new PointHitTestParameters(new Point(1, 1));
                enteredHitTest = true;
                VisualTreeHelper.HitTest(
                    root,
                    _ =>
                    {
                        filterCalls++;
                        return HitTestFilterBehavior.Continue;
                    },
                    _ =>
                    {
                        resultCalls++;
                        return HitTestResultBehavior.Continue;
                    },
                    parameters);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        thread.Start();
        var completed = thread.Join(TimeSpan.FromSeconds(TimeoutSeconds));

        await Assert.That(completed).IsTrue();
        await Assert.That(ownerAccess).IsTrue();
        await Assert.That(foreignAccess).IsFalse();
        await Assert.That(enteredHitTest).IsTrue();
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(filterCalls).IsEqualTo(0);
        await Assert.That(resultCalls).IsEqualTo(0);
    }

    /// <summary>An empty built-in tree is pruned before its root filter is called.</summary>
    /// <param name="drawingRoot">Whether the root is a drawing visual.</param>
    /// <param name="nested">Whether the root contains empty built-in descendants.</param>
    /// <param name="geometry">Whether to test a geometry instead of a point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(false, false, true)]
    [Arguments(false, true, false)]
    [Arguments(false, true, true)]
    [Arguments(true, false, false)]
    [Arguments(true, false, true)]
    [Arguments(true, true, false)]
    [Arguments(true, true, true)]
    public async Task EmptyBuiltInTreeSkipsFilter(bool drawingRoot, bool nested, bool geometry)
    {
        ContainerVisual root = drawingRoot ? new DrawingVisual() : new ContainerVisual();
        if (nested)
        {
            var child = new ContainerVisual();
            _ = child.Children.Add(new DrawingVisual());
            _ = root.Children.Add(child);
        }

        var (filters, hits) = Query(root, geometry);

        await Assert.That(filters.Count).IsEqualTo(0);
        await Assert.That(hits.Count).IsEqualTo(0);
    }

    /// <summary>Empty child slots contribute no hit-test bounds at either tree level.</summary>
    /// <param name="drawingRoot">Whether the root is a drawing visual.</param>
    /// <param name="geometry">Whether to test a geometry instead of a point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task EmptyChildSlotsDoNotPreventPruning(bool drawingRoot, bool geometry)
    {
        const int RootSlots = 2;
        ContainerVisual root = drawingRoot ? new DrawingVisual() : new ContainerVisual();
        var child = new ContainerVisual();
        _ = child.Children.Add(null!);
        _ = root.Children.Add(null!);
        _ = root.Children.Add(child);

        await Assert.That(root.Children.Count).IsEqualTo(RootSlots);
        await Assert.That(root.Children[0]).IsNull();
        await Assert.That(child.Children.Count).IsEqualTo(1);
        await Assert.That(child.Children[0]).IsNull();

        var (filters, hits) = Query(root, geometry);

        await Assert.That(filters.Count).IsEqualTo(0);
        await Assert.That(hits.Count).IsEqualTo(0);
    }

    /// <summary>A populated built-in drawing tree remains reachable during traversal.</summary>
    /// <param name="nested">Whether the drawing is a descendant of an empty container.</param>
    /// <param name="geometry">Whether to test a geometry instead of a point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task PopulatedBuiltInTreeIsNotPruned(bool nested, bool geometry)
    {
        const int NestedFilterCount = 2;
        var drawing = new DrawingVisual();
        DrawRectangle(drawing);
        ContainerVisual root = drawing;
        if (nested)
        {
            root = new();
            _ = root.Children.Add(drawing);
        }

        var (filters, hits) = Query(root, geometry);

        await Assert.That(filters.Count).IsEqualTo(nested ? NestedFilterCount : 1);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        if (nested)
        {
            await Assert.That(filters[1]).IsSameReferenceAs(drawing);
        }

        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(drawing);
    }

    /// <summary>A custom drawing visual with retained ink remains reachable from a built-in parent.</summary>
    /// <param name="geometry">Whether to test a geometry instead of a point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PopulatedCustomDescendantIsNotPruned(bool geometry)
    {
        const int ExpectedFilters = 2;
        var root = new ContainerVisual();
        var drawing = new CustomDrawingVisual();
        DrawRectangle(drawing);
        _ = root.Children.Add(drawing);

        var (filters, hits) = Query(root, geometry);

        await Assert.That(filters.Count).IsEqualTo(ExpectedFilters);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(filters[1]).IsSameReferenceAs(drawing);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(drawing);
        await Assert.That(drawing.Calls).IsEqualTo(1);
    }

    /// <summary>A custom visual without own ink still exposes a populated descendant.</summary>
    /// <param name="geometry">Whether to test a geometry instead of a point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmptyCustomVisualWithPopulatedChildIsNotPruned(bool geometry)
    {
        const int ExpectedFilters = 3;
        const int ExpectedHits = 2;
        var root = new ContainerVisual();
        var custom = new CustomDrawingVisual();
        var drawing = new DrawingVisual();
        DrawRectangle(drawing);
        _ = custom.Children.Add(drawing);
        _ = root.Children.Add(custom);

        var (filters, hits) = Query(root, geometry);

        await Assert.That(filters.Count).IsEqualTo(ExpectedFilters);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(filters[1]).IsSameReferenceAs(custom);
        await Assert.That(filters[2]).IsSameReferenceAs(drawing);
        await Assert.That(hits.Count).IsEqualTo(ExpectedHits);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(drawing);
        await Assert.That(hits[1].VisualHit).IsSameReferenceAs(custom);
        await Assert.That(custom.Calls).IsEqualTo(1);
    }

    /// <summary>Draws a rectangle that contains both test queries.</summary>
    /// <param name="visual">The visual to populate.</param>
    private static void DrawRectangle(DrawingVisual visual)
    {
        const int Extent = 10;
        using var drawing = visual.RenderOpen();
        drawing.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
    }

    /// <summary>Records the filters and results for a point or a geometry query.</summary>
    /// <param name="root">The root visual.</param>
    /// <param name="geometry">Whether to query a geometry.</param>
    /// <returns>The recorded filter invocations and hit results.</returns>
    private static (List<DependencyObject> Filters, List<HitTestResult> Hits) Query(Visual root, bool geometry)
    {
        List<DependencyObject> filters = [];
        List<HitTestResult> hits = [];
        HitTestParameters parameters = geometry
            ? new GeometryHitTestParameters(new RectangleGeometry(new Rect(1, 1, 1, 1)))
            : new PointHitTestParameters(new Point(1, 1));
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
            parameters);
        return (filters, hits);
    }

    /// <summary>Exposes dispatch to user-defined hit-test overrides.</summary>
    private sealed class CustomDrawingVisual : DrawingVisual
    {
        /// <summary>Gets the number of dispatched hit tests.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        protected override HitTestResult HitTestCore(PointHitTestParameters hitTestParameters)
        {
            Calls++;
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
