// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Media.Tests;

/// <content>Rejected timelines of a slipping clock, slip while the media buffers, and the buffering and script command events of the player.</content>
public sealed partial class MediaClockBindingTests
{
    /// <summary>The step of the virtual time while a leg is played.</summary>
    private const int LegStepMilliseconds = 100;

    /// <summary>The acceleration or deceleration ratio of the rejected timelines.</summary>
    private const double HalfRatio = 0.5;

    /// <summary>The number of steps of the buffering stall.</summary>
    private const int StallSteps = 20;

    /// <summary>The buffering progress the fixture reports.</summary>
    private const double ReportedBufferingProgress = 0.25;

    /// <summary>The download progress the fixture reports.</summary>
    private const double ReportedDownloadProgress = 0.5;

    /// <summary>The timing properties a slipping clock rejects.</summary>
    public enum RejectedTiming
    {
        /// <summary>The timeline reverses.</summary>
        AutoReverse,

        /// <summary>The timeline accelerates.</summary>
        Acceleration,

        /// <summary>The timeline decelerates.</summary>
        Deceleration,
    }

    /// <summary>A media timeline with AutoReverse, an acceleration ratio or a deceleration ratio cannot slip: the clock is rejected as in WPF.</summary>
    /// <param name="kind">The property of the media timeline that is set.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(RejectedTiming.AutoReverse)]
    [Arguments(RejectedTiming.Acceleration)]
    [Arguments(RejectedTiming.Deceleration)]
    public async Task OwnComplexTimingIsRejected(RejectedTiming kind)
    {
        Exception? failure = null;
        await Run((_, _) => failure = Capture(() => Apply(new MediaTimeline(ClockSource), kind).CreateClock()));

        await Assert.That(failure).IsTypeOf<NotSupportedException>();
        await Assert.That(failure!.Message).IsEqualTo("CanSlip is supported only on timelines without AutoReverse, AccelerationRatio, or DecelerationRatio.");
    }

    /// <summary>A parent with AutoReverse, an acceleration ratio or a deceleration ratio rejects a slipping child.</summary>
    /// <param name="kind">The property of the parent that is set.</param>
    /// <param name="storyboard">Whether the parent is a storyboard instead of a parallel timeline.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(RejectedTiming.AutoReverse, false)]
    [Arguments(RejectedTiming.Acceleration, false)]
    [Arguments(RejectedTiming.Deceleration, false)]
    [Arguments(RejectedTiming.AutoReverse, true)]
    [Arguments(RejectedTiming.Acceleration, true)]
    [Arguments(RejectedTiming.Deceleration, true)]
    public async Task ParentComplexTimingIsRejected(RejectedTiming kind, bool storyboard)
    {
        Exception? failure = null;
        await Run((_, _) => failure = Capture(() => CreateParent(kind, storyboard, TimeSpan.Zero).CreateClock()));

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(failure!.Message).IsEqualTo("Clocks with CanSlip cannot have parents or ancestors with AutoReverse, AccelerationRatio, or DecelerationRatio.");
    }

    /// <summary>A zero duration, or a child without begin time, is not rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClocksThatDoNotSlipAreNotRejected()
    {
        Exception? zeroDuration = null;
        Exception? withoutBeginTime = null;
        await Run((_, _) =>
        {
            var empty = new MediaTimeline(ClockSource) { AutoReverse = true, Duration = TimeSpan.Zero };
            zeroDuration = Capture(() => empty.CreateClock());
            withoutBeginTime = Capture(static () => CreateParent(RejectedTiming.AutoReverse, false, null).CreateClock());
        });

        await Assert.That(zeroDuration).IsNull();
        await Assert.That(withoutBeginTime).IsNull();
    }

    /// <summary>The clock slips while the provider reports that the media buffers and goes on when the media plays.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClockSlipsWhileTheMediaBuffers()
    {
        var seen = new SlipObservation();
        await Run((time, dispatcher) =>
        {
            var provider = InstallProvider();
            var clock = CreateClock();
            var player = new MediaPlayer { Clock = clock };
            AwaitOpened(provider, dispatcher);
            var session = provider.Last!;
            Advance(time, dispatcher, TimeSpan.FromMilliseconds(LegStepMilliseconds));
            session.PublishRecord(MediaEventKind.State, true);
            PumpUntil(dispatcher, () => player.IsBuffering);
            Advance(time, dispatcher, TimeSpan.FromMilliseconds(LegStepMilliseconds));
            seen.Held = clock.CurrentTime ?? TimeSpan.Zero;
            for (var step = 0; step < StallSteps; step++)
            {
                Advance(time, dispatcher, TimeSpan.FromMilliseconds(LegStepMilliseconds));
            }

            seen.AfterStall = clock.CurrentTime ?? TimeSpan.Zero;
            session.PublishRecord(MediaEventKind.State, false);
            PumpUntil(dispatcher, () => !player.IsBuffering);
            Advance(time, dispatcher, TimeSpan.FromMilliseconds(LegStepMilliseconds));
            Advance(time, dispatcher, TimeSpan.FromMilliseconds(LegStepMilliseconds));
            seen.Resumed = clock.CurrentTime ?? TimeSpan.Zero;
            player.Close();
            AwaitClosed(session);
        });

        await Assert.That(seen.AfterStall).IsEqualTo(seen.Held);
        await Assert.That(seen.Resumed).IsGreaterThan(seen.AfterStall);
    }

