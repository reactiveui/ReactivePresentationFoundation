// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Windows.Media.Animation;
using RPF.Presentation;

namespace RPF.Media.Tests;

/// <summary>Verifies paint, video and clock observers share one retained drawing transaction.</summary>
public sealed class MixedDrawingTransactionTests
{
    /// <summary>The non-default exactly stored player volume.</summary>
    private const double AdjustedVolume = 0.75;

    /// <summary>The deterministic paused seek offset.</summary>
    private const int SeekMilliseconds = 250;

    /// <summary>The bounded foreign-owner fixture deadline.</summary>
    private const int ThreadWaitSeconds = 10;

    /// <summary>The small text size used without invoking a text renderer.</summary>
    private const int FontSize = 12;

    /// <summary>The one-pixel fixture image dimension.</summary>
    private const int ImageExtent = 1;

    /// <summary>The independently observed shared brush and owning pen.</summary>
    private const int SharedPaintNotifications = 2;

    /// <summary>The finite geometry stored by every fixture command.</summary>
    private static readonly Rect Rectangle = new(0, 0, ImageExtent, ImageExtent);

    /// <summary>A foreign stroke rejects the entire mixed proposal before observing any new resource.</summary>
    [Test]
    public void ForeignStrokeBrushPreservesPublishedMixedDrawing()
    {
        using var original = new Sources();
        using var proposed = new Sources();
        var foreignPen = CreateForeignPen();
        var visual = new DrawingVisual();
        var probe = new InvalidationProbe(visual);
        try
        {
            var published = PublishMixed(visual, original);
            using var replacement = visual.RenderOpen();
            RecordMixed(replacement, proposed);
            replacement.DrawRectangle(null, foreignPen, Rectangle);
            var before = probe.Count;
            var failure = CaptureFailure(replacement.Close);
            Check(failure is InvalidOperationException, "A foreign mutable stroke brush must reject a mixed drawing commit.");
            Check(probe.Count == before, "Rejected paint validation must not publish an invalidation.");
            CheckReplayIdentity(visual, published);
            CheckAllSourcesInvalidate(original, probe);
            before = probe.Count;
            ChangeSources(proposed);
            Check(probe.Count == before, "Rejected paint validation must leave proposed brush, player and clock observers detached.");
        }
        finally
        {
            visual.RenderOpen().Close();
        }
    }

    /// <summary>A reserved player's real Changed accessor failure rolls back earlier paint, player and clock observers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReservedPlayerRollsBackStagedMixedObservers()
    {
        var original = new Sources();
        var proposed = new Sources();
        var visual = new DrawingVisual();
        var probe = new InvalidationProbe(visual);
        bool canFreeze;
        Exception? failure;
        bool preservedPublication;
        bool replayPreserved;
        int brushInvalidations;
        int playerInvalidations;
        int clockInvalidations;
        int proposedInvalidations;
        try
        {
            var published = PublishMixed(visual, original);
            using var replacement = visual.RenderOpen();
            RecordMixed(replacement, proposed);
            var reserved = new ReservedPlayer();
            _ = reserved.GetValue(ReservedPlayer.FallbackProperty);
            reserved.Attempt = replacement.Close;
            replacement.DrawVideo(reserved, Rectangle);
            var before = probe.Count;
            canFreeze = reserved.CanFreeze;
            failure = reserved.Failure;
            preservedPublication = probe.Count == before;
            replayPreserved = ReplayMatches(visual, published);
            before = probe.Count;
            original.Brush.Color = Colors.Blue;
            brushInvalidations = probe.Count - before;
            before = probe.Count;
            original.Player.Volume = AdjustedVolume;
            playerInvalidations = probe.Count - before;
            before = probe.Count;
            original.Clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(SeekMilliseconds), TimeSeekOrigin.BeginTime);
            clockInvalidations = probe.Count - before;
            before = probe.Count;
            ChangeSources(proposed);
            reserved.Volume = AdjustedVolume;
            proposedInvalidations = probe.Count - before;
        }
        finally
        {
            visual.RenderOpen().Close();
            original.Dispose();
            proposed.Dispose();
        }

