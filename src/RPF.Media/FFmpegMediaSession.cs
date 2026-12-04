// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>Owns native control affinity on one dedicated thread and bounded managed handoffs.</summary>
internal sealed class FFmpegMediaSession : IMediaSession, IFFmpegMediaDiagnostics
{
    /// <summary>The number of replaceable independent control kinds.</summary>
    private const int CommandKindCount = 5;

    /// <summary>The ordinary final-frame and Ended outbox capacity.</summary>
    private const int OrdinaryCriticalCapacity = 2;

    /// <summary>The critical capacity including one reserved terminal failure.</summary>
    private const int TerminalCriticalCapacity = 3;

    /// <summary>The immutable source and resource configuration.</summary>
    private readonly MediaOpenRequest _request;

    /// <summary>The validated local absolute file path.</summary>
    private readonly string _path;

    /// <summary>The bounded replaceable command-kind mailbox.</summary>
    private readonly MediaCommand?[] _commands = new MediaCommand?[CommandKindCount];

    /// <summary>Serializes command publication and actor dequeue.</summary>
    private readonly MediaAdapterLock _commandGate = new();

    /// <summary>The bounded ordered lifecycle outbox with one reserved terminal failure slot.</summary>
    private readonly Queue<MediaEvent> _ordered = new(TerminalCriticalCapacity);

    /// <summary>The provider-owned native client affinity.</summary>
    private readonly FFmpegMediaActor _actor;

    /// <summary>The bounded single-consumer lifecycle handoff.</summary>
    private readonly Channel<MediaEvent> _events;

    /// <summary>The source opening cancellation registration.</summary>
    private readonly CancellationTokenRegistration _openCancellation;

    /// <summary>Completes only after genuine native metadata publication.</summary>
    private readonly TaskCompletionSource<IMediaSession> _opened = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Acknowledges managed actor relinquishment of native session ownership.</summary>
    private readonly TaskCompletionSource _completed = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Serializes current-frame ownership and retained render acquisition.</summary>
    private readonly MediaAdapterLock _frameGate = new();

    /// <summary>Serializes one coalesced diagnostic query and terminal query completion.</summary>
    private readonly MediaAdapterLock _queryGate = new();

    /// <summary>The single pending or in-flight actor query shared by concurrent callers.</summary>
    private TaskCompletionSource<MediaSnapshot>? _snapshotQuery;

    /// <summary>The one owned current native allocation lease.</summary>
    private IMediaFrameLease? _frame;

    /// <summary>The immutable natural metadata published after native opening.</summary>
    private MediaMetadata? _metadata;

    /// <summary>The immutable state committed with natural metadata.</summary>
    private MediaSnapshot? _initialSnapshot;

    /// <summary>The latest consistent acknowledged native state.</summary>
    private MediaSnapshot? _latestSnapshot;

    /// <summary>The latest immutable native and adapter diagnostic counters.</summary>
    private FFmpegMediaStatistics? _statistics;

    /// <summary>The session handle invalidated atomically during cleanup.</summary>
    private long _nativeHandle;

    /// <summary>The acknowledged source traversal identity.</summary>
    private ulong _traversal = 1;

    /// <summary>The last seek serial that established a new traversal.</summary>
    private ulong _lastSeekAcknowledgement;

    /// <summary>The number of occupied desired-command mailbox slots.</summary>
    private int _queuedCommands;

    /// <summary>The atomic session cancellation flag.</summary>
    private int _cancelled;

    /// <summary>Whether the lifecycle channel already holds a coalesced state marker.</summary>
    private int _statePending;

    /// <summary>Whether the lifecycle channel already holds a coalesced current-frame marker.</summary>
    private int _framePending;

    /// <summary>Whether real native opening metadata was committed.</summary>
    private bool _hasOpened;

    /// <summary>Whether native create/open acceptance completed on this actor.</summary>
    private bool _initialized;

    /// <summary>Whether the actor already relinquished session ownership.</summary>
    private bool _cleanedUp;

    /// <summary>The observed terminal native or adapter failure.</summary>
    private Exception? _failure;

    /// <summary>Whether a new current frame still needs a presentation marker.</summary>
    private int _frameDirty;

    /// <summary>The acquired late-preview count, distinct from on-time presentation.</summary>
    private ulong _latePreviewFrames;

    /// <summary>The last actor frame-acquisition monotonic timestamp.</summary>
    private long _lastFramePoll;

    /// <summary>The last coalesced state publication monotonic timestamp.</summary>
    private long _lastStateNotification;

    /// <summary>The latest playback rate accepted into native command ownership.</summary>
    private double _acceptedRate;

    /// <summary>The embedded script commands of an ASF source, read in the background.</summary>
    private AsfScriptCommandSource? _scripts;

    /// <summary>Initializes a new instance of the <see cref="FFmpegMediaSession"/> class.</summary>
    /// <param name="actor">The provider-owned native client actor.</param>
    /// <param name="request">Immutable configuration.</param>
    /// <param name="path">Validated absolute local path.</param>
    /// <param name="cancellationToken">Cancellation installed before native creation/probing.</param>
    internal FFmpegMediaSession(FFmpegMediaActor actor, MediaOpenRequest request, string path, CancellationToken cancellationToken)
    {
        _actor = actor;
        _request = request;
        _path = path;
        _acceptedRate = request.SpeedRatio;
        _events = Channel.CreateBounded<MediaEvent>(new BoundedChannelOptions(request.Budget.EventCapacity)
        {
            SingleReader = true,
            SingleWriter = true,
            FullMode = BoundedChannelFullMode.Wait,
            AllowSynchronousContinuations = false,
        });
        _openCancellation = cancellationToken.Register(Cancel);
        _scripts = new(path);
    }

