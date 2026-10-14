// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Plays independent desktop media through the optional registered provider.</summary>
public class MediaPlayer : Animatable
{
    /// <summary>The current mutable source controller, absent for genuinely closed players.</summary>
    private MediaPlaybackController? _controller;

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

    /// <summary>Reports media-embedded commands when supported by a future provider.</summary>
    /// <remarks>The initial local-media provider does not parse script-command tracks.</remarks>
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

    /// <summary>Gets or sets a synchronized media clock.</summary>
    /// <remarks>Independent mode is implemented. Clock-driven audio synchronization is explicitly unsupported.</remarks>
    public MediaClock? Clock
    {
        get
        {
            ReadPreamble();
            return null;
        }
        set
        {
            WritePreamble();
            if (value is null)
            {
                return;
            }

            throw new NotSupportedException("Clock-driven media transport requires an audio presentation-clock binding that is not available in this provider slice.");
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
            return _speedRatio;
        }
        set
        {
            WritePreamble();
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
        var controller = _controller;
        _controller = null;
        controller?.Dispose();
        WritePostscript();
    }

    /// <summary>Retains the current allocation for one synchronous drawing/upload pass.</summary>
    /// <returns>An independent allocation lease, or null while no frame is due.</returns>
    internal IMediaFrameLease? AcquireVideoFrame()
    {
        ReadPreamble();
        return _controller?.AcquireFrame();
    }

    /// <summary>Checks frozen-read and dispatcher access.</summary>
    protected new void ReadPreamble() => base.ReadPreamble();

    /// <summary>Checks mutable dispatcher access.</summary>
    protected new void WritePreamble() => base.WritePreamble();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new MediaPlayer();

    /// <inheritdoc/>
    protected override bool FreezeCore(bool isChecking) => _controller is null && base.FreezeCore(isChecking);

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

    /// <summary>Rejects shallow sharing of mutable native transport during graph cloning.</summary>
    /// <param name="source">The source player whose immutable settings will be copied.</param>
    private static void EnsureClosedClone(Freezable source)
    {
        if (((MediaPlayer)source)._controller is null)
        {
            return;
        }

        throw new NotSupportedException("Cloning an open media session requires verified shared-resource semantics; close the source before cloning this independent-mode player.");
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

            player._opened?.Invoke(player, EventArgs.Empty);
        };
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
        controller.Failed += (_, error) =>
        {
            if (!weak.TryGetTarget(out var player))
            {
                return;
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
        controller.SetMix(_mix);
        controller.SetRate(_speedRatio);
        controller.SetScrubbing(_scrubbing);
        controller.SetTransport(_desired);
        return controller;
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
        _desired = transport;
        _controller?.SetTransport(transport);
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
