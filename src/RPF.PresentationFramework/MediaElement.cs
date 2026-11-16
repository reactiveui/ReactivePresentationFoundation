// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;
using RPF.Presentation;
using WpfMediaPlayer = System.Windows.Media.MediaPlayer;

namespace System.Windows.Controls;

/// <summary>Displays provider-backed desktop media with presentation-lifetime transport policies.</summary>
public class MediaElement : FrameworkElement, IUriContext
{
    /// <summary>Identifies the Volume property.</summary>
    public static readonly DependencyProperty VolumeProperty = DependencyProperty.Register(
        nameof(Volume),
        typeof(double),
        typeof(MediaElement),
        new(0.5D),
        static value => value is double number && double.IsFinite(number) && number >= 0 && number <= 1);

    /// <summary>Identifies the Balance property.</summary>
    public static readonly DependencyProperty BalanceProperty = DependencyProperty.Register(
        nameof(Balance),
        typeof(double),
        typeof(MediaElement),
        new(0D),
        static value => value is double number && double.IsFinite(number) && number >= -1 && number <= 1);

    /// <summary>Identifies the IsMuted property.</summary>
    public static readonly DependencyProperty IsMutedProperty = DependencyProperty.Register(nameof(IsMuted), typeof(bool), typeof(MediaElement), new(false));

    /// <summary>Identifies the ScrubbingEnabled property.</summary>
    public static readonly DependencyProperty ScrubbingEnabledProperty = DependencyProperty.Register(nameof(ScrubbingEnabled), typeof(bool), typeof(MediaElement), new(false));

    /// <summary>Identifies the Source property.</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(nameof(Source), typeof(Uri), typeof(MediaElement), new(null));

    /// <summary>Identifies the LoadedBehavior property.</summary>
    public static readonly DependencyProperty LoadedBehaviorProperty = DependencyProperty.Register(
        nameof(LoadedBehavior),
        typeof(MediaState),
        typeof(MediaElement),
        new(MediaState.Play),
        static value => value is MediaState state && Enum.IsDefined(state));

    /// <summary>Identifies the UnloadedBehavior property.</summary>
    public static readonly DependencyProperty UnloadedBehaviorProperty = DependencyProperty.Register(
        nameof(UnloadedBehavior),
        typeof(MediaState),
        typeof(MediaElement),
        new(MediaState.Close),
        static value => value is MediaState state && Enum.IsDefined(state));

    /// <summary>Identifies the Stretch property.</summary>
    public static readonly DependencyProperty StretchProperty = DependencyProperty.Register(
        nameof(Stretch),
        typeof(Stretch),
        typeof(MediaElement),
        new(Stretch.Uniform),
        static value => value is Stretch stretch && Enum.IsDefined(stretch));

    /// <summary>Identifies the StretchDirection property.</summary>
    public static readonly DependencyProperty StretchDirectionProperty = DependencyProperty.Register(
        nameof(StretchDirection),
        typeof(StretchDirection),
        typeof(MediaElement),
        new(StretchDirection.Both),
        static value => value is StretchDirection direction && Enum.IsDefined(direction));

    /// <summary>Identifies the bubbling BufferingStarted event.</summary>
    public static readonly RoutedEvent BufferingStartedEvent = EventManager.RegisterRoutedEvent(
        nameof(BufferingStarted),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(MediaElement));

    /// <summary>Identifies the bubbling BufferingEnded event.</summary>
    public static readonly RoutedEvent BufferingEndedEvent = EventManager.RegisterRoutedEvent(
        nameof(BufferingEnded),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(MediaElement));

    /// <summary>Identifies the bubbling MediaOpened event.</summary>
    public static readonly RoutedEvent MediaOpenedEvent = EventManager.RegisterRoutedEvent(
        nameof(MediaOpened),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(MediaElement));

    /// <summary>Identifies the bubbling MediaEnded event.</summary>
    public static readonly RoutedEvent MediaEndedEvent = EventManager.RegisterRoutedEvent(
        nameof(MediaEnded),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(MediaElement));

    /// <summary>Identifies the bubbling MediaFailed event.</summary>
    public static readonly RoutedEvent MediaFailedEvent = EventManager.RegisterRoutedEvent(
        nameof(MediaFailed),
        RoutingStrategy.Bubble,
        typeof(EventHandler<ExceptionRoutedEventArgs>),
        typeof(MediaElement));

