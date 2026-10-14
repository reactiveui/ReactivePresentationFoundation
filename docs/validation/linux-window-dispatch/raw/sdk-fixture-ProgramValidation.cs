// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Licensed under the MIT license. See the repository LICENSE file.
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using ProgressFeedbackCard;
using RPF.Platform.Rust;
using RPF.Presentation;

namespace SDKConsumer;

/// <summary>Observes actual packaged startup, real external button routes and native presentation without inspecting private control state.</summary>
internal sealed class ProgramValidation
{
    private readonly App _application;
    private readonly ProgressFeedbackView _view;
    private readonly Window _window;
    private readonly ProgressBar _feedback;
    private readonly ProgressBar _determinate;
    private readonly Button _actual;
    private readonly Button _continuous;
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private readonly DispatcherTimer _observerTimer = new() { Interval = TimeSpan.FromMilliseconds(20) };
    private readonly int _owner = Environment.CurrentManagedThreadId;
    private readonly Stopwatch _elapsed = Stopwatch.StartNew();
    private readonly RetainingFactory _factory;
    private readonly JsonArray _events = [];
    private readonly JsonObject _snapshots = [];
    private readonly JsonArray _sourceGuards;
    private readonly string _output;
    private readonly string _ack = "ack-" + Guid.NewGuid().ToString("N");
    private readonly int _deadlineSeconds;
    private long _phaseStart;
    private long _frameStart;
    private int _phase;
    private int _observerTicks;
    private int _actualClicks;
    private int _continuousClicks;
    private int _loaded;
    private int _unloaded;
    private int _closed;
    private bool _shutdownObserved;
    private JsonObject? _cleanup;

    private ProgramValidation(App application, ProgressFeedbackView view, Window window)
    {
        _application = application;
        _view = view;
        _window = window;
        _feedback = view.FindName("Feedback") as ProgressBar ?? throw new InvalidOperationException("Actual generated sample Feedback name is missing.");
        var border = view.Content as Border ?? throw new InvalidOperationException("Actual reusable view root is not its unchanged Border.");
        var panel = border.Child as StackPanel ?? throw new InvalidOperationException("Actual reusable view stack is missing.");
        _determinate = panel.Children.OfType<ProgressBar>().Last();
        var buttons = panel.Children.OfType<StackPanel>().Single();
        _actual = buttons.Children.OfType<Button>().Single(button => Equals(button.Content, "Use actual value"));
        _continuous = buttons.Children.OfType<Button>().Single(button => Equals(button.Content, "Show continuous feedback"));
        var inputPath = Environment.GetEnvironmentVariable("RPF_PROGRESS_SDK_INPUT") ?? throw new InvalidOperationException("Observer must supply RPF_PROGRESS_SDK_INPUT.");
        var input = JsonNode.Parse(File.ReadAllBytes(inputPath))?.AsObject() ?? throw new InvalidOperationException("Validation input must be an object.");
        _sourceGuards = input["sourceGuards"]?.AsArray() ?? throw new InvalidOperationException("Supply explicit source/package/compiler/runtime byte guards.");
        Require(_sourceGuards.Count > 0, "An empty source guard input is rejected.");
        VerifyGuards();
        _output = Path.GetFullPath(input["output"]!.GetValue<string>());
        Require(!Directory.Exists(_output) && !File.Exists(_output), "Validation output must be fresh.");
        _deadlineSeconds = input["deadlineSeconds"]?.GetValue<int>() ?? 120;
        Require(_deadlineSeconds is >= 10 and <= 300, "Deadline must be between 10 and 300 seconds.");
        Directory.CreateDirectory(_output);
        _factory = new(PresentationRuntime.HostFactory ?? throw new InvalidOperationException("Actual packaged bootstrap did not register a host factory."));
        Require(_factory.Inner.GetType().Assembly == typeof(RustWpfWindow).Assembly, "Bootstrap factory does not belong to the actual native platform module.");
        Require(RPF.Media.MediaServices.Provider is null && ViewportServices.Provider is null, "Optional provider adapters must be disabled in this consumer.");
        PresentationRuntime.HostFactory = _factory;
        _view.Loaded += ViewLoaded;
        _view.Unloaded += ViewUnloaded;
        _window.Closed += WindowClosed;
        _actual.Click += ActualClicked;
        _continuous.Click += ContinuousClicked;
        _dispatcher.ShutdownFinished += ShutdownFinished;
        _observerTimer.Tick += Tick;
        _snapshots["constructor"] = Snapshot();
        Require(!_view.IsLoaded && !_application.Resources.ContainsKey("ActualGeneratedProgressStartup"), "Actual generated construction boundary differs.");
        Require(_feedback.IsIndeterminate && _determinate.Value == 75, "Actual unchanged generated view values differ.");
        Event("actual consumer constructor before generated App initialization");
        _observerTimer.Start();
    }

