// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace DesktopControlLab;

/// <summary>Exercises actual desktop media and three-dimensional control lifetimes.</summary>
public sealed partial class MediaViewportLabWindow : Window
{
    /// <summary>The configured default scene count for this bounded lab.</summary>
    private const int DefaultSceneCount = 48;

    /// <summary>The configured alternate scene count for this bounded lab.</summary>
    private const int AlternateSceneCount = 96;

    /// <summary>The configured maximum scene count for this bounded lab.</summary>
    private const int MaximumSceneCount = 192;

    /// <summary>The configured sample count for this bounded lab.</summary>
    private const int SampleCount = 120;

    /// <summary>The configured metrics interval milliseconds for this bounded lab.</summary>
    private const int MetricsIntervalMilliseconds = 500;

    /// <summary>The configured scenario interval milliseconds for this bounded lab.</summary>
    private const int ScenarioIntervalMilliseconds = 16;

    /// <summary>The configured resource replacement interval for this bounded lab.</summary>
    private const int ResourceReplacementInterval = 12;

    /// <summary>The configured resource replacement cycle for this bounded lab.</summary>
    private const int ResourceReplacementCycle = 24;

    /// <summary>The configured camera update interval for this bounded lab.</summary>
    private const int CameraUpdateInterval = 15;

    /// <summary>The configured layout update interval for this bounded lab.</summary>
    private const int LayoutUpdateInterval = 20;

    /// <summary>The configured rotation period seconds for this bounded lab.</summary>
    private const int RotationPeriodSeconds = 5;

    /// <summary>The configured degrees per step for this bounded lab.</summary>
    private const int DegreesPerStep = 3;

    /// <summary>The configured full rotation degrees for this bounded lab.</summary>
    private const int FullRotationDegrees = 360;

    /// <summary>The configured bytes per kibibyte for this bounded lab.</summary>
    private const int BytesPerKibibyte = 1024;

    /// <summary>The configured bytes per mebibyte for this bounded lab.</summary>
    private const int BytesPerMebibyte = 1048576;

    /// <summary>The configured milliseconds per second for this bounded lab.</summary>
    private const int MillisecondsPerSecond = 1000;

    /// <summary>The actual arranged three-dimensional scene control.</summary>
    private readonly Viewport3D _viewport = new();

    /// <summary>The mutable owner-thread rotation shared by the tower models.</summary>
    private readonly AxisAngleRotation3D _rotation = new(new Vector3D(0, 1, 0), 0);

    /// <summary>The lifecycle-driven media session in the first drawing surface.</summary>
    private readonly MediaElement _element = new()
    {
        LoadedBehavior = MediaState.Manual,
        UnloadedBehavior = MediaState.Close,
        Stretch = Stretch.Uniform,
        ScrubbingEnabled = true,
    };

    /// <summary>The independent media session in the retained drawing surface.</summary>
    private readonly MediaPlayer _player = new() { ScrubbingEnabled = true };

    /// <summary>The editable local media path.</summary>
    private readonly TextBox _source = new() { MinWidth = 180, Text = string.Empty };

    /// <summary>The editable invariant source position in seconds.</summary>
    private readonly TextBox _seek = new() { Width = 64, Text = "0" };

    /// <summary>The independent media event and metadata observations.</summary>
    private readonly TextBlock _mediaStatus = new() { Text = "Enter a local media path to open both surfaces.", TextWrapping = TextWrapping.Wrap };

    /// <summary>The configured scene state, without claiming native rendering.</summary>
    private readonly TextBlock _sceneStatus = new() { TextWrapping = TextWrapping.Wrap };

    /// <summary>The sampled managed allocation, heap and resident observations.</summary>
    private readonly TextBlock _metrics = new() { TextWrapping = TextWrapping.Wrap };

    /// <summary>The bounded command and worker observations.</summary>
    private readonly TextBlock _runStatus = new() { Text = "Ready for a bounded scenario.", TextWrapping = TextWrapping.Wrap };

    /// <summary>The layout owner used to detach and reattach the media element.</summary>
    private readonly Border _elementSlot = new() { Background = Brushes.Black };

    /// <summary>The scene and command columns whose widths can be changed.</summary>
    private readonly Grid _sceneLayout = new();

    /// <summary>The dispatcher timer that samples counters outside rendering.</summary>
    private readonly DispatcherTimer _sampleTimer = new() { Interval = TimeSpan.FromMilliseconds(MetricsIntervalMilliseconds) };

