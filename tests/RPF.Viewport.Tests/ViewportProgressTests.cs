// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Tests;

/// <summary>Checks completed images remain observable while compatible source updates continue.</summary>
public sealed class ViewportProgressTests
{
    /// <summary>Defines the number of continuously superseding owner requests.</summary>
    private const int UpdateCount = 12;

    /// <summary>Defines the bounded submissions needed for twelve updates and one final coalesced request.</summary>
    private const int MaximumSubmissions = 5;

    /// <summary>Defines the native target capacity available to current, pending and briefly retained pixels.</summary>
    private const int MaximumLiveFrames = 3;

    /// <summary>Defines a replacement target dimension.</summary>
    private const int ReplacementDimension = 16;

    /// <summary>Defines the failed submission and its one queued successful replacement.</summary>
    private const int RecoverySubmissions = 2;

    /// <summary>Defines the camera change applied before each native readback result.</summary>
    private const double CameraStep = 0.01;

    /// <summary>Checks progress before the producer stops, with no externally retained frame backlog.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContinuousCameraUpdatesPublishBeforeTheProducerStops()
    {
        using var native = new TestNativeApi();
        using var readback = new ControlledReadback();
        native.ReadbackReady = readback.IsReady;
        await using var provider = new SoftwareViewportProvider(() => native);
        var viewport = TestViewport.Create();
        var source = TestViewport.Source(viewport);
        HashSet<ulong> observed = [];
        ulong lastSequence = 0;
        try
        {
            provider.AcquireFrame(source, 1, 1)?.Dispose();
            for (var index = 0; index < UpdateCount; index++)
            {
                readback.WaitUntilEntered();
                ((OrthographicCamera)viewport.Camera!).Position = new(CameraStep * (index + 1), 0, TestViewport.CameraDistance);
                using var candidate = provider.AcquireFrame(source, 1, 1);
                if (candidate is not null)
                {
                    lastSequence = candidate.Sequence;
                    _ = observed.Add(candidate.Sequence);
                }

                readback.Continue();
            }

            readback.WaitUntilEntered();
            using var last = provider.AcquireFrame(source, 1, 1);
            if (last is not null)
            {
                lastSequence = last.Sequence;
                _ = observed.Add(last.Sequence);
            }
        }
        finally
        {
            readback.Stop();
        }

        var expectedCameraRevision = source.Prepare(1, 1)!.CameraRevision;
        TestViewport.WaitUntil(() => native.LastCameraRevision == expectedCameraRevision);
        using var completed = TestViewport.Frame(provider, source, lastSequence);
        completed.Dispose();
        provider.Dispose();
        TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        await Assert.That(native.RenderCalls <= MaximumSubmissions).IsTrue();
        await Assert.That(native.PeakFrames <= MaximumLiveFrames).IsTrue();
        await Assert.That(native.ReleasedFrames).IsEqualTo(native.RenderCalls);
        await Assert.That(observed.Count).IsNotEqualTo(0);
        await Assert.That(observed.Count >= 2).IsTrue();
    }

    /// <summary>Checks a target change during native readback rejects old pixels before a replacement completes.</summary>
    /// <param name="retire">Whether to retire explicitly instead of changing target dimensions.</param>
    /// <param name="fail">Whether the obsolete readback fails instead of completing.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task TargetChangeDuringReadbackRejectsTheOldCompletion(bool retire, bool fail)
    {
        using var native = new TestNativeApi();
        using var readback = new ControlledReadback(1);
        native.ReadbackReady = readback.IsReady;
        await using var provider = new SoftwareViewportProvider(() => native);
        var viewport = TestViewport.Create();
        var source = TestViewport.Source(viewport);
        bool firstPending;
        bool replacementPending;
        try
        {
            provider.AcquireFrame(source, 1, 1)?.Dispose();
            readback.WaitUntilEntered();
            if (retire)
            {
                ViewportRendering.RetireTarget(viewport);
            }
            else
            {
                viewport.Viewport = new(0, 0, ReplacementDimension, ReplacementDimension);
            }

            using var first = provider.AcquireFrame(source, 1, 1);
            firstPending = first is null;
            native.ReadbackFailure = fail ? new InvalidOperationException("Obsolete target readback failed.") : null;
            readback.Continue();
            readback.WaitUntilEntered();
            using var replacement = provider.AcquireFrame(source, 1, 1);
            replacementPending = replacement is null;
        }
        finally
        {
            readback.Stop();
        }

        using var completed = TestViewport.Frame(provider, source);
        var width = completed.PixelWidth;
        completed.Dispose();
        provider.Dispose();
        TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        await Assert.That(firstPending).IsTrue();
        await Assert.That(replacementPending).IsTrue();
        await Assert.That(width).IsEqualTo(retire ? TestViewport.Dimension : ReplacementDimension);
        await Assert.That(native.ReleasedFrames).IsEqualTo(native.RenderCalls);
    }

