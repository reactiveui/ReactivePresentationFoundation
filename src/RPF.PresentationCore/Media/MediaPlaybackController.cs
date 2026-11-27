// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>Owns independent-mode source generations and observed state without owning decoder implementations.</summary>
internal sealed class MediaPlaybackController : IDisposable
{
    /// <summary>The bounded owner-thread dispatch seam.</summary>
    private readonly IMediaDispatcher _dispatcher;

    /// <summary>The optional decode/audio provider captured by this controller.</summary>
    private readonly IMediaProvider? _provider;

    /// <summary>The immutable native resource limits.</summary>
    private readonly MediaResourceBudget _budget;

    /// <summary>The optional isolated allocator seam used only by deterministic ownership fixtures.</summary>
    private readonly Func<ulong>? _allocateGeneration;

    /// <summary>The one retained current presentation allocation.</summary>
    private readonly MediaFrameSlot _frame = new();

    /// <summary>The current asynchronous source lifetime.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Usage",
        "CA2213:Disposable fields should be disposed",
        Justification = "ObserveAsync owns each lifetime; its finally awaits ReleaseAsync and provider DisposeAsync. " +
            "Close cancels and drops the borrowed current pointer. Synchronous disposal would race token registrations.")]
    private OpenLifetime? _opening;

    /// <summary>The never-reused source identity.</summary>
    private ulong _generation;

    /// <summary>The last successfully submitted command serial.</summary>
    private ulong _serial;

    /// <summary>The last traversal whose completion was published.</summary>
    private ulong? _endedTraversal;

    /// <summary>The desired independent transport.</summary>
    private MediaTransport _transport;

    /// <summary>The desired immutable gain settings.</summary>
    private MediaMix _mix = MediaMix.Default;

    /// <summary>The desired playback rate.</summary>
    private double _speedRatio = 1;

    /// <summary>Whether paused seek frames may be published.</summary>
    private bool _scrubbing;

    /// <summary>Whether a finalizer worker owns abandonment and publication must stop immediately.</summary>
    private int _abandoned;

    /// <summary>Whether mutable controller ownership was released.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="MediaPlaybackController"/> class.</summary>
    /// <param name="dispatcher">The owning dispatcher seam.</param>
    /// <param name="provider">The optional provider.</param>
    /// <param name="budget">The finite resource limits, or defaults.</param>
    /// <param name="allocateGeneration">The optional isolated allocator used by exhaustion fixtures.</param>
    internal MediaPlaybackController(
        IMediaDispatcher dispatcher,
        IMediaProvider? provider,
        MediaResourceBudget? budget = null,
        Func<ulong>? allocateGeneration = null)
    {
        _dispatcher = dispatcher;
        _provider = provider;
        _allocateGeneration = allocateGeneration;
        _budget = budget ?? MediaResourceBudget.Default;
        _budget.Validate();
        dispatcher.VerifyAccess();
        dispatcher.ShutdownStarted += OnShutdown;
    }

    /// <summary>Occurs after natural metadata is committed.</summary>
    internal event EventHandler? Opened;

    /// <summary>Occurs once after all output drains for an acknowledged traversal.</summary>
    internal event EventHandler? Ended;

    /// <summary>Occurs after a buffering-start edge is committed.</summary>
    internal event EventHandler? BufferingStarted;

    /// <summary>Occurs after a buffering-end edge is committed.</summary>
    internal event EventHandler? BufferingEnded;

    /// <summary>Occurs when the source reports an embedded command that is due.</summary>
    internal event EventHandler<(string Type, string Parameter)>? ScriptCommand;

    /// <summary>Occurs after the current source commits terminal failure.</summary>
    internal event EventHandler<System.Windows.Media.ExceptionEventArgs>? Failed;

    /// <summary>Occurs after the current presentation frame is replaced.</summary>
    internal event EventHandler? FrameChanged;

    /// <summary>Gets the selected source URI, or null while closed.</summary>
    internal Uri? Source { get; private set; }

    /// <summary>Gets committed immutable natural stream metadata.</summary>
    internal MediaMetadata Metadata { get; private set; } = MediaMetadata.Empty;

    /// <summary>Gets the last consistent acknowledged provider state.</summary>
    internal MediaSnapshot Snapshot { get; private set; } = new(0, 0, 0, MediaPlaybackState.Closed, TimeSpan.Zero, false, null, null);

    /// <summary>Gets completion for host diagnostics; UI code never synchronously waits for it.</summary>
    internal Task PendingCompletion => _opening?.Completion ?? Task.CompletedTask;

    /// <inheritdoc/>
    public void Dispose()
    {
        _dispatcher.VerifyAccess();
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _dispatcher.ShutdownStarted -= OnShutdown;
        CloseCore();
        _frame.Dispose();
    }

    /// <summary>Replaces the source and initiates asynchronous provider probing.</summary>
    /// <param name="source">The source value.</param>
    internal void Open(Uri source)
    {
        VerifyWritable();
        ArgumentNullException.ThrowIfNull(source);
        if (!source.IsAbsoluteUri)
        {
            throw new ArgumentException("The owner must resolve a relative media URI against its base URI.", nameof(source));
        }

        var generation = _allocateGeneration?.Invoke() ?? MediaServices.AllocateSourceGeneration();
        if (generation == 0)
        {
            throw new InvalidOperationException("A media source allocator must provide a positive identity.");
        }

        _opening?.Cancel();
        _frame.Replace(null);
        _generation = generation;
        _serial = 0;
        _endedTraversal = null;
        Source = source;
        Metadata = MediaMetadata.Empty;
        Snapshot = new(generation, 0, 0, MediaPlaybackState.Opening, TimeSpan.Zero, false, null, null);
        var lifetime = new OpenLifetime(generation);
        _opening = lifetime;
        var request = new MediaOpenRequest(source, generation, _transport, _mix, _speedRatio, _scrubbing, _budget);
        lifetime.Completion = Task.Run(() => ObserveAsync(lifetime, request));
    }

    /// <summary>Cancels source publication and releases presentation ownership.</summary>
    internal void Close()
    {
        VerifyWritable();
        CloseCore();
    }

    /// <summary>Updates desired transport without pretending native acknowledgement.</summary>
    /// <param name="transport">The transport value.</param>
    internal void SetTransport(MediaTransport transport)
    {
        VerifyWritable();
        if (!Enum.IsDefined(transport))
        {
            throw new ArgumentOutOfRangeException(nameof(transport));
        }

        _transport = transport;
        _ = Send(MediaCommandKind.Transport);
    }

    /// <summary>Validates and submits independent gain settings.</summary>
    /// <param name="mix">The mix value.</param>
    internal void SetMix(MediaMix mix)
    {
        VerifyWritable();
        mix.Validate();
        _mix = mix;
        _ = Send(MediaCommandKind.Mix);
    }

    /// <summary>Validates and submits playback rate.</summary>
    /// <param name="speedRatio">The speedRatio value.</param>
    internal void SetRate(double speedRatio)
    {
        VerifyWritable();
        if (!double.IsFinite(speedRatio) || speedRatio < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(speedRatio));
        }

        _speedRatio = speedRatio;
        _ = Send(MediaCommandKind.Rate);
    }

    /// <summary>Submits paused-frame publication policy.</summary>
    /// <param name="enabled">The enabled value.</param>
    internal void SetScrubbing(bool enabled)
    {
        VerifyWritable();
        _scrubbing = enabled;
        _ = Send(MediaCommandKind.Scrubbing);
    }

    /// <summary>Requests a provider-acknowledged seek only after opening.</summary>
    /// <param name="position">The target presentation time.</param>
    /// <returns>Whether the seek was accepted into the provider queue.</returns>
    internal bool TrySeek(TimeSpan position)
    {
        VerifyWritable();
        ArgumentOutOfRangeException.ThrowIfNegative(position.Ticks, nameof(position));
        if (_opening?.Published != true)
        {
            return false;
        }

        return Send(MediaCommandKind.Seek, position);
    }

    /// <summary>Commits a genuinely unsupported clock operation through the existing current-generation failure route.</summary>
    /// <param name="error">The actual unsupported provider capability.</param>
    internal void ReportClockFailure(Exception error)
    {
        VerifyWritable();
        if (_opening is not { } lifetime || !IsCurrent(lifetime))
        {
            return;
        }

        PublishFailure(lifetime, error);
    }

    /// <summary>Retains the current allocation for one render pass.</summary>
    /// <returns>A retained allocation, or null when no frame is available.</returns>
    internal IMediaFrameLease? AcquireFrame() => _frame.Acquire();

    /// <summary>Invalidates publication and queues worker teardown without executing callbacks on the finalizer thread.</summary>
    internal void Abandon()
    {
        if (Interlocked.Exchange(ref _abandoned, 1) != 0)
        {
            return;
        }

        _ = Task.Run(CompleteAbandonAsync);
    }

    /// <summary>Rejects malformed terminal/lifecycle records before dispatch.</summary>
    /// <param name="record">The provider record.</param>
    private static void ValidateRecord(MediaEvent record)
    {
        record.Snapshot.Validate();
        var validEnd = record.Kind != MediaEventKind.Ended || (record.Snapshot.State == MediaPlaybackState.Ended && !record.Snapshot.IsBuffering);
        var validFailure = record.Kind != MediaEventKind.Failed || record.Snapshot.State == MediaPlaybackState.Failed;
        var validScript = (record.Kind == MediaEventKind.ScriptCommand) == (record.ScriptCommandType is not null);
        if (Enum.IsDefined(record.Kind) && (record.Kind == MediaEventKind.Failed) == (record.Error is not null) && validEnd && validFailure && validScript)
        {
            return;
        }

        throw new InvalidDataException("The provider returned an invalid lifecycle event.");
    }

    /// <summary>Tests source generation, cancellation and dispatcher lifetime.</summary>
    /// <param name="lifetime">The lifetime value.</param>
    /// <returns>Whether this lifetime may still publish current-source state.</returns>
    private bool IsCurrent(OpenLifetime lifetime) =>
        !_disposed && Volatile.Read(ref _abandoned) == 0 && !_dispatcher.HasShutdownStarted &&
        ReferenceEquals(_opening, lifetime) && !lifetime.Token.IsCancellationRequested;

    /// <summary>Cancels off the finalizer thread and schedules owner-affine controller cleanup.</summary>
    /// <returns>Completion of worker cancellation and owner cleanup delivery.</returns>
    private async Task CompleteAbandonAsync()
    {
        try
        {
            Volatile.Read(ref _opening)?.Cancel();
        }
        finally
        {
            _frame.Dispose();
            try
            {
                await _dispatcher.InvokeAsync(Dispose, CancellationToken.None).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (_dispatcher.HasShutdownStarted)
            {
                // ShutdownStarted already owns controller cleanup on the dispatcher.
            }
        }
    }

    /// <summary>Observes one source lifetime and guarantees cancellation-safe provider release.</summary>
    /// <param name="lifetime">The source lifetime.</param>
    /// <param name="request">The immutable initial configuration.</param>
    /// <returns>Completion of this source's managed observation and provider ownership release.</returns>
    private async Task ObserveAsync(OpenLifetime lifetime, MediaOpenRequest request)
    {
        try
        {
            var session = await OpenSessionAsync(lifetime, request).ConfigureAwait(false);
            await _dispatcher.InvokeAsync(() => PublishOpened(lifetime), lifetime.Token).ConfigureAwait(false);
            await ReadEventsAsync(lifetime, session).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (lifetime.Token.IsCancellationRequested || _dispatcher.HasShutdownStarted)
        {
            // Replacement, close and shutdown own silent teardown below.
        }
        catch (Exception exception)
        {
            await PublishErrorAsync(lifetime, exception).ConfigureAwait(false);
        }
        finally
        {
            await lifetime.ReleaseAsync().ConfigureAwait(false);
        }
    }

    /// <summary>Opens and validates provider metadata before any UI publication.</summary>
    /// <param name="lifetime">The source lifetime.</param>
    /// <param name="request">The immutable source configuration.</param>
    /// <returns>The opened session.</returns>
    private async ValueTask<IMediaSession> OpenSessionAsync(OpenLifetime lifetime, MediaOpenRequest request)
    {
        if (_provider is null)
        {
            throw new NotSupportedException("No desktop media provider is registered. Install the platform media runtime to open this source.");
        }

        var session = await _provider.OpenAsync(request, lifetime.Token).ConfigureAwait(false);
        lifetime.SetSession(session);
        lifetime.Token.ThrowIfCancellationRequested();
        session.Metadata.Validate();
        session.InitialSnapshot.Validate();
        if (session.InitialSnapshot.SourceGeneration != lifetime.Generation)
        {
            throw new InvalidDataException("The provider opened a different source generation.");
        }

        return session;
    }

    /// <summary>Awaits at most one lifecycle dispatcher operation and ignores stale native source records.</summary>
    /// <param name="lifetime">The source lifetime.</param>
    /// <param name="session">The single event consumer's session.</param>
    /// <returns>Completion of observation.</returns>
    private async Task ReadEventsAsync(OpenLifetime lifetime, IMediaSession session)
    {
        await foreach (var record in session.ReadEventsAsync(lifetime.Token).WithCancellation(lifetime.Token).ConfigureAwait(false))
        {
            if (record.Snapshot.SourceGeneration != lifetime.Generation)
            {
                continue;
            }

            ValidateRecord(record);
            await _dispatcher.InvokeAsync(() => Publish(lifetime, record), lifetime.Token).ConfigureAwait(false);
        }

        lifetime.Token.ThrowIfCancellationRequested();
        throw new EndOfStreamException("The provider ended its lifecycle stream before the session was closed.");
    }

    /// <summary>Posts provider failure only if source identity and dispatcher lifetime remain current.</summary>
    /// <param name="lifetime">The source lifetime.</param>
    /// <param name="error">The provider failure.</param>
    /// <returns>Completion of the publication attempt.</returns>
    private async Task PublishErrorAsync(OpenLifetime lifetime, Exception error)
    {
        if (lifetime.Token.IsCancellationRequested || _dispatcher.HasShutdownStarted)
        {
            return;
        }

        try
        {
            await _dispatcher.InvokeAsync(() => PublishFailure(lifetime, error), lifetime.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Shutdown or replacement won publication.
        }
    }

    /// <summary>Commits metadata before ordered potentially reentrant opened callbacks.</summary>
    /// <param name="lifetime">The lifetime value.</param>
    private void PublishOpened(OpenLifetime lifetime)
    {
        if (!IsCurrent(lifetime))
        {
            return;
        }

        Metadata = lifetime.Session!.Metadata;
        Snapshot = lifetime.Session.InitialSnapshot;
        lifetime.Published = true;

        // Reapply settings changed during asynchronous open, in serial order.
        _ = Send(MediaCommandKind.Mix);
        _ = Send(MediaCommandKind.Rate);
        _ = Send(MediaCommandKind.Scrubbing);
        _ = Send(MediaCommandKind.Transport);
        if (!IsCurrent(lifetime))
        {
            return;
        }

        Opened?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Commits state before callbacks and rechecks generation after buffering callbacks.</summary>
    /// <param name="lifetime">The source lifetime.</param>
    /// <param name="record">The validated provider record.</param>
    private void Publish(OpenLifetime lifetime, MediaEvent record)
    {
        if (!IsCurrent(lifetime))
        {
            return;
        }

        var bufferingWasActive = Snapshot.IsBuffering;
        Snapshot = record.Snapshot;
        if (record.Kind == MediaEventKind.Failed)
        {
            PublishFailure(lifetime, record.Error!);
            return;
        }

        if (bufferingWasActive != Snapshot.IsBuffering)
        {
            (Snapshot.IsBuffering ? BufferingStarted : BufferingEnded)?.Invoke(this, EventArgs.Empty);
        }

        if (!IsCurrent(lifetime))
        {
            return;
        }

        PublishKind(lifetime, record);
    }

    /// <summary>Raises the notification that belongs to the kind of a record that changed no failure or buffering state.</summary>
    /// <param name="lifetime">The source lifetime.</param>
    /// <param name="record">The validated provider record.</param>
    private void PublishKind(OpenLifetime lifetime, MediaEvent record)
    {
        if (record.Kind == MediaEventKind.FrameAvailable)
        {
            PublishFrame(lifetime);
        }
        else if (record.Kind == MediaEventKind.Ended)
        {
            PublishEnded();
        }
        else if (record.Kind == MediaEventKind.ScriptCommand)
        {
            ScriptCommand?.Invoke(this, (record.ScriptCommandType!, record.ScriptCommandParameter ?? string.Empty));
        }
    }

    /// <summary>Validates and transfers a current native lease before invalidating presentation.</summary>
    /// <param name="lifetime">The source lifetime.</param>
    private void PublishFrame(OpenLifetime lifetime)
    {
        IMediaFrameLease? next;
        try
        {
            next = lifetime.Session!.TryAcquireFrame();
        }
        catch (Exception error)
        {
            PublishFailure(lifetime, error);
            return;
        }

        if (next is null)
        {
            return;
        }

        try
        {
            next.Descriptor.Validate(_budget.VideoBytes);
            if (next.Descriptor.SourceGeneration != lifetime.Generation || next.PixelAddress == 0)
            {
                throw new InvalidDataException("The provider returned a stale or null video frame.");
            }
        }
        catch (Exception error)
        {
            next.Dispose();
            PublishFailure(lifetime, error);
            return;
        }

        _frame.Replace(next);
        FrameChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Commits once-per-traversal completion before invoking potentially reentrant handlers.</summary>
    private void PublishEnded()
    {
        if (_endedTraversal == Snapshot.Traversal)
        {
            return;
        }

        _endedTraversal = Snapshot.Traversal;
        Ended?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Commits one terminal failure before cancelling provider ownership.</summary>
    /// <param name="lifetime">The lifetime value.</param>
    /// <param name="error">The error value.</param>
    private void PublishFailure(OpenLifetime lifetime, Exception error)
    {
        if (!IsCurrent(lifetime) || lifetime.Failed)
        {
            return;
        }

        lifetime.Failed = true;
        Snapshot = Snapshot with { State = MediaPlaybackState.Failed, IsBuffering = false };
        _frame.Replace(null);
        lifetime.Cancel();
        Failed?.Invoke(this, new System.Windows.Media.ExceptionEventArgs(error));
    }

    /// <summary>Submits a stamped command without waiting for queue capacity.</summary>
    /// <param name="kind">The desired operation.</param>
    /// <param name="position">The seek target when applicable.</param>
    /// <returns>Whether the provider accepted this request.</returns>
    private bool Send(MediaCommandKind kind, TimeSpan position = default)
    {
        var lifetime = _opening;
        if (lifetime?.Published != true || !IsCurrent(lifetime))
        {
            return false;
        }

        var serial = checked(_serial + 1);
        var command = new MediaCommand(_generation, serial, kind, _transport, position, _mix, _speedRatio, _scrubbing);
        MediaCommandResult result;
        try
        {
            result = lifetime.Session!.TryCommand(command);
        }
        catch (Exception exception)
        {
            PublishFailure(lifetime, exception);
            return false;
        }

        if (result != MediaCommandResult.Accepted)
        {
            PublishFailure(lifetime, new InvalidOperationException($"The media provider rejected {kind}: {result}."));
            return false;
        }

        _serial = serial;
        return true;
    }

    /// <summary>Requires mutable controller ownership and a live dispatcher.</summary>
    private void VerifyWritable()
    {
        _dispatcher.VerifyAccess();
        ObjectDisposedException.ThrowIf(_disposed || Volatile.Read(ref _abandoned) != 0, this);
        if (!_dispatcher.HasShutdownStarted)
        {
            return;
        }

        throw new InvalidOperationException("The dispatcher is shutting down.");
    }

    /// <summary>Invalidates the source before cancelling and releasing its current frame.</summary>
    private void CloseCore()
    {
        _generation = 0;
        _opening?.Cancel();
        _opening = null;
        Source = null;
        Metadata = MediaMetadata.Empty;
        Snapshot = new(_generation, 0, 0, MediaPlaybackState.Closed, TimeSpan.Zero, false, null, null);
        _frame.Replace(null);
    }

    /// <summary>Releases controller ownership when the dispatcher starts shutdown.</summary>
    /// <param name="sender">The sender value.</param>
    /// <param name="args">The args value.</param>
    private void OnShutdown(object? sender, EventArgs args) => Dispose();

    /// <summary>Owns cancellation and asynchronous native ownership for one source generation.</summary>
    private sealed class OpenLifetime : IDisposable
    {
        /// <summary>Serializes cancellation entry and deferred registration disposal.</summary>
        private readonly MediaFrameLock _cancellationGate = new();

        /// <summary>The source registration identity, disposed after observation and active callbacks.</summary>
        private CancellationTokenSource? _cancellation = new();

        /// <summary>The number of cancellation calls whose callbacks may still be executing.</summary>
        private int _activeCancels;

        /// <summary>Whether observation relinquished provider ownership and requested final disposal.</summary>
        private bool _disposeRequested;

        /// <summary>The provider session owned by this source lifetime.</summary>
        private IMediaSession? _session;

        /// <summary>Initializes a new instance of the <see cref="OpenLifetime"/> class.</summary>
        /// <param name="generation">The never-reused source identity.</param>
        internal OpenLifetime(ulong generation)
        {
            Generation = generation;
            Token = _cancellation!.Token;
        }

        /// <summary>Gets this lifetime source identity.</summary>
        internal ulong Generation { get; }

        /// <summary>Gets the cached cancellation identity, readable after registration disposal.</summary>
        internal CancellationToken Token { get; }

        /// <summary>Gets the current owned provider session.</summary>
        internal IMediaSession? Session => Volatile.Read(ref _session);

        /// <summary>Gets or sets this lifetime observer completion.</summary>
        internal Task Completion { get; set; } = Task.CompletedTask;

        /// <summary>Gets or sets whether immutable open metadata has been published.</summary>
        internal bool Published { get; set; }

        /// <summary>Gets or sets whether this generation published terminal failure.</summary>
        internal bool Failed { get; set; }

        /// <inheritdoc/>
        public void Dispose()
        {
            lock (_cancellationGate)
            {
                _disposeRequested = true;
                if (_activeCancels == 0)
                {
                    _cancellation?.Dispose();
                    _cancellation = null;
                }
            }
        }

        /// <summary>Publishes session ownership and immediately cancels late open completion.</summary>
        /// <param name="session">The session value.</param>
        internal void SetSession(IMediaSession session)
        {
            Volatile.Write(ref _session, session);
            if (!Token.IsCancellationRequested)
            {
                return;
            }

            session.Cancel();
        }

        /// <summary>Interrupts native IO without overlapping cancellation callbacks and registration disposal.</summary>
        internal void Cancel()
        {
            CancellationTokenSource? cancellation;
            lock (_cancellationGate)
            {
                cancellation = _disposeRequested ? null : _cancellation;
                if (cancellation is not null)
                {
                    _activeCancels++;
                }
            }

            try
            {
                cancellation?.Cancel();
            }
            finally
            {
                if (cancellation is not null)
                {
                    ReleaseCancellation();
                }

                Session?.Cancel();
            }
        }

        /// <summary>Releases provider ownership and disposes the cancellation registration identity safely.</summary>
        /// <returns>Completion of provider ownership release.</returns>
        internal async ValueTask ReleaseAsync()
        {
            try
            {
                var session = Interlocked.Exchange(ref _session, null);
                if (session is not null)
                {
                    session.Cancel();
                    await session.DisposeAsync().ConfigureAwait(false);
                }
            }
            finally
            {
                Dispose();
            }
        }

        /// <summary>Finishes one callback traversal and completes deferred disposal after the last traversal.</summary>
        private void ReleaseCancellation()
        {
            lock (_cancellationGate)
            {
                _activeCancels--;
                if (_disposeRequested && _activeCancels == 0)
                {
                    _cancellation?.Dispose();
                    _cancellation = null;
                }
            }
        }
    }
}