    /// <summary>The dispatcher timer that schedules bounded command samples.</summary>
    private readonly DispatcherTimer _runTimer = new() { Interval = TimeSpan.FromMilliseconds(ScenarioIntervalMilliseconds) };

    /// <summary>The retained process wrapper used for resident memory samples.</summary>
    private readonly Process _process = Process.GetCurrentProcess();

    /// <summary>The independent wall-time clock for the bounded scenario.</summary>
    private readonly Stopwatch _runClock = new();

    /// <summary>The fixed collection of measured mutation/layout durations.</summary>
    private readonly double[] _workMilliseconds = new double[SampleCount];

    /// <summary>The independent retained media drawing surface.</summary>
    private readonly PlayerSurface _playerSurface;

    /// <summary>The owner thread identifier captured when the window is constructed.</summary>
    private readonly int _uiThreadId;

    /// <summary>The frozen cube geometry retained by the current scene.</summary>
    private MeshGeometry3D? _sharedMesh;

    /// <summary>The frozen diffuse/specular material retained by the current scene.</summary>
    private Material? _sharedMaterial;

    /// <summary>The number of configured tower instances.</summary>
    private int _instanceCount;

    /// <summary>The next bounded command sample index.</summary>
    private int _step;

    /// <summary>The count of completed scene-resource replacements.</summary>
    private int _sceneRevision;

    /// <summary>The report generation invalidated when work stops.</summary>
    private int _generation;

    /// <summary>The closed-state flag checked before posting worker reports.</summary>
    private int _closed;

    /// <summary>Releases the sample owner's reference before session cleanup can report an error.</summary>
    private Action<MediaViewportLabWindow>? _releaseOwnership;

    /// <summary>Whether the element has observed MediaOpened for its current source.</summary>
    private bool _elementOpened;

    /// <summary>Whether the independent player has observed MediaOpened.</summary>
    private bool _playerOpened;

    /// <summary>Whether the repeating shared rotation animation is attached.</summary>
    private bool _animationActive;

    /// <summary>Whether the current camera uses orthographic projection.</summary>
    private bool _orthographic;

    /// <summary>The latest common transport request or policy observation.</summary>
    private string _mediaEvent = "No media session";

    /// <summary>The latest element-specific media event observation.</summary>
    private string _elementEvent = "not opened";

    /// <summary>The latest independent-player media event observation.</summary>
    private string _playerEvent = "not opened";

    /// <summary>The current-thread allocation count captured on load.</summary>
    private long _threadAllocatedBaseline;

    /// <summary>The process managed allocation count captured on load.</summary>
    private long _processAllocatedBaseline;

    /// <summary>The current-thread allocations summed over command intervals.</summary>
    private long _scenarioThreadBytes;

    /// <summary>The process managed allocations summed over command intervals.</summary>
    private long _scenarioProcessBytes;

    /// <summary>The generation-zero collection count captured on load.</summary>
    private int _collectionBaseline;

    /// <summary>Whether bounded updates replace shared scene resources.</summary>
    private bool _replaceResources;

    /// <summary>Initializes a new instance of the <see cref="MediaViewportLabWindow"/> class.</summary>
    public MediaViewportLabWindow() : this(null)
    {
    }

    /// <summary>Initializes an owned sample window with an independently attempted ownership release.</summary>
    /// <param name="releaseOwnership">Removes this window from its sample owner's retained references.</param>
    internal MediaViewportLabWindow(Action<MediaViewportLabWindow>? releaseOwnership)
    {
        _releaseOwnership = releaseOwnership;
        Title = "Media and 3D lab";
        Width = 1160;
        Height = 880;
        Background = Brushes.White;
        ConfigureLightSurface();
        _uiThreadId = Environment.CurrentManagedThreadId;
#if RPF_RUST_MEDIA || RPF_RUST_VIEWPORT
        ReadBackendObservation = ReadPortableBackendObservation;
#endif
        _playerSurface = new(_player);
        _elementSlot.Child = _element;
        Content = CreateContents();
        _element.MediaOpened += ElementOpened;
        _element.MediaEnded += ElementEnded;
        _element.MediaFailed += ElementFailed;
        _player.MediaOpened += PlayerOpened;
        _player.MediaEnded += PlayerEnded;
        _player.MediaFailed += PlayerFailed;
        _sampleTimer.Tick += Sample;
        _runTimer.Tick += AdvanceScenario;
        Loaded += SessionLoaded;
        Closed += SessionClosed;
        ReplaceScene(DefaultSceneCount);
        SelectCamera(false);
    }

    /// <summary>Gets the real scene control for arranged-scene probes.</summary>
    public Viewport3D SceneViewport => _viewport;

