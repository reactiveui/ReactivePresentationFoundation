// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Media.Rust;
using RPF.Platform.Rust;
using RPF.Presentation;
using RPF.Viewport.Rust;
using System.Runtime.ExceptionServices;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace SdkNativeDesktopFixture;

/// <summary>Records actual generated startup, native readiness and post-entry-point SDK-owned teardown.</summary>
internal sealed class NativeObservation
{
    /// <summary>The bounded real native/capture deadline.</summary>
    private const int DeadlineMilliseconds = 30_000;

    /// <summary>The actual application admitted by the generated construction factory.</summary>
    private readonly App _application;

    /// <summary>The actual root window whose owned scene window also requires mandatory release.</summary>
    private readonly Window _owner = new() { Title = "RPF generated SDK native owner", Width = 340, Height = 110, Background = Brushes.White };

    /// <summary>The genuine shared lab controls and independently authored small scene.</summary>
    private readonly NativeScene _scene = new();

    /// <summary>The real owner dispatcher used by the generated SDK.</summary>
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;

    /// <summary>The bounded owner-thread readiness/capture poll timer for ordinary Run.</summary>
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(10) };

    /// <summary>The exact caller-supplied configuration.</summary>
    private readonly JsonNode _input;

    /// <summary>The reserved fresh receipt directory.</summary>
    private readonly string _directory;

    /// <summary>The unique external capture acknowledgment name.</summary>
    private readonly string _acknowledgment = "ack-" + Guid.NewGuid().ToString("N");

    /// <summary>The actual local media file input.</summary>
    private readonly string _mediaPath;

    /// <summary>The exact media bytes captured before genuine decoder admission.</summary>
    private readonly string _mediaInputHash;

    /// <summary>The actual source input snapshot before presentation.</summary>
    private readonly SortedDictionary<string, string> _sources;

    /// <summary>The genuine SDK-owned native media provider.</summary>
    private readonly RustMediaProvider _media;

    /// <summary>The genuine SDK-owned native viewport provider.</summary>
    private readonly RustViewportProvider _viewport;

    /// <summary>The forwarding retention wrapper around the original native host factory.</summary>
    private readonly RetainingFactory _factory;

    /// <summary>The creating owner thread.</summary>
    private readonly int _ownerThread = Environment.CurrentManagedThreadId;

    /// <summary>The independently observed event transcript.</summary>
    private readonly JsonArray _events = [];

    /// <summary>The genuine constructor/current observation.</summary>
    private readonly bool _currentDuringConstructor;

    /// <summary>The marker absence before actual compiled App initialization.</summary>
    private readonly bool _markupAbsentDuringConstructor;

    /// <summary>The exact original public failure that the generated SDK must preserve.</summary>
    private readonly InvalidOperationException _expected = new("actual SDK native fixture expected original failure");

    /// <summary>The deadline for current readiness or acknowledgment.</summary>
    private long _deadline;

    /// <summary>The actual observed initial animated angle.</summary>
    private double _initialAngle;

    /// <summary>The real MediaElement opening count.</summary>
    private int _elementOpened;

    /// <summary>The independent real player opening count.</summary>
    private int _playerOpened;

    /// <summary>The independent real MediaElement close/unload count.</summary>
    private int _elementUnloaded;

    /// <summary>The actual window closure event count.</summary>
    private int _closed;

    /// <summary>The first genuine asynchronous media failure.</summary>
    private ExceptionDispatchInfo? _mediaFailure;

    /// <summary>The immutable values written before any close/fallback cleanup.</summary>
    private JsonObject? _ready;

    /// <summary>The immutable owner-thread state at genuine dispatcher retirement.</summary>
    private JsonObject? _cleanup;

    /// <summary>Initializes a new instance of the <see cref="NativeObservation"/> class.</summary>
    /// <param name="application">The actual generated factory's current application.</param>
    internal NativeObservation(App application)
    {
        _application = application;
        _currentDuringConstructor = ReferenceEquals(Application.Current, application);
        _markupAbsentDuringConstructor = !application.Resources.ContainsKey("GeneratedStartupMarker");
        var inputPath = Environment.GetEnvironmentVariable("RPF_SDK_NATIVE_FIXTURE_INPUT") ?? throw new InvalidOperationException("Supply the explicit fixture input JSON through the observer.");
        _input = JsonNode.Parse(File.ReadAllBytes(inputPath)) ?? throw new InvalidOperationException("Fixture input JSON is empty.");
        Mode = _input["mode"]!.GetValue<string>();
        Require(Mode is "render" or "constructor-throw" or "close-throw", "Unsupported native generated fixture mode.");
        _directory = Path.GetFullPath(_input["output"]!.GetValue<string>());
        Require(!Directory.Exists(_directory), "Fixture receipt directory must be fresh.");
        using (var reservation = new FileStream(_directory + ".reservation", FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            _ = Directory.CreateDirectory(_directory);
        }

        _mediaPath = Path.GetFullPath(_input["media"]!.GetValue<string>());
        _mediaInputHash = Evidence.HashFile(_mediaPath);
        _sources = Evidence.Sources(_input);
        _media = RPF.Media.MediaServices.Provider as RustMediaProvider ?? throw new InvalidOperationException("Actual generated bootstrap did not install the genuine Rust media provider.");
        _viewport = ViewportServices.Provider as RustViewportProvider ?? throw new InvalidOperationException("Actual generated bootstrap did not install the genuine Rust viewport provider.");
        _factory = new(PresentationRuntime.HostFactory ?? throw new InvalidOperationException("Actual generated bootstrap did not install a native host factory."));
        PresentationRuntime.HostFactory = _factory;
        _dispatcher.ShutdownFinished += OwnerShutdownFinished;
        _timer.Tick += Tick;
        _scene.Window.MediaControl.MediaOpened += (_, _) => { _elementOpened++; Event("element.MediaOpened"); };
        _scene.Window.IndependentPlayer.MediaOpened += (_, _) => { _playerOpened++; Event("player.MediaOpened"); };
        _scene.Window.MediaControl.MediaFailed += (_, args) => { _mediaFailure ??= ExceptionDispatchInfo.Capture(args.ErrorException); Event("element.MediaFailed"); };
        _scene.Window.IndependentPlayer.MediaFailed += (_, args) => { _mediaFailure ??= ExceptionDispatchInfo.Capture(args.ErrorException); Event("player.MediaFailed"); };
        _scene.Window.MediaControl.Unloaded += (_, _) => { _elementUnloaded++; Event("element.Unloaded"); };
        _owner.Closed += (_, _) => { _closed++; Event("owner.Closed"); };
        _scene.Window.Closed += (_, _) => { _closed++; Event("scene.Closed"); };
    }

    /// <summary>Gets the chosen genuine fresh-process scenario.</summary>
    internal string Mode { get; }

    /// <summary>Gets the independently retained exact failure instance.</summary>
    internal Exception ExpectedFailure => _expected;

    /// <summary>Shows genuine native owners and starts real decoding/animation.</summary>
    internal void Show()
    {
        _application.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        _application.MainWindow = _owner;
        _owner.Content = new TextBlock { Text = "Owner thread " + _ownerThread + " · generated SDK construction", FontSize = 16 };
        _owner.Show();
        _scene.Window.Owner = _owner;
        _scene.Window.Show();
        _scene.Window.OpenMedia(_mediaPath);
        _scene.Window.SetPlayback(true);
        _scene.Animate();
        _initialAngle = _scene.Rotation.Angle;
        _deadline = Environment.TickCount64 + DeadlineMilliseconds;
        Event("actual native owners shown during derived constructor");
    }

    /// <summary>Polls through actual Application.Run after compiled initialization.</summary>
    internal void StartTimer() => _timer.Start();

    /// <summary>Services actual native hosts while derived construction is still active, then returns only after capture acknowledgment.</summary>
    internal void WaitInsideConstructor()
    {
        while (!Poll())
        {
            _dispatcher.Pump();
            foreach (var item in _factory.Hosts)
            {
                Require(item.Host.IsOpen, "Native host closed before constructor capture completed.");
                item.Host.Pump();
            }

            Thread.Sleep(5);
        }

        Event("acknowledged original constructor failure about to throw");
    }

    /// <summary>Finalizes actual post-generated-entry-point observations; no application/provider cleanup is substituted here.</summary>
    /// <param name="observed">The actual original error escaping the generated entry point, or null.</param>
    /// <returns>Whether independent original-error/native/SDK cleanup requirements actually hold.</returns>
    internal bool Complete(Exception? observed)
    {
        var stable = Evidence.Same(_sources, Evidence.Sources(_input)) && Evidence.HashFile(_mediaPath) == _mediaInputHash;
        var originalFailure = ReferenceEquals(observed, _expected);
        var expectedExit = Mode == "render" ? observed is null && AppDomain.CurrentDomain.GetData("RPF.SDK.NativeFixture.EntryPointExitCode") is 0 : originalFailure;
        var passed = expectedExit && stable && _ready is not null && File.Exists(Path.Combine(_directory, _acknowledgment)) &&
            Environment.CurrentManagedThreadId == _ownerThread && _currentDuringConstructor && _markupAbsentDuringConstructor &&
            _cleanup is not null && _cleanup["ownerCleanupPassed"]!.GetValue<bool>() && _elementUnloaded == 1 &&
            _media.ActiveNativeClientThreads == 0 && _viewport.ActiveNativeClientThreads == 0 &&
            RPF.Media.MediaServices.Provider is null && ViewportServices.Provider is null;
        var report = new JsonObject
        {
            ["status"] = passed ? "passed" : "failed",
            ["mode"] = Mode,
            ["observedUtc"] = TimeProvider.System.GetUtcNow().ToString("O", System.Globalization.CultureInfo.InvariantCulture),
            ["ownerThread"] = _ownerThread,
            ["reportThread"] = Environment.CurrentManagedThreadId,
            ["currentObservedDuringDerivedConstructor"] = _currentDuringConstructor,
            ["generatedMarkupAbsentDuringConstructor"] = _markupAbsentDuringConstructor,
            ["generatedEntryPointReturnedCode"] = AppDomain.CurrentDomain.GetData("RPF.SDK.NativeFixture.EntryPointExitCode") is int code ? code : -1,
            ["originalExpectedFailureEscapedGeneratedEntryPoint"] = originalFailure,
            ["actualEscapedError"] = observed?.ToString(),
            ["readyBeforeCleanup"] = _ready?.DeepClone(),
            ["ownerCleanup"] = _cleanup?.DeepClone(),
            ["events"] = _events.DeepClone(),
            ["mediaActorsAfterActualSdkReturn"] = _media.ActiveNativeClientThreads,
            ["viewportActorsAfterActualSdkReturn"] = _viewport.ActiveNativeClientThreads,
            ["viewportStatisticsAfterActualSdkReturn"] = Evidence.Statistics(_viewport.Statistics),
            ["mediaProviderDeregistered"] = RPF.Media.MediaServices.Provider is null,
            ["viewportProviderDeregistered"] = ViewportServices.Provider is null,
            ["sourcesStable"] = stable,
            ["sources"] = Evidence.SourceJson(_sources),
            ["compilerAssembly"] = Evidence.CompilerIdentity(),
            ["modules"] = Evidence.Modules(),
            ["deployedNativeFiles"] = Evidence.NativeFiles(typeof(App).Assembly.Location),
            ["mediaInputSha256"] = _mediaInputHash,
            ["externalCaptureAcknowledgment"] = _acknowledgment,
            ["screenshotVerificationClaimed"] = false,
            ["scope"] = "Actual generated SDK entry point, RustWpfWindow hosts, native provider decoding/rendering and owner cleanup. Native counters are sampled; zero managed actor threads does not certify all decoder/audio worker retirement. No native rebuild, hardware/FPS/MSRV/WPF/platform parity claim.",
        };
        Evidence.Write(Path.Combine(_directory, "report.json"), report);
        _scene.Window.IndependentPlayer.Changed -= ThrowDuringClose;
        AppDomain.CurrentDomain.SetData("RPF.SDK.NativeFixture.Finalize", null);
        return passed;
    }

    /// <summary>Checks genuine actual readiness and a bounded external capture acknowledgment.</summary>
    /// <returns>Whether an acknowledged actual frame has been observed.</returns>
    private bool Poll()
    {
        Require(Environment.CurrentManagedThreadId == _ownerThread && Environment.TickCount64 < _deadline, "Owner-thread native readiness/capture timed out or moved thread.");
        _mediaFailure?.Throw();
        if (_ready is null)
        {
            if (_elementOpened == 0 || _playerOpened == 0 || !_scene.Window.MediaControl.HasVideo || _scene.Window.MediaControl.Position <= TimeSpan.Zero ||
                _viewport.Statistics.RenderedFrames == 0 || _scene.Rotation.Angle == _initialAngle)
            {
                return false;
            }

            _scene.Window.UpdateLayout();
            var bridge = (Viewport3DVisual)VisualTreeHelper.GetChild(_scene.Window.SceneViewport, 0);
            using var drawing = new DrawingContext();
            bridge.RenderDrawing(drawing);
            Require(drawing.Commands.Count == 1 && drawing.Commands[0] is ViewportDrawCommand, "Real arranged viewport has no genuine retained scene command.");
            var source = ((ViewportDrawCommand)drawing.Commands[0]).Source;
            var snapshot = source.Prepare(1, 1) ?? throw new InvalidOperationException("Genuine arranged quad scene has no prepared snapshot.");
            Require(snapshot.Instances.Length == 1 && snapshot.Meshes.Length == 1 && snapshot.Meshes.Span[0].Vertices.Length == 4 && snapshot.Meshes.Span[0].Indices.Length == 6,
                "Actual native scene is not the retained four-vertex/two-triangle quad.");
            using var frame = _viewport.AcquireFrame(source, 1, 1);
            if (frame is null || frame.Sequence == 0)
            {
                return false;
            }

            Require(frame.PixelAddress != IntPtr.Zero && frame.PixelWidth > 0 && frame.PixelHeight > 0 && frame.ByteLength >= (long)frame.RowBytes * frame.PixelHeight,
                "Actual native quad frame has invalid readable image metadata.");
            foreach (var item in _factory.Hosts)
            {
                Require(item.Host.IsOpen && item.Host.PresentedFrames > 0, "Genuine native owner/scene host has no actually presented frame.");
            }

            var markupInitialized = _application.Resources.ContainsKey("GeneratedStartupMarker");
            Require(markupInitialized == (Mode != "constructor-throw"), "Actual generated App initialization boundary differs from its scenario.");
            _scene.Status.Text = "Ready: native media " + _scene.Window.MediaControl.NaturalVideoWidth + " x " + _scene.Window.MediaControl.NaturalVideoHeight +
                " | native quad frame " + frame.Sequence + " | owner thread " + _ownerThread;
            foreach (var item in _factory.Hosts)
            {
                item.Host.Pump();
            }

            _ready = new JsonObject
            {
                ["mode"] = Mode, ["title"] = _scene.Window.Title, ["ackName"] = _acknowledgment, ["ownerThread"] = _ownerThread,
                ["generatedMarkupInitialized"] = markupInitialized,
                ["sceneOwnerIsActualRootWindow"] = ReferenceEquals(_scene.Window.Owner, _owner),
                ["mediaElementOpened"] = _elementOpened, ["independentPlayerOpened"] = _playerOpened,
                ["videoWidth"] = _scene.Window.MediaControl.NaturalVideoWidth, ["videoHeight"] = _scene.Window.MediaControl.NaturalVideoHeight,
                ["actualMediaPositionSeconds"] = _scene.Window.MediaControl.Position.TotalSeconds,
                ["actualAnimatedAngle"] = _scene.Rotation.Angle, ["initialAnimatedAngle"] = _initialAngle,
                ["actualPreparedSceneRevision"] = snapshot.SceneRevision, ["actualPreparedCameraRevision"] = snapshot.CameraRevision,
                ["actualQuadVertices"] = snapshot.Meshes.Span[0].Vertices.Length, ["actualQuadIndices"] = snapshot.Meshes.Span[0].Indices.Length,
                ["actualViewportFrameSequence"] = frame.Sequence, ["viewportFrameWidth"] = frame.PixelWidth, ["viewportFrameHeight"] = frame.PixelHeight,
                ["mediaActorsBeforeCleanup"] = _media.ActiveNativeClientThreads, ["viewportActorsBeforeCleanup"] = _viewport.ActiveNativeClientThreads,
                ["nativeViewportStatistics"] = Evidence.Statistics(_viewport.Statistics), ["hosts"] = Hosts(),
            };
            Evidence.Write(Path.Combine(_directory, "ready.json"), _ready);
            _deadline = Environment.TickCount64 + DeadlineMilliseconds;
            Event("actual native media + animated quad frame ready before cleanup");
        }

        return File.Exists(Path.Combine(_directory, _acknowledgment));
    }

    /// <summary>Leaves actual Run only after the external observer has acknowledged the native window capture.</summary>
    /// <param name="sender">The actual timer.</param>
    /// <param name="args">The actual owner-thread tick.</param>
    private void Tick(object? sender, EventArgs args)
    {
        if (!Poll())
        {
            return;
        }

        _timer.Stop();
        Event("acknowledged close requested through actual public APIs");
        if (Mode == "close-throw")
        {
            _scene.Window.IndependentPlayer.Changed += ThrowDuringClose;
            _scene.Window.Close();
            throw new InvalidOperationException("Actual public close did not deliver the expected real Changed failure.");
        }

        _application.Shutdown();
    }

    /// <summary>Injects the exact actual public callback failure during real independent media close.</summary>
    /// <param name="sender">The actual player.</param>
    /// <param name="args">The genuine public change notification.</param>
    private void ThrowDuringClose(object? sender, EventArgs args)
    {
        Event("actual player.Changed throwing during close");
        throw _expected;
    }

    /// <summary>Records owner-affine state at actual generated dispatcher retirement, before its provider join returns.</summary>
    /// <param name="sender">The real owner dispatcher.</param>
    /// <param name="args">The actual shutdown completion notification.</param>
    private void OwnerShutdownFinished(object? sender, EventArgs args)
    {
        _timer.Stop();
        var expectedClosedCallbacks = Mode == "close-throw" ? 1 : 2;
        var passed = Environment.CurrentManagedThreadId == _ownerThread && _dispatcher.HasShutdownFinished && _application.Windows.Count == 0 &&
            _closed == expectedClosedCallbacks && !_owner.IsLoaded && !_scene.Window.IsLoaded && !_scene.Window.MediaControl.IsLoaded &&
            _scene.Window.MediaControl.Source is null && _scene.Window.SceneViewport.Children.Count == 0 && _scene.Window.SceneViewport.Camera is null &&
            _scene.Window.SharedSceneMaterial is null && _factory.Hosts.Count == 2;
        foreach (var item in _factory.Hosts)
        {
            passed &= !item.Host.IsOpen;
        }

        _cleanup = new JsonObject
        {
            ["ownerCleanupPassed"] = passed, ["thread"] = Environment.CurrentManagedThreadId, ["dispatcherShutdownFinished"] = _dispatcher.HasShutdownFinished,
            ["applicationWindows"] = _application.Windows.Count, ["closedCallbacks"] = _closed, ["mediaElementUnloaded"] = _elementUnloaded,
            ["expectedClosedCallbacks"] = expectedClosedCallbacks,
            ["expectedClosedCallbackSkipCause"] = Mode == "close-throw"
                ? "The earlier shared SessionClosed subscriber rethrows the injected player.Changed failure after resource cleanup; ordinary Closed multicast invocation skips the later scene observer. The owner Closed observer still runs."
                : null,
            ["mediaSourceCleared"] = _scene.Window.MediaControl.Source is null, ["viewportChildren"] = _scene.Window.SceneViewport.Children.Count,
            ["viewportCameraCleared"] = _scene.Window.SceneViewport.Camera is null, ["sharedSampleMaterialCleared"] = _scene.Window.SharedSceneMaterial is null,
            ["hosts"] = Hosts(),
        };
        PresentationRuntime.HostFactory = _factory.Inner;
        Event("actual owner dispatcher ShutdownFinished");
    }

    /// <summary>Copies actual native host identities/state/counters into immutable receipt values.</summary>
    /// <returns>The actual original native host observations.</returns>
    private JsonArray Hosts()
    {
        var result = new JsonArray();
        foreach (var item in _factory.Hosts)
        {
            result.Add((JsonNode)new JsonObject { ["title"] = item.Window.Title, ["type"] = item.Host.GetType().AssemblyQualifiedName, ["isOpen"] = item.Host.IsOpen, ["presentedFrames"] = item.Host.PresentedFrames });
        }

        return result;
    }

    /// <summary>Records actual callback ordering/thread values rather than predicted lifecycle fields.</summary>
    /// <param name="name">The actual public callback/boundary.</param>
    private void Event(string name) => _events.Add((JsonNode)new JsonObject { ["event"] = name, ["thread"] = Environment.CurrentManagedThreadId, ["applicationWindows"] = _application.Windows.Count });

    /// <summary>Rejects an unmet real observation without substituting a simulated result.</summary>
    /// <param name="condition">The actual condition.</param>
    /// <param name="message">The concrete failure.</param>
    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    /// <summary>Retains only hosts returned by the actual SDK-created native factory.</summary>
    /// <param name="inner">The actual original host factory.</param>
    private sealed class RetainingFactory(IPresentationHostFactory inner) : IPresentationHostFactory
    {
        /// <summary>Gets the original genuine host factory.</summary>
        internal IPresentationHostFactory Inner => inner;

        /// <summary>Gets the actual native hosts and their genuine owning Window objects.</summary>
        internal List<(Window Window, RustWpfWindow Host)> Hosts { get; } = [];

        /// <inheritdoc/>
        public IWindowHost Create(Window window)
        {
            var host = inner.Create(window) as RustWpfWindow ?? throw new InvalidOperationException("Actual generated SDK factory returned a nonnative host.");
            Hosts.Add((window, host));
            return host;
        }
    }
}
