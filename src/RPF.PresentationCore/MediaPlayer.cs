// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Plays independent desktop media through the optional registered provider.</summary>
public class MediaPlayer : Animatable
{
    /// <summary>The current mutable source controller, absent for genuinely closed players.</summary>
    private MediaPlaybackController? _controller;

    /// <summary>The genuine clock association, with weak callbacks from retained clocks.</summary>
    private MediaClockBinding? _clockBinding;

    /// <summary>The desired independent audio mix.</summary>
    private MediaMix _mix = MediaMix.Default;

    /// <summary>The desired finite playback rate.</summary>
    private double _speedRatio = 1;

    /// <summary>The paused seek-frame publication preference.</summary>
    private bool _scrubbing;

    /// <summary>The desired independent transport before opening.</summary>
    private MediaTransport _desired;

    /// <summary>The opened event subscriptions.</summary>
    private EventHandler? _opened;

    /// <summary>The drained traversal completion subscriptions.</summary>
    private EventHandler? _ended;

    /// <summary>The buffering-start subscriptions.</summary>
    private EventHandler? _bufferingStarted;

    /// <summary>The buffering-end subscriptions.</summary>
    private EventHandler? _bufferingEnded;

    /// <summary>The native/provider failure subscriptions.</summary>
    private EventHandler<ExceptionEventArgs>? _failed;

    /// <summary>The future supported embedded-command subscriptions.</summary>
    private EventHandler<MediaScriptCommandEventArgs>? _script;

    /// <summary>Finalizes an instance of the <see cref="MediaPlayer"/> class.</summary>
    ~MediaPlayer() => _controller?.Abandon();

    /// <summary>Occurs after natural metadata becomes available.</summary>
    public event EventHandler MediaOpened
    {
        add
        {
            WritePreamble();
            _opened += value;
        }

        remove
        {
            WritePreamble();
            _opened -= value;
        }
    }

    /// <summary>Occurs after every output stream has drained for a traversal.</summary>
    public event EventHandler MediaEnded
    {
        add
        {
            WritePreamble();
            _ended += value;
        }

        remove
        {
            WritePreamble();
            _ended -= value;
        }
    }

    /// <summary>Occurs when the provider enters buffering.</summary>
    public event EventHandler BufferingStarted
    {
        add
        {
            WritePreamble();
            _bufferingStarted += value;
        }

        remove
        {
            WritePreamble();
            _bufferingStarted -= value;
        }
    }

    /// <summary>Occurs when the provider exits buffering.</summary>
    public event EventHandler BufferingEnded
    {
        add
        {
            WritePreamble();
            _bufferingEnded += value;
        }

        remove
        {
            WritePreamble();
            _bufferingEnded -= value;
        }
    }

    /// <summary>Occurs when opening or playback fails.</summary>
    public event EventHandler<ExceptionEventArgs> MediaFailed
    {
        add
        {
            WritePreamble();
            _failed += value;
        }

        remove
        {
            WritePreamble();
            _failed -= value;
        }
    }

    /// <summary>Reports media-embedded commands when the provider reports them.</summary>
    /// <remarks>
    /// A provider reports a command with a ScriptCommand lifecycle event. The FFmpeg provider never does: WPF script commands are the
    /// script-command objects of ASF files, which FFmpeg does not expose as streams or packets.
    /// </remarks>
    public event EventHandler<MediaScriptCommandEventArgs> ScriptCommand
    {
        add
        {
            WritePreamble();
            _script += value;
        }

        remove
        {
            WritePreamble();
            _script -= value;
        }
    }

    /// <summary>Gets the selected absolute URI, or null while closed.</summary>
    public Uri? Source
    {
        get
        {
            ReadPreamble();
            return _controller?.Source;
        }
    }

    /// <summary>Gets or sets the genuine forward timing association.</summary>
    /// <remarks>Clock source/state/rate/seeks drive actual provider requests. Audio-slip synchronization and reverse transport remain unsupported.</remarks>
    public MediaClock? Clock
    {
        get
        {
            ReadPreamble();
            return _clockBinding?.Clock;
        }

        set
        {
            WritePreamble();
            SetClock(value);
        }
    }

