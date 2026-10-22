// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using RPF.Presentation;
using RPF.Media;
using RPF.Media.Rust;

namespace MediaClockNativeProbe;

/// <summary>Owns all mutable presentation work on one genuine dispatcher until its explicit retirement.</summary>
internal sealed partial class NativeScenario : IDisposable
{
    private readonly List<Target> _targets = [];
    private readonly Uri _source;
    private readonly ProbeOptions _options;
    private readonly ProbeReceipt _receipt;
    private readonly RustMediaProvider _provider;
    private readonly Dispatcher _dispatcher;
    private ExceptionDispatchInfo? _mediaFailure;
    private IMediaFrameLease? _retained;
    private FrameObservation? _retainedObservation;

    internal NativeScenario(ProbeOptions options, ProbeReceipt receipt, RustMediaProvider provider, Dispatcher dispatcher)
    {
        _options = options;
        _receipt = receipt;
        _provider = provider;
        _dispatcher = dispatcher;
        _source = new(options.Fixture);
    }

    internal void Execute()
    {
        _dispatcher.VerifyAccess();
        _receipt.ActorThreadsBefore = _provider.ActiveNativeClientThreads;
        _receipt.DecoderThreadsBefore = ProbeChecks.DecoderThreads();
        ProbeChecks.Require(_receipt.ActorThreadsBefore == 0, "Constructing the real provider unexpectedly started a native actor.");
        var target = OpenNaturalClock();
        using var first = Acquire(target, static frame => frame.Descriptor.PresentationTime >= TimeSpan.Zero);
        _retained = first.Retain();
        _retainedObservation = ProbeChecks.Frame(_retained);
        Observe("natural-paused-preroll", target, first);
        VerifyForeignOwner(target);
        ExerciseControls(target, first.Descriptor);
        target.Player.Close();
        ProbeChecks.Require(target.Player.Clock is null && target.Player.Source is null && FrameIsAbsent(target), "Explicit Close did not detach actual clock/source/frame visibility.");
        CheckRetained();
        _receipt.RetainedBytesAfterClose = true;
        target.Clock.Controller!.Remove();
        ExerciseRepeatAndFill();
        ExerciseOwnerShutdown();
    }

    internal void CleanupOwner(ref ExceptionDispatchInfo? failure)
    {
        foreach (var target in _targets)
        {
            Capture(target.Player.Close, ref failure);
            Capture(() => target.Visual.RenderOpen().Close(), ref failure);
        }

        if (!_dispatcher.HasShutdownFinished)
        {
            Capture(_dispatcher.InvokeShutdown, ref failure);
        }
    }

    internal void CheckRetainedPixelsAfterActorDispose()
    {
        if (_retained is null)
        {
            return;
        }

        CheckRetained();
        _receipt.RetainedBytesAfterActorDispose = true;
    }

    public void Dispose()
    {
        _retained?.Dispose();
        _retained = null;
    }

    internal void ReleaseRetainedFrame(ref ExceptionDispatchInfo? failure)
    {
        Capture(Dispose, ref failure);
        _retained = null;
    }

    private Target CreateTarget(MediaClock clock)
    {
        var player = new MediaPlayer { ScrubbingEnabled = true };
        player.MediaFailed += (_, error) => _mediaFailure ??= ExceptionDispatchInfo.Capture(error.ErrorException);
        var visual = new DrawingVisual();
        visual.Invalidated += (_, _) => _receipt.DrawingInvalidations++;
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawVideo(player, new Rect(0, 0, 1, 1));
        }

        using var replay = new DrawingRecorder();
        visual.RenderDrawing(replay);
        ProbeChecks.Require(replay.Commands.Count == 1 && replay.Commands[0] is VideoDrawCommand, "Public retained DrawVideo replay did not expose its real video source.");
        var target = new Target(player, clock, visual, (VideoDrawCommand)replay.Commands[0]);
        _targets.Add(target);
        player.MediaOpened += (_, _) => target.Opened = true;
        player.Clock = clock;
        Until(() => target.Opened);
        ProbeChecks.Require(player.HasVideo && !player.HasAudio && player.CanPause, "Use a real finite video-only fixture that supports actual pause.");
        _receipt.ActorThreadsWhileOpen = _provider.ActiveNativeClientThreads;
        _receipt.DecoderThreadsWhileOpen = ProbeChecks.DecoderThreads();
        ProbeChecks.Require(_receipt.ActorThreadsWhileOpen == 1, "Real sources did not use the single production native-client actor.");
        if (_receipt.DecoderThreadsWhileOpen is { } native)
        {
            ProbeChecks.Require(native > 0, "The decoded video has no observable actual named native decoder worker.");
        }

        return target;
    }

    private void Until(Func<bool> ready)
    {
        var deadline = Environment.TickCount64 + (ProbeOptions.TimeoutSeconds * 1000L);
        while (true)
        {
            _dispatcher.Pump();
            _mediaFailure?.Throw();
            if (ready())
            {
                return;
            }

            if (Environment.TickCount64 >= deadline)
            {
                throw new TimeoutException("The public clock/native observation did not complete within fifteen seconds.");
            }

            Thread.Sleep(ProbeOptions.PollMilliseconds);
        }
    }

    private IMediaFrameLease Acquire(Target target, Func<IMediaFrameLease, bool> ready)
    {
        IMediaFrameLease? retained = null;
        Until(() =>
        {
            var frame = target.Video.AcquireFrame();
            if (frame is null)
            {
                return false;
            }

            try
            {
                if (ready(frame))
                {
                    retained = frame;
                    return true;
                }
            }
            catch
            {
                frame.Dispose();
                throw;
            }

            frame.Dispose();
            return false;
        });
        return retained ?? throw new InvalidOperationException("A successful real frame observation retained no lease.");
    }

    private void Observe(string phase, Target target, IMediaFrameLease? frame = null) =>
        _receipt.Phases.Add(new(phase, target.Player.Position.Ticks, target.Clock.CurrentState.ToString(), target.Clock.CurrentTime?.Ticks,
            target.Player.SpeedRatio, frame is null ? null : ProbeChecks.Frame(frame)));

    private static bool FrameIsAbsent(Target target)
    {
        using var frame = target.Video.AcquireFrame();
        return frame is null;
    }

    private void CheckRetained()
    {
        var actual = ProbeChecks.Frame(_retained ?? throw new InvalidOperationException("The independent real lease was not retained."));
        ProbeChecks.Require(actual == _retainedObservation, "A retained actual frame descriptor/marker changed after its owner retired.");
    }

    private static void Capture(Action cleanup, ref ExceptionDispatchInfo? failure)
    {
        try
        {
            cleanup();
        }
        catch (Exception error)
        {
            failure ??= ExceptionDispatchInfo.Capture(error);
        }
    }

    private sealed class Target(MediaPlayer player, MediaClock clock, DrawingVisual visual, VideoDrawCommand video)
    {
        internal MediaPlayer Player { get; } = player;
        internal MediaClock Clock { get; } = clock;
        internal DrawingVisual Visual { get; } = visual;
        internal VideoDrawCommand Video { get; } = video;
        internal bool Opened { get; set; }
    }
}

