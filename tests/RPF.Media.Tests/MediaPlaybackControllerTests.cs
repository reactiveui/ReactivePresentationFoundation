// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media.Tests;

/// <summary>Deterministic ownership/state fixtures; these do not validate decoding or audio devices.</summary>
public sealed class MediaPlaybackControllerTests
{
    /// <summary>The fixture deadline in seconds.</summary>
    private const int WaitTimeoutSeconds = 5;

    /// <summary>The synthetic video width in pixels.</summary>
    private const int FixtureVideoWidth = 2;

    /// <summary>The independently selected test gain.</summary>
    private const double FixtureVolume = 0.75;

    /// <summary>The independently selected test channel balance.</summary>
    private const double FixtureBalance = -0.25;

    /// <summary>The unsupported seek target in seconds.</summary>
    private const int TargetSeekSeconds = 10;

    /// <summary>The expected number of reentrant source openings.</summary>
    private const int ReentrantOpenCount = 2;

    /// <summary>The expected number of distinct completed traversals.</summary>
    private const int CompletedTraversalCount = 2;

    /// <summary>The acknowledged second traversal identity.</summary>
    private const ulong SecondTraversal = 2;

    /// <summary>The synthetic pixel used to verify retained allocation accessibility.</summary>
    private const byte FixturePixel = 42;

    /// <summary>The deadline for every bounded fixture wait.</summary>
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(WaitTimeoutSeconds);

    /// <summary>The initial test source.</summary>
    private static readonly Uri FirstSource = new("file:///first.wav");

    /// <summary>The replacing test source.</summary>
    private static readonly Uri SecondSource = new("file:///second.wav");

    /// <summary>Stale asynchronous opens are disposed without publishing old metadata/events.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task SourceReplacementRejectsLateOpen()
    {
        var dispatcher = new ManualDispatcher();
        using var provider = new ControlledProvider();
        var player = new MediaPlaybackController(dispatcher, provider);
        var opened = 0;
        player.Opened += (_, _) => opened++;
        player.Open(FirstSource);
        var first = provider.WaitRequest();
        player.Open(SecondSource);
        var second = provider.WaitRequest();
        var oldSession = new TestSession(first.Request.SourceGeneration);
        first.Completion.SetResult(oldSession);
        var newSession = new TestSession(second.Request.SourceGeneration);
        second.Completion.SetResult(newSession);
        dispatcher.PumpUntil(() => opened == 1 && oldSession.Disposed == 1);
        var source = player.Source;
        player.Dispose();
        dispatcher.PumpUntil(() => newSession.Disposed == 1);
        await Assert.That(source).IsEqualTo(SecondSource);
        await Assert.That(opened).IsEqualTo(1);
        await Assert.That(oldSession.Commands.Count).IsEqualTo(0);
    }

    /// <summary>Metadata precedes opened, and transport/settings entered while probing are retained.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task OpenedSeesMetadataAndLatestDesiredTransport()
    {
        var dispatcher = new ManualDispatcher();
        using var provider = new ControlledProvider();
        var player = new MediaPlaybackController(dispatcher, provider);
        var visibleWidth = 0;
        player.Opened += (_, _) => visibleWidth = player.Metadata.VideoWidth;
        player.Open(FirstSource);
        var request = provider.WaitRequest();
        player.SetTransport(MediaTransport.Play);
        player.SetMix(new(FixtureVolume, FixtureBalance, true));
        var session = new TestSession(request.Request.SourceGeneration);
        request.Completion.SetResult(session);
        dispatcher.PumpUntil(() => visibleWidth != 0);
        var command = session.Commands[^1];
        var mix = session.Commands[0].Mix;
        player.Dispose();
        dispatcher.PumpUntil(() => session.Disposed == 1);
        await Assert.That(visibleWidth).IsEqualTo(FixtureVideoWidth);
        await Assert.That(command.Transport).IsEqualTo(MediaTransport.Play);
        await Assert.That(mix).IsEqualTo(new(FixtureVolume, FixtureBalance, true));
    }