    /// <summary>Installs observation after the unchanged generated view has attached its original button handlers.</summary>
    internal static void Install(App application, ProgressFeedbackView view, Window window)
    {
        var observation = new ProgramValidation(application, view, window);
        AppDomain.CurrentDomain.SetData("RPF.ProgressSdk.Complete", new Func<Exception?, int, bool>(observation.Complete));
    }

    private void ViewLoaded(object? sender, RoutedEventArgs args)
    {
        _loaded++;
        Event("actual reusable view Loaded");
    }

    private void ViewUnloaded(object? sender, RoutedEventArgs args)
    {
        _unloaded++;
        Event("actual reusable view Unloaded");
    }

    private void WindowClosed(object? sender, EventArgs args)
    {
        _closed++;
        Event("actual native Window Closed");
    }

    private void ActualClicked(object sender, RoutedEventArgs args)
    {
        Require(_phase == 1 && ReferenceEquals(sender, _actual), "Actual-value click occurred outside the expected real button phase.");
        _actualClicks++;
        Require(!_feedback.IsIndeterminate && _feedback.Value == 75, "Original real sample handler did not set the public determinate state.");
        _snapshots["afterActualButton"] = Snapshot();
        Event("actual routed Use actual value Click after original sample handler");
        _phaseStart = _elapsed.ElapsedMilliseconds;
        _phase = 2;
    }

    private void ContinuousClicked(object sender, RoutedEventArgs args)
    {
        Require(_phase == 4 && ReferenceEquals(sender, _continuous), "Continuous click occurred outside the expected real button phase.");
        _continuousClicks++;
        Require(_feedback.IsIndeterminate && _feedback.Value == 75, "Original real sample handler did not restore continuous feedback while retaining the actual value.");
        _snapshots["afterContinuousButton"] = Snapshot();
        Event("actual routed Show continuous feedback Click after original sample handler");
        _frameStart = Frames;
        _phaseStart = _elapsed.ElapsedMilliseconds;
        _phase = 5;
    }

    private void Tick(object? sender, EventArgs args)
    {
        VerifyOwner();
        Require(ReferenceEquals(Application.Current, _application), "Actual generated application is not current after activation.");
        _observerTicks++;
        Require(_elapsed.Elapsed.TotalSeconds < _deadlineSeconds, "Actual external-input/capture deadline expired.");
        if (_factory.Host is not { IsOpen: true } || !_view.IsLoaded)
        {
            return;
        }

        Require(_application.Resources.ContainsKey("ActualGeneratedProgressStartup"), "Actual generated App initialization marker is missing.");
        switch (_phase)
        {
            case 0:
                if (_phaseStart == 0)
                {
                    _phaseStart = _elapsed.ElapsedMilliseconds;
                    _frameStart = Frames;
                }

                if (_elapsed.ElapsedMilliseconds - _phaseStart >= 400)
                {
                    Require(_feedback.IsIndeterminate && Frames > _frameStart, "Initial public continuous state or genuine native presentation is missing.");
                    Ready("initial-continuous", "Capture initial-continuous.png, then externally click Use actual value.");
                    _phase = 1;
                }

                break;
            case 2:
                if (_elapsed.ElapsedMilliseconds - _phaseStart >= 200)
                {
                    _frameStart = Frames;
                    _phaseStart = _elapsed.ElapsedMilliseconds;
                    _phase = 3;
                }

                break;
            case 3:
                if (_elapsed.ElapsedMilliseconds - _phaseStart >= 250)
                {
                    Require(!_feedback.IsIndeterminate && _feedback.Value == 75, "Settled actual determinate state changed before external capture.");
                    Ready("determinate", "Capture determinate.png, then externally click Show continuous feedback.");
                    _phase = 4;
                }

                break;
            case 5:
                if (_elapsed.ElapsedMilliseconds - _phaseStart >= 400)
                {
                    Require(_feedback.IsIndeterminate && _feedback.Value == 75 && Frames > _frameStart, "Restored public continuous state or genuine native presentation is missing.");
                    Ready("resumed-continuous", "Capture resumed-continuous.png, then create the exact acknowledgment file to request public Window.Close.");
                    _phase = 6;
                }

                break;
            case 6:
                if (File.Exists(Path.Combine(_output, _ack)))
                {
                    Event("external capture acknowledgment observed before public Window.Close");
                    _observerTimer.Stop();
                    _phase = 7;
                    _window.Close();
                }

                break;
        }
    }