    /// <summary>Buffering edges, progress and script commands of the provider reach the player events and properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlayerRaisesBufferingAndScriptCommandEvents()
    {
        var seen = new EventObservation();
        await Run((time, dispatcher) =>
        {
            var provider = InstallProvider();
            var player = new MediaPlayer { Clock = CreateClock() };
            player.BufferingStarted += (_, _) => seen.Started++;
            player.BufferingEnded += (_, _) => seen.Ended++;
            player.ScriptCommand += (_, args) => seen.Commands.Add((args.ParameterType, args.ParameterValue));
            AwaitOpened(provider, dispatcher);
            var session = provider.Last!;
            Advance(time, dispatcher, TimeSpan.FromMilliseconds(LegStepMilliseconds));
            session.PublishRecord(MediaEventKind.State, true);
            PumpUntil(dispatcher, () => seen.Started == 1);
            seen.BufferingProgress = player.BufferingProgress;
            seen.DownloadProgress = player.DownloadProgress;
            session.PublishRecord(MediaEventKind.ScriptCommand, true, "TEXT", "caption");
            PumpUntil(dispatcher, () => seen.Commands.Count == 1);
            session.PublishRecord(MediaEventKind.State, false);
            PumpUntil(dispatcher, () => seen.Ended == 1);
            player.Close();
            AwaitClosed(session);
        });

        await Assert.That(seen.Started).IsEqualTo(1);
        await Assert.That(seen.Ended).IsEqualTo(1);
        await Assert.That(seen.BufferingProgress).IsEqualTo(ReportedBufferingProgress);
        await Assert.That(seen.DownloadProgress).IsEqualTo(ReportedDownloadProgress);
        await Assert.That(seen.Commands.Count).IsEqualTo(1);
        await Assert.That(seen.Commands[0].Type).IsEqualTo("TEXT");
        await Assert.That(seen.Commands[0].Value).IsEqualTo("caption");
    }

    /// <summary>Sets one of the properties a slipping clock does not support.</summary>
    /// <param name="timeline">The timeline.</param>
    /// <param name="kind">The property.</param>
    /// <returns>The timeline that was passed in, changed.</returns>
    private static Timeline Apply(Timeline timeline, RejectedTiming kind)
    {
        timeline.AutoReverse = kind == RejectedTiming.AutoReverse;
        timeline.AccelerationRatio = kind == RejectedTiming.Acceleration ? HalfRatio : 0;
        timeline.DecelerationRatio = kind == RejectedTiming.Deceleration ? HalfRatio : 0;
        return timeline;
    }

    /// <summary>Creates a parent that holds a media timeline.</summary>
    /// <param name="kind">The property set on the parent.</param>
    /// <param name="storyboard">Whether the parent is a storyboard.</param>
    /// <param name="childBegin">The begin time of the media timeline.</param>
    /// <returns>The parent.</returns>
    private static ParallelTimeline CreateParent(RejectedTiming kind, bool storyboard, TimeSpan? childBegin)
    {
        ParallelTimeline parent = storyboard ? new Storyboard() : new ParallelTimeline();
        _ = Apply(parent, kind);
        parent.Children.Add(new MediaTimeline(ClockSource) { BeginTime = childBegin });
        return parent;
    }

    /// <summary>What the slip test observed on the owner thread.</summary>
    private sealed class SlipObservation
    {
        /// <summary>Gets or sets the clock time when the stall began.</summary>
        internal TimeSpan Held { get; set; }

        /// <summary>Gets or sets the clock time after the stall.</summary>
        internal TimeSpan AfterStall { get; set; }

        /// <summary>Gets or sets the clock time after the media played again.</summary>
        internal TimeSpan Resumed { get; set; }
    }

    /// <summary>What the event test observed on the owner thread.</summary>
    private sealed class EventObservation
    {
        /// <summary>Gets the script commands the player raised.</summary>
        internal List<(string Type, string Value)> Commands { get; } = [];

        /// <summary>Gets or sets the number of buffering starts.</summary>
        internal int Started { get; set; }

        /// <summary>Gets or sets the number of buffering ends.</summary>
        internal int Ended { get; set; }

        /// <summary>Gets or sets the buffering progress during the stall.</summary>
        internal double BufferingProgress { get; set; }

        /// <summary>Gets or sets the download progress during the stall.</summary>
        internal double DownloadProgress { get; set; }
    }
}