    /// <summary>A reentrant opened handler may replace Source safely.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task OpenedReplacementCancelsOldObservation()
    {
        var dispatcher = new ManualDispatcher();
        using var provider = new ControlledProvider();
        var player = new MediaPlaybackController(dispatcher, provider);
        var opens = 0;
        player.Opened += (_, _) =>
        {
            opens++;
            if (opens != 1)
            {
                return;
            }

            player.Open(SecondSource);
        };
        player.Open(FirstSource);
        var first = provider.WaitRequest();
        var oldSession = new TestSession(first.Request.SourceGeneration);
        first.Completion.SetResult(oldSession);
        dispatcher.PumpUntil(() => opens == 1);
        var second = provider.WaitRequest();
        var newSession = new TestSession(second.Request.SourceGeneration);
        second.Completion.SetResult(newSession);
        dispatcher.PumpUntil(() => opens == ReentrantOpenCount && oldSession.Disposed == 1);
        player.Dispose();
        dispatcher.PumpUntil(() => newSession.Disposed == 1);
        await Assert.That(opens).IsEqualTo(ReentrantOpenCount);
    }

    /// <summary>Handler faults are dispatcher faults and do not manufacture decoder failure.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ThrowingOpenedHandlerDoesNotFailProvider()
    {
        var dispatcher = new ManualDispatcher();
        using var provider = new ControlledProvider();
        var player = new MediaPlaybackController(dispatcher, provider);
        var failures = 0;
        var ended = 0;
        player.Opened += static (_, _) => throw new InvalidOperationException("User callback fault");
        player.Failed += (_, _) => failures++;
        player.Ended += (_, _) => ended++;
        player.Open(FirstSource);
        var request = provider.WaitRequest();
        var session = new TestSession(request.Request.SourceGeneration);
        request.Completion.SetResult(session);
        dispatcher.PumpUntil(() => dispatcher.Errors.Count == 1);
        session.Push(MediaEventKind.Ended, MediaPlaybackState.Ended);
        dispatcher.PumpUntil(() => ended == 1);
        player.Dispose();
        dispatcher.PumpUntil(() => session.Disposed == 1);
        await Assert.That(failures).IsEqualTo(0);
        await Assert.That(ended).IsEqualTo(1);
    }

    /// <summary>Commands rejected by a bounded provider are honest terminal failures.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task UnsupportedSeekDoesNotPretendPositionMoved()
    {
        var dispatcher = new ManualDispatcher();
        using var provider = new ControlledProvider();
        var player = new MediaPlaybackController(dispatcher, provider);
        var failures = 0;
        var opened = false;
        player.Failed += (_, _) => failures++;
        player.Opened += (_, _) => opened = true;
        player.Open(FirstSource);
        var request = provider.WaitRequest();
        var session = new TestSession(request.Request.SourceGeneration);
        request.Completion.SetResult(session);
        dispatcher.PumpUntil(() => opened);
        session.Rejection = MediaCommandResult.Unsupported;
        var accepted = player.TrySeek(TimeSpan.FromSeconds(TargetSeekSeconds));
        var snapshot = player.Snapshot;
        dispatcher.PumpUntil(() => session.Disposed == 1);
        player.Dispose();
        await Assert.That(accepted).IsFalse();
        await Assert.That(snapshot.Position).IsEqualTo(TimeSpan.Zero);
        await Assert.That(snapshot.State).IsEqualTo(MediaPlaybackState.Failed);
        await Assert.That(failures).IsEqualTo(1);
    }

    /// <summary>Repeated completion is suppressed until a new traversal is acknowledged.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task EndedIsOncePerAcknowledgedTraversal()
    {
        var dispatcher = new ManualDispatcher();
        using var provider = new ControlledProvider();
        var player = new MediaPlaybackController(dispatcher, provider);
        var opened = false;
        var ended = 0;
        player.Opened += (_, _) => opened = true;
        player.Ended += (_, _) => ended++;
        player.Open(FirstSource);
        var request = provider.WaitRequest();
        var session = new TestSession(request.Request.SourceGeneration);
        request.Completion.SetResult(session);
        dispatcher.PumpUntil(() => opened);
        session.Push(MediaEventKind.Ended, MediaPlaybackState.Ended);
        session.Push(MediaEventKind.Ended, MediaPlaybackState.Ended);
        session.Push(MediaEventKind.Ended, MediaPlaybackState.Ended, traversal: SecondTraversal);
        dispatcher.PumpUntil(() => ended == CompletedTraversalCount);
        player.Dispose();
        dispatcher.PumpUntil(() => session.Disposed == 1);
        await Assert.That(ended).IsEqualTo(CompletedTraversalCount);
    }

