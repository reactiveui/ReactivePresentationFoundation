// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Binds genuine forward leaf timing to owner-validated provider requests without synthesizing native acknowledgements.</summary>
internal sealed class MediaClockBinding : IDisposable
{
    /// <summary>The weak player target; retained clocks never own their player's lifetime.</summary>
    private readonly WeakReference<MediaPlayer> _player;

    /// <summary>The genuine source-bearing timing clock owned by this player association.</summary>
    private readonly MediaClock _clock;

    /// <summary>The validated immutable timeline URI, or null for a source-less clock.</summary>
    private readonly Uri? _source;

    /// <summary>The weak owner shutdown subscription allocated only after construction completes.</summary>
    private EventHandler? _shutdown;

    /// <summary>The actually opened source generation admitted by this binding.</summary>
    private ulong _generation;

    /// <summary>The last observed actual discontinuity revision.</summary>
    private ulong _version;

    /// <summary>The last observed actual iteration.</summary>
    private int? _iteration;

    /// <summary>The desired rate last submitted to this source controller.</summary>
    private double? _rate;

    /// <summary>The desired transport last submitted to this source controller.</summary>
    private MediaTransport? _transport;

    /// <summary>The last timing state whose presentation boundary was published.</summary>
    private ClockState? _state;

    /// <summary>Whether genuine accepted metadata has arrived.</summary>
    private bool _ready;

    /// <summary>Coalesces clock callbacks raised while accepted metadata resolves natural duration.</summary>
    private bool _resolvingMetadata;

    /// <summary>Whether a real source/command failure has stopped further clock requests.</summary>
    private bool _failed;

    /// <summary>Whether this association has been retired.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="MediaClockBinding"/> class after validating all proposed ownership/source conditions.</summary>
    /// <param name="player">The mutable owner player.</param>
    /// <param name="clock">The genuine source-bearing clock.</param>
    internal MediaClockBinding(MediaPlayer player, MediaClock clock)
    {
        clock.VerifyAccess();
        if (!ReferenceEquals(player.Dispatcher, clock.Dispatcher) || player.Dispatcher.HasShutdownStarted)
        {
            throw new InvalidOperationException("A media clock requires the player's same live owner dispatcher.");
        }

        _player = new(player);
        _clock = clock;
        _source = ResolveSource(clock.Timeline);
    }

    /// <summary>Gets the actual clock associated with this player.</summary>
    internal MediaClock Clock => _clock;

    /// <summary>Gets a value indicating whether the provider reports that the media waits for data, which makes the clock slip.</summary>
    internal bool IsBuffering => TryGetController(out _, out var controller) && controller.Snapshot.IsBuffering;

    /// <summary>Gets the desired positive forward timing rate without pretending provider acknowledgement.</summary>
    internal double RequestedSpeed => _clock.Timeline.SpeedRatio * (_clock.Controller?.SpeedRatio ?? 1);

    /// <inheritdoc/>
    public void Dispose()
    {
        _clock.VerifyAccess();
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _clock.CurrentTimeInvalidated -= OnTimingChanged;
        _clock.CurrentStateInvalidated -= OnTimingChanged;
        _clock.CurrentGlobalSpeedInvalidated -= OnTimingChanged;
        _clock.RemoveRequested -= OnRemove;
        _clock.Dispatcher.ShutdownStarted -= _shutdown;
        _clock.UnregisterBinding(this);
    }

    /// <summary>Stages owner-safe subscriptions before the player publishes this association.</summary>
    internal void Attach()
    {
        _shutdown = CreateShutdownHandler(new(this));
        _clock.CurrentTimeInvalidated += OnTimingChanged;
        _clock.CurrentStateInvalidated += OnTimingChanged;
        _clock.CurrentGlobalSpeedInvalidated += OnTimingChanged;
        _clock.RemoveRequested += OnRemove;
        _clock.Dispatcher.ShutdownStarted += _shutdown;
        _clock.RegisterBinding(this);
    }

    /// <summary>Stops automatic requests after a genuinely failed provider generation.</summary>
    internal void MarkFailed() => _failed = true;

