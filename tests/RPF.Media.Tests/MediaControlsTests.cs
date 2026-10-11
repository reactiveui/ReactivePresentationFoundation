// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Windows.Media.Animation;
using RPF.Presentation;

namespace RPF.Media.Tests;

/// <summary>Verifies public independent-mode controls using a deterministic provider.</summary>
[NotInParallel]
public sealed class MediaControlsTests
{
    /// <summary>The exactly stored default player volume.</summary>
    private const double DefaultVolume = 0.5;

    /// <summary>The exactly stored non-default volume.</summary>
    private const double AdjustedVolume = 0.75;

    /// <summary>The exactly stored left balance.</summary>
    private const double AdjustedBalance = -0.5;

    /// <summary>The permitted rounding error for computed layout.</summary>
    private const double LayoutTolerance = 1e-9;

    /// <summary>The deterministic natural video width.</summary>
    private const int VideoWidth = 2;

    /// <summary>The deterministic natural video height.</summary>
    private const int VideoHeight = 1;

    /// <summary>The finite layout constraint.</summary>
    private const int LayoutExtent = 10;

    /// <summary>The larger down-only layout constraint.</summary>
    private const int LargeLayoutExtent = 100;

    /// <summary>The video width after aspect scaling.</summary>
    private const int ScaledVideoWidth = 20;

    /// <summary>The finite native and animation duration.</summary>
    private const int DurationSeconds = 2;

    /// <summary>The immediate finite clock seek.</summary>
    private const int SeekMilliseconds = 750;

    /// <summary>The earlier rectangle animation seek.</summary>
    private const int EarlierSeekMilliseconds = 250;

    /// <summary>The clip, video and pop command count.</summary>
    private const int ExpectedRetainedCommands = 3;

    /// <summary>The retained video command index.</summary>
    private const int VideoCommandIndex = 1;

    /// <summary>The retained pop command index.</summary>
    private const int PopCommandIndex = 2;

    /// <summary>The original clip horizontal position.</summary>
    private const int OriginalClipX = 1;

    /// <summary>The original clip vertical position.</summary>
    private const int OriginalClipY = 2;

    /// <summary>The bounded dispatcher polling deadline.</summary>
    private const int WaitSeconds = 5;

    /// <summary>The bounded foreign-owner completion deadline.</summary>
    private const int ThreadWaitSeconds = 10;

    /// <summary>The deterministic source URI.</summary>
    private const string FixtureSource = "file:///fixture.mp4";

    /// <summary>The original video horizontal position.</summary>
    private const int OriginalVideoX = 3;

    /// <summary>The original video vertical position.</summary>
    private const int OriginalVideoY = 4;

    /// <summary>The original video width.</summary>
    private const int OriginalVideoWidth = 5;

    /// <summary>The original video height.</summary>
    private const int OriginalVideoHeight = 6;

    /// <summary>The clip retained around the original video.</summary>
    private static readonly Rect OriginalClip = new(OriginalClipX, OriginalClipY, LayoutExtent, LayoutExtent);

    /// <summary>The original video destination.</summary>
    private static readonly Rect OriginalRectangle = new(OriginalVideoX, OriginalVideoY, OriginalVideoWidth, OriginalVideoHeight);

    /// <summary>The visibly different replacement destination.</summary>
    private static readonly Rect ReplacementRectangle = new(LayoutExtent, LayoutExtent, ScaledVideoWidth, LayoutExtent);

    /// <summary>The element defaults and non-DP interactive properties match the audited public shape.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task DefaultsAndPropertyIdentitiesMatchPublicContract()
    {
        var element = new MediaElement();
        var player = new MediaPlayer();
        var hasInteractiveFields = typeof(MediaElement).GetField("PositionProperty") is not null
            || typeof(MediaElement).GetField("SpeedRatioProperty") is not null || typeof(MediaElement).GetField("ClockProperty") is not null;
        var naturalDuration = player.NaturalDuration;
        await Assert.That(element.Volume).IsEqualTo(DefaultVolume);
        await Assert.That(element.Balance).IsEqualTo(0D);
        await Assert.That(element.IsMuted).IsFalse();
        await Assert.That(element.ScrubbingEnabled).IsFalse();
        await Assert.That(element.SpeedRatio).IsEqualTo(1D);
        await Assert.That(element.Position).IsEqualTo(TimeSpan.Zero);
        await Assert.That(element.Source).IsNull();
        await Assert.That(element.Clock).IsNull();
        await Assert.That(element.LoadedBehavior).IsEqualTo(MediaState.Play);
        await Assert.That(element.UnloadedBehavior).IsEqualTo(MediaState.Close);
        await Assert.That(element.Stretch).IsEqualTo(Stretch.Uniform);
        await Assert.That(element.StretchDirection).IsEqualTo(StretchDirection.Both);
        await Assert.That(hasInteractiveFields).IsFalse();
        await Assert.That(naturalDuration).IsEqualTo(Duration.Automatic);
        await Assert.That(typeof(MediaPlayer).BaseType).IsEqualTo(typeof(Animatable));
    }