    /// <summary>Gets or sets linear gain from zero through one.</summary>
    public double Volume
    {
        get
        {
            ReadPreamble();
            return _mix.Volume;
        }
        set
        {
            WritePreamble();
            SetMix(_mix with { Volume = value });
        }
    }

    /// <summary>Gets or sets balance from minus one through one.</summary>
    public double Balance
    {
        get
        {
            ReadPreamble();
            return _mix.Balance;
        }
        set
        {
            WritePreamble();
            SetMix(_mix with { Balance = value });
        }
    }

    /// <summary>Gets or sets whether audio is muted.</summary>
    public bool IsMuted
    {
        get
        {
            ReadPreamble();
            return _mix.IsMuted;
        }
        set
        {
            WritePreamble();
            SetMix(_mix with { IsMuted = value });
        }
    }

    /// <summary>Gets or sets a finite nonnegative playback rate.</summary>
    public double SpeedRatio
    {
        get
        {
            ReadPreamble();
            return _clockBinding?.RequestedSpeed ?? _speedRatio;
        }
        set
        {
            WritePreamble();
            VerifyIndependentControl();
            if (!double.IsFinite(value) || value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            _speedRatio = value;
            _controller?.SetRate(value);
            WritePostscript();
        }
    }

    /// <summary>Gets or sets whether paused seeking publishes a new video frame.</summary>
    public bool ScrubbingEnabled
    {
        get
        {
            ReadPreamble();
            return _scrubbing;
        }
        set
        {
            WritePreamble();
            _scrubbing = value;
            _controller?.SetScrubbing(value);
            WritePostscript();
        }
    }

    /// <summary>Gets or sets provider-acknowledged presentation time through seek requests after open.</summary>
    public TimeSpan Position
    {
        get
        {
            ReadPreamble();
            return _controller?.Snapshot.Position ?? TimeSpan.Zero;
        }
        set
        {
            WritePreamble();
            VerifyIndependentControl();
            ArgumentOutOfRangeException.ThrowIfNegative(value.Ticks, nameof(value));
            _ = _controller?.TrySeek(value);
        }
    }

    /// <summary>Gets whether the selected source supports pause.</summary>
    public bool CanPause
    {
        get
        {
            ReadPreamble();
            return Metadata.CanPause;
        }
    }

    /// <summary>Gets whether an audio stream was selected.</summary>
    public bool HasAudio
    {
        get
        {
            ReadPreamble();
            return Metadata.HasAudio;
        }
    }

    /// <summary>Gets whether a video stream was selected.</summary>
    public bool HasVideo
    {
        get
        {
            ReadPreamble();
            return Metadata.HasVideo;
        }
    }

    /// <summary>Gets whether the provider is buffering.</summary>
    public bool IsBuffering
    {
        get
        {
            ReadPreamble();
            return _controller?.Snapshot.IsBuffering ?? false;
        }
    }

    /// <summary>Gets known playable-horizon progress; unsupported progress reads as zero.</summary>
    public double BufferingProgress
    {
        get
        {
            ReadPreamble();
            return _controller?.Snapshot.BufferingProgress ?? 0;
        }
    }

    /// <summary>Gets known byte download progress; unavailable totals read as zero.</summary>
    public double DownloadProgress
    {
        get
        {
            ReadPreamble();
            return _controller?.Snapshot.DownloadProgress ?? 0;
        }
    }

    /// <summary>Gets natural duration independently of rate.</summary>
    public Duration NaturalDuration
    {
        get
        {
            ReadPreamble();
            return Metadata.Duration;
        }
    }

    /// <summary>Gets natural video width, or zero for audio-only/closed media.</summary>
    public int NaturalVideoWidth
    {
        get
        {
            ReadPreamble();
            return Metadata.VideoWidth;
        }
    }

    /// <summary>Gets natural video height, or zero for audio-only/closed media.</summary>
    public int NaturalVideoHeight
    {
        get
        {
            ReadPreamble();
            return Metadata.VideoHeight;
        }
    }

    /// <summary>Gets immutable committed metadata, or the explicit empty closed state.</summary>
    private MediaMetadata Metadata => _controller?.Metadata ?? MediaMetadata.Empty;

    /// <summary>Asynchronously opens an absolute URI and replaces the previous source.</summary>
    /// <param name="source">The absolute source URI.</param>
    public void Open(Uri source)
    {
        WritePreamble();
        VerifyIndependentControl();
        ArgumentNullException.ThrowIfNull(source);
        if (!source.IsAbsoluteUri)
        {
            throw new ArgumentException("MediaPlayer.Open requires an absolute URI; resolve relative content through its owner's BaseUri.", nameof(source));
        }

        var controller = _controller ??= CreateController();
        controller.Open(source);
        WritePostscript();
    }

    /// <summary>Requests playback; requests entered during open are retained.</summary>
    public void Play() => SetTransport(MediaTransport.Play);

    /// <summary>Requests pause without changing presentation time.</summary>
    public void Pause() => SetTransport(MediaTransport.Pause);

    /// <summary>Requests a reset to the beginning without advancing playback.</summary>
    public void Stop() => SetTransport(MediaTransport.Stop);

    /// <summary>Closes the source and releases session ownership; this player remains reopenable.</summary>
    public void Close()
    {
        WritePreamble();
        var binding = _clockBinding;
        var controller = _controller;
        _clockBinding = null;
        _controller = null;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        CaptureCleanup(() => binding?.Dispose(), ref failure);
        CaptureCleanup(() => controller?.Dispose(), ref failure);
        CaptureCleanup(WritePostscript, ref failure);
        failure?.Throw();
    }

    /// <summary>Retains the current allocation for one synchronous drawing/upload pass.</summary>
    /// <returns>An independent allocation lease, or null while no frame is due.</returns>
    internal IMediaFrameLease? AcquireVideoFrame()
    {
        ReadPreamble();
        return _clockBinding?.Clock.CurrentState == ClockState.Stopped ? null : _controller?.AcquireFrame();
    }

    /// <summary>Creates actual clock-mode source ownership only for the exact current association.</summary>
    /// <param name="binding">The owner-validated current association.</param>
    /// <returns>The actual source controller.</returns>
    internal MediaPlaybackController CreateClockController(MediaClockBinding binding)
    {
        WritePreamble();
        if (!IsClockBindingCurrent(binding))
        {
            throw new InvalidOperationException("The proposed media clock association is no longer current.");
        }

        return _controller ??= CreateController();
    }

    /// <summary>Reads only source ownership belonging to this exact clock association.</summary>
    /// <param name="binding">The association requesting actual source state.</param>
    /// <returns>The current source controller, or null for a stale association.</returns>
    internal MediaPlaybackController? GetClockController(MediaClockBinding binding) => IsClockBindingCurrent(binding) ? _controller : null;

    /// <summary>Checks actual published clock authority after potentially reentrant provider callbacks.</summary>
    /// <param name="binding">The observed association.</param>
    /// <returns>Whether this exact binding remains published.</returns>
    internal bool IsClockBindingCurrent(MediaClockBinding binding) => ReferenceEquals(_clockBinding, binding);

    /// <summary>Invalidates retained drawings after a clock state changes actual frame visibility.</summary>
    /// <param name="binding">The source association whose state was committed.</param>
    internal void InvalidateClockPresentation(MediaClockBinding binding)
    {
        if (!IsClockBindingCurrent(binding))
        {
            return;
        }

        WritePostscript();
    }

    /// <summary>Reports a genuine unsupported clock operation through the current generation's ordinary terminal failure protocol.</summary>
    /// <param name="binding">The exact requesting association.</param>
    /// <param name="error">The real capability failure.</param>
    internal void ReportClockFailure(MediaClockBinding binding, Exception error)
    {
        if (!IsClockBindingCurrent(binding))
        {
            return;
        }

        _controller?.ReportClockFailure(error);
    }

    /// <summary>Checks frozen-read and dispatcher access.</summary>
    protected new void ReadPreamble() => base.ReadPreamble();

    /// <summary>Checks mutable dispatcher access.</summary>
    protected new void WritePreamble() => base.WritePreamble();

    /// <inheritdoc/>
#nullable disable annotations
    protected override Freezable CreateInstanceCore()
#nullable restore annotations
        => new MediaPlayer();

    /// <inheritdoc/>
    protected override bool FreezeCore(bool isChecking) => _controller is null && _clockBinding is null && base.FreezeCore(isChecking);

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        EnsureClosedClone(sourceFreezable);
        base.CloneCore(sourceFreezable);
        CopySettings((MediaPlayer)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        EnsureClosedClone(sourceFreezable);
        base.CloneCurrentValueCore(sourceFreezable);
        CopySettings((MediaPlayer)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        EnsureClosedClone(sourceFreezable);
        base.GetAsFrozenCore(sourceFreezable);
        CopySettings((MediaPlayer)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        EnsureClosedClone(sourceFreezable);
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopySettings((MediaPlayer)sourceFreezable);
    }

    /// <summary>Attempts every independent retirement/publication phase while preserving the first error.</summary>
    /// <param name="cleanup">The actual owner cleanup or notification.</param>
    /// <param name="failure">The first retained error.</param>
    private static void CaptureCleanup(Action cleanup, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            cleanup();
        }
        catch (Exception error)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error);
        }
    }