    private long Frames => _factory.Host?.PresentedFrames ?? 0;

    private void Ready(string phase, string instruction)
    {
        Require(_actual.RenderSize.Width > 0 && _actual.RenderSize.Height > 0 && _continuous.RenderSize.Width > 0 && _continuous.RenderSize.Height > 0,
            "Actual external-input buttons have not acquired positive arranged sizes.");
        Require(IsInWindow(_actual) && IsInWindow(_continuous), "Actual external-input buttons are disconnected from the shown window.");
        Require(IsInWindow(_feedback) && IsInWindow(_determinate) && _feedback.RenderSize.Width > 0 && _feedback.RenderSize.Height > 0 &&
            _determinate.RenderSize.Width > 0 && _determinate.RenderSize.Height > 0, "Actual pixel observation tracks are not arranged in the shown window.");
        var snapshot = Snapshot();
        _snapshots[phase] = snapshot.DeepClone();
        var ready = new JsonObject
        {
            ["phase"] = phase,
            ["windowTitle"] = _window.Title,
            ["capturePath"] = Path.Combine(_output, phase + ".png"),
            ["acknowledgmentPath"] = Path.Combine(_output, _ack),
            ["instruction"] = instruction,
            ["observation"] = snapshot,
        };
        File.WriteAllText(Path.Combine(_output, phase + ".json"), ready.ToJsonString());
        File.WriteAllText(Path.Combine(_output, "ready.json"), ready.ToJsonString());
        Event("native phase ready: " + phase);
    }

    private JsonObject Snapshot() => new()
    {
        ["thread"] = Environment.CurrentManagedThreadId,
        ["ownerThread"] = _owner,
        ["elapsedMilliseconds"] = _elapsed.ElapsedMilliseconds,
        ["observerTimerTicks"] = _observerTicks,
        ["observerTimerEnabled"] = _observerTimer.IsEnabled,
        ["feedbackIsIndeterminateGetValue"] = (bool)_feedback.GetValue(ProgressBar.IsIndeterminateProperty)!,
        ["feedbackValueGetValue"] = (double)_feedback.GetValue(System.Windows.Controls.Primitives.RangeBase.ValueProperty)!,
        ["fixedDeterminateValue"] = _determinate.Value,
        ["viewLoaded"] = _view.IsLoaded,
        ["feedbackLoaded"] = _feedback.IsLoaded,
        ["presentedFrames"] = Frames,
        ["nativeHostType"] = _factory.Host?.GetType().AssemblyQualifiedName,
        ["nativeHostOpen"] = _factory.Host?.IsOpen,
        ["actualValueClicks"] = _actualClicks,
        ["continuousClicks"] = _continuousClicks,
        ["applicationWindows"] = _application.Windows.Count,
        ["dispatcherShutdownStarted"] = _dispatcher.HasShutdownStarted,
        ["dispatcherShutdownFinished"] = _dispatcher.HasShutdownFinished,
        ["actualValueButtonClientRect"] = ClientRectangle(_actual),
        ["continuousButtonClientRect"] = ClientRectangle(_continuous),
        ["feedbackControl"] = ControlObservation(_feedback),
        ["fixedDeterminateControl"] = ControlObservation(_determinate),
        ["windowClientBounds"] = new JsonObject
        {
            ["coordinateSpace"] = "window-client-layout-units",
            ["x"] = 0,
            ["y"] = 0,
            ["width"] = _window.RenderSize.Width,
            ["height"] = _window.RenderSize.Height,
        },
    };