    /// <summary>Unavailable native providers produce asynchronous failure and reopenable closed state.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task MissingProviderFailsWithoutBlockingOpen()
    {
        using var providerScope = new ProviderScope(null);
        var dispatcher = Dispatcher.CurrentDispatcher;
        var player = new MediaPlayer();
        Exception? failure = null;
        player.MediaFailed += (_, error) => failure = error.ErrorException;
        player.Open(new("file:///missing.wav"));
        PumpUntil(dispatcher, () => failure is not null);
        player.Close();
        var closed = player.Source is null && player.NaturalVideoWidth == 0;
        await Assert.That(failure is NotSupportedException).IsTrue();
        await Assert.That(closed).IsTrue();
    }

    /// <summary>A closed player can freeze and clone settings; native session ownership forbids freezing or shallow cloning.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task FreezeAndCloneDoNotShareMutableNativeSessions()
    {
        var provider = new FixtureProvider();
        using var providerScope = new ProviderScope(provider);
        var dispatcher = Dispatcher.CurrentDispatcher;
        var player = new MediaPlayer { Volume = AdjustedVolume, Balance = AdjustedBalance, ScrubbingEnabled = true };
        var clone = (MediaPlayer)player.Clone();
        clone.Freeze();
        var frozenSettings = clone.ScrubbingEnabled && clone.IsFrozen;
        player.Open(new(FixtureSource));
        var canFreezeOpen = player.CanFreeze;
        Exception? cloneFailure = null;
        try
        {
            _ = player.Clone();
        }
        catch (Exception error)
        {
            cloneFailure = error;
        }

        player.Close();
        PumpUntil(dispatcher, () => provider.Last?.Disposed == true);
        var canFreezeClosed = player.CanFreeze;
        await Assert.That(clone.Volume).IsEqualTo(AdjustedVolume);
        await Assert.That(clone.Balance).IsEqualTo(AdjustedBalance);
        await Assert.That(frozenSettings).IsTrue();
        await Assert.That(canFreezeOpen).IsFalse();
        await Assert.That(cloneFailure is NotSupportedException).IsTrue();
        await Assert.That(canFreezeClosed).IsTrue();
    }

    /// <summary>Manual transport and relative Source resolve through BaseUri; aspect layout honors unconstrained axes.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ManualPlaybackResolvesUriAndAspectGeometry()
    {
        var provider = new FixtureProvider();
        using var providerScope = new ProviderScope(provider);
        var dispatcher = Dispatcher.CurrentDispatcher;
        var element = new MeasurableElement { LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual };
        ((IUriContext)element).BaseUri = new("file:///media/view.xaml");
        var opened = false;
        element.MediaOpened += (_, _) => opened = true;
        element.Source = new("movie.mp4", UriKind.Relative);
        element.Play();
        PumpUntil(dispatcher, () => opened);
        var source = provider.LastRequest!.Source;
        var desiredPlay = provider.Last!.LastTransport;
        var measured = element.MeasureMedia(new(double.PositiveInfinity, LayoutExtent));
        element.Stretch = Stretch.UniformToFill;
        var fill = element.MeasureMedia(new(LayoutExtent, LayoutExtent));
        element.StretchDirection = StretchDirection.DownOnly;
        var constrained = element.MeasureMedia(new(LargeLayoutExtent, LargeLayoutExtent));
        element.Close();
        PumpUntil(dispatcher, () => provider.Last!.Disposed);
        await Assert.That(source).IsEqualTo(new("file:///media/movie.mp4"));
        await Assert.That(desiredPlay).IsEqualTo(MediaTransport.Play);
        CheckSize(measured, new(ScaledVideoWidth, LayoutExtent));
        CheckSize(fill, new(ScaledVideoWidth, LayoutExtent));
        CheckSize(constrained, new(VideoWidth, VideoHeight));
    }

    /// <summary>DrawingVisual preserves live video source and clipping across retained replay.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task RetainedReplayPreservesVideoAndDrawingState()
    {
        var player = new MediaPlayer();
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.PushClip(OriginalClip);
            drawing.DrawVideo(player, OriginalRectangle);
            drawing.Pop();
        }