    /// <summary>Rejects shallow sharing of mutable native transport during graph cloning.</summary>
    /// <param name="source">The source player whose immutable settings will be copied.</param>
    private static void EnsureClosedClone(Freezable source)
    {
        var player = (MediaPlayer)source;
        if (player._controller is null && player._clockBinding is null)
        {
            return;
        }

        throw new NotSupportedException("Cloning an open media session requires verified shared-resource semantics; close the source before cloning this independent-mode player.");
    }

    /// <summary>Forwards the lifecycle edges of a source controller to the events of the player without rooting the player.</summary>
    /// <param name="controller">The source controller.</param>
    /// <param name="weak">The weak reference to the player.</param>
    private static void AttachForwardedEvents(MediaPlaybackController controller, WeakReference<MediaPlayer> weak)
    {
        controller.Ended += (_, _) =>
        {
            if (!weak.TryGetTarget(out var player))
            {
                return;
            }

            player._ended?.Invoke(player, EventArgs.Empty);
        };
        controller.BufferingStarted += (_, _) =>
        {
            if (!weak.TryGetTarget(out var player))
            {
                return;
            }

            player._bufferingStarted?.Invoke(player, EventArgs.Empty);
        };
        controller.BufferingEnded += (_, _) =>
        {
            if (!weak.TryGetTarget(out var player))
            {
                return;
            }

            player._bufferingEnded?.Invoke(player, EventArgs.Empty);
        };
        controller.ScriptCommand += (_, command) =>
        {
            if (!weak.TryGetTarget(out var player))
            {
                return;
            }

            player._script?.Invoke(player, new(command.Type, command.Parameter));
        };
    }