    /// <summary>Rendering retains pixels through Close and releases the allocation exactly once.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task RenderLeaseOutlivesClose()
    {
        var dispatcher = new ManualDispatcher();
        using var provider = new ControlledProvider();
        var player = new MediaPlaybackController(dispatcher, provider);
        var opened = false;
        var frames = 0;
        player.Opened += (_, _) => opened = true;
        player.FrameChanged += (_, _) => frames++;
        player.Open(FirstSource);
        var request = provider.WaitRequest();
        var session = new TestSession(request.Request.SourceGeneration);
        request.Completion.SetResult(session);
        dispatcher.PumpUntil(() => opened);
        var allocation = new TestPixels(request.Request.SourceGeneration);
        session.NextFrame = allocation.Lease();
        session.Push(MediaEventKind.FrameAvailable);
        dispatcher.PumpUntil(() => frames == 1);
        var rendering = player.AcquireFrame()!;
        player.Dispose();
        dispatcher.PumpUntil(() => session.Disposed == 1);
        var byteAfterClose = Marshal.ReadByte(rendering.PixelAddress);
        var freedBeforeRelease = allocation.Freed;
        rendering.Dispose();
        rendering.Dispose();
        await Assert.That(byteAfterClose).IsEqualTo(FixturePixel);
        await Assert.That(freedBeforeRelease).IsFalse();
        await Assert.That(allocation.Freed).IsTrue();
    }

    /// <summary>Shutdown cancels idle sessions and clears queued callbacks.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ShutdownReclaimsIdleSession()
    {
        var dispatcher = new ManualDispatcher();
        using var provider = new ControlledProvider();
        var player = new MediaPlaybackController(dispatcher, provider);
        var opened = false;
        player.Opened += (_, _) => opened = true;
        player.Open(FirstSource);
        var request = provider.WaitRequest();
        var session = new TestSession(request.Request.SourceGeneration);
        request.Completion.SetResult(session);
        dispatcher.PumpUntil(() => opened);
        dispatcher.Shutdown();
        dispatcher.PumpUntil(() => session.Disposed == 1);
        var closedState = player.Snapshot.State;
        player.Dispose();
        await Assert.That(closedState).IsEqualTo(MediaPlaybackState.Closed);
        await Assert.That(dispatcher.PendingCount).IsEqualTo(0);
    }

    /// <summary>Close never disposes source registrations before delayed provider ownership is relinquished.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task CloseWaitsForAsynchronousProviderRelinquishment()
    {
        var dispatcher = new ManualDispatcher();
        using var provider = new ControlledProvider();
        var player = new MediaPlaybackController(dispatcher, provider);
        var opened = false;
        player.Opened += (_, _) => opened = true;
        player.Open(FirstSource);
        var request = provider.WaitRequest();
        var session = new TestSession(request.Request.SourceGeneration)
        {
            ReleaseGate = new(TaskCreationOptions.RunContinuationsAsynchronously),
        };
        request.Completion.SetResult(session);
        dispatcher.PumpUntil(() => opened);
        var observation = player.PendingCompletion;
        player.Dispose();
        dispatcher.PumpUntil(() => session.ReleaseStarted.Task.IsCompleted);
        var completedBeforeRelinquishment = observation.IsCompleted;
        var registrationsAliveBeforeRelinquishment = request.CancellationToken.WaitHandle is not null;
        var disposedBeforeRelinquishment = session.Disposed;
        session.ReleaseGate.SetResult();
        await observation.WaitAsync(WaitTimeout);
        await Assert.That(completedBeforeRelinquishment).IsFalse();
        await Assert.That(registrationsAliveBeforeRelinquishment).IsTrue();
        await Assert.That(disposedBeforeRelinquishment).IsEqualTo(0);
        await Assert.That(session.Disposed).IsEqualTo(1);
    }

