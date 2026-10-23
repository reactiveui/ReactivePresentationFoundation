// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Tests;

/// <summary>Checks shared persistent resources and independent source-owner notification dispatch.</summary>
public sealed class ViewportSharingTests
{
    /// <summary>Defines source count for the retained viewport.</summary>
    private const int SourceCount = 2;

    /// <summary>Checks two active viewports upload shared geometry/material resources once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TwoViewportsSharePersistentNativeResources()
    {
        using var native = new TestNativeApi();
        await using var provider = new SoftwareViewportProvider(() => native);
        var firstViewport = TestViewport.Create();
        var secondViewport = TestViewport.Create();
        ((ModelVisual3D)secondViewport.Children[0]).Content = ((ModelVisual3D)firstViewport.Children[0]).Content;
        var firstSource = TestViewport.Source(firstViewport);
        var secondSource = TestViewport.Source(secondViewport);
        using var first = TestViewport.Frame(provider, firstSource);
        using var second = TestViewport.Frame(provider, secondSource);
        var distinct = first.Sequence != second.Sequence;
        var uploads = native.MeshUploads;
        var materials = native.MaterialUploads;
        first.Dispose();
        second.Dispose();
        provider.Dispose();
        TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        await Assert.That(distinct).IsTrue();
        await Assert.That(uploads).IsEqualTo(1);
        await Assert.That(materials).IsEqualTo(1);
    }

    /// <summary>Checks one actor services two real source-owner OS threads and UI invalidation never crosses ownership.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TwoOwnerDispatchersReceiveIndependentWeakNotifications()
    {
        using var native = new TestNativeApi();
        await using var provider = new SoftwareViewportProvider(() => native);
        var failures = new ConcurrentQueue<Exception>();
        var owners = new ConcurrentQueue<int>();
        using var ready = new Barrier(SourceCount);
        var threads = new Thread[SourceCount];
        for (var index = 0; index < threads.Length; index++)
        {
            threads[index] = new(() => RunSource(provider, owners, failures, ready));
            threads[index].Start();
        }

        foreach (var thread in threads)
        {
            if (!thread.Join(TestViewport.TimeoutMilliseconds))
            {
                throw new TimeoutException("The independent viewport source owner did not finish.");
            }
        }

        provider.Dispose();
        TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        var nativeThreads = TestViewport.UniqueThreadIds(native.CallThreads);
        var ownerThreads = TestViewport.UniqueThreadIds(owners);
        await Assert.That(failures.IsEmpty).IsTrue();
        await Assert.That(ownerThreads.Length).IsEqualTo(SourceCount);
        await Assert.That(nativeThreads.Length).IsEqualTo(1);
        await Assert.That(Array.IndexOf(ownerThreads, nativeThreads[0]) >= 0).IsFalse();
    }

    /// <summary>Keeps an independent owner-thread source alive until both owners hold frames.</summary>
    /// <param name="provider">The provider.</param>
    /// <param name="owners">The owners.</param>
    /// <param name="failures">The failures.</param>
    /// <param name="ready">The ready.</param>
    private static void RunSource(SoftwareViewportProvider provider, ConcurrentQueue<int> owners, ConcurrentQueue<Exception> failures, Barrier ready)
    {
        try
        {
            owners.Enqueue(Environment.CurrentManagedThreadId);
            var viewport = TestViewport.Create();
            var source = TestViewport.Source(viewport);
            using var frame = TestViewport.Frame(provider, source);
            Dispatcher.CurrentDispatcher.Pump();
            if (!ready.SignalAndWait(TestViewport.TimeoutMilliseconds))
            {
                throw new TimeoutException("Both source-owner threads must retain frames before either source retires.");
            }

            ViewportRendering.RetireTarget(viewport);
        }
        catch (Exception error)
        {
            failures.Enqueue(error);
        }
    }
}
