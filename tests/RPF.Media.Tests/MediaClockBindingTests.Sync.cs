// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media.Animation;

namespace RPF.Media.Tests;

/// <content>The sync slip of the media clock: the clock follows the position of the player and reads it as its current time core.</content>
public sealed partial class MediaClockBindingTests
{
    /// <summary>The step of the virtual time in the sync tests.</summary>
    private const int SyncStepMilliseconds = 100;

    /// <summary>The clock advances by what the playing player advanced: a player that falls behind holds the clock, one that runs ahead moves it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClockFollowsThePlayerPositionWhileItPlays()
    {
        var seen = new SyncObservation();
        await Run((time, dispatcher) =>
        {
            var provider = InstallProvider();
            var clock = CreateClock();
            var player = new MediaPlayer { Clock = clock };
            AwaitOpened(provider, dispatcher);
            var session = provider.Last!;
            Advance(time, dispatcher, TimeSpan.FromMilliseconds(SyncStepMilliseconds));

            // The first position is not zero, so that the wait below ends only when the playing snapshot has arrived.
            var first = TimeSpan.FromMilliseconds(SyncStepMilliseconds);
            session.PublishPosition(first);
            PumpUntil(dispatcher, () => player.Position == first);
            Advance(time, dispatcher, TimeSpan.FromMilliseconds(SyncStepMilliseconds));
            Advance(time, dispatcher, TimeSpan.FromMilliseconds(SyncStepMilliseconds));
            seen.Free = clock.CurrentTime ?? TimeSpan.Zero;

            // The player reports less than the clock followed: it fell behind.
            var behind = first + TimeSpan.FromMilliseconds(1);
            session.PublishPosition(behind);
            PumpUntil(dispatcher, () => player.Position == behind);
            Advance(time, dispatcher, TimeSpan.FromMilliseconds(SyncStepMilliseconds));
            seen.Behind = clock.CurrentTime ?? TimeSpan.Zero;
            session.PublishPosition(TimeSpan.FromSeconds(StreamSeconds - 1));
            PumpUntil(dispatcher, () => player.Position == TimeSpan.FromSeconds(StreamSeconds - 1));
            Advance(time, dispatcher, TimeSpan.FromMilliseconds(SyncStepMilliseconds));
            seen.Ahead = clock.CurrentTime ?? TimeSpan.Zero;
            player.Close();
            AwaitClosed(session);
        });

        await Assert.That(seen.Behind).IsEqualTo(seen.Free);
        await Assert.That(seen.Ahead).IsGreaterThan(seen.Behind + TimeSpan.FromSeconds(1));
    }

    /// <summary>A protected read of the current time core returns the player position of an associated player.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurrentTimeCoreReturnsThePlayerPosition()
    {
        var seen = new SyncObservation();
        await Run((time, dispatcher) =>
        {
            var provider = InstallProvider();
            var timeline = new CoreProbeTimeline(ClockSource);
            var clock = (CoreProbeClock)timeline.CreateClock();
            var player = new MediaPlayer { Clock = clock };
            AwaitOpened(provider, dispatcher);
            var session = provider.Last!;
            Advance(time, dispatcher, TimeSpan.FromMilliseconds(SyncStepMilliseconds));
            session.PublishPosition(TimeSpan.FromSeconds(1), MediaPlaybackState.Paused);
            PumpUntil(dispatcher, () => player.Position == TimeSpan.FromSeconds(1));
            seen.Behind = clock.ReadCore();
            player.Close();
            AwaitClosed(session);
        });

        await Assert.That(seen.Behind).IsEqualTo(TimeSpan.FromSeconds(1));
    }

    /// <summary>A seek of the clock restarts the follow from the new traversal instead of jumping by the distance of the seek.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SeekRestartsTheFollowFromTheNewTraversal()
    {
        var seen = new SyncObservation();
        await Run((time, dispatcher) =>
        {
            var provider = InstallProvider();
            var clock = CreateClock();
            var player = new MediaPlayer { Clock = clock };
            AwaitOpened(provider, dispatcher);
            var session = provider.Last!;
            Advance(time, dispatcher, TimeSpan.FromMilliseconds(SyncStepMilliseconds));
            var first = TimeSpan.FromMilliseconds(SyncStepMilliseconds);
            session.PublishPosition(first);
            PumpUntil(dispatcher, () => player.Position == first);
            Advance(time, dispatcher, TimeSpan.FromMilliseconds(SyncStepMilliseconds));
            var target = TimeSpan.FromSeconds(StreamSeconds - 1);
            clock.Controller!.SeekAlignedToLastTick(target, TimeSeekOrigin.BeginTime);
            Advance(time, dispatcher, TimeSpan.FromMilliseconds(SyncStepMilliseconds));
            session.PublishPosition(target, MediaPlaybackState.Playing, true);
            PumpUntil(dispatcher, () => player.Position == target);
            Advance(time, dispatcher, TimeSpan.FromMilliseconds(SyncStepMilliseconds));
            seen.Ahead = clock.CurrentTime ?? TimeSpan.Zero;
            player.Close();
            AwaitClosed(session);
        });

        await Assert.That(seen.Ahead).IsLessThan(TimeSpan.FromSeconds(StreamSeconds));
        await Assert.That(seen.Ahead).IsGreaterThanOrEqualTo(TimeSpan.FromSeconds(StreamSeconds - 1));
    }

    /// <summary>The times the sync tests observed on the owner thread.</summary>
    private sealed class SyncObservation
    {
        /// <summary>Gets or sets the clock time before the player reports a position.</summary>
        internal TimeSpan Free { get; set; }

        /// <summary>Gets or sets the clock time after the player fell behind.</summary>
        internal TimeSpan Behind { get; set; }

        /// <summary>Gets or sets the clock time after the player ran ahead.</summary>
        internal TimeSpan Ahead { get; set; }
    }

    /// <summary>A media timeline whose clock exposes the protected current time core.</summary>
    /// <param name="source">The media source.</param>
    private sealed class CoreProbeTimeline(Uri source) : MediaTimeline(source)
    {
        /// <inheritdoc/>
        protected internal override Clock AllocateClock() => new CoreProbeClock(this);

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new CoreProbeTimeline(Source!);
    }

    /// <summary>A media clock that makes the protected current time core readable.</summary>
    private sealed class CoreProbeClock : MediaClock
    {
        /// <summary>Initializes a new instance of the <see cref="CoreProbeClock"/> class.</summary>
        /// <param name="media">The timeline.</param>
        internal CoreProbeClock(MediaTimeline media)
            : base(media)
        {
        }

        /// <summary>Reads the current time core.</summary>
        /// <returns>The time the clock reports.</returns>
        internal TimeSpan ReadCore() => GetCurrentTimeCore();
    }
}
