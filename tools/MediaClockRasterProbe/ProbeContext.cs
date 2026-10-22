// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using RPF.Presentation;
using RPF.Media;
using RPF.Media.Rust;

namespace MediaClockRasterProbe;

/// <summary>Owns real dispatcher, provider, clock, control and retained lease cleanup.</summary>
internal sealed class ProbeContext : IDisposable
{
    private const int DeadlineSeconds = 15;
    private const int PumpMilliseconds = 5;
    private const int PauseObservationMilliseconds = 120;
    private const long NativePauseToleranceTicks = 10_000;
    private readonly string _native;
    private readonly string _fixture;
    private readonly string _output;
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private readonly RustMediaProvider _provider = new();
    private readonly IMediaProvider? _previousProvider;
    private readonly MediaElement _element;
    private readonly MediaClock _clock;
    private readonly ClockController _controller;
    private readonly List<object> _phases = [];
    private ExceptionDispatchInfo? _mediaFailure;
    private IMediaFrameLease? _held;
    private VideoDrawCommand? _command;
    private int _opened;
    private int _ended;
    private bool _disposed;
    private bool _registered;
    private object? _report;

    /// <summary>Uses real public timing and registers the actual provider directly.</summary>
    internal ProbeContext(string native, string fixture, string output)
    {
        ProbeFiles.VerifyNative(native);
        ProbeFiles.Require(File.Exists(fixture), "The independent FFmpeg-generated RGBA fixture does not exist.");
        _native = native;
        _fixture = fixture;
        _output = output;
        ProbeFiles.Require(!File.Exists(Path.Combine(output, "report.json")), "Use an output directory without a prior report.json to avoid ambiguous receipts.");
        _ = Directory.CreateDirectory(output);
        _previousProvider = MediaServices.Provider;
        _element = new()
        {
            Width = RasterChecks.Width,
            Height = RasterChecks.Height,
            Stretch = Stretch.Fill,
            ScrubbingEnabled = true,
            LoadedBehavior = MediaState.Manual,
            UnloadedBehavior = MediaState.Manual,
        };
        _element.MediaOpened += (_, _) => _opened++;
        _element.MediaEnded += (_, _) => _ended++;
        _element.MediaFailed += (_, args) => _mediaFailure ??= ExceptionDispatchInfo.Capture(args.ErrorException);
        var timeline = new MediaTimeline(new Uri(fixture)) { FillBehavior = FillBehavior.HoldEnd };
        _clock = timeline.CreateClock();
        _controller = _clock.Controller ?? throw new InvalidOperationException("MediaTimeline.CreateClock did not create a controllable root.");
        _controller.Pause();
    }

    /// <summary>Exercises actual public clock transitions and real emitted-frame raster output.</summary>
    internal void Run()
    {
        MediaServices.Provider = _provider;
        _registered = true;
        _element.Clock = _clock;
        _element.Measure(new(RasterChecks.Width, RasterChecks.Height));
        _element.Arrange(new(0, 0, RasterChecks.Width, RasterChecks.Height));
        PumpUntil(() => _opened == 1 && _element.HasVideo && HasFrame(), "Accepted metadata and actual paused native frame");
        ProbeFiles.Require(ReferenceEquals(_element.Clock, _clock), "The actual element must retain the genuine assigned MediaClock.");
        ProbeFiles.Require(_clock.NaturalDuration.HasTimeSpan && _clock.NaturalDuration.TimeSpan == TimeSpan.FromSeconds(1), "Natural clock duration must resolve from the real one-second stream.");
        ProbeFiles.Require(_element.NaturalDuration == _clock.NaturalDuration, "Clock and associated player natural durations disagree.");
        _command = Command();
        _held = _command.AcquireFrame() ?? throw new InvalidOperationException("Actual paused native frame vanished.");
        var heldBefore = RasterChecks.Frame(_held);
        Capture("initial-paused", true, ClockState.Active, paused: true);
        ActiveAndPause();
        Fill();
        StopAndClose();
        var heldAfterClose = RasterChecks.Frame(_held);
        ProbeFiles.Require(heldAfterClose == heldBefore, "Retained native allocation changed after real element Close.");
        RetireProvider();
        var heldAfterProvider = RasterChecks.Frame(_held);
        ProbeFiles.Require(heldAfterProvider == heldBefore, "Retained native allocation changed after provider DisposeAsync.");
        ProbeFiles.Require(_opened == 1 && _mediaFailure is null, "The real source must open exactly once without MediaFailed.");
        _report = new
        {
            passed = true,
            kind = "real-native-media-clock-headless-skia-raster",
            inputs = ProbeFiles.Inputs(_native, _fixture),
            phases = _phases,
            opened = _opened,
            ended = _ended,
            heldBefore,
            heldAfterClose,
            heldAfterProvider,
            activeNativeClientThreadsAfterDispose = _provider.ActiveNativeClientThreads,
            limits = "Headless Linux/native-provider CPU Skia pixels and independent dispatcher timing. No physical audio device, window presentation, WPF, hardware, Windows/macOS, FPS or audio-slip claim. Managed actor completion does not assert synchronous native decoder-thread exit.",
        };
    }

