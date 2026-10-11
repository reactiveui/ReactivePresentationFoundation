// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Tests;

/// <summary>Checks asynchronous ownership, coalescing and honest errors with an injected call boundary.</summary>
public sealed class ViewportActorTests
{
    /// <summary>Defines coalesced updates for the retained viewport.</summary>
    private const int CoalescedUpdates = 32;

    /// <summary>Defines camera shift for the retained viewport.</summary>
    private const double CameraShift = 0.25;

    /// <summary>Defines unexpected generation for the retained viewport.</summary>
    private const ulong UnexpectedGeneration = 99;

    /// <summary>Defines maximum coalesced frames for the retained viewport.</summary>
    private const int MaximumCoalescedFrames = 2;

    /// <summary>Checks startup never waits on the UI thread and camera bursts produce bounded native work.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StartupIsPendingAndCameraBurstCoalescesWithoutMeshCopies()
    {
        using var native = new TestNativeApi();
        native.CreateAllowed.Reset();
        await using var provider = new SoftwareViewportProvider(() => native);
        var viewport = TestViewport.Create();
        var source = TestViewport.Source(viewport);
        var first = provider.AcquireFrame(source, 1, 1);
        TestViewport.WaitUntil(() => native.CreateEntered.IsSet);
        for (var index = 0; index < CoalescedUpdates; index++)
        {
            ((OrthographicCamera)viewport.Camera!).Position = new(CameraShift * (index + 1) / CoalescedUpdates, 0, TestViewport.CameraDistance);
            provider.AcquireFrame(source, 1, 1)?.Dispose();
        }

        native.CreateAllowed.Set();
        using var image = TestViewport.Frame(provider, source);
        var meshUploads = native.MeshUploads;
        var materialUploads = native.MaterialUploads;
        var renderCalls = native.RenderCalls;
        var threads = TestViewport.UniqueThreadIds(native.CallThreads);
        image.Dispose();
        provider.Dispose();
        TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        await Assert.That(first is null).IsTrue();
        await Assert.That(meshUploads).IsEqualTo(1);
        await Assert.That(materialUploads).IsEqualTo(1);
        await Assert.That(renderCalls <= MaximumCoalescedFrames).IsTrue();
        await Assert.That(threads.Length).IsEqualTo(1);
    }

    /// <summary>Checks camera updates transfer no mesh/material revisions or instance deltas.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CameraOnlyFrameReusesResourcesAndReturnsPriorImageWhilePending()
    {
        using var native = new TestNativeApi();
        await using var provider = new SoftwareViewportProvider(() => native);
        var viewport = TestViewport.Create();
        var source = TestViewport.Source(viewport);
        using var first = TestViewport.Frame(provider, source);
        native.ReadbackAllowed.Reset();
        ((OrthographicCamera)viewport.Camera!).Position = new(CameraShift, 0, TestViewport.CameraDistance);
        using var pending = provider.AcquireFrame(source, 1, 1);
        TestViewport.WaitUntil(() => native.RenderCalls == MaximumCoalescedFrames);
        native.ReadbackAllowed.Set();
        using var second = TestViewport.Frame(provider, source, first.Sequence);
        var meshUploads = native.MeshUploads;
        var layerUploads = native.MaterialUploads;
        var upserts = native.LastUpserts;
        var prior = ReferenceEquals(pending!.CacheIdentity, first.CacheIdentity);
        var changed = second.Sequence != first.Sequence;
        first.Dispose();
        second.Dispose();
        pending.Dispose();
        provider.Dispose();
        TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        await Assert.That(prior).IsTrue();
        await Assert.That(changed).IsTrue();
        await Assert.That(meshUploads).IsEqualTo(1);
        await Assert.That(layerUploads).IsEqualTo(1);
        await Assert.That(upserts).IsEqualTo(1);
    }

    /// <summary>Checks source preparation rejects the wrong thread before lazy native startup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WrongThreadSourcePreparationDoesNotStartNativeWork()
    {
        using var native = new TestNativeApi();
        await using var provider = new SoftwareViewportProvider(() => native);
        var source = TestViewport.Source(TestViewport.Create());
        var rejected = false;
        TestViewport.RunOnWorker(() => rejected = ThrowsInvalidOperation(() => provider.AcquireFrame(source, 1, 1)));
        var threads = provider.ActiveNativeClientThreads;
        await Assert.That(rejected).IsTrue();
        await Assert.That(threads).IsEqualTo(0);
        await Assert.That(native.CallThreads.IsEmpty).IsTrue();
    }

    /// <summary>Checks native failures are asynchronously observable on the correct owner acquire.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedMaterialTransferSurfacesActualErrorInsteadOfBlankSuccess()
    {
        using var native = new TestNativeApi { FailMaterial = true };
        await using var provider = new SoftwareViewportProvider(() => native);
        var source = TestViewport.Source(TestViewport.Create());
        var initial = provider.AcquireFrame(source, 1, 1);
        TestViewport.WaitUntil(() => native.MaterialUploads == 1);
        var failure = false;
        TestViewport.WaitUntil(() => failure = ThrowsInvalidOperation(() => provider.AcquireFrame(source, 1, 1)?.Dispose()));
        provider.Dispose();
        TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        await Assert.That(initial is null).IsTrue();
        await Assert.That(failure).IsTrue();
        await Assert.That(native.RenderCalls).IsEqualTo(0);
    }

    /// <summary>Checks an unexpected device generation faults stale caches rather than reusing their handles.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnexpectedDeviceGenerationFailsCachedNativeResources()
    {
        using var native = new TestNativeApi();
        await using var provider = new SoftwareViewportProvider(() => native);
        var source = TestViewport.Source(TestViewport.Create());
        using var frame = TestViewport.Frame(provider, source);
        native.ReportedGeneration = UnexpectedGeneration;
        var failure = false;
        TestViewport.WaitUntil(() => failure = ThrowsInvalidOperation(() => provider.AcquireFrame(source, 1, 1)?.Dispose()));
        frame.Dispose();
        provider.Dispose();
        TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        await Assert.That(failure).IsTrue();
    }

    /// <summary>Checks malformed native metadata never exposes pixels and its actual allocation is retired.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidReturnedImageHeaderFailsBeforePublishingPixelPointer()
    {
        using var native = new TestNativeApi { InvalidImageHeader = true };
        await using var provider = new SoftwareViewportProvider(() => native);
        var source = TestViewport.Source(TestViewport.Create());
        var first = provider.AcquireFrame(source, 1, 1);
        var failure = false;
        TestViewport.WaitUntil(() => failure = ThrowsInvalidOperation(() => provider.AcquireFrame(source, 1, 1)?.Dispose()));
        TestViewport.WaitUntil(() => native.ReleasedFrames == 1);
        provider.Dispose();
        TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        await Assert.That(first is null).IsTrue();
        await Assert.That(failure).IsTrue();
        await Assert.That(native.ReleasedFrames).IsEqualTo(1);
    }

    /// <summary>Checks the actual asynchronous native failure on the owner thread.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The operation result.</returns>
    private static bool ThrowsInvalidOperation(Action action)
    {
        try
        {
            action();
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }
}