    /// <summary>Checks lifetime fencing even when a reattached request reuses the identical immutable target snapshot.</summary>
    /// <param name="fail">Whether the retired lifetime readback fails instead of completing.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SameSnapshotReattachmentRejectsRetiredLifetimeCompletion(bool fail)
    {
        using var native = new TestNativeApi();
        using var readback = new ControlledReadback(1);
        native.ReadbackReady = readback.IsReady;
        await using var actor = new SoftwareViewportActor(() => native);
        var source = TestViewport.Source(TestViewport.Create());
        var snapshot = source.Prepare(1, 1)!;
        var session = new SoftwareViewportSession(actor, source, Dispatcher.CurrentDispatcher);
        bool reattachedPending;
        bool completionRejected;
        try
        {
            session.Request(snapshot)?.Dispose();
            readback.WaitUntilEntered();
            session.Retire();
            using var reattached = session.Request(snapshot);
            reattachedPending = reattached is null;
            native.ReadbackFailure = fail ? new InvalidOperationException("Retired lifetime readback failed.") : null;
            readback.Continue();
            readback.WaitUntilEntered();
            using var stale = session.Request(snapshot);
            completionRejected = stale is null;
        }
        finally
        {
            readback.Stop();
        }

        IViewportFrameLease? completed = null;
        TestViewport.WaitUntil(() => (completed = session.Request(snapshot)) is not null);
        completed!.Dispose();
        session.Detach();
        actor.Dispose();
        TestViewport.WaitUntil(() => actor.ActiveThreads == 0);
        GC.KeepAlive(source);
        await Assert.That(reattachedPending).IsTrue();
        await Assert.That(completionRejected).IsTrue();
        await Assert.That(native.ReleasedFrames).IsEqualTo(native.RenderCalls);
    }

    /// <summary>Checks ordinary resizing retires the current owner without invalidating independently retained pixels.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResizeReturnsPendingAndKeepsIndependentlyHeldPixelsReadable()
    {
        using var native = new TestNativeApi();
        await using var provider = new SoftwareViewportProvider(() => native);
        var viewport = TestViewport.Create();
        var source = TestViewport.Source(viewport);
        using var first = TestViewport.Frame(provider, source);
        var marker = Marshal.ReadByte(first.PixelAddress);
        native.ReadbackAllowed.Reset();
        viewport.Viewport = new(0, 0, ReplacementDimension, ReplacementDimension);
        using var pending = provider.AcquireFrame(source, 1, 1);
        TestViewport.WaitUntil(() => native.RenderCalls > 1);
        native.ReadbackAllowed.Set();
        using var replacement = TestViewport.Frame(provider, source, first.Sequence);
        var preserved = Marshal.ReadByte(first.PixelAddress) == marker;
        var width = replacement.PixelWidth;
        first.Dispose();
        replacement.Dispose();
        pending?.Dispose();
        provider.Dispose();
        TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        await Assert.That(pending is null).IsTrue();
        await Assert.That(preserved).IsTrue();
        await Assert.That(width).IsEqualTo(ReplacementDimension);
        await Assert.That(native.ReleasedFrames).IsEqualTo(native.RenderCalls);
    }