    /// <summary>Emits a successful receipt only after the complete owner cleanup succeeded.</summary>
    internal void WriteReport()
    {
        ProbeFiles.Require(_disposed && _report is not null, "The actual workload and owner cleanup must finish before a successful receipt is emitted.");
        ProbeFiles.Report(_output, _report!);
    }

    /// <summary>Checks real forward clock advancement and a bounded pause after actual provider progress.</summary>
    private void ActiveAndPause()
    {
        _controller.Resume();
        PumpUntil(() => _clock.CurrentState == ClockState.Active && !_clock.IsPaused && _clock.CurrentTime > TimeSpan.Zero && _element.Position > TimeSpan.Zero && HasFrame(), "Actual active clock and acknowledged native progress");
        Capture("active", true, ClockState.Active, paused: false);
        _controller.Pause();
        PumpFor(PauseObservationMilliseconds);
        var clockPosition = _clock.CurrentTime;
        var nativePosition = _element.Position;
        PumpFor(PauseObservationMilliseconds);
        ProbeFiles.Require(_clock.CurrentTime == clockPosition, "Paused real clock advanced while its owner dispatcher continued pumping.");
        ProbeFiles.Require(Math.Abs((_element.Position - nativePosition).Ticks) < NativePauseToleranceTicks, "Acknowledged native position advanced after real clock pause settled.");
        Capture("paused", true, ClockState.Active, paused: true);
    }

    /// <summary>Checks genuine finite fill endpoint acknowledgement and held final-image raster.</summary>
    private void Fill()
    {
        _controller.SkipToFill();
        var endpoint = _clock.NaturalDuration.TimeSpan;
        PumpUntil(() => _clock.CurrentState == ClockState.Filling && _element.Position == endpoint && HasFrame(), "Real fill endpoint seek acknowledgement and held frame");
        ProbeFiles.Require(_clock.CurrentTime == endpoint, "HoldEnd clock did not hold its finite endpoint.");
        Capture("fill", true, ClockState.Filling, paused: true);
    }

    /// <summary>Checks stopped masking and explicit control Close through the same public drawing tree.</summary>
    private void StopAndClose()
    {
        _controller.Stop();
        PumpUntil(() => _clock.CurrentState == ClockState.Stopped, "Stopped clock state");
        using (var stopped = _command!.AcquireFrame())
        {
            ProbeFiles.Require(stopped is null, "A stopped clock still exposed a drawable native lease.");
        }

        Capture("stopped", false, ClockState.Stopped, paused: true);
        _element.Close();
        _dispatcher.Pump();
        ProbeFiles.Require(_element.Clock is null, "Explicit element Close did not detach its genuine clock.");
        using (var closed = _command!.AcquireFrame())
        {
            ProbeFiles.Require(closed is null, "The actual closed player still exposed a frame lease.");
        }

        Capture("closed", false, ClockState.Stopped, paused: true);
    }

