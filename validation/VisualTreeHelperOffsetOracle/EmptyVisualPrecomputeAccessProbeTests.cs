// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks the visual write restrictions during a resource check.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class EmptyVisualPrecomputeAccessProbeTests
{
    /// <summary>The size of the rectangles published by pre-opened drawing contexts.</summary>
    private const double DrawingSize = 10;

    /// <summary>Stores the resource that invokes a visual operation from its freeze check.</summary>
    private static readonly DependencyProperty ProbeProperty = DependencyProperty.RegisterAttached("Probe", typeof(ProbeFreezable), typeof(EmptyVisualPrecomputeAccessProbeTests), new(null));

    /// <summary>Describes the operation attempted from the freeze check.</summary>
    public enum Operation
    {
        /// <summary>Queries the current visual.</summary>
        QuerySameRoot,

        /// <summary>Queries a distinct visual on the same dispatcher.</summary>
        QueryDistinctRoot,

        /// <summary>Measures retained content on the same dispatcher.</summary>
        ReadContentBounds,

        /// <summary>Measures descendant bounds on the same dispatcher.</summary>
        ReadDescendantBounds,

        /// <summary>Measures three-dimensional content on the same dispatcher.</summary>
        ReadContentBounds3D,

        /// <summary>Measures three-dimensional descendant bounds on the same dispatcher.</summary>
        ReadDescendantBounds3D,

        /// <summary>Changes the current visual's offset.</summary>
        ChangeOffset,

        /// <summary>Changes the current visual's opacity.</summary>
        ChangeOpacity,

        /// <summary>Changes the current visual's bitmap cache.</summary>
        ChangeCacheMode,

        /// <summary>Attaches a new child to the current visual.</summary>
        AddChild,

        /// <summary>Opens a drawing session on another visual.</summary>
        OpenDrawing,
    }

    /// <summary>The precompute scope rejects nested queries and direct visual writes.</summary>
    /// <param name="operation">The operation attempted by the resource.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(Operation.QuerySameRoot)]
    [Arguments(Operation.QueryDistinctRoot)]
    [Arguments(Operation.ReadContentBounds)]
    [Arguments(Operation.ReadDescendantBounds)]
    [Arguments(Operation.ReadContentBounds3D)]
    [Arguments(Operation.ReadDescendantBounds3D)]
    [Arguments(Operation.ChangeOffset)]
    [Arguments(Operation.ChangeOpacity)]
    [Arguments(Operation.ChangeCacheMode)]
    [Arguments(Operation.AddChild)]
    [Arguments(Operation.OpenDrawing)]
    public async Task PrecomputeDisallowsVisualWritesAndNestedHitTests(Operation operation)
    {
        var probe = new ProbeFreezable();
        var transform = new MatrixTransform();
        transform.SetValue(ProbeProperty, probe);
        var root = new ContainerVisual { Transform = transform };
        var distinct = new ContainerVisual();
        var model = new ModelVisual3D();
        var drawing = new DrawingVisual();
        var cache = new BitmapCache();
        probe.Invoke = operation switch
        {
            Operation.QuerySameRoot => () => _ = VisualTreeHelper.HitTest(root, new(0, 0)),
            Operation.QueryDistinctRoot => () => _ = VisualTreeHelper.HitTest(distinct, new(0, 0)),
            Operation.ReadContentBounds => () => _ = VisualTreeHelper.GetContentBounds(distinct),
            Operation.ReadDescendantBounds => () => _ = VisualTreeHelper.GetDescendantBounds(distinct),
            Operation.ReadContentBounds3D => () => _ = VisualTreeHelper.GetContentBounds(model),
            Operation.ReadDescendantBounds3D => () => _ = VisualTreeHelper.GetDescendantBounds(model),
            Operation.ChangeOffset => () => root.Offset = new(1, 0),
            Operation.ChangeOpacity => () => root.Opacity = 0,
            Operation.ChangeCacheMode => () => root.CacheMode = cache,
            Operation.AddChild => () => _ = root.Children.Add(distinct),
            Operation.OpenDrawing => () => drawing.RenderOpen().Close(),
            _ => throw new ArgumentOutOfRangeException(nameof(operation)),
        };

        Exception? failure = null;
        try
        {
            _ = VisualTreeHelper.HitTest(root, new(0, 0));
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        var childCount = root.Children.Count;
        var offset = root.Offset;
        var opacity = root.Opacity;
        var cacheMode = root.CacheMode;
        var calls = probe.Calls;
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(childCount).IsEqualTo(0);
        await Assert.That(offset).IsEqualTo(new(0, 0));
        await Assert.That(opacity).IsEqualTo(1.0);
        await Assert.That(cacheMode).IsNull();
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>A 3D ray query cannot reenter the active visual precompute scope.</summary>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    public async Task PrecomputeDisallowsNestedRayHitTest()
    {
        var probe = new ProbeFreezable();
        var transform = new MatrixTransform();
        transform.SetValue(ProbeProperty, probe);
        var root = new ContainerVisual { Transform = transform };
        var model = new ModelVisual3D();
        var ray = new RayHitTestParameters(default, new Vector3D(0, 0, 1));
        probe.Invoke = () => VisualTreeHelper.HitTest(model, null, static _ => HitTestResultBehavior.Continue, ray);

        await Assert.That(() => QueryDrawing(root, false)).Throws<InvalidOperationException>();
        await Assert.That(probe.Calls).IsEqualTo(1);
    }

    /// <summary>A drawing context acquired before precompute can publish during the resource check.</summary>
    /// <param name="pendingChild">Whether precompute has yet to reach the drawing visual.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PrecomputeAllowsClosingPreviouslyOpenedDrawingContext(bool pendingChild)
    {
        var probe = new ProbeFreezable();
        var transform = new MatrixTransform();
        transform.SetValue(ProbeProperty, probe);
        var drawingVisual = new DrawingVisual();
        ContainerVisual root = drawingVisual;
        if (pendingChild)
        {
            root = new();
            _ = root.Children.Add(new ContainerVisual { Transform = transform });
            _ = root.Children.Add(drawingVisual);
        }
        else
        {
            root.Transform = transform;
        }

        using var drawing = drawingVisual.RenderOpen();
        drawing.DrawRectangle(Brushes.Black, null, new(0, 0, DrawingSize, DrawingSize));
        probe.Invoke = () =>
        {
            probe.Invoke = null;
            drawing.Close();
        };

        var first = VisualTreeHelper.HitTest(root, new(1, 1));
        var second = VisualTreeHelper.HitTest(root, new(1, 1));
        await Assert.That(first?.VisualHit).IsEqualTo(pendingChild ? drawingVisual : null);
        await Assert.That(second?.VisualHit).IsEqualTo(drawingVisual);
        await Assert.That(probe.Calls).IsEqualTo(1);
    }

    /// <summary>A dirty drawing published after its inner check recomputes on a direct hit test.</summary>
    /// <param name="nested">Whether a previously visited child is the published drawing.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LateDrawingPublicationRechecksDirtyVisualResources(bool nested)
    {
        var drawingProbe = new ProbeFreezable();
        var drawingTransform = new MatrixTransform();
        drawingTransform.SetValue(ProbeProperty, drawingProbe);
        var drawingVisual = new DrawingVisual { Transform = drawingTransform };
        ContainerVisual root = drawingVisual;
        var closingProbe = drawingProbe;
        if (nested)
        {
            closingProbe = new();
            var closingTransform = new MatrixTransform();
            closingTransform.SetValue(ProbeProperty, closingProbe);
            root = new();
            _ = root.Children.Add(drawingVisual);
            _ = root.Children.Add(new ContainerVisual { Transform = closingTransform });
        }

        using var drawing = drawingVisual.RenderOpen();
        drawing.DrawRectangle(Brushes.Black, null, new(0, 0, DrawingSize, DrawingSize));
        closingProbe.Invoke = () => drawing.Close();
        var first = QueryDrawing(root, false);

        var expected = new InvalidOperationException("The published drawing's resource check failed.");
        drawingProbe.Invoke = () => throw expected;
        var actual = await Assert.That(() => QueryDrawing(drawingVisual, false)).Throws<InvalidOperationException>();
        drawingProbe.Invoke = null;
        var recovered = QueryDrawing(drawingVisual, false);
        await Assert.That(first).IsNull();
        await Assert.That(ReferenceEquals(actual, expected)).IsTrue();
        await Assert.That(recovered).IsEqualTo(drawingVisual);
    }

    /// <summary>Ordinary traversal sees drawings reparented with previously empty cached bounds.</summary>
    /// <param name="geometry">Whether to query using a geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReparentedDrawingParticipatesInOrdinaryTraversal(bool geometry)
    {
        var original = new ContainerVisual();
        var destination = new ContainerVisual();
        var moving = new DrawingVisual();
        var fresh = new DrawingVisual();
        _ = original.Children.Add(moving);
        var originalEmpty = QueryDrawing(original, geometry);
        var destinationEmpty = QueryDrawing(destination, geometry);

        using (var context = moving.RenderOpen())
        {
            context.DrawRectangle(Brushes.Black, null, new(0, 0, DrawingSize, DrawingSize));
        }

        using (var context = fresh.RenderOpen())
        {
            context.DrawRectangle(Brushes.Black, null, new(DrawingSize, DrawingSize, DrawingSize, DrawingSize));
        }

        original.Children.Remove(moving);
        _ = destination.Children.Add(fresh);
        _ = destination.Children.Add(moving);
        var fromOriginal = QueryDrawing(original, geometry);
        var fromDestination = QueryDrawing(destination, geometry);

        await Assert.That(originalEmpty).IsNull();
        await Assert.That(destinationEmpty).IsNull();
        await Assert.That(fromOriginal).IsNull();
        await Assert.That(fromDestination).IsEqualTo(moving);
    }

    /// <summary>A pending drawing does not bypass the outer checks of remaining visuals.</summary>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    public async Task DrawingPublishedDuringPrecomputeStillChecksRootResources()
    {
        var rootProbe = new ProbeFreezable();
        var rootTransform = new MatrixTransform();
        rootTransform.SetValue(ProbeProperty, rootProbe);
        var root = new ContainerVisual { Transform = rootTransform };
        var closingProbe = new ProbeFreezable();
        var closingTransform = new MatrixTransform();
        closingTransform.SetValue(ProbeProperty, closingProbe);
        _ = root.Children.Add(new ContainerVisual { Transform = closingTransform });
        var drawingVisual = new DrawingVisual();
        _ = root.Children.Add(drawingVisual);

        using var drawing = drawingVisual.RenderOpen();
        drawing.DrawRectangle(Brushes.Black, null, new(0, 0, DrawingSize, DrawingSize));
        closingProbe.Invoke = () =>
        {
            closingProbe.Invoke = null;
            drawing.Close();
        };
        var expected = new InvalidOperationException("Root transform check failed.");
        rootProbe.Invoke = () => throw expected;

        var actual = await Assert.That(() => VisualTreeHelper.HitTest(root, new(1, 1))).Throws<InvalidOperationException>();
        await Assert.That(ReferenceEquals(actual, expected)).IsTrue();
        await Assert.That(closingProbe.Calls).IsEqualTo(1);
        await Assert.That(rootProbe.Calls).IsEqualTo(1);
    }

    /// <summary>Publishing a drawing before a child failure does not bypass precompute on retry.</summary>
    /// <param name="geometry">Whether to query using a geometry.</param>
    /// <param name="nestedRoot">Whether to start by querying an ancestor of the retried subtree.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task RetryChecksChildResourcesAfterDrawingWasPublished(bool geometry, bool nestedRoot)
    {
        var closingProbe = new ProbeFreezable();
        var closingTransform = new MatrixTransform();
        closingTransform.SetValue(ProbeProperty, closingProbe);
        var failingProbe = new ProbeFreezable();
        var failingTransform = new MatrixTransform();
        failingTransform.SetValue(ProbeProperty, failingProbe);
        var pending = new DrawingVisual();
        var root = new ContainerVisual();
        _ = root.Children.Add(new ContainerVisual { Transform = closingTransform });
        _ = root.Children.Add(pending);
        _ = root.Children.Add(new ContainerVisual { Transform = failingTransform });
        var firstRoot = root;
        if (nestedRoot)
        {
            firstRoot = new();
            _ = firstRoot.Children.Add(root);
        }

        using var drawing = pending.RenderOpen();
        drawing.DrawRectangle(Brushes.Black, null, new(0, 0, DrawingSize, DrawingSize));
        closingProbe.Invoke = () =>
        {
            closingProbe.Invoke = null;
            drawing.Close();
        };
        var expected = new InvalidOperationException("The child resource check failed.");
        failingProbe.Invoke = () => throw expected;

        var first = await Assert.That(() => QueryDrawing(firstRoot, geometry)).Throws<InvalidOperationException>();
        var retry = await Assert.That(() => QueryDrawing(root, geometry)).Throws<InvalidOperationException>();
        failingProbe.Invoke = null;
        var recovered = QueryDrawing(root, geometry);
        await Assert.That(ReferenceEquals(first, expected)).IsTrue();
        await Assert.That(ReferenceEquals(retry, expected)).IsTrue();
        await Assert.That(recovered).IsEqualTo(pending);
        await Assert.That(closingProbe.Calls).IsEqualTo(1);
    }

    /// <summary>Content published after a visual was visited stays out of hit tests while the root is clean.</summary>
    /// <param name="geometry">Whether to query using a geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DrawingPublishedAfterItsVisualWasVisitedWaitsUntilRootIsDirty(bool geometry)
    {
        const double FarOffset = 20;
        var root = new ContainerVisual();
        var visited = new DrawingVisual();
        var pending = new DrawingVisual();
        var probe = new ProbeFreezable();
        var transform = new MatrixTransform();
        transform.SetValue(ProbeProperty, probe);
        _ = root.Children.Add(visited);
        _ = root.Children.Add(new ContainerVisual { Transform = transform });
        _ = root.Children.Add(pending);

        using var visitedContext = visited.RenderOpen();
        using var pendingContext = pending.RenderOpen();
        visitedContext.DrawRectangle(Brushes.Black, null, new(0, 0, DrawingSize, DrawingSize));
        pendingContext.DrawRectangle(Brushes.Black, null, new(FarOffset, FarOffset, DrawingSize, DrawingSize));
        probe.Invoke = () =>
        {
            probe.Invoke = null;
            visitedContext.Close();
            pendingContext.Close();
        };

        var first = QueryDrawing(root, geometry);
        var second = QueryDrawing(root, geometry);
        root.Offset = new(1, 0);
        var afterInvalidation = QueryDrawing(root, geometry);
        await Assert.That(first).IsNull();
        await Assert.That(second).IsNull();
        await Assert.That(afterInvalidation).IsEqualTo(visited);
        await Assert.That(probe.Calls).IsEqualTo(1);
    }

    /// <summary>A cached empty result still requires access to the root's dispatcher.</summary>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    public async Task CachedEmptyDrawingRequiresOwnerThread()
    {
        var root = new ContainerVisual();
        var visited = new DrawingVisual();
        var probe = new ProbeFreezable();
        var transform = new MatrixTransform();
        transform.SetValue(ProbeProperty, probe);
        _ = root.Children.Add(visited);
        _ = root.Children.Add(new ContainerVisual { Transform = transform });

        DependencyObject? first;
        DependencyObject? second;
        using (var drawing = visited.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.Black, null, new(0, 0, DrawingSize, DrawingSize));
            probe.Invoke = () =>
            {
                probe.Invoke = null;
                drawing.Close();
            };
            first = QueryDrawing(root, false);
            second = QueryDrawing(root, false);
        }

        var completion = new TaskCompletionSource<Exception?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var otherThread = new Thread(() =>
        {
            try
            {
                _ = QueryDrawing(root, false);
                completion.SetResult(null);
            }
            catch (Exception exception)
            {
                completion.SetResult(exception);
            }
        });
        otherThread.Start();
        var failure = await completion.Task;
        await Assert.That(first).IsNull();
        await Assert.That(second).IsNull();
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>A direct hit test refreshes a child's bounds for subsequent parent traversal.</summary>
    /// <param name="refreshInFilter">Whether the child is queried by the parent's filter callback.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RefreshedChildCanHitWithinCachedParentBounds(bool refreshInFilter)
    {
        var root = new ContainerVisual();
        var visited = new DrawingVisual();
        var pending = new DrawingVisual();
        var probe = new ProbeFreezable();
        var transform = new MatrixTransform();
        transform.SetValue(ProbeProperty, probe);
        _ = root.Children.Add(visited);
        _ = root.Children.Add(new ContainerVisual { Transform = transform });
        _ = root.Children.Add(pending);

        using var visitedContext = visited.RenderOpen();
        using var pendingContext = pending.RenderOpen();
        visitedContext.DrawRectangle(Brushes.Black, null, new(0, 0, DrawingSize, DrawingSize));
        pendingContext.DrawRectangle(Brushes.Black, null, new(0, DrawingSize, DrawingSize, DrawingSize));
        pendingContext.DrawRectangle(Brushes.Black, null, new(DrawingSize, 0, DrawingSize, DrawingSize));
        probe.Invoke = () =>
        {
            probe.Invoke = null;
            visitedContext.Close();
            pendingContext.Close();
        };

        var first = QueryDrawing(root, false);
        DependencyObject? direct = null;
        if (!refreshInFilter)
        {
            direct = QueryDrawing(visited, false);
        }

        var second = QueryDrawing(root, false, target =>
        {
            if (refreshInFilter && ReferenceEquals(target, root))
            {
                direct = QueryDrawing(visited, false);
            }

            return HitTestFilterBehavior.Continue;
        });
        await Assert.That(first).IsNull();
        await Assert.That(direct).IsEqualTo(visited);
        await Assert.That(second).IsEqualTo(visited);
    }

    /// <summary>A mixed branch refreshed directly can contribute a previously empty descendant to its parent.</summary>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    public async Task RefreshedMixedBranchCanHitWithinCachedParentBounds()
    {
        var root = new ContainerVisual();
        var branch = new ContainerVisual();
        var visited = new DrawingVisual();
        var pending = new DrawingVisual();
        var probe = new ProbeFreezable();
        var transform = new MatrixTransform();
        transform.SetValue(ProbeProperty, probe);
        _ = branch.Children.Add(visited);
        _ = root.Children.Add(branch);
        _ = root.Children.Add(new ContainerVisual { Transform = transform });
        _ = root.Children.Add(pending);

        using var visitedContext = visited.RenderOpen();
        using var pendingContext = pending.RenderOpen();
        visitedContext.DrawRectangle(Brushes.Black, null, new(0, 0, DrawingSize, DrawingSize));
        pendingContext.DrawRectangle(Brushes.Black, null, new(0, DrawingSize, DrawingSize, DrawingSize));
        pendingContext.DrawRectangle(Brushes.Black, null, new(DrawingSize, 0, DrawingSize, DrawingSize));
        probe.Invoke = () =>
        {
            probe.Invoke = null;
            visitedContext.Close();
            pendingContext.Close();
        };

        var first = QueryDrawing(root, false);
        var fresh = new DrawingVisual();
        using (var freshContext = fresh.RenderOpen())
        {
            freshContext.DrawRectangle(Brushes.Black, null, new(DrawingSize, DrawingSize, DrawingSize, DrawingSize));
        }

        _ = branch.Children.Add(fresh);
        var beforeRefresh = QueryDrawing(root, false);
        var direct = QueryDrawing(branch, false);
        var afterRefresh = QueryDrawing(root, false);

        await Assert.That(first).IsNull();
        await Assert.That(beforeRefresh).IsNull();
        await Assert.That(direct).IsEqualTo(visited);
        await Assert.That(afterRefresh).IsEqualTo(visited);
    }

    /// <summary>The inner bounds are cached even if the root's outer resource check fails.</summary>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    public async Task ThrowingOuterCheckPreservesEmptyInnerBounds()
    {
        var rootProbe = new ProbeFreezable();
        var rootTransform = new MatrixTransform();
        rootTransform.SetValue(ProbeProperty, rootProbe);
        var root = new ContainerVisual { Transform = rootTransform };
        var visited = new DrawingVisual();
        var closingProbe = new ProbeFreezable();
        var closingTransform = new MatrixTransform();
        closingTransform.SetValue(ProbeProperty, closingProbe);
        _ = root.Children.Add(visited);
        _ = root.Children.Add(new ContainerVisual { Transform = closingTransform });

        using var drawing = visited.RenderOpen();
        drawing.DrawRectangle(Brushes.Black, null, new(0, 0, DrawingSize, DrawingSize));
        closingProbe.Invoke = () =>
        {
            closingProbe.Invoke = null;
            drawing.Close();
        };
        var expected = new InvalidOperationException("The outer resource check failed.");
        rootProbe.Invoke = () => throw expected;

        var actual = await Assert.That(() => QueryDrawing(root, false)).Throws<InvalidOperationException>();
        var retry = QueryDrawing(root, false);
        await Assert.That(ReferenceEquals(actual, expected)).IsTrue();
        await Assert.That(retry).IsNull();
        await Assert.That(rootProbe.Calls).IsEqualTo(1);
    }

    /// <summary>Cached bounds do not keep a removed drawing visual alive.</summary>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    public async Task CachedBoundsDoNotRetainDetachedDrawing()
    {
        const int AllocationBytes = 1_048_576;
        const int MaximumAllocations = 256;
        var (root, removed) = CreateRootWithDetachedDrawing();
        for (var count = 0; count < MaximumAllocations && IsAlive(removed); count++)
        {
            GC.KeepAlive(new byte[AllocationBytes]);
        }

        var remainsAlive = IsAlive(removed);
        GC.KeepAlive(root);

        await Assert.That(remainsAlive).IsFalse();
    }

    /// <summary>Checks a weak target without extending its lifetime into the caller.</summary>
    /// <param name="reference">The drawing's weak reference.</param>
    /// <returns>Whether the target is still reachable.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsAlive(WeakReference<DrawingVisual> reference) => reference.TryGetTarget(out _);

    /// <summary>Removes a drawing from an already dirty child of a root with cached bounds.</summary>
    /// <returns>The retained root and the weak reference to the removed drawing.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (ContainerVisual Root, WeakReference<DrawingVisual> Removed) CreateRootWithDetachedDrawing()
    {
        var closingProbe = new ProbeFreezable();
        var closingTransform = new MatrixTransform();
        closingTransform.SetValue(ProbeProperty, closingProbe);
        var changingProbe = new ProbeFreezable();
        var changingTransform = new MatrixTransform();
        changingTransform.SetValue(ProbeProperty, changingProbe);
        var mask = new SolidColorBrush(Colors.Black);
        var branch = new ContainerVisual { OpacityMask = mask };
        var drawnVisual = new DrawingVisual();
        _ = branch.Children.Add(drawnVisual);
        var root = new ContainerVisual();
        _ = root.Children.Add(new ContainerVisual { Transform = closingTransform });
        _ = root.Children.Add(branch);
        _ = root.Children.Add(new ContainerVisual { Transform = changingTransform });

        using var drawing = drawnVisual.RenderOpen();
        drawing.DrawRectangle(Brushes.Black, null, new(0, 0, DrawingSize, DrawingSize));
        closingProbe.Invoke = () =>
        {
            closingProbe.Invoke = null;
            drawing.Close();
        };
        changingProbe.Invoke = () =>
        {
            changingProbe.Invoke = null;
            mask.Color = Colors.White;
        };
        _ = QueryDrawing(root, false);
        branch.Children.Remove(drawnVisual);
        return (root, new(drawnVisual));
    }

    /// <summary>Returns the first visual hit near the origin.</summary>
    /// <param name="root">The query root.</param>
    /// <param name="geometry">Whether to query using a geometry.</param>
    /// <param name="filter">The optional query filter.</param>
    /// <returns>The hit visual, if any.</returns>
    private static DependencyObject? QueryDrawing(ContainerVisual root, bool geometry, HitTestFilterCallback? filter = null)
    {
        DependencyObject? hit = null;
        HitTestParameters parameters = geometry
            ? new GeometryHitTestParameters(new RectangleGeometry(new Rect(1, 1, 1, 1)))
            : new PointHitTestParameters(new Point(1, 1));
        VisualTreeHelper.HitTest(
            root,
            filter,
            result =>
            {
                hit = result.VisualHit;
                return HitTestResultBehavior.Stop;
            },
            parameters);
        return hit;
    }

    /// <summary>Invokes an armed operation during the transform's freeze check.</summary>
    private sealed class ProbeFreezable : Freezable
    {
        /// <summary>Gets or sets the operation to invoke during a check.</summary>
        public Action? Invoke { get; set; }

        /// <summary>Gets the number of armed checks.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        protected override bool FreezeCore(bool isChecking)
        {
            if (Invoke is { } invoke)
            {
                Calls++;
                invoke();
            }

            return base.FreezeCore(isChecking);
        }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new ProbeFreezable();
    }
}