    /// <summary>Identifies the bubbling ScriptCommand event.</summary>
    public static readonly RoutedEvent ScriptCommandEvent = EventManager.RegisterRoutedEvent(
        nameof(ScriptCommand),
        RoutingStrategy.Bubble,
        typeof(EventHandler<MediaScriptCommandRoutedEventArgs>),
        typeof(MediaElement));

    /// <summary>The number of equal margins around a centered video rectangle.</summary>
    private const int CenteringDivisor = 2;

    /// <summary>The independently owned media player whose weak controller forwards native events.</summary>
    private readonly WpfMediaPlayer _player = new();

    /// <summary>The absolute content base for relative source resolution.</summary>
    private Uri? _baseUri;

    /// <summary>The current revision of source, lifecycle policy and manual transport application.</summary>
    private ulong _policyRevision;

    /// <summary>The desired transport while both lifecycle policies permit manual control.</summary>
    private MediaState _manualTransport = MediaState.Pause;

    /// <summary>Tracks successful private-player event forwarding setup after construction.</summary>
    private bool _playerEventsAttached;

    /// <summary>Initializes a new instance of the <see cref="MediaElement"/> class.</summary>
    public MediaElement()
    {
        AddHandler(LoadedEvent, new RoutedEventHandler(OnPresentationChanged));
        AddHandler(UnloadedEvent, new RoutedEventHandler(OnPresentationChanged));
    }