    private JsonObject ControlObservation(ProgressBar control) => new()
    {
        ["clientRect"] = ClientRectangle(control),
        ["isIndeterminate"] = (bool)control.GetValue(ProgressBar.IsIndeterminateProperty)!,
        ["minimum"] = control.Minimum,
        ["maximum"] = control.Maximum,
        ["value"] = control.Value,
        ["orientation"] = control.Orientation.ToString(),
        ["hasCustomTemplate"] = control.Template is not null,
        ["foreground"] = BrushObservation(control.Foreground),
        ["background"] = BrushObservation(control.Background),
        ["borderInsetLogical"] = 1,
    };

    private static JsonObject? BrushObservation(System.Windows.Media.Brush? brush) => brush is System.Windows.Media.SolidColorBrush solid
        ? new JsonObject { ["a"] = solid.Color.A, ["r"] = solid.Color.R, ["g"] = solid.Color.G, ["b"] = solid.Color.B, ["opacity"] = solid.Opacity }
        : null;

    private JsonObject ClientRectangle(FrameworkElement element)
    {
        VerifyOwner();
        double x = 0;
        double y = 0;
        System.Windows.Media.Visual? current = element;
        while (current is not null && !ReferenceEquals(current, _window))
        {
            // This implementation's renderer and hit testing both translate by public Bounds.
            x += current.Bounds.X;
            y += current.Bounds.Y;
            current = current.VisualParent;
        }

        return new JsonObject
        {
            ["coordinateSpace"] = "window-client-layout-units",
            ["connectedToWindow"] = ReferenceEquals(current, _window),
            ["x"] = x,
            ["y"] = y,
            ["width"] = element.RenderSize.Width,
            ["height"] = element.RenderSize.Height,
            ["centerX"] = x + (element.RenderSize.Width / 2),
            ["centerY"] = y + (element.RenderSize.Height / 2),
            ["hasPositiveArrangedSize"] = element.RenderSize.Width > 0 && element.RenderSize.Height > 0,
        };
    }

    private bool IsInWindow(System.Windows.Media.Visual visual)
    {
        for (System.Windows.Media.Visual? current = visual; current is not null; current = current.VisualParent)
        {
            if (ReferenceEquals(current, _window))
            {
                return true;
            }
        }

        return false;
    }

    private void ShutdownFinished(object? sender, EventArgs args)
    {
        VerifyOwner();
        _observerTimer.Stop();
        _shutdownObserved = true;
        _cleanup = Snapshot();
        Event("actual owner dispatcher ShutdownFinished");
        _actual.Click -= ActualClicked;
        _continuous.Click -= ContinuousClicked;
        _view.Loaded -= ViewLoaded;
        _view.Unloaded -= ViewUnloaded;
        _window.Closed -= WindowClosed;
        _observerTimer.Tick -= Tick;
        _dispatcher.ShutdownFinished -= ShutdownFinished;
        if (ReferenceEquals(PresentationRuntime.HostFactory, _factory))
        {
            PresentationRuntime.HostFactory = _factory.Inner;
        }
    }

