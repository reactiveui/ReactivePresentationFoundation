// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks parent-driven clock topology, clipping and control propagation.</summary>
public sealed class ClockTreeTests
{
    /// <summary>The forward group duration.</summary>
    private const int Seconds = 4;

    /// <summary>The delayed child duration.</summary>
    private const int ChildSeconds = 2;

    /// <summary>The fraction remaining after an early parent end.</summary>
    private const double Quarter = 0.25;

    /// <summary>The child midpoint progress.</summary>
    private const double Half = 0.5;

    /// <summary>Late media metadata resolves ancestor durations and root seeks reach media discontinuity hooks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MediaMetadataAndDiscontinuities()
    {
        using var timing = new ClockTestTiming();
        ParallelTimeline branch = new();
        branch.Children.Add(new MediaTimeline());
        ParallelTimeline timeline = new();
        timeline.Children.Add(branch);
        var root = timeline.CreateClock();
        try
        {
            var group = (ClockGroup)root.Children[0];
            var media = (MediaClock)group.Children[0];
            await Assert.That(root.NaturalDuration).IsEqualTo(Duration.Automatic);
            var resolve = typeof(Clock).GetMethod("ResolveMediaDuration", BindingFlags.Instance | BindingFlags.NonPublic)!;
            _ = resolve.Invoke(media, [new Duration(TimeSpan.FromSeconds(ChildSeconds))]);
            await Assert.That(root.NaturalDuration).IsEqualTo(new(TimeSpan.FromSeconds(ChildSeconds)));
            await Assert.That(group.NaturalDuration).IsEqualTo(root.NaturalDuration);
            var revision = typeof(MediaClock).GetProperty("DiscontinuityVersion", BindingFlags.Instance | BindingFlags.NonPublic)!;
            root.Controller!.Pause();
            timing.Frame();
            var before = (ulong)revision.GetValue(media)!;
            root.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(1), TimeSeekOrigin.BeginTime);
            await Assert.That(media.CurrentProgress).IsEqualTo(Half);
            await Assert.That((ulong)revision.GetValue(media)!).IsEqualTo(before + 1);
        }
        finally
        {
            root.Controller!.Remove();
            timing.Frame();
        }
    }

    /// <summary>Slip mode retains WPF's simple-root restrictions even without native media.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SlipRestrictions()
    {
        ParallelTimeline timeline = new() { SlipBehavior = SlipBehavior.Slip, AutoReverse = true };
        timeline.Children.Add(new DoubleAnimation(0, 1, TimeSpan.FromSeconds(Seconds)));
        await Assert.That(() => timeline.CreateClock()).Throws<NotSupportedException>();
        timeline.AutoReverse = false;
        ParallelTimeline parent = new();
        parent.Children.Add(timeline);
        await Assert.That(() => parent.CreateClock()).Throws<NotSupportedException>();
    }

    /// <summary>One root controller drives delayed child clocks and immutable snapshots.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DelayedChildrenAndSnapshot()
    {
        using var timing = new ClockTestTiming();
        DoubleAnimation child = new(0, 1, TimeSpan.FromSeconds(ChildSeconds)) { BeginTime = TimeSpan.FromSeconds(1) };
        ParallelTimeline timeline = new();
        timeline.Children.Add(child);
        var clock = timeline.CreateClock();
        try
        {
            var leaf = (AnimationClock)clock.Children[0];
            await Assert.That(ReferenceEquals(leaf.Parent, clock)).IsTrue();
            await Assert.That(leaf.Controller).IsNull();
            await Assert.That(leaf.HasControllableRoot).IsTrue();
            await Assert.That(clock.NaturalDuration).IsEqualTo(new(TimeSpan.FromSeconds(ChildSeconds + 1)));
            clock.Controller!.Pause();
            timing.Frame();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(ChildSeconds), TimeSeekOrigin.BeginTime);
            await Assert.That(leaf.CurrentProgress).IsEqualTo(Half);
            await Assert.That(leaf.IsPaused).IsTrue();
            child.To = Seconds;
            await Assert.That((double)leaf.GetCurrentValue(0D, 0D)).IsEqualTo(Half);
            clock.Controller.Stop();
            timing.Frame();
            await Assert.That(leaf.CurrentState).IsEqualTo(ClockState.Stopped);
        }
        finally
        {
            clock.Controller!.Remove();
            timing.Frame();
        }
    }

    /// <summary>Parent reversal changes child time and signed global speed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedReverseAndEarlyFill()
    {
        using var timing = new ClockTestTiming();
        ParallelTimeline nested = new() { Duration = TimeSpan.FromSeconds(Seconds) };
        nested.Children.Add(new DoubleAnimation(0, 1, TimeSpan.FromSeconds(Seconds)));
        ParallelTimeline timeline = new() { Duration = TimeSpan.FromSeconds(Seconds), AutoReverse = true };
        timeline.Children.Add(nested);
        var root = timeline.CreateClock();
        try
        {
            var branch = (ClockGroup)root.Children[0];
            var leaf = branch.Children[0];
            root.Controller!.SeekAlignedToLastTick(TimeSpan.FromSeconds(Seconds + 1), TimeSeekOrigin.BeginTime);
            await Assert.That(leaf.CurrentProgress).IsEqualTo(1 - Quarter);
            await Assert.That(leaf.CurrentGlobalSpeed).IsEqualTo(-1D);
            await Assert.That(ReferenceEquals(leaf.Parent, branch)).IsTrue();
        }
        finally
        {
            root.Controller!.Remove();
            timing.Frame();
        }

        ParallelTimeline clipped = new() { Duration = TimeSpan.FromSeconds(1) };
        clipped.Children.Add(new DoubleAnimation(0, 1, TimeSpan.FromSeconds(Seconds)));
        var clippedRoot = clipped.CreateClock();
        try
        {
            clippedRoot.Controller!.SkipToFill();
            timing.Frame();
            await Assert.That(clippedRoot.Children[0].CurrentState).IsEqualTo(ClockState.Filling);
            await Assert.That(clippedRoot.Children[0].CurrentProgress).IsEqualTo(Quarter);
        }
        finally
        {
            clippedRoot.Controller!.Remove();
            timing.Frame();
        }
    }

    /// <summary>Removal reaches descendant bindings and callback failures do not block siblings.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DescendantRemovalAndFailureIsolation()
    {
        using var timing = new ClockTestTiming();
        ParallelTimeline timeline = new() { Duration = TimeSpan.FromSeconds(Seconds) };
        timeline.Children.Add(new DoubleAnimation(0, 1, TimeSpan.FromSeconds(Seconds)));
        timeline.Children.Add(new DoubleAnimation(0, 1, TimeSpan.FromSeconds(Seconds)));
        var root = timeline.CreateClock();
        var removals = 0;
        root.Children[1].RemoveRequested += (_, _) => removals++;
        EventHandler failure = static (_, _) => throw new InvalidOperationException("Expected callback failure.");
        root.Children[0].CurrentTimeInvalidated += failure;
        try
        {
            await Assert.That(() => root.Controller!.SeekAlignedToLastTick(TimeSpan.FromSeconds(ChildSeconds), TimeSeekOrigin.BeginTime)).Throws<InvalidOperationException>();
            await Assert.That(root.Children[1].CurrentProgress).IsEqualTo(Half);
        }
        finally
        {
            root.Children[0].CurrentTimeInvalidated -= failure;
            root.Controller!.Remove();
            timing.Frame();
        }

        await Assert.That(removals).IsEqualTo(1);
    }
}