    /// <summary>Applies the existing independently configured player settings before any source is opened.</summary>
    /// <param name="controller">The genuinely created source controller.</param>
    private void ConfigureController(MediaPlaybackController controller)
    {
        controller.SetMix(_mix);
        controller.SetRate(_speedRatio);
        controller.SetScrubbing(_scrubbing);
        controller.SetTransport(_desired);
    }

    /// <summary>Creates independent session ownership with weak player event targets.</summary>
    /// <returns>The configured mutable source controller.</returns>
    private MediaPlaybackController CreateController()
    {
        var controller = new MediaPlaybackController(new DispatcherMediaDispatcher(Dispatcher), MediaServices.Provider);
        var weak = new WeakReference<MediaPlayer>(this);
        controller.Opened += (_, _) =>
        {
            if (!weak.TryGetTarget(out var player))
            {
                return;
            }

            player.OnControllerOpened(controller);
        };
        AttachForwardedEvents(controller, weak);
        controller.Failed += (_, error) =>
        {
            if (!weak.TryGetTarget(out var player))
            {
                return;
            }

            if (ReferenceEquals(player._controller, controller))
            {
                player._clockBinding?.MarkFailed();
            }

            player.OnControllerFailed(error);
        };
        controller.FrameChanged += (_, _) =>
        {
            if (!weak.TryGetTarget(out var player))
            {
                return;
            }

            player.WritePostscript();
        };
        ConfigureController(controller);
        return controller;
    }