    /// <summary>Occurs when BufferingStarted is reported.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2304",
        Justification = "The public WPF API inventory declares RoutedEventHandler for MediaElement.BufferingStarted.")]
    public event RoutedEventHandler BufferingStarted
    {
        add => AddHandler(BufferingStartedEvent, value);
        remove => RemoveHandler(BufferingStartedEvent, value);
    }

    /// <summary>Occurs when BufferingEnded is reported.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2304",
        Justification = "The public WPF API inventory declares RoutedEventHandler for MediaElement.BufferingEnded.")]
    public event RoutedEventHandler BufferingEnded
    {
        add => AddHandler(BufferingEndedEvent, value);
        remove => RemoveHandler(BufferingEndedEvent, value);
    }

    /// <summary>Occurs when MediaOpened is reported.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2304",
        Justification = "The public WPF API inventory declares RoutedEventHandler for MediaElement.MediaOpened.")]
    public event RoutedEventHandler MediaOpened
    {
        add => AddHandler(MediaOpenedEvent, value);
        remove => RemoveHandler(MediaOpenedEvent, value);
    }

    /// <summary>Occurs when MediaEnded is reported.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2304",
        Justification = "The public WPF API inventory declares RoutedEventHandler for MediaElement.MediaEnded.")]
    public event RoutedEventHandler MediaEnded
    {
        add => AddHandler(MediaEndedEvent, value);
        remove => RemoveHandler(MediaEndedEvent, value);
    }

    /// <summary>Occurs when MediaFailed is reported.</summary>
    public event EventHandler<ExceptionRoutedEventArgs> MediaFailed
    {
        add => AddHandler(MediaFailedEvent, value);
        remove => RemoveHandler(MediaFailedEvent, value);
    }

    /// <summary>Occurs when ScriptCommand is reported.</summary>
    public event EventHandler<MediaScriptCommandRoutedEventArgs> ScriptCommand
    {
        add => AddHandler(ScriptCommandEvent, value);
        remove => RemoveHandler(ScriptCommandEvent, value);
    }

    /// <summary>Gets or sets Volume.</summary>
    public double Volume
    {
        get => (double)GetValue(VolumeProperty)!;
        set => SetValue(VolumeProperty, value);
    }

    /// <summary>Gets or sets Balance.</summary>
    public double Balance
    {
        get => (double)GetValue(BalanceProperty)!;
        set => SetValue(BalanceProperty, value);
    }

    /// <summary>Gets or sets IsMuted.</summary>
    public bool IsMuted
    {
        get => (bool)GetValue(IsMutedProperty)!;
        set => SetValue(IsMutedProperty, value);
    }

    /// <summary>Gets or sets ScrubbingEnabled.</summary>
    public bool ScrubbingEnabled
    {
        get => (bool)GetValue(ScrubbingEnabledProperty)!;
        set => SetValue(ScrubbingEnabledProperty, value);
    }

    /// <summary>Gets or sets Source.</summary>
    public Uri? Source
    {
        get => (Uri?)GetValue(SourceProperty);
        set
        {
            VerifyAccess();
            VerifyClockNotSet();
            SetValue(SourceProperty, value);
        }
    }

    /// <summary>Gets or sets LoadedBehavior.</summary>
    public MediaState LoadedBehavior
    {
        get => (MediaState)GetValue(LoadedBehaviorProperty)!;
        set => SetValue(LoadedBehaviorProperty, value);
    }

    /// <summary>Gets or sets UnloadedBehavior.</summary>
    public MediaState UnloadedBehavior
    {
        get => (MediaState)GetValue(UnloadedBehaviorProperty)!;
        set => SetValue(UnloadedBehaviorProperty, value);
    }

    /// <summary>Gets or sets Stretch.</summary>
    public Stretch Stretch
    {
        get => (Stretch)GetValue(StretchProperty)!;
        set => SetValue(StretchProperty, value);
    }

    /// <summary>Gets or sets StretchDirection.</summary>
    public StretchDirection StretchDirection
    {
        get => (StretchDirection)GetValue(StretchDirectionProperty)!;
        set => SetValue(StretchDirectionProperty, value);
    }

    /// <summary>Gets or sets the genuine forward clock that supplies source and timing authority.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public MediaClock? Clock
    {
        get
        {
            VerifyAccess();
            return _player.Clock;
        }

        set
        {
            VerifyAccess();
            _policyRevision = unchecked(_policyRevision + 1);
            var revision = _policyRevision;
            EnsurePlayerEvents();
            _player.Clock = value;
            if (value is not null || _player.Clock is not null || revision != _policyRevision)
            {
                return;
            }

            ApplyPolicy();
        }
    }

    /// <summary>Gets or sets provider-acknowledged presentation time through seek requests after opening.</summary>
    public TimeSpan Position
    {
        get
        {
            VerifyAccess();
            return _player.Position;
        }

        set
        {
            VerifyAccess();
            _player.Position = value;
        }
    }

    /// <summary>Gets or sets playback rate; negative element rates normalize to zero.</summary>
    public double SpeedRatio
    {
        get
        {
            VerifyAccess();
            return _player.SpeedRatio;
        }

        set
        {
            VerifyAccess();
            _player.SpeedRatio = value < 0 ? 0 : value;
        }
    }

    /// <summary>Gets whether the source supports pausing.</summary>
    public bool CanPause
    {
        get
        {
            VerifyAccess();
            return _player.CanPause;
        }
    }

    /// <summary>Gets whether a usable audio stream was selected.</summary>
    public bool HasAudio
    {
        get
        {
            VerifyAccess();
            return _player.HasAudio;
        }
    }

    /// <summary>Gets whether a usable video stream was selected.</summary>
    public bool HasVideo
    {
        get
        {
            VerifyAccess();
            return _player.HasVideo;
        }
    }

    /// <summary>Gets whether playback is buffering.</summary>
    public bool IsBuffering
    {
        get
        {
            VerifyAccess();
            return _player.IsBuffering;
        }
    }

    /// <summary>Gets known playable-horizon progress.</summary>
    public double BufferingProgress
    {
        get
        {
            VerifyAccess();
            return _player.BufferingProgress;
        }
    }

    /// <summary>Gets known byte download progress.</summary>
    public double DownloadProgress
    {
        get
        {
            VerifyAccess();
            return _player.DownloadProgress;
        }
    }

    /// <summary>Gets natural duration independently of rate.</summary>
    public Duration NaturalDuration
    {
        get
        {
            VerifyAccess();
            return _player.NaturalDuration;
        }
    }

    /// <summary>Gets natural video width, or zero for audio-only content.</summary>
    public int NaturalVideoWidth
    {
        get
        {
            VerifyAccess();
            return _player.NaturalVideoWidth;
        }
    }

    /// <summary>Gets natural video height, or zero for audio-only content.</summary>
    public int NaturalVideoHeight
    {
        get
        {
            VerifyAccess();
            return _player.NaturalVideoHeight;
        }
    }

    /// <inheritdoc/>
    Uri? IUriContext.BaseUri
    {
        get
        {
            VerifyAccess();
            return _baseUri;
        }

        set
        {
            VerifyAccess();
            if (value?.IsAbsoluteUri == false)
            {
                throw new ArgumentException("BaseUri must be absolute.", nameof(value));
            }

            _baseUri = value;
            if (Source is not { IsAbsoluteUri: false })
            {
                return;
            }

            ApplyPolicy();
        }
    }

    /// <summary>Requests playback when LoadedBehavior permits manual control.</summary>
    public void Play() => ApplyInteractive(MediaState.Play);

    /// <summary>Requests pause when LoadedBehavior permits manual control.</summary>
    public void Pause() => ApplyInteractive(MediaState.Pause);

    /// <summary>Requests stop when LoadedBehavior permits manual control.</summary>
    public void Stop() => ApplyInteractive(MediaState.Stop);

    /// <summary>Closes the current session when LoadedBehavior permits manual control.</summary>
    public void Close() => ApplyInteractive(MediaState.Close);

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize) => MediaGeometry.Scale(new(NaturalVideoWidth, NaturalVideoHeight), availableSize, Stretch, StretchDirection);

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize) => finalSize;

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        if (!HasVideo)
        {
            return;
        }

        var available = new Size(ActualWidth, ActualHeight);
        var scaled = MediaGeometry.Scale(new(NaturalVideoWidth, NaturalVideoHeight), available, Stretch, StretchDirection);
        if (scaled.Width <= 0 || scaled.Height <= 0)
        {
            return;
        }

        drawingContext.PushClip(new Rect(0, 0, available.Width, available.Height));
        drawingContext.DrawVideo(_player, new((available.Width - scaled.Width) / CenteringDivisor, (available.Height - scaled.Height) / CenteringDivisor, scaled.Width, scaled.Height));
        drawingContext.Pop();
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == SourceProperty)
        {
            VerifyClockNotSet();
        }

        base.OnPropertyChanged(e);
        if (IsAudioMixProperty(e.Property))
        {
            _player.Volume = Volume;
            _player.Balance = Balance;
            _player.IsMuted = IsMuted;
        }
        else if (e.Property == ScrubbingEnabledProperty)
        {
            _player.ScrubbingEnabled = ScrubbingEnabled;
        }
        else if (e.Property == SourceProperty || e.Property == LoadedBehaviorProperty || e.Property == UnloadedBehaviorProperty)
        {
            ApplyPolicy();
            InvalidateMeasure();
        }
        else if (e.Property == StretchProperty || e.Property == StretchDirectionProperty)
        {
            InvalidateMeasure();
        }

        InvalidateVisual();
    }

    /// <summary>Identifies the three properties forwarded together as the current audio mix.</summary>
    /// <param name="property">The actual changed dependency property.</param>
    /// <returns>Whether the committed audio mix must be forwarded.</returns>
    private static bool IsAudioMixProperty(DependencyProperty property) =>
        property == VolumeProperty || property == BalanceProperty || property == IsMutedProperty;

    /// <summary>Applies the policy selected by the already committed presentation-lifetime state.</summary>
    /// <param name="sender">The lifecycle event source.</param>
    /// <param name="args">The lifecycle event data.</param>
    private void OnPresentationChanged(object sender, RoutedEventArgs args) => ApplyPolicy();

    /// <summary>Refreshes natural layout and publishes committed open metadata.</summary>
    private void OnMediaOpened()
    {
        InvalidateMeasure();
        InvalidateVisual();
        Publish(MediaOpenedEvent);
    }

    /// <summary>Raises a bubbling lifecycle event with this element as its source.</summary>
    /// <param name="identity">The lifecycle event identity.</param>
    private void Publish(RoutedEvent identity) => RaiseEvent(new(identity) { Source = this });

    /// <summary>Selects the loaded or unloaded policy, retaining manual transport when requested.</summary>
    private void ApplyPolicy()
    {
        _policyRevision = unchecked(_policyRevision + 1);
        if (_player.Clock is not null)
        {
            return;
        }

        var policy = IsLoaded ? LoadedBehavior : UnloadedBehavior;
        ApplyTransport(policy == MediaState.Manual ? _manualTransport : policy);
    }

    /// <summary>Applies interactive transport only while both applicable policies permit manual control.</summary>
    /// <param name="transport">The requested independent transport.</param>
    private void ApplyInteractive(MediaState transport)
    {
        VerifyAccess();
        if (_player.Clock is not null)
        {
            if (transport != MediaState.Close)
            {
                throw new InvalidOperationException("Use the associated MediaClock.Controller while timing drives media playback.");
            }

            _policyRevision = unchecked(_policyRevision + 1);
            _manualTransport = MediaState.Close;
            _player.Close();
            return;
        }

        if (LoadedBehavior != MediaState.Manual || (!IsLoaded && UnloadedBehavior != MediaState.Manual))
        {
            return;
        }

        _manualTransport = transport;
        ApplyTransport(transport);
    }

    /// <summary>Resolves and replaces media ownership before requesting independent transport.</summary>
    /// <param name="transport">The effective lifecycle or manual policy.</param>
    private void ApplyTransport(MediaState transport)
    {
        _policyRevision = unchecked(_policyRevision + 1);
        var revision = _policyRevision;
        EnsurePlayerEvents();
        var source = Source;
        if (transport == MediaState.Close || source is null)
        {
            _player.Close();
            return;
        }

        Uri uri;
        try
        {
            uri = ResolveSource(source);
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or UriFormatException)
        {
            _player.Close();
            if (revision != _policyRevision)
            {
                return;
            }

            RaiseEvent(new ExceptionRoutedEventArgs(MediaFailedEvent, error) { Source = this });
            return;
        }

        if (_player.Source != uri)
        {
            // Desired transport precedes open, including first-frame paused preroll.
            RequestTransport(transport);
            if (revision != _policyRevision)
            {
                return;
            }

            _player.Open(uri);
        }
        else
        {
            RequestTransport(transport);
        }
    }

    /// <summary>Forwards playable independent policies without manufacturing lifecycle events.</summary>
    /// <param name="transport">The effective independent transport.</param>
    private void RequestTransport(MediaState transport)
    {
        if (transport == MediaState.Play)
        {
            _player.Play();
        }
        else if (transport == MediaState.Pause)
        {
            _player.Pause();
        }
        else if (transport == MediaState.Stop)
        {
            _player.Stop();
        }
    }

    /// <summary>Attaches weak private-player forwarding once, before any provider can publish source events.</summary>
    private void EnsurePlayerEvents()
    {
        if (_playerEventsAttached)
        {
            return;
        }

        var weak = new WeakReference<MediaElement>(this);
        AttachLifecycleEvents(weak);
        AttachContentEvents(weak);
        _playerEventsAttached = true;
    }

    /// <summary>Forwards opened, ended, and buffering lifecycle events through a weak element target.</summary>
    /// <param name="weak">The element target created after construction.</param>
    private void AttachLifecycleEvents(WeakReference<MediaElement> weak)
    {
        _player.MediaOpened += (_, _) =>
        {
            if (!weak.TryGetTarget(out var element))
            {
                return;
            }

            element.OnMediaOpened();
        };
        _player.MediaEnded += (_, _) =>
        {
            if (!weak.TryGetTarget(out var element))
            {
                return;
            }

            element.Publish(MediaEndedEvent);
        };
        _player.BufferingStarted += (_, _) =>
        {
            if (!weak.TryGetTarget(out var element))
            {
                return;
            }

            element.Publish(BufferingStartedEvent);
        };
        _player.BufferingEnded += (_, _) =>
        {
            if (!weak.TryGetTarget(out var element))
            {
                return;
            }

            element.Publish(BufferingEndedEvent);
        };
    }

    /// <summary>Forwards provider payloads and visual invalidation through the same weak element target.</summary>
    /// <param name="weak">The element target created after construction.</param>
    private void AttachContentEvents(WeakReference<MediaElement> weak)
    {
        _player.MediaFailed += (_, error) =>
        {
            if (!weak.TryGetTarget(out var element))
            {
                return;
            }

            element.RaiseEvent(new ExceptionRoutedEventArgs(MediaFailedEvent, error.ErrorException) { Source = element });
        };
        _player.ScriptCommand += (_, command) =>
        {
            if (!weak.TryGetTarget(out var element))
            {
                return;
            }

            element.RaiseEvent(new MediaScriptCommandRoutedEventArgs(ScriptCommandEvent, command.ParameterType, command.ParameterValue) { Source = element });
        };
        _player.Changed += (_, _) =>
        {
            if (!weak.TryGetTarget(out var element))
            {
                return;
            }

            element.InvalidateVisual();
        };
    }

    /// <summary>Rejects manual source mutation while the genuine timeline owns source selection.</summary>
    private void VerifyClockNotSet()
    {
        if (_player.Clock is null)
        {
            return;
        }

        throw new InvalidOperationException("Source can be set only while MediaElement.Clock is null.");
    }

    /// <summary>Resolves relative source identity against this element's immutable absolute content base.</summary>
    /// <param name="source">The source requested by the element.</param>
    /// <returns>The absolute provider source URI.</returns>
    private Uri ResolveSource(Uri source)
    {
        if (source.IsAbsoluteUri)
        {
            return source;
        }

        var baseUri = _baseUri ?? throw new InvalidOperationException("Relative media Source requires an absolute IUriContext.BaseUri.");
        return new(baseUri, source);
    }
}