    /// <summary>Checks malformed delayed readback remains observable and cleanup permits a later valid request.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DelayedFailureReleasesItsFrameAndALaterRequestRecovers()
    {
        using var native = new TestNativeApi { InvalidImageHeader = true };
        using var readback = new ControlledReadback();
        native.ReadbackReady = readback.IsReady;
        await using var provider = new SoftwareViewportProvider(() => native);
        var viewport = TestViewport.Create();
        var source = TestViewport.Source(viewport);
        var failure = false;
        try
        {
            provider.AcquireFrame(source, 1, 1)?.Dispose();
            readback.WaitUntilEntered();
            ((OrthographicCamera)viewport.Camera!).Position = new(CameraStep, 0, TestViewport.CameraDistance);
            provider.AcquireFrame(source, 1, 1)?.Dispose();
            readback.Continue();
            readback.WaitUntilEntered();
            readback.Continue();
            readback.WaitUntilEntered();
            readback.Stop();
            TestViewport.WaitUntil(() => failure = HasFailure(provider, source));
        }
        finally
        {
            readback.Stop();
        }

        native.InvalidImageHeader = false;
        ((OrthographicCamera)viewport.Camera!).Position = new(CameraStep + CameraStep, 0, TestViewport.CameraDistance);
        provider.AcquireFrame(source, 1, 1)?.Dispose();
        using var recovered = TestViewport.Frame(provider, source);
        recovered.Dispose();
        provider.Dispose();
        TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        await Assert.That(failure).IsTrue();
        await Assert.That(native.ReleasedFrames).IsEqualTo(native.RenderCalls);
    }

    /// <summary>Checks an old native failure keeps its true identity and queued compatible work recovers without another mutation.</summary>
    /// <param name="unreadableData">Whether optional error metadata rejects access.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NativeFailureKeepsSubmissionIdentityAndQueuedWorkRecovers(bool unreadableData)
    {
        using var native = new TestNativeApi();
        using var readback = new ControlledReadback(1);
        native.ReadbackReady = readback.IsReady;
        await using var provider = new SoftwareViewportProvider(() => native);
        var viewport = TestViewport.Create();
        var source = TestViewport.Source(viewport);
        var submitted = source.Prepare(1, 1)!;
        InvalidOperationException primary = unreadableData ? new UnannotatableFailure() : new InvalidOperationException("Original submitted native readback failed.");
        Exception? observed = null;
        ulong failedFrame;
        try
        {
            provider.AcquireFrame(source, 1, 1)?.Dispose();
            readback.WaitUntilEntered();
            failedFrame = readback.Frame;
            ((OrthographicCamera)viewport.Camera!).Position = new(CameraStep, 0, TestViewport.CameraDistance);
            provider.AcquireFrame(source, 1, 1)?.Dispose();
            native.ReadbackFailure = primary;
            readback.Continue();
            readback.WaitUntilEntered();
            try
            {
                provider.AcquireFrame(source, 1, 1)?.Dispose();
            }
            catch (InvalidOperationException error)
            {
                observed = error;
            }
        }
        finally
        {
            readback.Stop();
        }

        IViewportFrameLease? recovered = null;
        TestViewport.WaitUntil(() => TryAcquireRecovered(provider, source, out recovered));
        recovered!.Dispose();
        provider.Dispose();
        TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        await Assert.That(ReferenceEquals(observed, primary)).IsTrue();
        if (!unreadableData)
        {
            var identity = (SoftwareViewportSession.FailureIdentity)primary.Data[typeof(SoftwareViewportSession.FailureIdentity)]!;
            await Assert.That(identity.SourceId).IsEqualTo(submitted.SourceId);
            await Assert.That(identity.TargetRevision).IsEqualTo(submitted.TargetRevision);
            await Assert.That(identity.Epoch).IsEqualTo(1L);
            await Assert.That(identity.Generation).IsEqualTo(0L);
            await Assert.That(identity.Frame).IsEqualTo(failedFrame);
        }

        await Assert.That(native.RenderCalls).IsEqualTo(RecoverySubmissions);
        await Assert.That(native.ReleasedFrames).IsEqualTo(native.RenderCalls);
    }