        var probe = InvalidationProbe.ObserveVisual(visual);
        player.Volume = AdjustedVolume;
        Check(probe.Count > 0, "Changing a retained player must invalidate its visual.");
        using var replay = new DrawingRecorder();
        visual.RenderDrawing(replay);
        var video = (VideoDrawCommand)replay.Commands[VideoCommandIndex];
        var result = replay.Commands.Count == ExpectedRetainedCommands && replay.Commands[0] is ClipDrawCommand && replay.Commands[PopCommandIndex] is PopDrawCommand
            && ReferenceEquals(video.Player, player) && video.Rect == OriginalRectangle;
        visual.RenderOpen().Close();
        var before = probe.Count;
        player.Volume = DefaultVolume;

        await Assert.That(result).IsTrue();
        await Assert.That(probe.Count).IsEqualTo(before);
    }

    /// <summary>A real source-bearing leaf clock advances through timing and associates its source until genuine removal retires playback.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task MediaClockHasRealLeafTimingAndForwardTransportBinding()
    {
        Uri source = new(FixtureSource);
        var timeline = new MediaTimeline(source) { Duration = new(TimeSpan.FromSeconds(DurationSeconds)) };
        var clock = timeline.CreateClock();
        clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(SeekMilliseconds), TimeSeekOrigin.BeginTime);
        var time = clock.CurrentTime;
        var snapshotSource = clock.Timeline.Source;
        var player = new MediaPlayer { Clock = clock };
        var bound = ReferenceEquals(player.Clock, clock) && player.Source == source;
        clock.Controller.Remove();
        PumpUntil(clock.Dispatcher, () => player.Clock is null);
        await Assert.That(time).IsEqualTo((TimeSpan?)TimeSpan.FromMilliseconds(SeekMilliseconds));
        await Assert.That(snapshotSource).IsEqualTo(source);
        await Assert.That(bound).IsTrue();
        await Assert.That(player.Clock).IsNull();
        await Assert.That(player.Source).IsNull();
    }

    /// <summary>A closed frozen player has no mutable dispatcher controller and permits foreign reads after owner shutdown.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ClosedFrozenPlayerSurvivesOwnerShutdownAndForeignReads()
    {
        var completion = new TaskCompletionSource<(bool Readable, bool MutationRejected, bool Released)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var provider = new FixtureProvider();
        using var providerScope = new ProviderScope(provider);
        var owner = new Thread(() =>
        {
            try
            {
                var dispatcher = Dispatcher.CurrentDispatcher;
                var player = new MediaPlayer { Volume = AdjustedVolume };
                var opened = false;
                player.MediaOpened += (_, _) => opened = true;
                player.Open(new(FixtureSource));
                PumpUntil(dispatcher, () => opened);
                player.Close();
                player.Freeze();
                PumpUntil(dispatcher, () => provider.Last!.Disposed);
                dispatcher.InvokeShutdown();
                var readable = false;
                var rejected = false;
                var reader = new Thread(() =>
                {
                    readable = player.IsFrozen && HasExactStoredSetting(player.Volume, AdjustedVolume) && player.Source is null
                        && player.NaturalDuration == Duration.Automatic && !player.HasAudio && !player.HasVideo;
                    try
                    {
                        player.Volume = DefaultVolume;
                    }
                    catch (InvalidOperationException)
                    {
                        rejected = true;
                    }
                });
                reader.Start();
                JoinOwner(reader);
                completion.SetResult((readable, rejected, provider.Last!.Disposed));
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        }) { IsBackground = true };
        owner.Start();
        var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(ThreadWaitSeconds));
        await Assert.That(observed.Readable).IsTrue();
        await Assert.That(observed.MutationRejected).IsTrue();
        await Assert.That(observed.Released).IsTrue();
    }

    /// <summary>A failed foreign-player commit preserves the original drawing and observers without subscribing proposed sources.</summary>
    [Test]
    public void ForeignMutablePlayerReplacementPreservesPublishedTransaction()
    {
        var oldPlayer = new MediaPlayer();
        var proposedPlayer = new MediaPlayer();
        var oldClock = CreateRectangleClock();
        var proposedClock = CreateRectangleClock();
        var visual = new DrawingVisual();
        var probe = InvalidationProbe.ObserveVisual(visual);
        MediaPlayer? foreignPlayer = null;
        RunForeignOwner(() => foreignPlayer = new());
        try
        {
            PublishVideo(visual, oldPlayer, oldClock);
            using var replacement = visual.RenderOpen();
            replacement.DrawVideo(proposedPlayer, ReplacementRectangle, proposedClock);
            replacement.DrawVideo(foreignPlayer!, ReplacementRectangle);
            var before = probe.Count;
            var failure = CaptureFailure(replacement.Close);
            Check(failure is InvalidOperationException, "Closing a transaction containing a foreign mutable player must fail.");
            Check(probe.Count == before, "A rejected commit must not invalidate the published drawing.");
            CheckPublishedVideo(visual, oldPlayer, oldClock, OriginalRectangle);
            CheckOriginalSourcesStillInvalidate(oldPlayer, oldClock, probe);
            CheckProposedSourcesAreDetached(proposedPlayer, proposedClock, probe);
        }
        finally
        {
            visual.RenderOpen().Close();
            oldClock.Controller!.Remove();
            proposedClock.Controller!.Remove();
        }
    }

    /// <summary>Foreign rectangle clocks fail at recording while the published transaction remains observable.</summary>
    [Test]
    public void ForeignRectangleClockRecordingPreservesPublishedDrawing()
    {
        var oldPlayer = new MediaPlayer();
        var proposedPlayer = new MediaPlayer();
        var oldClock = CreateRectangleClock();
        AnimationClock? foreignClock = null;
        RunForeignOwner(() =>
        {
            foreignClock = CreateRectangleClock();
            foreignClock.Controller!.Remove();
        });
        var visual = new DrawingVisual();
        var probe = InvalidationProbe.ObserveVisual(visual);
        using var replacement = visual.RenderOpen();
        try
        {
            PublishVideo(visual, oldPlayer, oldClock);
            var before = probe.Count;
            var failure = CaptureFailure(() => replacement.DrawVideo(proposedPlayer, ReplacementRectangle, foreignClock));
            Check(failure is InvalidOperationException, "Recording a foreign rectangle clock must reject its owner access.");
            Check(((DrawingRecorder)replacement).Commands.Count == 0, "A rejected foreign clock must not append a proposed video command.");
            Check(probe.Count == before, "Recording failure must not publish or invalidate a drawing.");
            CheckPublishedVideo(visual, oldPlayer, oldClock, OriginalRectangle);
            CheckOriginalSourcesStillInvalidate(oldPlayer, oldClock, probe);
            before = probe.Count;
            proposedPlayer.Volume = AdjustedVolume;
            Check(probe.Count == before, "The rejected recording must not observe its proposed player.");
        }
        finally
        {
            // The rejected recording left this collector empty; closing it explicitly retires the old drawing.
            replacement.Close();
            oldClock.Controller!.Remove();
        }
    }

    /// <summary>Frozen foreign players publish successfully and replacement retires both prior player and rectangle-clock observers.</summary>
    [Test]
    public void FrozenForeignPlayerReplacementRetiresPriorSourcesAndClock()
    {
        MediaPlayer? frozenPlayer = null;
        RunForeignOwner(() =>
        {
            frozenPlayer = new MediaPlayer { Volume = AdjustedVolume };
            frozenPlayer.Freeze();
        });
        var oldPlayer = new MediaPlayer();
        var oldClock = CreateRectangleClock();
        var replacementClock = CreateRectangleClock();
        var visual = new DrawingVisual();
        var probe = InvalidationProbe.ObserveVisual(visual);
        try
        {
            PublishVideo(visual, oldPlayer, oldClock);
            using (var replacement = visual.RenderOpen())
            {
                replacement.PushClip(OriginalClip);
                replacement.DrawVideo(frozenPlayer!, OriginalRectangle, replacementClock);
                replacement.Pop();
            }

            CheckPublishedVideo(visual, frozenPlayer!, replacementClock, OriginalRectangle);
            var before = probe.Count;
            oldPlayer.Volume = AdjustedVolume;
            SeekRectangle(oldClock, EarlierSeekMilliseconds);
            Check(probe.Count == before, "Replacement must retire both old player and old clock observers.");
            SeekRectangle(replacementClock, SeekMilliseconds);
            Check(probe.Count > before, "The successfully published rectangle clock must invalidate the visual.");
            using var replay = new DrawingRecorder();
            visual.RenderDrawing(replay);
            Check(((VideoDrawCommand)replay.Commands[VideoCommandIndex]).GetRectangle() == ReplacementRectangle, "Retained replay must evaluate the real replacement clock.");
            visual.RenderOpen().Close();
            before = probe.Count;
            SeekRectangle(replacementClock, EarlierSeekMilliseconds);
            Check(probe.Count == before, "An empty replacement must retire the current rectangle clock.");
            Check(frozenPlayer!.IsFrozen && HasExactStoredSetting(frozenPlayer.Volume, AdjustedVolume), "A foreign frozen source must remain readable after owner shutdown.");
        }
        finally
        {
            visual.RenderOpen().Close();
            oldClock.Controller!.Remove();
            replacementClock.Controller!.Remove();
        }
    }

    /// <summary>Real synchronous transport failure reentry cannot reopen an obsolete replacement source.</summary>
    /// <param name="closeBeforeFallback">Whether the user first closes, then explicitly starts its fallback source.</param>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public void ReentrantFailureKeepsLatestElementSourceAndManualIntent(bool closeBeforeFallback)
    {
        const int ExpectedOpenedEvents = 2;
        Uri original = new("file:///reentry-original.mp4");
        Uri obsolete = new("file:///reentry-obsolete.mp4");
        Uri fallback = new("file:///reentry-fallback.mp4");
        var provider = new FixtureProvider();
        using var providerScope = new ProviderScope(provider);
        var element = new MediaElement { LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual };
        using var probe = ElementReentryProbe.Observe(element, fallback, closeBeforeFallback);
        try
        {
            element.Source = original;
            PumpUntil(Dispatcher.CurrentDispatcher, () => probe.OpenedCount == 1);
            provider.Last!.RejectCommands = true;
            element.Source = obsolete;
            PumpUntil(Dispatcher.CurrentDispatcher, () => probe.OpenedCount == ExpectedOpenedEvents);
            Check(probe.FailedCount == 1, "The original session must produce one actual rejected-transport failure.");
            Check(probe.Failure is InvalidOperationException, "Reentry must follow the real provider command rejection rather than a fabricated callback.");
            Check(element.Source == fallback, "The latest user-selected fallback source must remain the element's committed public source.");
            Check(provider.LastRequest!.Source == fallback, "The actually opened provider source must match the latest reentrant fallback, not the obsolete outer source.");
            var expectedTransport = closeBeforeFallback ? MediaTransport.Play : MediaTransport.Pause;
            Check(provider.LastRequest.Transport == expectedTransport, "The actual fallback open must preserve the latest reentrant manual transport intent.");
            Check(element.HasVideo, "The fallback must publish actual natural video metadata through the real controller.");
            foreach (var request in provider.Requests)
            {
                Check(request.Source != obsolete, "The stale outer replacement must never reach an actual provider open request.");
            }
        }
        finally
        {
            element.Close();
            PumpUntil(Dispatcher.CurrentDispatcher, () => provider.Last?.Disposed is not false);
        }
    }

    /// <summary>Creates a finite paused clock whose aligned seeks have deterministic rectangle values.</summary>
    /// <returns>The actual public animation clock.</returns>
    private static AnimationClock CreateRectangleClock()
    {
        var timeline = new RectangleFixtureAnimation { Duration = new(TimeSpan.FromSeconds(DurationSeconds)) };
        var clock = timeline.CreateClock();
        clock.Controller!.Pause();
        return clock;
    }

    /// <summary>Publishes the original clipped video through a complete drawing transaction.</summary>
    /// <param name="visual">The retained drawing owner.</param>
    /// <param name="player">The original player identity.</param>
    /// <param name="clock">The original rectangle timing source.</param>
    private static void PublishVideo(DrawingVisual visual, MediaPlayer player, AnimationClock clock)
    {
        using var drawing = visual.RenderOpen();
        drawing.PushClip(OriginalClip);
        drawing.DrawVideo(player, OriginalRectangle, clock);
        drawing.Pop();
    }

    /// <summary>Checks retained command order, clipping and exact source identities through public replay.</summary>
    /// <param name="visual">The drawing owner.</param>
    /// <param name="player">The expected retained player.</param>
    /// <param name="clock">The expected retained clock.</param>
    /// <param name="rectangle">The exactly stored base rectangle.</param>
    private static void CheckPublishedVideo(DrawingVisual visual, MediaPlayer player, AnimationClock clock, Rect rectangle)
    {
        using var replay = new DrawingRecorder();
        visual.RenderDrawing(replay);
        Check(replay.Commands.Count == ExpectedRetainedCommands, "The published clip/video/pop commands must survive replacement failure.");
        Check(replay.Commands[0] is ClipDrawCommand clip && clip.Rect == OriginalClip, "The published clip must preserve its rectangle.");
        Check(replay.Commands[PopCommandIndex] is PopDrawCommand, "The published clip must retain its matching pop.");
        var video = (VideoDrawCommand)replay.Commands[VideoCommandIndex];
        Check(ReferenceEquals(video.Player, player), "Replay must preserve the published player identity.");
        Check(ReferenceEquals(video.RectangleClock, clock), "Replay must preserve the published rectangle clock identity.");
        Check(video.Rect == rectangle, "Replay must preserve the exactly stored video rectangle.");
    }

    /// <summary>Proves both original event sources remain attached after a rejected replacement.</summary>
    /// <param name="player">The originally published player.</param>
    /// <param name="clock">The originally published rectangle clock.</param>
    /// <param name="probe">The synchronous public invalidation count.</param>
    private static void CheckOriginalSourcesStillInvalidate(MediaPlayer player, AnimationClock clock, InvalidationProbe probe)
    {
        var before = probe.Count;
        player.Volume = AdjustedVolume;
        Check(probe.Count > before, "The original player must still invalidate after replacement rejection.");
        before = probe.Count;
        SeekRectangle(clock, EarlierSeekMilliseconds);
        Check(probe.Count > before, "The original rectangle clock must still invalidate after replacement rejection.");
    }

    /// <summary>Proves earlier proposed commands did not acquire observers during a rejected replacement.</summary>
    /// <param name="player">The uncommitted proposed player.</param>
    /// <param name="clock">The uncommitted proposed rectangle clock.</param>
    /// <param name="probe">The synchronous public invalidation count.</param>
    private static void CheckProposedSourcesAreDetached(MediaPlayer player, AnimationClock clock, InvalidationProbe probe)
    {
        var before = probe.Count;
        player.Volume = AdjustedVolume;
        SeekRectangle(clock, SeekMilliseconds);
        Check(probe.Count == before, "Neither proposed player nor proposed clock may invalidate the published visual.");
    }

    /// <summary>Publishes a paused rectangle clock seek without scheduling or wall-clock dependence.</summary>
    /// <param name="clock">The real rectangle clock.</param>
    /// <param name="milliseconds">The finite local seek offset.</param>
    private static void SeekRectangle(AnimationClock clock, int milliseconds) => clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(milliseconds), TimeSeekOrigin.BeginTime);

    /// <summary>Records the actual public boundary exception without hiding a missing failure.</summary>
    /// <param name="operation">The public operation expected to reject an invalid owner.</param>
    /// <returns>The actual failure, or null if the operation unexpectedly succeeds.</returns>
    private static Exception? CaptureFailure(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Runs foreign-owner setup on a finite separate dispatcher thread and propagates its real failure.</summary>
    /// <param name="operation">The foreign owner setup.</param>
    private static void RunForeignOwner(Action operation)
    {
        ExceptionDispatchInfo? failure = null;
        var owner = new Thread(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            try
            {
                operation();
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
            finally
            {
                dispatcher.InvokeShutdown();
            }
        }) { IsBackground = true };
        owner.Start();
        JoinOwner(owner);
        failure?.Throw();
    }

    /// <summary>Bounds foreign-owner completion instead of blocking indefinitely on a fixture error.</summary>
    /// <param name="owner">The fixture thread to join.</param>
    private static void JoinOwner(Thread owner)
    {
        if (owner.Join(TimeSpan.FromSeconds(ThreadWaitSeconds)))
        {
            return;
        }

        throw new TimeoutException("The foreign media owner did not complete before the fixture deadline.");
    }

    /// <summary>Checks exact binary storage of an assigned, finite media setting without accepting rounding drift.</summary>
    /// <param name="actual">The setting read through the public property.</param>
    /// <param name="expected">The finite nonzero value previously assigned to that property.</param>
    /// <returns>Whether the property's stored bits match the assigned setting exactly.</returns>
    private static bool HasExactStoredSetting(double actual, double expected) => BitConverter.DoubleToInt64Bits(actual) == BitConverter.DoubleToInt64Bits(expected);

    /// <summary>Checks computed geometry with a finite rounding tolerance.</summary>
    /// <param name="actual">The computed media layout.</param>
    /// <param name="expected">The mathematically expected aspect size.</param>
    private static void CheckSize(Size actual, Size expected)
    {
        Check(Math.Abs(actual.Width - expected.Width) <= LayoutTolerance, "Computed media width must preserve the expected aspect ratio.");
        Check(Math.Abs(actual.Height - expected.Height) <= LayoutTolerance, "Computed media height must preserve the expected aspect ratio.");
    }

    /// <summary>Fails one named behavioral requirement without a broad analyzer exception.</summary>
    /// <param name="condition">The observable requirement.</param>
    /// <param name="message">The scenario-specific failure.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Pumps finite owner work until the deterministic provider publishes its expected state.</summary>
    /// <param name="dispatcher">The owner dispatcher.</param>
    /// <param name="condition">The observable state requirement.</param>
    private static void PumpUntil(Dispatcher dispatcher, Func<bool> condition)
    {
        var started = Stopwatch.GetTimestamp();
        while (!condition())
        {
            if (Stopwatch.GetElapsedTime(started) > TimeSpan.FromSeconds(WaitSeconds))
            {
                throw new TimeoutException("The deterministic provider did not reach its expected state.");
            }

            dispatcher.Pump();
            _ = Thread.Yield();
        }
    }

    /// <summary>Selects a fallback from an actual failure callback and optionally performs a close/manual-play transition first.</summary>
    private sealed class ElementReentryProbe : IDisposable
    {
        /// <summary>The actual element whose synchronous source transition is observed.</summary>
        private readonly MediaElement _element;

        /// <summary>The independently selected fallback source.</summary>
        private readonly Uri _fallback;

        /// <summary>Whether the callback changes manual close/play intent as well as source.</summary>
        private readonly bool _closeBeforeFallback;

        /// <summary>Initializes a new instance of the <see cref="ElementReentryProbe"/> class.</summary>
        /// <param name="element">The real element.</param>
        /// <param name="fallback">The fallback source.</param>
        /// <param name="closeBeforeFallback">Whether the callback performs a close/manual-play transition.</param>
        private ElementReentryProbe(MediaElement element, Uri fallback, bool closeBeforeFallback)
        {
            _element = element;
            _fallback = fallback;
            _closeBeforeFallback = closeBeforeFallback;
        }

        /// <summary>Gets actual successful opened event count.</summary>
        internal int OpenedCount { get; private set; }

        /// <summary>Gets actual synchronous rejected-transport failure count.</summary>
        internal int FailedCount { get; private set; }

        /// <summary>Gets the actual provider/controller failure.</summary>
        internal Exception? Failure { get; private set; }

        /// <inheritdoc/>
        public void Dispose()
        {
            _element.MediaOpened -= OnOpened;
            _element.MediaFailed -= OnFailed;
        }

        /// <summary>Attaches a fully constructed probe to the real routed media events.</summary>
        /// <param name="element">The real element.</param>
        /// <param name="fallback">The independent fallback source.</param>
        /// <param name="closeBeforeFallback">Whether the callback changes close/play intent.</param>
        /// <returns>The scoped event observer.</returns>
        internal static ElementReentryProbe Observe(MediaElement element, Uri fallback, bool closeBeforeFallback)
        {
            var probe = new ElementReentryProbe(element, fallback, closeBeforeFallback);
            element.MediaOpened += probe.OnOpened;
            element.MediaFailed += probe.OnFailed;
            return probe;
        }

        /// <summary>Observes actual deferred metadata publication.</summary>
        /// <param name="sender">The real source.</param>
        /// <param name="args">The routed event arguments.</param>
        private void OnOpened(object sender, RoutedEventArgs args) => OpenedCount++;

        /// <summary>Changes source and optionally manual transport through public operations inside the real failure callback.</summary>
        /// <param name="sender">The real source.</param>
        /// <param name="args">The actual failure event arguments.</param>
        private void OnFailed(object? sender, ExceptionRoutedEventArgs args)
        {
            FailedCount++;
            Failure = args.ErrorException;
            if (_closeBeforeFallback)
            {
                _element.Close();
            }

            _element.Source = _fallback;
            if (!_closeBeforeFallback)
            {
                return;
            }

            _element.Play();
        }
    }

    /// <summary>Counts synchronous public visual invalidations without captured-local flow-analysis assumptions.</summary>
    private sealed class InvalidationProbe
    {
        /// <summary>Gets the number of public invalidation events observed.</summary>
        internal int Count { get; private set; }

        /// <summary>Attaches a fully constructed probe to the public invalidation source.</summary>
        /// <param name="visual">The public invalidation source.</param>
        /// <returns>The independent event count probe.</returns>
        internal static InvalidationProbe ObserveVisual(DrawingVisual visual)
        {
            var probe = new InvalidationProbe();
            visual.Invalidated += probe.Observe;
            return probe;
        }

        /// <summary>Counts one public invalidation.</summary>
        /// <param name="sender">The visual raising the event.</param>
        /// <param name="args">The event arguments.</param>
        private void Observe(object? sender, EventArgs args) => Count++;
    }

    /// <summary>Implements deterministic rectangle value generation through the public custom animation protocol.</summary>
    private sealed class RectangleFixtureAnimation : AnimationTimeline
    {
        /// <inheritdoc/>
        public override Type TargetPropertyType => typeof(Rect);

        /// <inheritdoc/>
        public override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock)
        {
            ArgumentNullException.ThrowIfNull(animationClock);
            animationClock.VerifyAccess();
            return animationClock.CurrentTime >= TimeSpan.FromMilliseconds(SeekMilliseconds) ? ReplacementRectangle : defaultOriginValue;
        }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new RectangleFixtureAnimation();
    }

    /// <summary>Restores the previous global provider even when a public scenario fails.</summary>
    private sealed class ProviderScope : IDisposable
    {
        /// <summary>The provider to restore when this fixture scope exits.</summary>
        private readonly IMediaProvider? _previous;

        /// <summary>Initializes a new instance of the <see cref="ProviderScope"/> class.</summary>
        /// <param name="provider">The provider used only by this fixture scope.</param>
        internal ProviderScope(IMediaProvider? provider)
        {
            _previous = MediaServices.Provider;
            MediaServices.Provider = provider;
        }

        /// <inheritdoc/>
        public void Dispose() => MediaServices.Provider = _previous;
    }

    /// <summary>Exposes protected media layout through a real MediaElement.</summary>
    private sealed class MeasurableElement : MediaElement
    {
        /// <summary>Measures natural media geometry under the supplied constraint.</summary>
        /// <param name="available">The available layout size.</param>
        /// <returns>The computed media size.</returns>
        internal Size MeasureMedia(Size available) => MeasureOverride(available);
    }

    /// <summary>Opens deterministic independent sessions through the public provider contract.</summary>
    private sealed class FixtureProvider : IMediaProvider
    {
        /// <summary>The most recently opened session, published across worker and owner threads.</summary>
        private FixtureSession? _last;

        /// <summary>Gets the most recently opened deterministic session.</summary>
        internal FixtureSession? Last => Volatile.Read(ref _last);

        /// <summary>Gets the actual request used to resolve the source URI.</summary>
        internal MediaOpenRequest? LastRequest { get; private set; }

        /// <summary>Gets actual independently opened source requests for reentrant source identity assertions.</summary>
        internal ConcurrentQueue<MediaOpenRequest> Requests { get; } = new();

        /// <inheritdoc/>
        public ValueTask<IMediaSession> OpenAsync(MediaOpenRequest request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            Requests.Enqueue(request);
            var session = new FixtureSession(request.SourceGeneration);
            Volatile.Write(ref _last, session);
            return ValueTask.FromResult<IMediaSession>(session);
        }
    }

    /// <summary>Records transport while producing bounded, cancellation-aware independent events.</summary>
    /// <param name="generation">The source generation allocated by the actual controller.</param>
    private sealed class FixtureSession(ulong generation) : IMediaSession
    {
        /// <summary>The bounded deterministic event queue capacity.</summary>
        private const int EventCapacity = 8;

        /// <summary>The bounded public provider event stream.</summary>
        private readonly Channel<MediaEvent> _events = Channel.CreateBounded<MediaEvent>(EventCapacity);

        /// <summary>The atomically published release state.</summary>
        private int _disposed;

        /// <inheritdoc/>
        public MediaMetadata Metadata { get; } = new(new(TimeSpan.FromSeconds(DurationSeconds)), VideoWidth, VideoHeight, false, true, true, true);

        /// <inheritdoc/>
        public MediaSnapshot InitialSnapshot { get; } = new(generation, 0, 1, MediaPlaybackState.Paused, TimeSpan.Zero, false, null, null);

        /// <summary>Gets the commands accepted by the deterministic transport.</summary>
        internal ConcurrentQueue<MediaCommand> Commands { get; } = new();

        /// <summary>Gets whether asynchronous release has completed.</summary>
        internal bool Disposed => Volatile.Read(ref _disposed) != 0;

        /// <summary>Gets the last transport actually accepted, without a LINQ allocation.</summary>
        internal MediaTransport LastTransport
        {
            get
            {
                var transport = MediaTransport.Pause;
                foreach (var command in Commands)
                {
                    transport = command.Transport;
                }

                return transport;
            }
        }

        /// <summary>Gets or sets whether a subsequent real transport command is rejected.</summary>
        internal bool RejectCommands { get; set; }

        /// <inheritdoc/>
        public MediaCommandResult TryCommand(MediaCommand command)
        {
            Commands.Enqueue(command);
            return RejectCommands ? MediaCommandResult.Busy : MediaCommandResult.Accepted;
        }

        /// <inheritdoc/>
        public async IAsyncEnumerable<MediaEvent> ReadEventsAsync([EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await foreach (var record in _events.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
            {
                yield return record;
            }
        }

        /// <inheritdoc/>
        public IMediaFrameLease? TryAcquireFrame() => null;

        /// <inheritdoc/>
        public void Cancel() => _ = _events.Writer.TryComplete();

        /// <inheritdoc/>
        public ValueTask DisposeAsync()
        {
            Volatile.Write(ref _disposed, 1);
            return ValueTask.CompletedTask;
        }
    }
}