    /// <summary>Resolves only accepted current-generation metadata, then aligns actual provider requests before public opened callbacks.</summary>
    internal void OnOpened()
    {
        if (!TryGetController(out var player, out var controller))
        {
            return;
        }

        _ready = true;
        _resolvingMetadata = true;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            _clock.ResolveMediaDuration(controller.Metadata.Duration);
        }
        catch (Exception error)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error);
        }
        finally
        {
            _resolvingMetadata = false;
        }

        if (IsCurrent(player))
        {
            try
            {
                Synchronize(true);
            }
            catch (Exception error)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error);
            }
        }

        failure?.Throw();
    }

    /// <summary>Opens the immutable timeline source with genuine clock-selected initial settings.</summary>
    internal void Start()
    {
        if (!TryGetPlayer(out var player))
        {
            return;
        }

        _clock.ResolveMediaDuration(_clock.BoundNaturalDuration);
        if (!IsCurrent(player) || _source is null)
        {
            return;
        }

        var controller = player.CreateClockController(this);
        ApplyRate(player, controller);
        if (!IsCurrent(player) || _failed)
        {
            return;
        }

        ApplyTransport(player, controller);
        if (!IsCurrent(player) || _failed)
        {
            return;
        }

        controller.Open(_source);
        _generation = controller.Snapshot.SourceGeneration;
        _version = _clock.DiscontinuityVersion;
        _iteration = _clock.CurrentIteration;
    }

    /// <summary>Reads actual associated metadata without accepting stale/detached or closed generations.</summary>
    /// <param name="duration">The real selected stream duration.</param>
    /// <returns>Whether accepted current metadata exists.</returns>
    internal bool TryGetNaturalDuration(out Duration duration)
    {
        duration = Duration.Automatic;
        if (!TryGetController(out var player, out var controller) || (!controller.Metadata.HasAudio && !controller.Metadata.HasVideo))
        {
            return false;
        }

        duration = player.NaturalDuration;
        return true;
    }

    /// <summary>Creates a weak dispatcher callback that cannot turn a scheduled clock into a player/clock lifetime root.</summary>
    /// <param name="target">The actual binding target.</param>
    /// <returns>The weak owner cleanup callback.</returns>
    private static EventHandler CreateShutdownHandler(WeakReference<MediaClockBinding> target) => (_, _) =>
    {
        if (!target.TryGetTarget(out var binding))
        {
            return;
        }

        binding.OnShutdown();
    };

    /// <summary>Resolves only explicit immutable source/base input rather than guessing a filesystem or pack URI.</summary>
    /// <param name="timeline">The actual frozen clock description.</param>
    /// <returns>The resolved source URI, or null.</returns>
    private static Uri? ResolveSource(MediaTimeline timeline)
    {
        var source = timeline.Source;
        if (source?.IsAbsoluteUri != false)
        {
            return source;
        }

        var baseUri = ((IUriContext)timeline).BaseUri;
        if (baseUri?.IsAbsoluteUri != true)
        {
            throw new ArgumentException("A relative MediaTimeline source requires an explicit absolute BaseUri.", nameof(timeline));
        }

        return new(baseUri, source);
    }

    /// <summary>Applies changed forward rates only, avoiding commands and allocations on unchanged timing ticks.</summary>
    /// <param name="player">The current mutable player.</param>
    /// <param name="controller">The current source controller.</param>
    private void ApplyRate(MediaPlayer player, MediaPlaybackController controller)
    {
        var requested = RequestedSpeed;
        if (_rate is { } previous && BitConverter.DoubleToInt64Bits(previous) == BitConverter.DoubleToInt64Bits(requested))
        {
            return;
        }

        controller.SetRate(requested);
        if (!IsCurrent(player) || _failed)
        {
            return;
        }

        _rate = requested;
    }

    /// <summary>Submits genuine transport changes, including an explicit unsupported-pause failure when metadata rejects it.</summary>
    /// <param name="player">The current mutable player.</param>
    /// <param name="controller">The current source controller.</param>
    private void ApplyTransport(MediaPlayer player, MediaPlaybackController controller)
    {
        var requested = GetRequestedTransport();
        if (_ready && requested == MediaTransport.Pause && !controller.Metadata.CanPause)
        {
            player.ReportClockFailure(this, new NotSupportedException("The selected provider cannot pause this clock-driven source."));
            return;
        }

        if (_transport == requested)
        {
            return;
        }

        controller.SetTransport(requested);
        if (!IsCurrent(player) || _failed)
        {
            return;
        }

        _transport = requested;
    }

    /// <summary>Selects genuine stopped transport before considering filling or interactive pause.</summary>
    /// <returns>The same forward clock-selected transport request.</returns>
    private MediaTransport GetRequestedTransport()
    {
        var state = _clock.CurrentState;
        if (state == ClockState.Stopped)
        {
            return MediaTransport.Stop;
        }

        return state == ClockState.Filling || _clock.IsPaused ? MediaTransport.Pause : MediaTransport.Play;
    }

    /// <summary>Checks that a callback still belongs to the exact published player association.</summary>
    /// <param name="player">The weak player resolved by this callback.</param>
    /// <returns>Whether this association remains current.</returns>
    private bool IsCurrent(MediaPlayer player) => !_disposed && player.IsClockBindingCurrent(this);

    /// <summary>Retires association ownership when the clock requests removal.</summary>
    /// <param name="sender">The genuine clock.</param>
    /// <param name="args">The clock notification.</param>
    private void OnRemove(object? sender, EventArgs args)
    {
        if (!TryGetPlayer(out var player))
        {
            return;
        }

        player.Close();
    }

    /// <summary>Closes only the current weak player's association at owner shutdown.</summary>
    private void OnShutdown()
    {
        if (!TryGetPlayer(out var player))
        {
            return;
        }

        player.Close();
    }

    /// <summary>Observes actual clock changes after state/time commit without seeking on ordinary advances.</summary>
    /// <param name="sender">The genuine clock.</param>
    /// <param name="args">The clock notification.</param>
    private void OnTimingChanged(object? sender, EventArgs args) => Synchronize(false);

    /// <summary>Aligns changed transport/rate and only actual discontinuity/repeat/fill transitions.</summary>
    /// <param name="opened">Whether initial provider alignment is being attempted.</param>
    private void Synchronize(bool opened)
    {
        if (!TryGetSynchronizationController(out var player, out var controller))
        {
            return;
        }

        var version = _clock.DiscontinuityVersion;
        var iteration = _clock.CurrentIteration;
        var state = _clock.CurrentState;
        var iterationSeek = RequiresIterationSeek(iteration, controller);
        var seek = opened || version != _version || iterationSeek || (state == ClockState.Filling && _state != state);
        _version = version;
        _iteration = iteration;
        var changed = _state != state;
        _state = state;
        if (!SynchronizeRequests(player, controller, opened, seek, state))
        {
            return;
        }

        if (!changed || !IsCurrent(player))
        {
            return;
        }

        player.InvalidateClockPresentation(this);
    }

    /// <summary>Requires iteration alignment except for a naturally activated source already at the acknowledged position.</summary>
    /// <param name="iteration">The current clock iteration before the binding commits it.</param>
    /// <param name="controller">The current source whose snapshot contains an independently acknowledged position.</param>
    /// <returns>Whether the actual iteration change requires a seek request.</returns>
    private bool RequiresIterationSeek(int? iteration, MediaPlaybackController controller)
    {
        var firstActivation = _iteration is null && iteration is not null;
        return iteration != _iteration &&
            (!firstActivation || _clock.CurrentTime != controller.Snapshot.Position);
    }

    /// <summary>Submits the unchanged request sequence with current/failure checks between actual reentrant phases.</summary>
    /// <param name="player">The admitted actual player.</param>
    /// <param name="controller">The admitted current source controller.</param>
    /// <param name="opened">Whether initial provider alignment is being attempted.</param>
    /// <param name="seek">The explicitly calculated original discontinuity/iteration/fill predicate.</param>
    /// <param name="state">The actual timing state captured before submitting requests.</param>
    /// <returns>Whether the original flow reaches presentation invalidation.</returns>
    private bool SynchronizeRequests(MediaPlayer player, MediaPlaybackController controller, bool opened, bool seek, ClockState state)
    {
        ApplyRate(player, controller);
        if (!IsCurrent(player) || _failed)
        {
            return false;
        }

        ApplyTransport(player, controller);
        if (!IsCurrent(player) || _failed)
        {
            return false;
        }

        if (!_ready || !seek || state == ClockState.Stopped)
        {
            return true;
        }

        ApplySeek(player, controller, opened);
        return true;
    }

    /// <summary>Requests an actual acknowledged seek, including paused scrub policy, without assigning public position speculatively.</summary>
    /// <param name="player">The current mutable player.</param>
    /// <param name="controller">The current source controller.</param>
    /// <param name="opened">Whether already aligned initial provider position needs no redundant seek.</param>
    private void ApplySeek(MediaPlayer player, MediaPlaybackController controller, bool opened)
    {
        var position = _clock.CurrentTime ?? TimeSpan.Zero;
        if (opened && position == controller.Snapshot.Position)
        {
            return;
        }

        if (!controller.Metadata.CanSeek)
        {
            player.ReportClockFailure(this, new NotSupportedException("The selected provider cannot seek to this clock-driven position."));
            return;
        }

        _ = controller.TrySeek(position);
    }

    /// <summary>Prunes stale actual player/source ownership before checking failed or metadata-resolution timing guards.</summary>
    /// <param name="player">The actual current player.</param>
    /// <param name="controller">Its generation-validated source controller.</param>
    /// <returns>Whether the original synchronization admission conditions hold.</returns>
    private bool TryGetSynchronizationController(out MediaPlayer player, out MediaPlaybackController controller) =>
        TryGetController(out player, out controller) && !_failed && !_resolvingMetadata;

    /// <summary>Obtains only the current same-generation source controller; stale or source-less callbacks have no transport authority.</summary>
    /// <param name="player">The current weak player.</param>
    /// <param name="controller">The actually admitted source controller.</param>
    /// <returns>Whether the actual source still belongs to this association.</returns>
    private bool TryGetController(out MediaPlayer player, out MediaPlaybackController controller)
    {
        controller = null!;
        if (!TryGetPlayer(out player))
        {
            return false;
        }

        var current = player.GetClockController(this);
        if (current is null || _generation == 0 || current.Snapshot.SourceGeneration != _generation ||
            !ReferenceEquals(current.Source, _source))
        {
            return false;
        }

        controller = current;
        return true;
    }

    /// <summary>Prunes an abandoned binding before a retained clock can perform any further provider operation.</summary>
    /// <param name="player">The live current player, when any.</param>
    /// <returns>Whether the weak association remains live and published.</returns>
    private bool TryGetPlayer(out MediaPlayer player)
    {
        player = null!;
        if (_disposed)
        {
            return false;
        }

        if (!_player.TryGetTarget(out var current) || !IsCurrent(current))
        {
            Dispose();
            return false;
        }

        player = current;
        return true;
    }
}
