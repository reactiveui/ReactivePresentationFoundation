// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Observes hit-test precompute order through attached transform resources.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class EmptyVisualPrecomputeOrderProbeTests
{
    /// <summary>An opacity different from the default.</summary>
    private const double TranslucentOpacity = 0.5;

    /// <summary>The name used for an observed child.</summary>
    private const string ChildName = "child";

    /// <summary>Stores the resource that observes the transform's freeze check.</summary>
    private static readonly DependencyProperty ProbeProperty = DependencyProperty.RegisterAttached("Probe", typeof(ProbeFreezable), typeof(EmptyVisualPrecomputeOrderProbeTests), new(null));

    /// <summary>The throwing visual has already cleared its own dirty bit.</summary>
    /// <param name="nested">Whether the throwing visual is a child of the queried root.</param>
    /// <param name="geometry">Whether to query using geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ThrowingVisualIsCleanBeforeItsTransformCheck(bool nested, bool geometry)
    {
        var calls = new List<string>();
        var target = CreateVisual("target", calls, out var probe);
        var root = target;
        if (nested)
        {
            root = new();
            _ = root.Children.Add(target);
        }

        calls.Clear();
        var expected = new InvalidOperationException("The target transform failed.");
        probe.Failure = expected;

        var first = Query(root, geometry);
        var direct = Query(target, geometry);
        var retry = Query(root, geometry);
        probe.Failure = null;
        var recovered = Query(root, geometry);
        var clean = Query(root, geometry);
        var observed = string.Join(",", calls);

        await Assert.That(ReferenceEquals(first, expected)).IsTrue();
        await Assert.That(direct).IsNull();
        await Assert.That(ReferenceEquals(retry, nested ? expected : null)).IsTrue();
        await Assert.That(recovered).IsNull();
        await Assert.That(clean).IsNull();
        await Assert.That(observed).IsEqualTo(nested ? "target,target,target" : "target");
    }

    /// <summary>A dirty parent visits its direct children even when their inner bounds are clean.</summary>
    /// <param name="geometry">Whether to query using geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DirtyParentRechecksCleanChildrenWithoutRecheckingCleanGrandchildren(bool geometry)
    {
        var calls = new List<string>();
        var root = CreateVisual("root", calls, out _);
        var left = CreateVisual("left", calls, out _);
        var right = CreateVisual("right", calls, out _);
        var grandchild = CreateVisual("grandchild", calls, out _);
        _ = left.Children.Add(grandchild);
        _ = root.Children.Add(left);
        _ = root.Children.Add(right);

        calls.Clear();
        var firstFailure = Query(root, geometry);
        var initial = string.Join(",", calls);
        calls.Clear();
        right.Offset = new(1, 0);
        var dirtyFailure = Query(root, geometry);
        var afterDirtyChild = string.Join(",", calls);
        calls.Clear();
        root.Opacity = TranslucentOpacity;
        var opacityFailure = Query(root, geometry);
        var afterOpacity = string.Join(",", calls);

        await Assert.That(firstFailure).IsNull();
        await Assert.That(dirtyFailure).IsNull();
        await Assert.That(opacityFailure).IsNull();
        await Assert.That(initial).IsEqualTo("grandchild,left,right,root");
        await Assert.That(afterDirtyChild).IsEqualTo("left,right,root");
        await Assert.That(afterOpacity).IsEmpty();
    }

    /// <summary>Bounds-affecting resources dirty their owner on replacement and mutation.</summary>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    public async Task OpacityMaskAndCacheChangesInvalidateEmptyBounds()
    {
        var calls = new List<string>();
        var root = CreateVisual("root", calls, out _);
        var mask = new SolidColorBrush(Colors.Black);
        var cache = new BitmapCache();

        calls.Clear();
        var initial = Query(root, false);
        root.OpacityMask = mask;
        var replacedMask = Query(root, false);
        mask.Color = Colors.White;
        var changedMask = Query(root, false);
        root.CacheMode = cache;
        var replacedCache = Query(root, false);
        cache.SnapsToDevicePixels = true;
        var changedCache = Query(root, false);
        var clean = Query(root, false);

        await Assert.That(initial).IsNull();
        await Assert.That(replacedMask).IsNull();
        await Assert.That(changedMask).IsNull();
        await Assert.That(replacedCache).IsNull();
        await Assert.That(changedCache).IsNull();
        await Assert.That(clean).IsNull();
        await Assert.That(string.Join(",", calls)).IsEqualTo("root,root,root,root,root");
    }

    /// <summary>Clip changes invalidate an empty tree, and nonidentity transforms skip the freeze check.</summary>
    /// <param name="geometry">Whether to query using a geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ClippedEmptyVisualRechecksBoundsWithoutFreezingNonidentityTransform(bool geometry)
    {
        const int ExpectedRootChecks = 2;
        var calls = new List<string>();
        var root = CreateVisual(nameof(ContainerVisual), calls, out _);
        var childProbe = new ProbeFreezable(ChildName, calls);
        var transform = new MatrixTransform(new Matrix(1, 0, 0, 1, 1, 0));
        transform.SetValue(ProbeProperty, childProbe);
        var clip = new RectangleGeometry(new Rect(0, 0, 1, 1));
        _ = root.Children.Add(new ContainerVisual { Clip = clip, Transform = transform });
        childProbe.Failure = new InvalidOperationException("A nonidentity transform should skip the freeze check.");

        calls.Clear();
        var first = Query(root, geometry);
        clip.Rect = new(1, 0, 1, 1);
        var afterClipChange = Query(root, geometry);
        var clean = Query(root, geometry);

        await Assert.That(first).IsNull();
        await Assert.That(afterClipChange).IsNull();
        await Assert.That(clean).IsNull();
        await Assert.That(calls.Count).IsEqualTo(ExpectedRootChecks);
        await Assert.That(calls[0]).IsEqualTo(nameof(ContainerVisual));
        await Assert.That(calls[1]).IsEqualTo(nameof(ContainerVisual));
    }

    /// <summary>Only ancestors of the changed resource's visual become dirty.</summary>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    public async Task UnrelatedResourceMutationLeavesQueriedBoundsClean()
    {
        var calls = new List<string>();
        var child = CreateVisual(ChildName, calls, out var probe);
        var root = new ContainerVisual();
        _ = root.Children.Add(child);
        var unrelatedTransform = new TranslateTransform();
        var unrelated = new ContainerVisual { Transform = unrelatedTransform };
        probe.OnCheck = () => unrelatedTransform.X++;

        calls.Clear();
        var first = Query(root, false);
        var second = Query(root, false);
        GC.KeepAlive(unrelated);

        await Assert.That(first).IsNull();
        await Assert.That(second).IsNull();
        await Assert.That(unrelatedTransform.X).IsEqualTo(1.0);
        await Assert.That(string.Join(",", calls)).IsEqualTo(ChildName);
    }

    /// <summary>Precompute clears the ancestor after its child updates an attached resource.</summary>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    public async Task ChildResourceCallbackLeavesAncestorCleanAfterPrecompute()
    {
        var calls = new List<string>();
        var root = CreateVisual("root", calls, out _);
        var child = CreateVisual(ChildName, calls, out var probe);
        var mask = new SolidColorBrush(Colors.Black);
        root.OpacityMask = mask;
        _ = root.Children.Add(child);
        probe.OnCheck = () => mask.Color = Colors.White;

        calls.Clear();
        var first = Query(root, false);
        var second = Query(root, false);

        await Assert.That(first).IsNull();
        await Assert.That(second).IsNull();
        await Assert.That(mask.Color).IsEqualTo(Colors.White);
        await Assert.That(string.Join(",", calls)).IsEqualTo("child,root");
    }

    /// <summary>Creates an empty visual with an observable transform.</summary>
    /// <param name="name">The name appended to the call log.</param>
    /// <param name="calls">The shared call log for the visual tree.</param>
    /// <param name="probe">The resource controlling the transform check.</param>
    /// <returns>The configured visual.</returns>
    private static ContainerVisual CreateVisual(string name, List<string> calls, out ProbeFreezable probe)
    {
        probe = new(name, calls);
        var transform = new MatrixTransform();
        transform.SetValue(ProbeProperty, probe);
        return new ContainerVisual { Transform = transform };
    }

    /// <summary>Captures a hit-test failure so subsequent queries can inspect its effect.</summary>
    /// <param name="root">The query root.</param>
    /// <param name="geometry">Whether to query using geometry.</param>
    /// <returns>The original exception, if any.</returns>
    private static Exception? Query(ContainerVisual root, bool geometry)
    {
        try
        {
            HitTestParameters parameters = geometry
                ? new GeometryHitTestParameters(new RectangleGeometry(new Rect(0, 0, 1, 1)))
                : new PointHitTestParameters(new Point(0, 0));
            VisualTreeHelper.HitTest(root, null, static _ => HitTestResultBehavior.Continue, parameters);
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Records each visit and optionally propagates a supplied failure.</summary>
    /// <param name="name">The name appended to the call log.</param>
    /// <param name="calls">The shared call log for the visual tree.</param>
    private sealed class ProbeFreezable(string name, List<string> calls) : Freezable
    {
        /// <summary>Gets or sets the exception to propagate on a visit.</summary>
        public Exception? Failure { get; set; }

        /// <summary>Gets or sets an operation to execute during the freeze check.</summary>
        public Action? OnCheck { get; set; }

        /// <inheritdoc/>
        protected override bool FreezeCore(bool isChecking)
        {
            calls.Add(name);
            OnCheck?.Invoke();
            if (Failure is { } failure)
            {
                throw failure;
            }

            return base.FreezeCore(isChecking);
        }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new ProbeFreezable(name, calls);
    }
}