    /// <summary>Observer completion cannot dispose registrations while a simultaneous Cancel still executes callbacks.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task CancellationCallbacksOutliveConcurrentObserverRelease()
    {
        var dispatcher = new ManualDispatcher();
        using var provider = new ControlledProvider();
        var player = new MediaPlaybackController(dispatcher, provider);
        var opened = false;
        player.Opened += (_, _) => opened = true;
        player.Open(FirstSource);
        var request = provider.WaitRequest();
        using var barrier = new CancellationBarrier();
        await using var registration = request.CancellationToken.Register(static value => ((CancellationBarrier)value!).HoldCallback(), barrier);
        var session = new TestSession(request.Request.SourceGeneration)
        {
            ReleaseGate = new(TaskCreationOptions.RunContinuationsAsynchronously),
        };
        request.Completion.SetResult(session);
        dispatcher.PumpUntil(() => opened);
        var observation = player.PendingCompletion;
        Exception? callbackLifetimeError = null;
        var releaser = Task.Run(async () =>
        {
            try
            {
                if (!barrier.WaitStarted())
                {
                    throw new TimeoutException("The concurrent source-release fixture did not start cancellation.");
                }

                await session.ReleaseStarted.Task.WaitAsync(WaitTimeout);
                session.ReleaseGate.SetResult();
                await observation.WaitAsync(WaitTimeout);
                _ = request.CancellationToken.WaitHandle;
            }
            catch (Exception exception)
            {
                callbackLifetimeError = exception;
            }
            finally
            {
                barrier.Release();
            }
        });
        player.Dispose();
        await releaser.WaitAsync(WaitTimeout);
        await Assert.That(callbackLifetimeError).IsNull();
        await Assert.That(session.Disposed).IsEqualTo(1);
    }

    /// <summary>A replaced controller cannot reuse a source identity or publish a previously queued opened callback.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task CloseReopenAcrossControllersNeverReusesSourceIdentity()
    {
        var dispatcher = new ManualDispatcher();
        using var provider = new ControlledProvider();
        var first = new MediaPlaybackController(dispatcher, provider);
        var staleOpened = 0;
        first.Opened += (_, _) => staleOpened++;
        first.Open(FirstSource);
        var oldRequest = provider.WaitRequest();
        var oldSession = new TestSession(oldRequest.Request.SourceGeneration);
        oldRequest.Completion.SetResult(oldSession);
        if (!SpinWait.SpinUntil(() => dispatcher.PendingCount > 0, WaitTimeout))
        {
            throw new TimeoutException("The old source did not queue its opened callback.");
        }

        first.Dispose();
        var second = new MediaPlaybackController(dispatcher, provider);
        var newOpened = 0;
        second.Opened += (_, _) => newOpened++;
        second.Open(SecondSource);
        var newRequest = provider.WaitRequest();
        var newSession = new TestSession(newRequest.Request.SourceGeneration);
        newRequest.Completion.SetResult(newSession);
        dispatcher.PumpUntil(() => newOpened == 1 && oldSession.Disposed == 1);
        second.Dispose();
        dispatcher.PumpUntil(() => newSession.Disposed == 1);
        await Assert.That(oldRequest.Request.SourceGeneration < newRequest.Request.SourceGeneration).IsTrue();
        await Assert.That(staleOpened).IsEqualTo(0);
        await Assert.That(newOpened).IsEqualTo(1);
    }

    /// <summary>Allocator exhaustion preserves the current session and source; Close still performs cleanup with identity zero.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ExhaustedAllocatorPreservesCurrentSourceAndAllowsClose()
    {
        var dispatcher = new ManualDispatcher();
        using var provider = new ControlledProvider();
        long counter = 0;
        var player = new MediaPlaybackController(
            dispatcher,
            provider,
            allocateGeneration: () => MediaServices.AllocateSourceGeneration(ref counter));
        var opened = false;
        player.Opened += (_, _) => opened = true;
        player.Open(FirstSource);
        var request = provider.WaitRequest();
        var session = new TestSession(request.Request.SourceGeneration);
        request.Completion.SetResult(session);
        dispatcher.PumpUntil(() => opened);
        counter = long.MaxValue;
        Exception? allocationFailure = null;
        try
        {
            player.Open(SecondSource);
        }
        catch (Exception exception)
        {
            allocationFailure = exception;
        }

        var preservedSource = player.Source;
        var preservedMetadata = player.Metadata;
        var preservedGeneration = player.Snapshot.SourceGeneration;
        var cancelledBeforeClose = request.CancellationToken.IsCancellationRequested;
        player.Close();
        var closedGeneration = player.Snapshot.SourceGeneration;
        player.Dispose();
        dispatcher.PumpUntil(() => session.Disposed == 1);
        await Assert.That(allocationFailure is OverflowException).IsTrue();
        await Assert.That(counter).IsEqualTo(long.MaxValue);
        await Assert.That(preservedSource).IsEqualTo(FirstSource);
        await Assert.That(preservedMetadata.VideoWidth).IsEqualTo(FixtureVideoWidth);
        await Assert.That(preservedGeneration).IsEqualTo(request.Request.SourceGeneration);
        await Assert.That(cancelledBeforeClose).IsFalse();
        await Assert.That(closedGeneration).IsEqualTo(0UL);
        await Assert.That(session.Disposed).IsEqualTo(1);
    }