    /// <summary>Resolves only current-generation clock metadata before forwarding genuine opened publication.</summary>
    /// <param name="controller">The actual publishing source controller.</param>
    private void OnControllerOpened(MediaPlaybackController controller)
    {
        if (!ReferenceEquals(_controller, controller))
        {
            return;
        }

        _clockBinding?.OnOpened();
        if (!ReferenceEquals(_controller, controller) || controller.Snapshot.State == MediaPlaybackState.Failed)
        {
            return;
        }

        _opened?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Invalidates the committed cleared frame before failure callbacks and preserves the first notification failure.</summary>
    /// <param name="error">The actual terminal provider failure.</param>
    private void OnControllerFailed(ExceptionEventArgs error)
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            WritePostscript();
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            _failed?.Invoke(this, error);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Records desired transport and submits it only to an existing mutable source.</summary>
    /// <param name="transport">The independent transport.</param>
    private void SetTransport(MediaTransport transport)
    {
        WritePreamble();
        VerifyIndependentControl();
        _desired = transport;
        _controller?.SetTransport(transport);
    }

    /// <summary>Publishes a validated association only after its proposed source and subscriptions are ready.</summary>
    /// <param name="clock">The genuine owner clock, or null for independent mode.</param>
    private void SetClock(MediaClock? clock)
    {
        if (ReferenceEquals(_clockBinding?.Clock, clock))
        {
            return;
        }

        MediaClockBinding? proposed = null;
        if (clock is not null)
        {
            proposed = new(this, clock);
            proposed.Attach();
        }

        var oldBinding = _clockBinding;
        var oldController = _controller;
        _clockBinding = proposed;
        _controller = null;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        CaptureCleanup(() => oldBinding?.Dispose(), ref failure);
        CaptureCleanup(() => oldController?.Dispose(), ref failure);
        CaptureCleanup(() => StartClockBinding(proposed), ref failure);
        CaptureCleanup(WritePostscript, ref failure);
        failure?.Throw();
    }

    /// <summary>Retires only a proposed/current association when synchronous clock startup fails, preserving reentrant replacement ownership.</summary>
    /// <param name="binding">The newly published association, when any.</param>
    private void StartClockBinding(MediaClockBinding? binding)
    {
        if (binding is null)
        {
            return;
        }

        try
        {
            binding.Start();
        }
        catch (Exception error)
        {
            Runtime.ExceptionServices.ExceptionDispatchInfo? failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error);
            MediaPlaybackController? controller = null;
            if (IsClockBindingCurrent(binding))
            {
                controller = _controller;
                _controller = null;
                _clockBinding = null;
            }

            CaptureCleanup(binding.Dispose, ref failure);
            CaptureCleanup(() => controller?.Dispose(), ref failure);
            failure?.Throw();
        }
    }

    /// <summary>Prevents manual transport/source mutation while the timing engine owns playback.</summary>
    private void VerifyIndependentControl()
    {
        if (_clockBinding is null)
        {
            return;
        }

        throw new InvalidOperationException("Use the associated MediaClock.Controller while timing drives media playback.");
    }

    /// <summary>Validates immutable gains before committing desired audio settings.</summary>
    /// <param name="mix">The gain/balance/mute settings.</param>
    private void SetMix(MediaMix mix)
    {
        mix.Validate();
        _mix = mix;
        _controller?.SetMix(mix);
        WritePostscript();
    }

    /// <summary>Copies settings without transferring native handles or controller callbacks.</summary>
    /// <param name="source">The closed source player.</param>
    private void CopySettings(MediaPlayer source)
    {
        _mix = source._mix;
        _speedRatio = source._speedRatio;
        _scrubbing = source._scrubbing;
        _desired = source._desired;
    }
}