    private bool Complete(Exception? failure, int exitCode)
    {
        var report = new JsonObject
        {
            ["status"] = "Failed",
            ["generatedEntryPointExitCode"] = exitCode,
            ["generatedEntryPointFailure"] = failure?.ToString(),
            ["phase"] = _phase,
            ["loadedCallbacks"] = _loaded,
            ["unloadedCallbacks"] = _unloaded,
            ["closedCallbacks"] = _closed,
            ["events"] = _events.DeepClone(),
            ["snapshots"] = _snapshots.DeepClone(),
            ["cleanup"] = _cleanup?.DeepClone(),
            ["sourceGuards"] = _sourceGuards.DeepClone(),
            ["limits"] = "Actual packaged generated UserControl, external native button callbacks and native presentation counts. The native host continuously presents in every mode; frame counts do not prove control feedback work. Observer timer ticks are separate from control feedback ticks. No private timer/phase inspection, synthetic clicks, screenshot certification, FPS, WPF-theme timing or cross-platform claim.",
        };
        try
        {
            VerifyOwner();
            VerifyGuards();
            Require(failure is null && exitCode == 0 && _phase == 7, "Actual generated entry point failed or external observation phases were incomplete.");
            Require(_actualClicks == 1 && _continuousClicks == 1 && _loaded >= 1 && _unloaded >= 1 && _closed == 1, "Actual public input/lifetime callbacks differ.");
            Require(_shutdownObserved && _dispatcher.HasShutdownFinished && !_observerTimer.IsEnabled && !_view.IsLoaded && !_feedback.IsLoaded && _application.Windows.Count == 0 && _factory.Host is { IsOpen: false }, "Actual owner/window/view/timer cleanup did not complete.");
            var captures = new JsonArray();
            foreach (var phase in new[] { "initial-continuous", "determinate", "resumed-continuous" })
            {
                var path = Path.Combine(_output, phase + ".png");
                var bytes = File.ReadAllBytes(path);
                Require(bytes.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }), "External capture PNG is missing or malformed: " + phase);
                captures.Add((JsonNode)new JsonObject { ["path"] = path, ["bytes"] = bytes.Length, ["sha256"] = Hash(bytes) });
            }

            report["captures"] = captures;
            report["managedAssemblies"] = ManagedAssemblies();
            report["mappedNativeModules"] = NativeModules();
            report["status"] = "ActualPackagedGeneratedSampleAndNativeInputPassed";
        }
        catch (Exception error)
        {
            report["validationFailure"] = error.ToString();
        }

        File.WriteAllText(Path.Combine(_output, "report.json"), report.ToJsonString());
        Console.WriteLine(report.ToJsonString());
        return report["status"]!.GetValue<string>() == "ActualPackagedGeneratedSampleAndNativeInputPassed";
    }

    private void VerifyGuards()
    {
        foreach (var node in _sourceGuards)
        {
            var path = node!["path"]!.GetValue<string>();
            Require(Path.IsPathFullyQualified(path), "Source guard paths must be absolute.");
            Require(Hash(File.ReadAllBytes(path)) == node["sha256"]!.GetValue<string>(), "Actual guarded input changed: " + path);
        }
    }

    private static JsonArray ManagedAssemblies()
    {
        var result = new JsonArray();
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies().Where(assembly => !assembly.IsDynamic && assembly.Location.Length > 0).OrderBy(assembly => assembly.Location, StringComparer.Ordinal))
        {
            result.Add((JsonNode)new JsonObject { ["identity"] = assembly.FullName, ["path"] = assembly.Location, ["sha256"] = Hash(File.ReadAllBytes(assembly.Location)) });
        }

        return result;
    }

    private static JsonArray NativeModules()
    {
        var result = new JsonArray();
        using var process = Process.GetCurrentProcess();
        foreach (ProcessModule module in process.Modules)
        {
            var path = module.FileName;
            if (path.Contains("rpf_", StringComparison.Ordinal) || path.Contains("libSkia", StringComparison.Ordinal) || path.Contains("libHarf", StringComparison.Ordinal))
            {
                result.Add((JsonNode)new JsonObject { ["path"] = path, ["sha256"] = Hash(File.ReadAllBytes(path)) });
            }
        }

        return result;
    }

    private void Event(string name)
    {
        VerifyOwner();
        _events.Add((JsonNode)new JsonObject { ["event"] = name, ["thread"] = Environment.CurrentManagedThreadId, ["elapsedMilliseconds"] = _elapsed.ElapsedMilliseconds, ["presentedFrames"] = Frames });
    }

    private void VerifyOwner() => Require(Environment.CurrentManagedThreadId == _owner && _dispatcher.CheckAccess(), "Actual callback left the genuine owner dispatcher.");

    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class RetainingFactory(IPresentationHostFactory inner) : IPresentationHostFactory
    {
        internal IPresentationHostFactory Inner => inner;

        internal RustWpfWindow? Host { get; private set; }

        public IWindowHost Create(Window window)
        {
            Require(Host is null, "The consumer must create one genuine native window.");
            Host = inner.Create(window) as RustWpfWindow ?? throw new InvalidOperationException("Actual SDK factory returned a nonnative window host.");
            return Host;
        }
    }
}