    /// <summary>Finalizer-like abandonment returns before a deliberately blocked cancellation callback finishes on a worker.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task AbandonDoesNotRunCancellationCallbacksOnFinalizerThread()
    {
        var dispatcher = new ManualDispatcher();
        using var provider = new ControlledProvider();
        var player = new MediaPlaybackController(dispatcher, provider);
        var opened = false;
        player.Opened += (_, _) => opened = true;
        player.Open(FirstSource);
        var request = provider.WaitRequest();
        var session = new TestSession(request.Request.SourceGeneration);
        request.Completion.SetResult(session);
        dispatcher.PumpUntil(() => opened);
        using var barrier = new CancellationBarrier();
        await using var registration = request.CancellationToken.Register(static value => ((CancellationBarrier)value!).HoldCallback(), barrier);
        using var returned = new ManualResetEventSlim();
        Exception? abandonmentFailure = null;
        var abandonmentThread = new Thread(() =>
        {
            try
            {
                player.Abandon();
            }
            catch (Exception exception)
            {
                abandonmentFailure = exception;
            }
            finally
            {
                returned.Set();
            }
        }) { IsBackground = true };
        abandonmentThread.Start();
        bool returnedBeforeCallbackRelease;
        bool callbackStarted;
        bool callbackUsedWorker;
        try
        {
            returnedBeforeCallbackRelease = returned.Wait(WaitTimeout);
            callbackStarted = barrier.WaitStarted();
            callbackUsedWorker = barrier.CallbackThread != abandonmentThread.ManagedThreadId;
        }
        finally
        {
            barrier.Release();
        }

        dispatcher.PumpUntil(() => player.Source is null && session.Disposed == 1);
        player.Dispose();
        var abandonedThreadRetired = abandonmentThread.Join(WaitTimeout);
        await Assert.That(returnedBeforeCallbackRelease).IsTrue();
        await Assert.That(callbackStarted).IsTrue();
        await Assert.That(callbackUsedWorker).IsTrue();
        await Assert.That(abandonedThreadRetired).IsTrue();
        await Assert.That(abandonmentFailure).IsNull();
    }

    /// <summary>Models late providers while retaining each immutable opening request.</summary>
    private sealed class ControlledProvider : IMediaProvider, IDisposable
    {
        /// <summary>The bounded test's pending opening requests.</summary>
        private readonly ConcurrentQueue<PendingOpen> _requests = new();

        /// <summary>The owned request-arrival notification.</summary>
        private readonly SemaphoreSlim _signal = new(0);

        /// <inheritdoc/>
        public ValueTask<IMediaSession> OpenAsync(MediaOpenRequest request, CancellationToken cancellationToken)
        {
            var pending = new PendingOpen(request, cancellationToken);
            _requests.Enqueue(pending);
            _ = _signal.Release();

            // Deliberately retain a blocked probe even after cancellation to validate late ownership release.
            return new(pending.Completion.Task);
        }

        /// <inheritdoc/>
        public void Dispose() => _signal.Dispose();

        /// <summary>Waits for one asynchronously initiated request on the fixture owner.</summary>
        /// <returns>The immutable request and controlled provider completion.</returns>
        internal PendingOpen WaitRequest()
        {
            if (!_signal.Wait(WaitTimeout) || !_requests.TryDequeue(out var request))
            {
                throw new TimeoutException("The controller did not initiate asynchronous open.");
            }

            return request;
        }
    }