    /// <summary>Captures actual clock, provider position, optional emitted frame and complete real raster.</summary>
    private void Capture(string phase, bool visible, ClockState state, bool paused)
    {
        _mediaFailure?.Throw();
        ProbeFiles.Require(_clock.CurrentState == state && _clock.IsPaused == paused, $"Unexpected genuine clock state during {phase}.");
        FrameEvidence? frame = null;
        if (visible)
        {
            using var lease = Command().AcquireFrame() ?? throw new InvalidOperationException($"No genuine lease during {phase}.");
            frame = RasterChecks.Frame(lease);
        }

        var raster = RasterChecks.Render(_element, _output, phase, visible);
        _phases.Add(new { phase, state = _clock.CurrentState.ToString(), paused = _clock.IsPaused, currentTimeTicks = _clock.CurrentTime?.Ticks, acknowledgedPositionTicks = _element.Position.Ticks, frame, raster });
    }

    /// <summary>Finds only commands emitted by the normal control OnRender path.</summary>
    private VideoDrawCommand Command()
    {
        using var drawing = new DrawingRecorder();
        _element.RenderDrawing(drawing);
        foreach (var command in drawing.Commands)
        {
            if (command is VideoDrawCommand video)
            {
                return video;
            }
        }

        throw new InvalidOperationException("The actual MediaElement emitted no VideoDrawCommand.");
    }

    /// <summary>Checks actual associated-player availability without retaining an extra allocation.</summary>
    private bool HasFrame()
    {
        if (!_element.HasVideo)
        {
            return false;
        }

        using var lease = Command().AcquireFrame();
        return lease is not null;
    }

    /// <summary>Pumps only the owner dispatcher with a fixed real-time per-phase deadline.</summary>
    private void PumpUntil(Func<bool> ready, string phase, bool checkMediaFailure = true)
    {
        var elapsed = Stopwatch.StartNew();
        while (true)
        {
            _dispatcher.Pump();
            if (checkMediaFailure)
            {
                _mediaFailure?.Throw();
            }
            if (ready())
            {
                return;
            }

            if (elapsed.Elapsed > TimeSpan.FromSeconds(DeadlineSeconds))
            {
                throw new TimeoutException($"{phase} exceeded {DeadlineSeconds} seconds; clock={_clock.CurrentState}, paused={_clock.IsPaused}, position={_element.Position}, opened={_opened}.");
            }

            Thread.Sleep(PumpMilliseconds);
        }
    }

    /// <summary>Observes actual wall time while continuing owner-thread dispatch.</summary>
    private void PumpFor(int milliseconds)
    {
        var elapsed = Stopwatch.StartNew();
        while (elapsed.ElapsedMilliseconds < milliseconds)
        {
            _dispatcher.Pump();
            _mediaFailure?.Throw();
            Thread.Sleep(PumpMilliseconds);
        }
    }

    /// <summary>Awaits genuine managed actor retirement without blocking dispatcher work.</summary>
    private void RetireProvider()
    {
        var retirement = _provider.DisposeAsync().AsTask();
        PumpUntil(() => retirement.IsCompleted, "Provider managed actor retirement", checkMediaFailure: false);
        retirement.GetAwaiter().GetResult();
        ProbeFiles.Require(_provider.ActiveNativeClientThreads == 0, "Provider disposal completed with an active managed native-client actor.");
    }

    /// <summary>Attempts all real ownership cleanup and preserves the first cleanup exception.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        ExceptionDispatchInfo? failure = null;
        TryCleanup(_element.Close, ref failure);
        TryCleanup(RetireProvider, ref failure);
        TryCleanup(() => _held?.Dispose(), ref failure);
        if (_registered)
        {
            MediaServices.Provider = _previousProvider;
        }

        TryCleanup(_dispatcher.InvokeShutdown, ref failure);
        failure?.Throw();
    }

    /// <summary>Preserves the first failure while independently attempting each owned release.</summary>
    private static void TryCleanup(Action action, ref ExceptionDispatchInfo? failure)
    {
        try
        {
            action();
        }
        catch (Exception error)
        {
            failure ??= ExceptionDispatchInfo.Capture(error);
        }
    }
}