        await Assert.That(canFreeze).IsFalse();
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(failure?.Message).IsEqualTo("A frozen or reserved Freezable cannot be modified.");
        await Assert.That(preservedPublication).IsTrue();
        await Assert.That(replayPreserved).IsTrue();
        await Assert.That(brushInvalidations).IsEqualTo(SharedPaintNotifications);
        await Assert.That(playerInvalidations).IsGreaterThan(0);
        await Assert.That(clockInvalidations).IsGreaterThan(0);
        await Assert.That(proposedInvalidations).IsEqualTo(0);
    }

    /// <summary>A throwing publication callback preserves the new mixed drawing and retires every old source.</summary>
    [Test]
    public void ThrowingPublicationRetiresEveryPreviousMixedObserver()
    {
        using var original = new Sources();
        using var proposed = new Sources();
        var visual = new DrawingVisual();
        var probe = new InvalidationProbe(visual);
        var callbackFailure = new InvalidOperationException("publication fixture failure");
        EventHandler throwing = (_, _) => throw callbackFailure;
        try
        {
            _ = PublishMixed(visual, original);
            using var replacement = visual.RenderOpen();
            RecordMixed(replacement, proposed);
            var published = SnapshotCommands(replacement);
            visual.Invalidated += throwing;
            var failure = CaptureFailure(replacement.Close);
            visual.Invalidated -= throwing;
            Check(ReferenceEquals(failure, callbackFailure), "Publication must preserve the actual first callback failure.");
            CheckReplayIdentity(visual, published);
            var before = probe.Count;
            ChangeSources(original);
            Check(probe.Count == before, "A throwing publication callback must not retain any previous brush, player or clock observer.");
            CheckAllSourcesInvalidate(proposed, probe);
            visual.RenderOpen().Close();
            before = probe.Count;
            proposed.Brush.Color = Colors.Green;
            proposed.Player.Volume = 1;
            proposed.Clock.Controller!.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
            Check(probe.Count == before, "An empty replacement must retire all newly published mixed sources.");
        }
        finally
        {
            visual.Invalidated -= throwing;
            visual.RenderOpen().Close();
        }
    }

    /// <summary>Generic replay retains command identity and observes shared brush and pen identities once each.</summary>
    [Test]
    public void ReplayPreservesAllCommandsAndObservesSharedPaint()
    {
        using var sources = new Sources();
        var visual = new DrawingVisual();
        var probe = new InvalidationProbe(visual);
        try
        {
            using var drawing = visual.RenderOpen();
            RecordMixed(drawing, sources);
            var formatted = new FormattedText("formatted", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new("fixture"), FontSize, sources.Brush);
            drawing.DrawText(formatted, default);
            drawing.DrawImage(new RgbaBitmapSource(ImageExtent, ImageExtent, [byte.MaxValue, 0, 0, byte.MaxValue]), Rectangle);
            drawing.DrawVisual(new ContainerVisual());
            var published = SnapshotCommands(drawing);
            drawing.Close();
            CheckReplayIdentity(visual, published);
            var before = probe.Count;
            sources.Brush.Color = Colors.Blue;
            Check(probe.Count == before + SharedPaintNotifications, "The shared brush and its owning pen must each invalidate once.");
        }
        finally
        {
            visual.RenderOpen().Close();
        }
    }

    /// <summary>Records distinct command types that share the same mutable paint identity.</summary>
    /// <param name="drawing">The uncommitted collector.</param>
    /// <param name="sources">The live source identities.</param>
    private static void RecordMixed(DrawingContext drawing, Sources sources)
    {
        drawing.PushClip(Rectangle);
        drawing.DrawRectangle(sources.Brush, new(sources.Brush, 1), Rectangle);
        drawing.DrawText("plain", sources.Brush, FontSize, default);
        drawing.DrawVideo(sources.Player, Rectangle, sources.Clock);
        drawing.Pop();
    }

    /// <summary>Publishes a complete mixed transaction and returns its actual retained command identities.</summary>
    /// <param name="visual">The drawing owner.</param>
    /// <param name="sources">The mutable live resources.</param>
    /// <returns>The original commands for identity-based public replay checks.</returns>
    private static DrawCommand[] PublishMixed(DrawingVisual visual, Sources sources)
    {
        using var drawing = visual.RenderOpen();
        RecordMixed(drawing, sources);
        return SnapshotCommands(drawing);
    }

    /// <summary>Copies actual recorded command identities in their original order without reconstructing commands.</summary>
    /// <param name="drawing">The collector whose commands are retained.</param>
    /// <returns>The command identity snapshot.</returns>
    private static DrawCommand[] SnapshotCommands(DrawingContext drawing)
    {
        var commands = ((DrawingRecorder)drawing).Commands;
        var snapshot = new DrawCommand[commands.Count];
        for (var index = 0; index < commands.Count; index++)
        {
            snapshot[index] = commands[index];
        }

        return snapshot;
    }

    /// <summary>Verifies every command survives replay in the exact retained order.</summary>
    /// <param name="visual">The retained owner.</param>
    /// <param name="expected">The successfully published identities.</param>
    private static void CheckReplayIdentity(DrawingVisual visual, DrawCommand[] expected)
    {
        using var replay = new DrawingRecorder();
        visual.RenderDrawing(replay);
        Check(replay.Commands.Count == expected.Length, "Replay must retain all published commands.");
        for (var index = 0; index < expected.Length; index++)
        {
            Check(ReferenceEquals(replay.Commands[index], expected[index]), "Replay must retain each command identity and order.");
        }
    }

    /// <summary>Checks retained command identities without making assertions on the dispatcher thread.</summary>
    /// <param name="visual">The retained owner.</param>
    /// <param name="expected">The successfully published identities.</param>
    /// <returns>Whether replay retains each identity in order.</returns>
    private static bool ReplayMatches(DrawingVisual visual, DrawCommand[] expected)
    {
        using var replay = new DrawingRecorder();
        visual.RenderDrawing(replay);
        if (replay.Commands.Count != expected.Length)
        {
            return false;
        }

        for (var index = 0; index < expected.Length; index++)
        {
            if (!ReferenceEquals(replay.Commands[index], expected[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Changes each independently mutable source to prove it has no uncommitted observer.</summary>
    /// <param name="sources">The uncommitted or retired resources.</param>
    private static void ChangeSources(Sources sources)
    {
        sources.Brush.Color = Colors.Blue;
        sources.Player.Volume = AdjustedVolume;
        sources.Clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(SeekMilliseconds), TimeSeekOrigin.BeginTime);
    }

    /// <summary>Proves each current resource independently invalidates its owner.</summary>
    /// <param name="sources">The successfully published resources.</param>
    /// <param name="probe">The public invalidation count.</param>
    private static void CheckAllSourcesInvalidate(Sources sources, InvalidationProbe probe)
    {
        var before = probe.Count;
        sources.Brush.Color = Colors.Blue;
        Check(probe.Count == before + SharedPaintNotifications, "The current brush and pen observers must remain attached exactly once each.");
        before = probe.Count;
        sources.Player.Volume = AdjustedVolume;
        Check(probe.Count > before, "The current player observer must remain attached.");
        before = probe.Count;
        sources.Clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(SeekMilliseconds), TimeSeekOrigin.BeginTime);
        Check(probe.Count > before, "The current rectangle clock observer must remain attached.");
    }

    /// <summary>Creates a genuinely foreign mutable pen graph and shuts down its creator dispatcher.</summary>
    /// <returns>The inaccessible mutable paint resource.</returns>
    private static Pen CreateForeignPen()
    {
        Pen? pen = null;
        ExceptionDispatchInfo? failure = null;
        var owner = new Thread(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            try
            {
                pen = new(new SolidColorBrush(Colors.Red), 1);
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
        if (!owner.Join(TimeSpan.FromSeconds(ThreadWaitSeconds)))
        {
            throw new TimeoutException("The foreign brush owner did not complete before the fixture deadline.");
        }

        failure?.Throw();
        return pen!;
    }

    /// <summary>Captures the actual public boundary failure.</summary>
    /// <param name="operation">The failing public operation.</param>
    /// <returns>The actual failure, or null if it unexpectedly succeeded.</returns>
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

    /// <summary>Fails one observable transaction requirement.</summary>
    /// <param name="condition">The required behavior.</param>
    /// <param name="message">The failure explanation.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Owns independent mutable paint, video and real paused timing sources for one drawing.</summary>
    private sealed class Sources : IDisposable
    {
        /// <summary>The finite rectangle animation duration.</summary>
        private const int DurationSeconds = 2;

        /// <summary>Initializes a new instance of the <see cref="Sources"/> class.</summary>
        internal Sources()
        {
            Clock = new RectangleFixtureAnimation { Duration = new(TimeSpan.FromSeconds(DurationSeconds)) }.CreateClock();
            Clock.Controller!.Pause();
        }

        /// <summary>Gets the mutable retained paint identity.</summary>
        internal SolidColorBrush Brush { get; } = new(Colors.Red);

        /// <summary>Gets the closed independent player identity.</summary>
        internal MediaPlayer Player { get; } = new();

        /// <summary>Gets the real rectangle timing identity.</summary>
        internal AnimationClock Clock { get; }

        /// <inheritdoc/>
        public void Dispose() => Clock.Controller!.Remove();
    }

    /// <summary>Attempts the commit while a previously observed fallback is captured for freezing.</summary>
    private sealed class ReservedPlayer : MediaPlayer
    {
        /// <summary>Identifies an unassigned fallback captured during freeze feasibility.</summary>
        internal static readonly DependencyProperty FallbackProperty = DependencyProperty.Register("Fallback", typeof(object), typeof(ReservedPlayer));

        /// <summary>Gets or sets the commit attempted inside the reservation.</summary>
        internal Action? Attempt { get; set; }

        /// <summary>Gets the first actual event-staging failure.</summary>
        internal Exception? Failure { get; private set; }

        /// <inheritdoc/>
        protected override object? ResolveFallbackValue(DependencyProperty dependencyProperty)
        {
            if (ReferenceEquals(dependencyProperty, FallbackProperty) && Attempt is { } attempt)
            {
                Attempt = null;
                Failure = CaptureFailure(attempt);
            }

            return base.ResolveFallbackValue(dependencyProperty);
        }

        /// <inheritdoc/>
        protected override bool FreezeCore(bool isChecking) => false;

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new ReservedPlayer();
    }

    /// <summary>Generates rectangles through the genuine custom animation protocol.</summary>
    private sealed class RectangleFixtureAnimation : AnimationTimeline
    {
        /// <inheritdoc/>
        public override Type TargetPropertyType => typeof(Rect);

        /// <inheritdoc/>
        public override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock)
        {
            ArgumentNullException.ThrowIfNull(animationClock);
            animationClock.VerifyAccess();
            return defaultOriginValue;
        }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new RectangleFixtureAnimation();
    }

    /// <summary>Counts synchronous invalidation through mutable probe state.</summary>
    private sealed class InvalidationProbe
    {
        /// <summary>Initializes a new instance of the <see cref="InvalidationProbe"/> class.</summary>
        /// <param name="visual">The public event source.</param>
        internal InvalidationProbe(DrawingVisual visual) => visual.Invalidated += Observe;

        /// <summary>Gets the number of observed public invalidations.</summary>
        internal int Count { get; private set; }

        /// <summary>Records one public invalidation.</summary>
        /// <param name="sender">The invalidated visual.</param>
        /// <param name="args">The event arguments.</param>
        private void Observe(object? sender, EventArgs args) => Count++;
    }
}