    /// <summary>Retains one immutable source request and its cancellation identity.</summary>
    /// <param name="request">The opening configuration.</param>
    /// <param name="cancellationToken">The observed source cancellation.</param>
    private sealed class PendingOpen(MediaOpenRequest request, CancellationToken cancellationToken)
    {
        /// <summary>Gets the immutable source request.</summary>
        internal MediaOpenRequest Request { get; } = request;

        /// <summary>Gets the source cancellation identity used to verify registration ownership.</summary>
        internal CancellationToken CancellationToken { get; } = cancellationToken;

        /// <summary>Gets the independently completed provider opening.</summary>
        internal TaskCompletionSource<IMediaSession> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    /// <summary>Publishes controlled metadata, state and retained pixels without decoding or audio claims.</summary>
    /// <param name="generation">The test source identity.</param>
    private sealed class TestSession(ulong generation) : IMediaSession
    {
        /// <summary>The synthetic video's finite duration in seconds.</summary>
        private const int FixtureDurationSeconds = 5;

        /// <summary>The controlled lifecycle capacity.</summary>
        private const int FixtureEventCapacity = 8;

        /// <summary>The bounded synthetic lifecycle stream.</summary>
        private readonly Channel<MediaEvent> _events = Channel.CreateBounded<MediaEvent>(FixtureEventCapacity);

        /// <summary>The number of completed provider ownership releases.</summary>
        private int _disposed;

        /// <inheritdoc/>
        public MediaMetadata Metadata { get; } = new(new Duration(TimeSpan.FromSeconds(FixtureDurationSeconds)), FixtureVideoWidth, 1, false, true, true, true);

        /// <inheritdoc/>
        public MediaSnapshot InitialSnapshot { get; } = new(generation, 0, 1, MediaPlaybackState.Paused, TimeSpan.Zero, false, null, null);

        /// <summary>Gets accepted immutable commands in serial order.</summary>
        internal List<MediaCommand> Commands { get; } = [];

        /// <summary>Gets or sets the next controlled command acknowledgement.</summary>
        internal MediaCommandResult Rejection { get; set; } = MediaCommandResult.Accepted;

        /// <summary>Gets or sets one owned synthetic frame awaiting acquisition.</summary>
        internal IMediaFrameLease? NextFrame { get; set; }

        /// <summary>Gets the completed ownership release count.</summary>
        internal int Disposed => Volatile.Read(ref _disposed);

        /// <summary>Gets an optional asynchronous ownership-release barrier.</summary>
        internal TaskCompletionSource? ReleaseGate { get; init; }

        /// <summary>Gets notification that asynchronous provider release has begun.</summary>
        internal TaskCompletionSource ReleaseStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <inheritdoc/>
        public MediaCommandResult TryCommand(MediaCommand command)
        {
            Commands.Add(command);
            return Rejection;
        }