    /// <inheritdoc/>
    public MediaMetadata Metadata => Volatile.Read(ref _metadata) ?? throw new InvalidOperationException("Media metadata is not available before open completes.");

    /// <inheritdoc/>
    public MediaSnapshot InitialSnapshot => Volatile.Read(ref _initialSnapshot) ?? throw new InvalidOperationException("Media state is not available before open completes.");

    /// <inheritdoc/>
    public FFmpegMediaStatistics? Statistics => Volatile.Read(ref _statistics);

    /// <inheritdoc/>
    public ValueTask<MediaSnapshot> GetSnapshotAsync() => GetSnapshotAsync(CancellationToken.None);

    /// <inheritdoc/>
    public ValueTask<MediaSnapshot> GetSnapshotAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Task<MediaSnapshot> completion;
        lock (_queryGate)
        {
            ObjectDisposedException.ThrowIf(Volatile.Read(ref _cancelled) != 0, this);
            if (Volatile.Read(ref _failure) is { } failure)
            {
                throw new InvalidOperationException("The media source has failed.", failure);
            }

            _snapshotQuery ??= new(TaskCreationOptions.RunContinuationsAsynchronously);
            completion = _snapshotQuery.Task;
        }

        _actor.Wake();
        return new(completion.WaitAsync(cancellationToken));
    }

    /// <inheritdoc/>
    public MediaCommandResult TryCommand(MediaCommand command)
    {
        if (!Enum.IsDefined(command.Kind) || command.Serial == 0)
        {
            return MediaCommandResult.Unsupported;
        }

        lock (_commandGate)
        {
            if (Volatile.Read(ref _cancelled) != 0 || Volatile.Read(ref _failure) is not null || command.SourceGeneration != _request.SourceGeneration)
            {
                return MediaCommandResult.Stale;
            }

            var index = (int)command.Kind;
            if (_commands[index] is { } previous && previous.Serial >= command.Serial)
            {
                return MediaCommandResult.Stale;
            }

            if (_commands[index] is null)
            {
                if (_queuedCommands >= _request.Budget.ControlCapacity)
                {
                    return MediaCommandResult.Busy;
                }

                _queuedCommands++;
            }

            _commands[index] = command;
        }

        _actor.Wake();
        return MediaCommandResult.Accepted;
    }

    /// <inheritdoc/>
    public async IAsyncEnumerable<MediaEvent> ReadEventsAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var record in _events.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
        {
            if (record.Kind == MediaEventKind.FrameAvailable)
            {
                Volatile.Write(ref _framePending, 0);
                yield return record with { Snapshot = Volatile.Read(ref _latestSnapshot) ?? record.Snapshot };
            }
            else if (record.Kind == MediaEventKind.State)
            {
                Volatile.Write(ref _statePending, 0);
                yield return record with { Snapshot = Volatile.Read(ref _latestSnapshot) ?? record.Snapshot };
            }
            else
            {
                yield return record;
            }
        }
    }

    /// <inheritdoc/>
    public IMediaFrameLease? TryAcquireFrame()
    {
        lock (_frameGate)
        {
            return _frame?.Retain();
        }
    }

    /// <inheritdoc/>
    public void Cancel()
    {
        if (Interlocked.Exchange(ref _cancelled, 1) != 0)
        {
            return;
        }

        _ = _opened.TrySetCanceled(new(true));
        CancelSnapshotQuery();
        var handle = unchecked((ulong)Interlocked.Read(ref _nativeHandle));
        if (handle != 0)
        {
            _ = NativeMethods.Cancel(handle);
        }

        _actor.Wake();
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        Cancel();
        await _completed.Task.ConfigureAwait(false);
        _scripts?.Dispose();
        _scripts = null;
    }

    /// <summary>Maps independent controls without losing seek tick precision.</summary>
    /// <param name="command">The immutable stamped control.</param>
    /// <returns>The blittable native control packet.</returns>
    internal static NativeCommand ToCommand(in MediaCommand command)
    {
        NativeCommand packet = command.Kind switch
        {
            MediaCommandKind.Transport => new()
            {
                Kind = command.Transport switch
                {
                    MediaTransport.Play => NativeProtocol.CommandPlay,
                    MediaTransport.Pause => NativeProtocol.CommandPause,
                    MediaTransport.Stop => NativeProtocol.CommandStop,
                    _ => throw new ArgumentOutOfRangeException(nameof(command)),
                },
            },
            MediaCommandKind.Seek => new() { Kind = NativeProtocol.CommandSeek, Position = command.Position.Ticks },
            MediaCommandKind.Rate => new() { Kind = NativeProtocol.CommandRate, Value = command.SpeedRatio },
            MediaCommandKind.Mix => new()
            {
                Kind = NativeProtocol.CommandMix,
                Value = command.Mix.Volume,
                Aux = command.Mix.Balance,
                Flag = command.Mix.IsMuted ? 1U : 0U,
            },
            MediaCommandKind.Scrubbing => new() { Kind = NativeProtocol.CommandScrub, Flag = command.ScrubbingEnabled ? 1U : 0U },
            _ => throw new ArgumentOutOfRangeException(nameof(command)),
        };
        packet.ByteSize = NativeCommand.PacketBytes;
        packet.AbiVersion = NativeMethods.AbiVersion;
        packet.SourceGeneration = command.SourceGeneration;
        packet.Serial = command.Serial;
        return packet;
    }

    /// <summary>Registers this session on its provider's native actor.</summary>
    /// <returns>A session only after successful native probing and preroll.</returns>
    internal async ValueTask<IMediaSession> Start()
    {
        try
        {
            _actor.Register(this);
        }
        catch
        {
            _ = _openCancellation.Unregister();
            _ = Interlocked.Exchange(ref _cancelled, 1);
            _ = _completed.TrySetResult();
            throw;
        }

        return await _opened.Task.ConfigureAwait(false);
    }

    /// <summary>Runs one bounded actor turn without waiting for managed lifecycle capacity.</summary>
    /// <returns>Whether the session requires another actor turn.</returns>
    internal bool PollTurn()
    {
        if (Volatile.Read(ref _cancelled) != 0)
        {
            Cleanup();
            return false;
        }

        try
        {
            return PollActiveTurn();
        }
        catch (Exception error)
        {
            return HandleFailure(error);
        }
    }

    /// <summary>Reads a validated snapshot on the owning native-client actor.</summary>
    /// <param name="handle">The actor-owned native session.</param>
    /// <returns>The consistent bounded native snapshot.</returns>
    private static NativeState ReadState(ulong handle)
    {
        var state = new NativeState { ByteSize = NativeState.PacketBytes, AbiVersion = NativeMethods.AbiVersion };
        NativeMethods.RequireSuccess(NativeMethods.State(handle, ref state), "state snapshot");
        if (state.ByteSize != NativeState.PacketBytes || state.AbiVersion != NativeMethods.AbiVersion ||
            state.DownloadParts > NativeProtocol.DownloadComplete || (state.Flags & ~NativeProtocol.StateFlagMask) != 0)
        {
            throw new InvalidDataException("The native provider returned an incompatible state packet.");
        }

        return state;
    }

    /// <summary>Converts actual stream/device metadata while rejecting unrepresented geometry.</summary>
    /// <param name="state">The native source metadata snapshot.</param>
    /// <returns>The immutable managed natural metadata.</returns>
    [SuppressMessage(
        "Performance",
        "PSH1003",
        Justification = "Ref-FFI packet remains mutable; in field reads do not invoke mutable members or need defensive copies. " +
            "Compiled IL inspection remains a parent gate.")]
    private static MediaMetadata ToMetadata(in NativeState state)
    {
        const double AspectTolerance = 0.000001;
        var duration = state.DurationKind switch
        {
            0 => Duration.Automatic,
            1 => new Duration(TimeSpan.FromTicks(state.Duration)),
            _ => throw new InvalidDataException("The native provider returned an unknown duration kind."),
        };
        if ((state.Flags & NativeProtocol.AudioFlag) != 0 && (state.Flags & NativeProtocol.AudioDeviceFlag) == 0)
        {
            throw new InvalidDataException("The native provider selected audio without an actual output device.");
        }

        // The current public metadata only represents integer natural geometry. Reject unnormalized SAR explicitly.
        var codedAspect = state.Height == 0 ? 0 : state.Width / (double)state.Height;
        if ((state.Flags & NativeProtocol.VideoFlag) != 0 && (!double.IsFinite(state.DisplayAspect) || state.DisplayAspect <= 0 || Math.Abs(state.DisplayAspect - codedAspect) > AspectTolerance))
        {
            throw new NotSupportedException("Anamorphic video requires normalized display-aspect metadata in the managed rendering contract.");
        }

        return new(
            duration,
            checked((int)state.Width),
            checked((int)state.Height),
            (state.Flags & NativeProtocol.AudioFlag) != 0,
            (state.Flags & NativeProtocol.VideoFlag) != 0,
            (state.Flags & NativeProtocol.CanPauseFlag) != 0,
            (state.Flags & NativeProtocol.CanSeekFlag) != 0);
    }

    /// <summary>Decodes a genuine bounded native diagnostic without copying the fixed event packet.</summary>
    /// <param name="record">The native failure edge.</param>
    /// <returns>The source error containing the strict decoded diagnostic.</returns>
    [SuppressMessage(
        "Performance",
        "PSH1003",
        Justification = "Only native fields and the readonly diagnostic method are read through in; no defensive packet copy is needed.")]
    private static InvalidOperationException CreateNativeError(in NativeEvent record)
    {
        var detail = record.GetMessage();
        return new(detail.Length == 0 ? $"Native media failure (status {record.Status})." : detail);
    }

    /// <summary>Rejects incompatible bounded lifecycle packets.</summary>
    /// <param name="record">The native event packet.</param>
    [SuppressMessage(
        "Performance",
        "PSH1003",
        Justification = "Ref-FFI packet remains mutable; in field reads do not invoke mutable members or need defensive copies. " +
            "Compiled IL inspection remains a parent gate.")]
    private static void ValidateEvent(in NativeEvent record)
    {
        var valid = record.ByteSize == NativeEvent.PacketBytes && record.AbiVersion == NativeMethods.AbiVersion &&
            record.Reserved == 0 && record.MessageLength <= NativeEvent.MessageCapacity;
        if (valid)
        {
            return;
        }

        throw new InvalidDataException("The native provider returned a malformed lifecycle packet.");
    }

    /// <summary>Rejects incompatible native allocation headers before pointer adoption.</summary>
    /// <param name="frame">The native acquired allocation.</param>
    [SuppressMessage(
        "Performance",
        "PSH1003",
        Justification = "Ref-FFI packet remains mutable; in field reads do not invoke mutable members or need defensive copies. " +
            "Compiled IL inspection remains a parent gate.")]
    private static void ValidateFrameHeader(in NativeFrame frame)
    {
        var valid = frame.ByteSize == NativeFrame.PacketBytes && frame.AbiVersion == NativeMethods.AbiVersion &&
            frame.Lease != 0 && frame.Pixels != 0;
        if (valid)
        {
            return;
        }

        throw new InvalidDataException("The native provider returned an invalid allocation header.");
    }

    /// <summary>Rejects unsupported pixel layout/color flags without silently changing rendering policy.</summary>
    /// <param name="frame">The native acquired allocation.</param>
    [SuppressMessage(
        "Performance",
        "PSH1003",
        Justification = "Ref-FFI packet remains mutable; in field reads do not invoke mutable members or need defensive copies. " +
            "Compiled IL inspection remains a parent gate.")]
    private static void ValidateFrameFormat(in NativeFrame frame)
    {
        var valid = frame.PixelFormat == NativeProtocol.PixelRgba8888 &&
            (frame.ColorFlags & NativeProtocol.SdrColorFlag) != 0 && (frame.ColorFlags & ~NativeProtocol.ColorFlagMask) == 0;
        if (valid)
        {
            return;
        }

        throw new InvalidDataException("The native provider returned an unsupported CPU pixel format.");
    }

    /// <summary>Drains controls even when ordered UI handoff is blocked, then polls bounded native output.</summary>
    /// <returns>Whether the session remains active.</returns>
    private bool PollActiveTurn()
    {
        var handoffAvailable = FlushOrdered();
        if (_failure is not null)
        {
            if (!handoffAvailable)
            {
                return true;
            }

            Cleanup();
            return false;
        }

        if (!_initialized)
        {
            InitializeNative();
            _initialized = true;
        }

        var handle = unchecked((ulong)Interlocked.Read(ref _nativeHandle));
        DrainCommands(handle);
        ProcessSnapshotQuery(handle);
        if (!handoffAvailable)
        {
            return true;
        }

        PollLifecycle(handle);
        if (_ordered.Count == 0 && _hasOpened)
        {
            PollPresentation(handle);
        }

        _ = FlushOrdered();
        return true;
    }

    /// <summary>Commits terminal failure with bounded ordered delivery or immediate cancelled cleanup.</summary>
    /// <param name="error">The real native or adapter failure.</param>
    /// <returns>Whether failure delivery still needs actor ownership.</returns>
    private bool HandleFailure(Exception error)
    {
        if (Volatile.Read(ref _cancelled) != 0)
        {
            Cleanup();
            return false;
        }

        if (!_hasOpened)
        {
            _ = _opened.TrySetException(error);
            Cleanup();
            return false;
        }

        Volatile.Write(ref _failure, error);
        FailSnapshotQuery(error);
        var handle = unchecked((ulong)Interlocked.Read(ref _nativeHandle));
        if (handle != 0)
        {
            _ = NativeMethods.Cancel(handle);
        }

        var snapshot = (Volatile.Read(ref _latestSnapshot) ?? InitialSnapshot) with
        {
            State = MediaPlaybackState.Failed,
            IsBuffering = false,
        };
        Volatile.Write(ref _latestSnapshot, snapshot);
        QueueOrdered(new(MediaEventKind.Failed, snapshot, error));
        _ = FlushOrdered();
        return true;
    }

    /// <summary>Polls acknowledged native state and due frames at bounded presentation cadences.</summary>
    /// <param name="handle">The actor-owned native session.</param>
    private void PollPresentation(ulong handle)
    {
        const int PlayingFrameMilliseconds = 10;
        const int PausedFrameMilliseconds = 50;
        const int StateNotificationMilliseconds = 50;
        var state = ReadState(handle);
        var current = ToSnapshot(in state);
        Volatile.Write(ref _latestSnapshot, current);
        _scripts?.Poll(current, _events.Writer);
        Volatile.Write(ref _statistics, new(
            state.DroppedFrames,
            state.AudioUnderruns,
            state.RetainedVideoBytes,
            state.QueuedAudioFrames,
            state.PendingCommands,
            (state.Flags & NativeProtocol.AudioDeviceFlag) != 0,
            (state.Flags & NativeProtocol.EstimatedAudioClockFlag) != 0,
            _latePreviewFrames));
        var now = Environment.TickCount64;
        var interval = state.ActualState == NativeProtocol.StatePlaying && _acceptedRate > 0
            ? PlayingFrameMilliseconds
            : PausedFrameMilliseconds;
        if (now - _lastFramePoll >= interval)
        {
            PollFrame(handle);
            _lastFramePoll = now;
        }

        TryPublishReplaceable(MediaEventKind.FrameAvailable);
        if (now - _lastStateNotification < StateNotificationMilliseconds)
        {
            return;
        }

        TryPublishReplaceable(MediaEventKind.State);
        _lastStateNotification = now;
    }

    /// <summary>Processes only an explicitly requested coalesced diagnostic snapshot on its native actor.</summary>
    /// <param name="handle">The actor-owned native session.</param>
    private void ProcessSnapshotQuery(ulong handle)
    {
        var query = Volatile.Read(ref _snapshotQuery);
        if (query is null)
        {
            return;
        }

        try
        {
            var state = ReadState(handle);
            var snapshot = ToSnapshot(in state);
            Volatile.Write(ref _latestSnapshot, snapshot);
            _ = query.TrySetResult(snapshot);
        }
        catch (Exception error)
        {
            _ = query.TrySetException(error);
        }
        finally
        {
            ClearSnapshotQuery(query);
        }
    }

    /// <summary>Cancels the pending/in-flight query without blocking native actor cleanup.</summary>
    private void CancelSnapshotQuery()
    {
        var query = DetachSnapshotQuery();
        _ = query?.TrySetCanceled(new(true));
    }

    /// <summary>Completes a diagnostic query with a genuine terminal source failure.</summary>
    /// <param name="error">The observed source failure.</param>
    private void FailSnapshotQuery(Exception error)
    {
        var query = DetachSnapshotQuery();
        _ = query?.TrySetException(error);
    }

    /// <summary>Relinquishes the one coalesced diagnostic query under its publication gate.</summary>
    /// <returns>The pending query, or null when there is no observer.</returns>
    private TaskCompletionSource<MediaSnapshot>? DetachSnapshotQuery()
    {
        lock (_queryGate)
        {
            var query = _snapshotQuery;
            _snapshotQuery = null;
            return query;
        }
    }

    /// <summary>Reclaims a completed query without discarding a later requested query.</summary>
    /// <param name="query">The query processed on the native actor.</param>
    private void ClearSnapshotQuery(TaskCompletionSource<MediaSnapshot> query)
    {
        lock (_queryGate)
        {
            if (!ReferenceEquals(_snapshotQuery, query))
            {
                return;
            }

            _snapshotQuery = null;
        }
    }

    /// <summary>Rejects cancelled native work using the atomic lifetime flag.</summary>
    private void ThrowIfCancelled()
    {
        if (Volatile.Read(ref _cancelled) == 0)
        {
            return;
        }

        throw new OperationCanceledException("The managed media session was cancelled.", new CancellationToken(true));
    }

    /// <summary>Creates bounded native ownership and submits copied opening configuration.</summary>
    private void InitializeNative()
    {
        const uint VideoFrameCapacity = 3;
        const uint DecodeThreadCount = 2;
        ThrowIfCancelled();
        NativeMethods.ValidateLayouts();
        var capabilities = new NativeCapabilities { ByteSize = NativeCapabilities.PacketBytes, AbiVersion = NativeMethods.AbiVersion };
        NativeMethods.RequireSuccess(NativeMethods.Capabilities(ref capabilities), "capability query");
        if (capabilities.AbiVersion != NativeMethods.AbiVersion || capabilities.ByteSize != NativeCapabilities.PacketBytes || capabilities.Reserved != 0)
        {
            throw new InvalidDataException("The installed media runtime uses incompatible capability packets.");
        }

        var create = new NativeCreate
        {
            ByteSize = NativeCreate.PacketBytes,
            AbiVersion = NativeMethods.AbiVersion,
            VideoBytes = checked((ulong)_request.Budget.VideoBytes),
            VideoFrames = VideoFrameCapacity,
            AudioMilliseconds = checked((uint)Math.Ceiling(_request.Budget.AudioBuffer.TotalMilliseconds)),
            DecodeThreads = DecodeThreadCount,
        };
        NativeMethods.RequireSuccess(NativeMethods.Create(ref create, out var handle), "session creation");
        _ = Interlocked.Exchange(ref _nativeHandle, unchecked((long)handle));
        ThrowIfCancelled();
        OpenNative(handle);
    }

    /// <summary>Invalidates native identity and relinquishes all managed session ownership exactly once.</summary>
    private void Cleanup()
    {
        if (_cleanedUp)
        {
            return;
        }

        _cleanedUp = true;
        _ = Interlocked.Exchange(ref _cancelled, 1);
        CancelSnapshotQuery();
        Exception? teardownFailure = null;
        var handle = unchecked((ulong)Interlocked.Exchange(ref _nativeHandle, 0));
        if (handle != 0)
        {
            try
            {
                _ = NativeMethods.Cancel(handle);
            }
            catch (Exception error)
            {
                teardownFailure = error;
            }

            try
            {
                NativeMethods.RequireSuccess(NativeMethods.Release(handle), "session release");
            }
            catch (Exception error)
            {
                teardownFailure ??= error;
            }
        }

        ReplaceFrame(null);
        _scripts?.Dispose();
        _scripts = null;
        _ = _events.Writer.TryComplete();
        _ = _openCancellation.Unregister();
        if (teardownFailure is null)
        {
            _ = _completed.TrySetResult();
        }
        else
        {
            _actor.ReportRetirementFailure(teardownFailure);
            _ = _completed.TrySetException(teardownFailure);
        }
    }

    /// <summary>Pins copied source bytes only for synchronous native opening acceptance.</summary>
    /// <param name="handle">The actor-owned native session.</param>
    private unsafe void OpenNative(ulong handle)
    {
        var bytes = new UTF8Encoding(false, true).GetBytes(_path);
        fixed (byte* source = bytes)
        {
            var open = new NativeOpen
            {
                ByteSize = NativeOpen.PacketBytes,
                AbiVersion = NativeMethods.AbiVersion,
                SourceGeneration = _request.SourceGeneration,
                Source = (nint)source,
                SourceLength = checked((ulong)bytes.Length),
                DesiredState = _request.Transport switch
                {
                    MediaTransport.Play => NativeProtocol.StatePlaying,
                    MediaTransport.Stop => NativeProtocol.StateStopped,
                    _ => NativeProtocol.StatePaused,
                },
                Scrubbing = _request.ScrubbingEnabled ? 1U : 0U,
                Rate = _request.SpeedRatio,
                Volume = _request.Mix.Volume,
                Balance = _request.Mix.Balance,
                Muted = _request.Mix.IsMuted ? 1U : 0U,
            };

            // Native copies synchronous input bytes; this pin ends before polling begins.
            NativeMethods.RequireSuccess(NativeMethods.Open(handle, ref open), "source open acceptance");
        }
    }

    /// <summary>Runs at most one fixed mailbox scan per control kind without waiting for native capacity.</summary>
    /// <param name="handle">The actor-owned native session.</param>
    private void DrainCommands(ulong handle)
    {
        for (var turn = 0; turn < _commands.Length; turn++)
        {
            var next = TakeCommand(out var selected);
            if (next is null)
            {
                return;
            }

            var command = next.Value;
            var packet = ToCommand(in command);
            var status = NativeMethods.Command(handle, ref packet);
            if (status == NativeMethods.Busy)
            {
                RestoreCommand(in command, selected);
                return;
            }

            NativeMethods.RequireSuccess(status, "command acceptance");
            if (command.Kind == MediaCommandKind.Rate)
            {
                _acceptedRate = command.SpeedRatio;
            }
        }
    }

    /// <summary>Dequeues the lowest accepted serial among desired replaceable controls.</summary>
    /// <param name="selected">The reclaimed mailbox slot.</param>
    /// <returns>The next desired control, or null if none is pending.</returns>
    private MediaCommand? TakeCommand(out int selected)
    {
        MediaCommand? next = null;
        selected = -1;
        lock (_commandGate)
        {
            for (var index = 0; index < _commands.Length; index++)
            {
                if (_commands[index] is { } candidate && (next is null || candidate.Serial < next.Value.Serial))
                {
                    next = candidate;
                    selected = index;
                }
            }

            if (selected >= 0)
            {
                _commands[selected] = null;
                _queuedCommands--;
            }
        }

        return next;
    }

    /// <summary>Restores native backpressure work unless a newer desired control superseded it.</summary>
    /// <param name="command">The not-yet-native-accepted control.</param>
    /// <param name="selected">Its previous desired mailbox slot.</param>
    private void RestoreCommand(in MediaCommand command, int selected)
    {
        lock (_commandGate)
        {
            if (_commands[selected] is null)
            {
                _commands[selected] = command;
                _queuedCommands++;
            }
        }
    }

    /// <summary>Polls a bounded lifecycle batch, stopping before ordered handoff can overflow.</summary>
    /// <param name="handle">The actor-owned native session.</param>
    private void PollLifecycle(ulong handle)
    {
        const int EventsPerTurn = 8;
        for (var index = 0; index < EventsPerTurn; index++)
        {
            var record = new NativeEvent { ByteSize = NativeEvent.PacketBytes, AbiVersion = NativeMethods.AbiVersion };
            var status = NativeMethods.PollEvent(handle, ref record);
            if (status == NativeMethods.Empty)
            {
                return;
            }

            NativeMethods.RequireSuccess(status, "event poll");
            ValidateEvent(in record);
            if (record.SourceGeneration == _request.SourceGeneration && !CommitLifecycle(handle, in record))
            {
                return;
            }
        }
    }

    /// <summary>Commits one validated native lifecycle edge on its owning actor.</summary>
    /// <param name="handle">The native session identity.</param>
    /// <param name="record">The bounded native lifecycle edge.</param>
    /// <returns>Whether another lifecycle edge may be polled this turn.</returns>
    [SuppressMessage(
        "Performance",
        "PSH1003",
        Justification = "Ref-FFI packet remains mutable; in field reads do not invoke mutable members or need defensive copies. " +
            "Compiled IL inspection remains a parent gate.")]
    private bool CommitLifecycle(ulong handle, in NativeEvent record)
    {
        return record.Kind switch
        {
            NativeProtocol.EventError => throw CreateNativeError(in record),
            NativeProtocol.EventOpened => CommitOpened(handle),
            NativeProtocol.EventSeeked => CommitSeeked(handle, record.Serial),
            NativeProtocol.EventEnd => CommitEnded(handle),
            NativeProtocol.EventClosed => CommitClosed(),
            _ => throw new InvalidDataException("The native provider returned an unknown lifecycle event."),
        };
    }

    /// <summary>Publishes true native metadata before completing asynchronous opening.</summary>
    /// <param name="handle">The actor-owned native session.</param>
    /// <returns>Whether another lifecycle edge may be consumed.</returns>
    private bool CommitOpened(ulong handle)
    {
        if (_hasOpened)
        {
            throw new InvalidDataException("The native provider opened the same generation twice.");
        }

        var state = ReadState(handle);
        var metadata = ToMetadata(in state);
        metadata.Validate();
        var snapshot = ToSnapshot(in state);
        Volatile.Write(ref _metadata, metadata);
        Volatile.Write(ref _initialSnapshot, snapshot);
        Volatile.Write(ref _latestSnapshot, snapshot);
        _hasOpened = true;
        _ = _opened.TrySetResult(this);
        return true;
    }

    /// <summary>Establishes a new traversal only from a native seek acknowledgement.</summary>
    /// <param name="handle">The actor-owned native session.</param>
    /// <param name="serial">The acknowledged control serial.</param>
    /// <returns>Whether another lifecycle edge may be consumed.</returns>
    private bool CommitSeeked(ulong handle, ulong serial)
    {
        if (serial > _lastSeekAcknowledgement)
        {
            _lastSeekAcknowledgement = serial;
            _traversal = checked(_traversal + 1);
        }

        var state = ReadState(handle);
        Volatile.Write(ref _latestSnapshot, ToSnapshot(in state));
        PollFrame(handle);
        TryPublishReplaceable(MediaEventKind.FrameAvailable);
        TryPublishReplaceable(MediaEventKind.State);
        return true;
    }

    /// <summary>Orders final-frame availability before the native drained-output Ended edge.</summary>
    /// <param name="handle">The actor-owned native session.</param>
    /// <returns>False, preserving the bounded critical outbox for this turn.</returns>
    private bool CommitEnded(ulong handle)
    {
        var state = ReadState(handle);
        var snapshot = ToSnapshot(in state) with { State = MediaPlaybackState.Ended };
        Volatile.Write(ref _latestSnapshot, snapshot);
        PollFrame(handle);
        if (_frameDirty != 0)
        {
            if (Interlocked.CompareExchange(ref _framePending, 1, 0) == 0)
            {
                QueueOrdered(new(MediaEventKind.FrameAvailable, snapshot));
            }

            _frameDirty = 0;
        }

        QueueOrdered(new(MediaEventKind.Ended, snapshot));
        return false;
    }

    /// <summary>Rejects native closure that was not requested by managed session ownership.</summary>
    /// <returns>Whether cancellation legitimately owns the native close edge.</returns>
    private bool CommitClosed()
    {
        if (Volatile.Read(ref _cancelled) != 0)
        {
            return true;
        }

        throw new EndOfStreamException("The native media session closed without a managed close request.");
    }

    /// <summary>Retains at most one due allocation and coalesces current-frame notification.</summary>
    /// <param name="handle">The actor-owned native session.</param>
    private void PollFrame(ulong handle)
    {
        var frame = new NativeFrame { ByteSize = NativeFrame.PacketBytes, AbiVersion = NativeMethods.AbiVersion };
        var status = NativeMethods.AcquireFrame(handle, ref frame);
        if (status is NativeMethods.Empty or NativeMethods.Busy)
        {
            return;
        }

        NativeMethods.RequireSuccess(status, "frame acquisition");
        var next = AdoptFrame(handle, in frame);
        if (next is null)
        {
            return;
        }

        try
        {
            ReplaceFrame(next);
        }
        catch
        {
            next.Dispose();
            throw;
        }

        if ((frame.ColorFlags & NativeProtocol.LatePreviewColorFlag) != 0)
        {
            _latePreviewFrames = checked(_latePreviewFrames + 1);
        }

        _frameDirty = 1;
        TryPublishReplaceable(MediaEventKind.FrameAvailable);
    }

    /// <summary>Transfers exactly one native lease into a managed retained allocation after validation.</summary>
    /// <param name="handle">The actor-owned native session.</param>
    /// <param name="frame">The acquired packet whose lease this method consumes.</param>
    /// <returns>A newly owned allocation, or null when unchanged current pixels were released.</returns>
    [SuppressMessage(
        "Performance",
        "PSH1003",
        Justification = "Ref-FFI packet remains mutable; in field reads do not invoke mutable members or need defensive copies. " +
            "Compiled IL inspection remains a parent gate.")]
    private IMediaFrameLease? AdoptFrame(ulong handle, in NativeFrame frame)
    {
        try
        {
            var descriptor = ValidateFrame(handle, in frame);
            if (HasCurrentSequence(descriptor.Sequence))
            {
                _ = NativeMethods.ReleaseFrame(handle, frame.Lease);
                return null;
            }

            return NativeFrameLease.Create(frame.Session, frame.Lease, in descriptor, frame.Pixels);
        }
        catch
        {
            _ = NativeMethods.ReleaseFrame(handle, frame.Lease);
            throw;
        }
    }

    /// <summary>Validates packet identity and bounded geometry before pointer adoption.</summary>
    /// <param name="handle">The actor-owned native session.</param>
    /// <param name="frame">The independently acquired native packet.</param>
    /// <returns>The validated immutable retained-frame geometry.</returns>
    [SuppressMessage(
        "Performance",
        "PSH1003",
        Justification = "Ref-FFI packet remains mutable; in field reads do not invoke mutable members or need defensive copies. " +
            "Compiled IL inspection remains a parent gate.")]
    private MediaFrameDescriptor ValidateFrame(ulong handle, in NativeFrame frame)
    {
        ValidateFrameHeader(in frame);
        ValidateFrameFormat(in frame);
        if (frame.Session != handle || frame.SourceGeneration != _request.SourceGeneration)
        {
            throw new InvalidDataException("The native frame belongs to a stale source or session.");
        }

        var descriptor = new MediaFrameDescriptor(
            frame.SourceGeneration,
            frame.Sequence,
            TimeSpan.FromTicks(frame.Pts),
            frame.Duration > 0 ? TimeSpan.FromTicks(frame.Duration) : null,
            checked((int)frame.Width),
            checked((int)frame.Height),
            checked((long)frame.Stride),
            checked((long)frame.ByteLength));
        descriptor.Validate(_request.Budget.VideoBytes);
        return descriptor;
    }

    /// <summary>Tests whether the actor already owns the same due native frame.</summary>
    /// <param name="sequence">The source-local frame identity.</param>
    /// <returns>Whether a redundant acquired native lease can be released immediately.</returns>
    private bool HasCurrentSequence(ulong sequence)
    {
        lock (_frameGate)
        {
            return _frame?.Descriptor.Sequence == sequence;
        }
    }

    /// <summary>Transfers current-frame ownership and releases the replaced independent reference.</summary>
    /// <param name="next">The new owned allocation, or null while closing.</param>
    private void ReplaceFrame(IMediaFrameLease? next)
    {
        IMediaFrameLease? previous;
        lock (_frameGate)
        {
            previous = _frame;
            _frame = next;
        }

        previous?.Dispose();
    }

    /// <summary>Coalesces current-frame/state markers without awaiting lifecycle capacity.</summary>
    /// <param name="kind">The replaceable marker kind.</param>
    private void TryPublishReplaceable(MediaEventKind kind)
    {
        if (kind == MediaEventKind.FrameAvailable)
        {
            TryPublishFrame();
            return;
        }

        if (Interlocked.CompareExchange(ref _statePending, 1, 0) != 0)
        {
            return;
        }

        if (_events.Writer.TryWrite(new(MediaEventKind.State, Volatile.Read(ref _latestSnapshot)!)))
        {
            return;
        }

        Volatile.Write(ref _statePending, 0);
    }

    /// <summary>Publishes at most one marker for the current retained frame without ref-alias atomic ambiguity.</summary>
    private void TryPublishFrame()
    {
        if (_frameDirty == 0 || Interlocked.CompareExchange(ref _framePending, 1, 0) != 0)
        {
            return;
        }

        if (_events.Writer.TryWrite(new(MediaEventKind.FrameAvailable, Volatile.Read(ref _latestSnapshot)!)))
        {
            _frameDirty = 0;
            return;
        }

        Volatile.Write(ref _framePending, 0);
    }

    /// <summary>Preserves bounded critical ordering with one reserved terminal failure slot.</summary>
    /// <param name="record">The critical lifecycle edge.</param>
    private void QueueOrdered(MediaEvent record)
    {
        if (_ordered.Count >= (record.Kind == MediaEventKind.Failed ? TerminalCriticalCapacity : OrdinaryCriticalCapacity))
        {
            throw new InvalidOperationException("The bounded critical media outbox is full.");
        }

        _ordered.Enqueue(record);
    }

    /// <summary>Hands off critical lifecycle records without waiting for the UI consumer.</summary>
    /// <returns>Whether every pending critical record was handed off.</returns>
    private bool FlushOrdered()
    {
        while (_ordered.TryPeek(out var record))
        {
            if (!_events.Writer.TryWrite(record))
            {
                return false;
            }

            _ = _ordered.Dequeue();
        }

        return true;
    }

    /// <summary>Converts one acknowledged native snapshot; buffering and download progress come only from network sources.</summary>
    /// <param name="state">The consistent source-native state.</param>
    /// <returns>The validated managed acknowledged snapshot.</returns>
    [SuppressMessage(
        "Performance",
        "PSH1003",
        Justification = "Ref-FFI packet remains mutable; in field reads do not invoke mutable members or need defensive copies. " +
            "Compiled IL inspection remains a parent gate.")]
    private MediaSnapshot ToSnapshot(in NativeState state)
    {
        if (state.SourceGeneration != _request.SourceGeneration)
        {
            throw new InvalidDataException("The native snapshot belongs to another source generation.");
        }

        var actual = state.ActualState switch
        {
            NativeProtocol.StateClosed => MediaPlaybackState.Closed,
            NativeProtocol.StateOpening => MediaPlaybackState.Opening,
            NativeProtocol.StateReady or NativeProtocol.StatePaused => MediaPlaybackState.Paused,
            NativeProtocol.StatePlaying => MediaPlaybackState.Playing,
            NativeProtocol.StateStopped => MediaPlaybackState.Stopped,
            NativeProtocol.StateEnded => MediaPlaybackState.Ended,
            NativeProtocol.StateFailed => MediaPlaybackState.Failed,
            _ => throw new InvalidDataException("The native snapshot has an unknown transport state."),
        };
        var buffering = (state.Flags & NativeProtocol.BufferingFlag) != 0;
        double? download = (state.Flags & NativeProtocol.DownloadKnownFlag) != 0 ? state.DownloadParts / (double)NativeProtocol.DownloadComplete : null;
        var snapshot = new MediaSnapshot(state.SourceGeneration, state.AcceptedSerial, _traversal, actual, TimeSpan.FromTicks(state.Position), buffering, null, download);
        snapshot.Validate();
        return snapshot;
    }
}