    /// <summary>Gets the element rendered in the first media surface.</summary>
    public MediaElement MediaControl => _element;

    /// <summary>Gets the independent player rendered in the second media surface.</summary>
    public MediaPlayer IndependentPlayer => _player;

    /// <summary>Gets the genuine shared frozen material retained by the currently configured scene.</summary>
    public Material? SharedSceneMaterial => _sharedMaterial;

    /// <summary>Gets the last bounded scenario observation.</summary>
    public string LastScenarioObservation => _runStatus.Text;

    /// <summary>Gets the last sampled counters.</summary>
    public string LastMetricsObservation => _metrics.Text;

    /// <summary>Gets actual independent opening, failure, end and acknowledged media-position observations.</summary>
    public string LastMediaObservation => _mediaStatus.Text;

    /// <summary>Gets or sets the optional callback for genuine public backend counters or errors.</summary>
    /// <remarks>Called on the owner thread at 500 ms intervals; absent providers leave the field empty.</remarks>
    public Func<string>? ReadBackendObservation { get; set; }

    /// <summary>Formats measured values with invariant culture.</summary>
    /// <param name="text">The measured observation to format with invariant culture.</param>
    /// <returns>The invariant media observation text.</returns>
    private static string Format(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

    /// <summary>Formats the observed source position, duration and natural media metadata.</summary>
    /// <param name="position">The observed media source position.</param>
    /// <param name="duration">The observed natural source duration.</param>
    /// <param name="width">The natural video width reported by the session.</param>
    /// <param name="height">The natural video height reported by the session.</param>
    /// <param name="audio">Whether the session reports an audio stream.</param>
    /// <param name="video">Whether the session reports a video stream.</param>
    /// <returns>The invariant media observation text.</returns>
    private static string Describe(TimeSpan position, Duration duration, int width, int height, bool audio, bool video)
    {
        var durationText = duration.HasTimeSpan
            ? $"{duration.TimeSpan.TotalSeconds.ToString("F2", CultureInfo.InvariantCulture)} s"
            : duration.ToString();
        return Format($"{position.TotalSeconds:F2} s / {durationText}; {width} × {height}; audio {audio}; video {video}");
    }

    /// <summary>Displays expected command failures without replacing them with success observations.</summary>
    /// <param name="action">The owner-thread command whose expected failures are displayed.</param>
    private void Guarded(Action action)
    {
        try
        {
            action();
        }
        catch (Exception error) when (error is InvalidOperationException or ArgumentException or NotSupportedException or IOException)
        {
            _runStatus.Text = $"{error.GetType().Name}: {error.Message}";
        }
    }

    /// <summary>Captures loaded baselines and starts periodic counter sampling.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The actual event arguments.</param>
    private void SessionLoaded(object sender, RoutedEventArgs args)
    {
        Loaded -= SessionLoaded;
        _threadAllocatedBaseline = GC.GetAllocatedBytesForCurrentThread();
        _processAllocatedBaseline = GC.GetTotalAllocatedBytes(false);
        _collectionBaseline = GC.CollectionCount(0);
        _sampleTimer.Start();
        Sample(null, EventArgs.Empty);
    }

    /// <summary>Samples real counters and each independently opened media session.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The actual event arguments.</param>
    private void Sample(object? sender, EventArgs args)
    {
        SampleCounters();
        AppendBackendObservation();

        var element = _elementOpened
            ? Describe(
                _element.Position,
                _element.NaturalDuration,
                _element.NaturalVideoWidth,
                _element.NaturalVideoHeight,
                _element.HasAudio,
                _element.HasVideo)
            : "awaiting MediaOpened";
        var player = _playerOpened
            ? Describe(
                _player.Position,
                _player.NaturalDuration,
                _player.NaturalVideoWidth,
                _player.NaturalVideoHeight,
                _player.HasAudio,
                _player.HasVideo)
            : "awaiting MediaOpened";
        _mediaStatus.Text = $"{_mediaEvent}\nElement: {_elementEvent} · {element}\nPlayer: {_playerEvent} · {player}";
    }

    /// <summary>Stops work and releases the session-owned handlers, media and scene references.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The actual event arguments.</param>
    private void SessionClosed(object? sender, EventArgs args)
    {
        if (Interlocked.Exchange(ref _closed, 1) != 0)
        {
            return;
        }

        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        var releaseOwnership = _releaseOwnership;
        _releaseOwnership = null;
        AttemptCleanup(() => releaseOwnership?.Invoke(this), ref failure);
        AttemptCleanup(RetireSession, ref failure);
        failure?.Throw();
    }
}