        /// <inheritdoc/>
        public async IAsyncEnumerable<MediaEvent> ReadEventsAsync([EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await foreach (var record in _events.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
            {
                yield return record;
            }
        }

        /// <inheritdoc/>
        public IMediaFrameLease? TryAcquireFrame()
        {
            var frame = NextFrame;
            NextFrame = null;
            return frame;
        }

        /// <inheritdoc/>
        public void Cancel()
        {
        }

        /// <inheritdoc/>
        public async ValueTask DisposeAsync()
        {
            _ = ReleaseStarted.TrySetResult();
            if (ReleaseGate is not null)
            {
                await ReleaseGate.Task.ConfigureAwait(false);
            }

            NextFrame?.Dispose();
            NextFrame = null;
            _ = Interlocked.Increment(ref _disposed);
        }

        /// <summary>Queues one controlled lifecycle transition.</summary>
        /// <param name="kind">The lifecycle edge.</param>
        /// <param name="state">The acknowledged transport state.</param>
        /// <param name="traversal">The acknowledged traversal identity.</param>
        internal void Push(MediaEventKind kind, MediaPlaybackState state = MediaPlaybackState.Paused, ulong traversal = 1)
        {
            var snapshot = InitialSnapshot with { State = state, Traversal = traversal };
            if (_events.Writer.TryWrite(new(kind, snapshot)))
            {
                return;
            }

            throw new InvalidOperationException("The fixture's bounded lifecycle queue is full.");
        }
    }

    /// <summary>Runs controlled owner-thread callbacks while retaining task faults and cancellation.</summary>
    private sealed class ManualDispatcher : IMediaDispatcher
    {
        /// <summary>The owner managed thread identity.</summary>
        private readonly int _thread = Environment.CurrentManagedThreadId;

        /// <summary>The test's pending owner callbacks.</summary>
        private readonly ConcurrentQueue<PendingDispatch> _pending = new();

        /// <inheritdoc/>
        public event EventHandler? ShutdownStarted;

        /// <inheritdoc/>
        public bool HasShutdownStarted { get; private set; }

        /// <summary>Gets recorded user callback faults.</summary>
        internal List<Exception> Errors { get; } = [];

        /// <summary>Gets the pending callback count.</summary>
        internal int PendingCount => _pending.Count;

        /// <inheritdoc/>
        public void VerifyAccess()
        {
            if (_thread == Environment.CurrentManagedThreadId)
            {
                return;
            }

            throw new InvalidOperationException("The controller escaped its owner thread.");
        }

        /// <inheritdoc/>
        public ValueTask InvokeAsync(Action action, CancellationToken cancellationToken)
        {
            if (HasShutdownStarted)
            {
                return ValueTask.FromCanceled(new(true));
            }

            var pending = new PendingDispatch(action, cancellationToken);
            _pending.Enqueue(pending);
            return new(pending.Completion.Task);
        }

        /// <summary>Invalidates the owner before cancelling every queued callback.</summary>
        internal void Shutdown()
        {
            VerifyAccess();
            HasShutdownStarted = true;
            ShutdownStarted?.Invoke(this, EventArgs.Empty);
            while (_pending.TryDequeue(out var pending))
            {
                pending.Cancel();
            }
        }

        /// <summary>Pumps owner callbacks until a bounded fixture condition succeeds.</summary>
        /// <param name="condition">The expected observed state.</param>
        internal void PumpUntil(Func<bool> condition)
        {
            VerifyAccess();
            var started = Stopwatch.GetTimestamp();
            while (!condition())
            {
                if (Stopwatch.GetElapsedTime(started) > WaitTimeout)
                {
                    throw new TimeoutException("The deterministic controller did not reach its expected state.");
                }

                if (_pending.TryDequeue(out var pending))
                {
                    pending.Execute(Errors);
                }
                else
                {
                    _ = Thread.Yield();
                }
            }
        }
    }

    /// <summary>Retains a cancellable owner callback until deterministic execution or cancellation.</summary>
    private sealed class PendingDispatch
    {
        /// <summary>The owned callback cancellation registration.</summary>
        private readonly CancellationTokenRegistration _registration;

        /// <summary>The callback reclaimed atomically by cancellation or execution.</summary>
        private Action? _action;

        /// <summary>Initializes a new instance of the <see cref="PendingDispatch"/> class.</summary>
        /// <param name="action">The owner callback.</param>
        /// <param name="cancellationToken">The source cancellation identity.</param>
        internal PendingDispatch(Action action, CancellationToken cancellationToken)
        {
            _action = action;
            _registration = cancellationToken.Register(Cancel);
        }

        /// <summary>Gets completion of callback execution or cancellation.</summary>
        internal TaskCompletionSource Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Executes and records faults without translating them into provider failures.</summary>
        /// <param name="errors">The owner fault sink.</param>
        internal void Execute(List<Exception> errors)
        {
            var action = Interlocked.Exchange(ref _action, null);
            if (action is not null)
            {
                try
                {
                    action();
                }
                catch (Exception exception)
                {
                    errors.Add(exception);
                }

                _ = Completion.TrySetResult();
            }

            _registration.Dispose();
        }

        /// <summary>Reclaims the callback before notifying the awaiting observer.</summary>
        internal void Cancel()
        {
            _ = Interlocked.Exchange(ref _action, null);
            _ = Completion.TrySetCanceled();
        }
    }

    /// <summary>Owns one synthetic allocation shared by independently disposable rendering leases.</summary>
    private sealed class TestPixels
    {
        /// <summary>The synthetic RGBA allocation size and row stride.</summary>
        private const int FixtureVideoBytes = 8;

        /// <summary>Serializes reference counting and native allocation reclamation.</summary>
        private readonly MediaTestLock _gate = new();

        /// <summary>The immutable validated pixel geometry.</summary>
        private readonly MediaFrameDescriptor _descriptor;

        /// <summary>The owned native allocation while any lease exists.</summary>
        private nint _address = Marshal.AllocHGlobal(FixtureVideoBytes);

        /// <summary>The number of independently owned active leases.</summary>
        private int _references;

        /// <summary>Initializes a new instance of the <see cref="TestPixels"/> class.</summary>
        /// <param name="generation">The immutable source identity.</param>
        internal TestPixels(ulong generation)
        {
            _descriptor = new(generation, 1, TimeSpan.Zero, null, FixtureVideoWidth, 1, FixtureVideoBytes, FixtureVideoBytes);
            Marshal.WriteByte(_address, FixturePixel);
        }

        /// <summary>Gets whether the final lease reclaimed the allocation.</summary>
        internal bool Freed => Volatile.Read(ref _address) == 0;

        /// <summary>Retains one independent synthetic rendering reference.</summary>
        /// <returns>A lease keeping native pixels alive until it is disposed.</returns>
        internal IMediaFrameLease Lease()
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_address == 0, this);
                _references++;
                return new TestLease(this, _descriptor, _address);
            }
        }

