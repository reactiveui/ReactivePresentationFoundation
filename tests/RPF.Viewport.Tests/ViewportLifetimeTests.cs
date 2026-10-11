// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Tests;

/// <summary>Checks independent image ownership, context destruction, source collection and target fences.</summary>
public sealed class ViewportLifetimeTests
{
    /// <summary>Defines resized dimension for the retained viewport.</summary>
    private const int ResizedDimension = 12;

    /// <summary>Defines camera shift for the retained viewport.</summary>
    private const double CameraShift = 0.25;

    /// <summary>Defines expected generations for the retained viewport.</summary>
    private const int ExpectedGenerations = 2;

    /// <summary>Checks a retained image survives logical context destruction and final release runs on the actor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [SuppressMessage(
        "Usage",
        "PSH1310",
        Justification = "This test intentionally observes nonblocking synchronous provider retirement while an independent lease remains held; " +
            "awaited fallback cleanup could block the bounded failure path before cross-thread release.")]
    public async Task IndependentLeaseSurvivesProviderDestroyAndCrossThreadFinalRelease()
    {
        using var native = new TestNativeApi();
        using var provider = new SoftwareViewportProvider(() => native);
        var uiThread = Environment.CurrentManagedThreadId;
        var source = TestViewport.Source(TestViewport.Create());
        var current = TestViewport.Frame(provider, source);
        var independent = current.Retain();
        var sameIdentity = ReferenceEquals(current.CacheIdentity, independent.CacheIdentity);
        var pixels = independent.PixelAddress;
        var before = Marshal.ReadByte(pixels);
        current.Dispose();
        provider.Dispose();
        TestViewport.WaitUntil(() => native.DestroyedContexts == 1);
        var after = Marshal.ReadByte(pixels);
        var heldActor = provider.ActiveNativeClientThreads;
        TestViewport.RunOnWorker(independent.Dispose);
        TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        var threads = TestViewport.UniqueThreadIds(native.CallThreads);
        await Assert.That(sameIdentity).IsTrue();
        await Assert.That(after).IsEqualTo(before);
        await Assert.That(heldActor).IsEqualTo(1);
        await Assert.That(native.ReleasedFrames).IsEqualTo(1);
        await Assert.That(threads.Length).IsEqualTo(1);
        await Assert.That(threads[0] != uiThread).IsTrue();
    }

    /// <summary>Checks target retirement cancels old readback and does not publish its stale completion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TargetFenceCancelsPendingFrameAndPreservesOldIndependentPixels()
    {
        using var native = new TestNativeApi();
        await using var provider = new SoftwareViewportProvider(() => native);
        var viewport = TestViewport.Create();
        var source = TestViewport.Source(viewport);
        using var first = TestViewport.Frame(provider, source);
        var marker = Marshal.ReadByte(first.PixelAddress);
        native.ReadbackAllowed.Reset();
        ((OrthographicCamera)viewport.Camera!).Position = new(CameraShift, 0, TestViewport.CameraDistance);
        provider.AcquireFrame(source, 1, 1)?.Dispose();
        TestViewport.WaitUntil(() => native.RenderCalls > 1);
        ViewportRendering.RetireTarget(viewport);
        viewport.Viewport = new(0, 0, ResizedDimension, ResizedDimension);
        var pending = provider.AcquireFrame(source, 1, 1);
        native.ReadbackAllowed.Set();
        using var replacement = TestViewport.Frame(provider, source, first.Sequence);
        var width = replacement.PixelWidth;
        var preserved = Marshal.ReadByte(first.PixelAddress) == marker;
        first.Dispose();
        replacement.Dispose();
        pending?.Dispose();
        provider.Dispose();
        TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        await Assert.That(pending is null).IsTrue();
        await Assert.That(width).IsEqualTo(ResizedDimension);
        await Assert.That(preserved).IsTrue();
    }

    /// <summary>Checks closing and reopening a source creates new context/resource generations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReattachedSourceNeverReusesDestroyedContextResourceHandles()
    {
        using var native = new TestNativeApi();
        await using var provider = new SoftwareViewportProvider(() => native);
        var viewport = TestViewport.Create();
        var source = TestViewport.Source(viewport);
        var first = TestViewport.Frame(provider, source);
        var generation = provider.Statistics.DeviceGeneration;
        first.Dispose();
        ViewportRendering.RetireTarget(viewport);
        TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        using var second = TestViewport.Frame(provider, source);
        var changed = provider.Statistics.DeviceGeneration != generation;
        var uploads = native.MeshUploads;
        second.Dispose();
        provider.Dispose();
        TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        await Assert.That(changed).IsTrue();
        await Assert.That(uploads).IsEqualTo(ExpectedGenerations);
    }

    /// <summary>Checks an immediate reattach waits for old context retirement without consuming or failing the newest request.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReattachDuringNativeRetirementRetainsNewestRequestUntilNewGeneration()
    {
        using var native = new TestNativeApi();
        await using var provider = new SoftwareViewportProvider(() => native);
        var viewport = TestViewport.Create();
        var source = TestViewport.Source(viewport);
        var first = TestViewport.Frame(provider, source);
        var generation = provider.Statistics.DeviceGeneration;
        first.Dispose();
        native.RetirementAllowed.Reset();
        ViewportRendering.RetireTarget(viewport);
        TestViewport.WaitUntil(() => native.DestroyedContexts == 1);
        var pending = provider.AcquireFrame(source, 1, 1);
        native.RetirementAllowed.Set();
        using var next = TestViewport.Frame(provider, source);
        var changed = provider.Statistics.DeviceGeneration != generation;
        next.Dispose();
        pending?.Dispose();
        provider.Dispose();
        TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        await Assert.That(pending is null).IsTrue();
        await Assert.That(changed).IsTrue();
        await Assert.That(native.MeshUploads).IsEqualTo(ExpectedGenerations);
    }

    /// <summary>Checks actor requests and queued weak notifications cannot retain an abandoned visual/source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AbandonedSourceCollectsWhileItsNativeStartupIsPending()
    {
        using var native = new TestNativeApi();
        native.CreateAllowed.Reset();
        await using var provider = new SoftwareViewportProvider(() => native);
        var abandoned = CreateAbandoned(provider);
        TestViewport.WaitUntil(() => native.CreateEntered.IsSet);
        CollectOwners();
        var collected = !abandoned.TryGetTarget(out _);
        native.CreateAllowed.Set();
        TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        await Assert.That(collected).IsTrue();
    }

    /// <summary>Checks forgotten independent wrappers finalize through the actor after provider/context destruction.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [SuppressMessage(
        "Usage",
        "PSH1310",
        Justification = "This test intentionally observes synchronous provider retirement before a forgotten lease finalizes; " +
            "awaited fallback cleanup could block the bounded failure path waiting for the finalization under test.")]
    public async Task AbandonedImageWrapperFinalizesOnActorAfterLogicalContextDestroy()
    {
        using var native = new TestNativeApi();
        using var provider = new SoftwareViewportProvider(() => native);
        var source = TestViewport.Source(TestViewport.Create());
        var abandoned = CreateAbandonedImage(provider, source);
        provider.Dispose();
        TestViewport.WaitUntil(() => native.DestroyedContexts == 1);
        CollectOwners();
        TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        var collected = !abandoned.TryGetTarget(out _);
        var threads = TestViewport.UniqueThreadIds(native.CallThreads).Length;
        await Assert.That(collected).IsTrue();
        await Assert.That(native.ReleasedFrames).IsEqualTo(1);
        await Assert.That(threads).IsEqualTo(1);
    }

    /// <summary>Checks an earlier throwing/reentrant owner cannot prevent actual native retirement or subsequent source reuse.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingReentrantRetirementPreservesFirstFailureAndClosesRealNativeResources()
    {
        using var native = new TestNativeApi();
        await using var provider = new SoftwareViewportProvider(() => native);
        var viewport = TestViewport.Create();
        var source = TestViewport.Source(viewport);
        var primary = new InvalidOperationException("retirement owner failure");
        EventHandler<ViewportSceneSource.TargetRetiredEventArgs> failure = (_, _) => throw primary;
        EventHandler<ViewportSceneSource.TargetRetiredEventArgs> reentrant = (_, _) => ViewportRendering.RetireTarget(viewport);
        source.TargetRetired += failure;
        source.TargetRetired += reentrant;
        var first = TestViewport.Frame(provider, source);
        Exception? caught = null;
        try
        {
            ViewportRendering.RetireTarget(viewport);
        }
        catch (InvalidOperationException error)
        {
            caught = error;
        }

        var ownerStillAttached = viewport.Children.Count == 1;
        first.Dispose();
        TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        source.TargetRetired -= failure;
        source.TargetRetired -= reentrant;
        using var next = TestViewport.Frame(provider, source);
        var reused = next.PixelWidth == TestViewport.Dimension;
        next.Dispose();
        provider.Dispose();
        TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        await Assert.That(ReferenceEquals(caught, primary)).IsTrue();
        await Assert.That(ownerStillAttached).IsTrue();
        await Assert.That(reused).IsTrue();
        await Assert.That(native.DestroyedContexts).IsEqualTo(ExpectedGenerations);
    }

    /// <summary>Starts a real source request without retaining its visual tree.</summary>
    /// <param name="provider">The provider.</param>
    /// <returns>The operation result.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<Viewport3DVisual> CreateAbandoned(SoftwareViewportProvider provider)
    {
        var viewport = TestViewport.Create();
        provider.AcquireFrame(TestViewport.Source(viewport), 1, 1)?.Dispose();
        return new(viewport);
    }

    /// <summary>Acquires an independent native image without retaining its wrapper.</summary>
    /// <param name="provider">The provider.</param>
    /// <param name="source">The source.</param>
    /// <returns>The operation result.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<IViewportFrameLease> CreateAbandonedImage(SoftwareViewportProvider provider, ViewportSceneSource source)
    {
        var frame = TestViewport.Frame(provider, source);
        return new(frame);
    }

    /// <summary>Forces collection to verify source and image ownership without managed retention.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [SuppressMessage("Performance", "PSH1021", Justification = "Forced collection proves native actor and dispatcher queues retain no source visual tree.")]
    private static void CollectOwners()
    {
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
    }
}