    /// <summary>Checks superseded preparation errors keep their own stamp and cannot fault newer queued work.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SupersededPreparationFailureKeepsItsStampAndQueuedWorkSurvives()
    {
        using var native = new TestNativeApi();
        native.CreateAllowed.Reset();
        await using var provider = new SoftwareViewportProvider(() => native);
        var viewport = TestViewport.Create();
        var source = TestViewport.Source(viewport);
        var submitted = source.Prepare(1, 1)!;
        var primary = new InvalidOperationException("Original preparation failed.");
        provider.AcquireFrame(source, 1, 1)?.Dispose();
        TestViewport.WaitUntil(() => native.CreateEntered.IsSet);
        ((OrthographicCamera)viewport.Camera!).Position = new(CameraStep, 0, TestViewport.CameraDistance);
        provider.AcquireFrame(source, 1, 1)?.Dispose();
        native.PreparationFailure = primary;
        native.CreateAllowed.Set();
        using var recovered = TestViewport.Frame(provider, source);
        recovered.Dispose();
        provider.Dispose();
        TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        var identity = (SoftwareViewportSession.FailureIdentity)primary.Data[typeof(SoftwareViewportSession.FailureIdentity)]!;
        await Assert.That(identity.SourceId).IsEqualTo(submitted.SourceId);
        await Assert.That(identity.TargetRevision).IsEqualTo(submitted.TargetRevision);
        await Assert.That(identity.Epoch).IsEqualTo(1L);
        await Assert.That(identity.Generation).IsEqualTo(0L);
        await Assert.That(identity.Frame).IsEqualTo(0UL);
        await Assert.That(native.RenderCalls).IsEqualTo(1);
        await Assert.That(native.ReleasedFrames).IsEqualTo(native.RenderCalls);
    }

    /// <summary>Waits for the queued newer request to clear its predecessor's native failure.</summary>
    /// <param name="provider">The native frame provider.</param>
    /// <param name="source">The live source whose latest request is unchanged.</param>
    /// <param name="frame">The independent recovered image, if one is available.</param>
    /// <returns>Whether the queued compatible request has completed successfully.</returns>
    private static bool TryAcquireRecovered(SoftwareViewportProvider provider, ViewportSceneSource source, out IViewportFrameLease? frame)
    {
        try
        {
            frame = provider.AcquireFrame(source, 1, 1);
            return frame is not null;
        }
        catch (InvalidOperationException)
        {
            frame = null;
            return false;
        }
    }

    /// <summary>Observes the actual asynchronous adapter error on the owning dispatcher.</summary>
    /// <param name="provider">The native provider.</param>
    /// <param name="source">The live scene source.</param>
    /// <returns>Whether the malformed image failure was surfaced.</returns>
    private static bool HasFailure(SoftwareViewportProvider provider, ViewportSceneSource source)
    {
        try
        {
            provider.AcquireFrame(source, 1, 1)?.Dispose();
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    /// <summary>Rejects optional diagnostics while retaining the authoritative native exception identity.</summary>
    private sealed class UnannotatableFailure : InvalidOperationException
    {
        /// <summary>Initializes a new instance of the <see cref="UnannotatableFailure"/> class.</summary>
        public UnannotatableFailure()
            : base("Native failure with inaccessible optional metadata.")
        {
        }

        /// <summary>Initializes a new instance of the <see cref="UnannotatableFailure"/> class.</summary>
        /// <param name="message">The original native error message.</param>
        public UnannotatableFailure(string message)
            : base(message)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="UnannotatableFailure"/> class.</summary>
        /// <param name="message">The original native error message.</param>
        /// <param name="innerException">The original causal error.</param>
        public UnannotatableFailure(string message, Exception innerException)
            : base(message, innerException)
        {
        }

        /// <inheritdoc/>
        public override System.Collections.IDictionary Data => throw new InvalidOperationException("Optional native failure metadata cannot be read.");
    }
}