        /// <summary>Reclaims native pixels exactly when the final independent lease is released.</summary>
        private void Release()
        {
            lock (_gate)
            {
                _references--;
                if (_references == 0)
                {
                    Marshal.FreeHGlobal(_address);
                    _address = 0;
                }
            }
        }

        /// <summary>Retains one protected pointer through the public provider allocation contract.</summary>
        /// <param name="pixels">The refcounted native allocation.</param>
        /// <param name="descriptor">The immutable geometry.</param>
        /// <param name="address">The pointer protected by this retained allocation.</param>
        private sealed class TestLease(TestPixels pixels, MediaFrameDescriptor descriptor, nint address) : IMediaFrameLease
        {
            /// <summary>The independently reclaimed allocation owner.</summary>
            private TestPixels? _pixels = pixels;

            /// <inheritdoc/>
            public MediaFrameDescriptor Descriptor { get; } = descriptor;

            /// <inheritdoc/>
            [SuppressMessage(
                "Interop",
                "SST2328",
                Justification = "Implements the retained IMediaFrameLease pointer contract; this lease protects the allocation.")]
            public nint PixelAddress { get; } = address;

            /// <inheritdoc/>
            public IMediaFrameLease Retain() => (Volatile.Read(ref _pixels) ?? throw new ObjectDisposedException(nameof(TestLease))).Lease();

            /// <inheritdoc/>
            public void Dispose() => Interlocked.Exchange(ref _pixels, null)?.Release();
        }
    }

    /// <summary>Owns the blocking callback barrier needed to prove concurrent token-source disposal safety.</summary>
    private sealed class CancellationBarrier : IDisposable
    {
        /// <summary>The owned callback-entry signal.</summary>
        private readonly ManualResetEventSlim _started = new();

        /// <summary>The owned callback-return signal.</summary>
        private readonly ManualResetEventSlim _release = new();

        /// <summary>The managed thread executing the deliberately blocked callback.</summary>
        private int _callbackThread;

        /// <summary>Gets the recorded callback thread identity.</summary>
        internal int CallbackThread => Volatile.Read(ref _callbackThread);

        /// <inheritdoc/>
        public void Dispose()
        {
            _started.Dispose();
            _release.Dispose();
        }

        /// <summary>Waits for the callback to begin on the cancelling owner.</summary>
        /// <returns>Whether callback entry occurred before the fixture deadline.</returns>
        internal bool WaitStarted() => _started.Wait(WaitTimeout);

        /// <summary>Allows the cancelling owner callback to return.</summary>
        internal void Release() => _release.Set();

        /// <summary>Holds the cancelling owner's callback while asynchronous observation relinquishes ownership.</summary>
        internal void HoldCallback()
        {
            Volatile.Write(ref _callbackThread, Environment.CurrentManagedThreadId);
            _started.Set();
            if (_release.Wait(WaitTimeout))
            {
                return;
            }

            throw new TimeoutException("The concurrent source-release fixture did not release cancellation.");
        }
    }
}
