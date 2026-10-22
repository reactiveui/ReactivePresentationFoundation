// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks group defaults, markup ownership and natural duration resolution.</summary>
public sealed class ParallelTimelineTests
{
    /// <summary>The child forward duration.</summary>
    private const int Seconds = 2;

    /// <summary>The repetition and speed multiplier.</summary>
    private const double Multiplier = 2;

    /// <summary>Children are per-owner mutable resources and group clones own independent graphs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsCopiesAndMarkup()
    {
        ParallelTimeline first = new();
        ParallelTimeline second = new();
        await Assert.That(ReferenceEquals(first.Children, second.Children)).IsFalse();
        await Assert.That(first.SlipBehavior).IsEqualTo(SlipBehavior.Grow);
        await Assert.That(() => first.SlipBehavior = (SlipBehavior)int.MaxValue).Throws<ArgumentException>();
        DoubleAnimation child = new() { To = 1 };
        IAddChild markup = first;
        markup.AddChild(child);
        await Assert.That(() => markup.AddChild(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => markup.AddChild("invalid")).Throws<ArgumentException>();
        await Assert.That(() => markup.AddText(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => markup.AddText(" ")).Throws<InvalidOperationException>();
        var clone = first.Clone();
        child.To = 0;
        await Assert.That(((DoubleAnimation)clone.Children[0]).To).IsEqualTo(1D);
        var frozen = (ParallelTimeline)first.GetAsFrozen();
        await Assert.That(frozen.Children.IsFrozen).IsTrue();
        await Assert.That(frozen.Children[0].IsFrozen).IsTrue();
        await Assert.That(() => ((IAddChild)frozen).AddChild(new DoubleAnimation())).Throws<InvalidOperationException>();
    }

    /// <summary>Natural duration includes delay, speed, reverse playback and repetition, and skips disabled children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EffectiveChildEndAndDisabledChildren()
    {
        ParallelTimeline timeline = new();
        timeline.Children.Add(new DoubleAnimation(0, 1, TimeSpan.FromSeconds(Seconds))
        {
            BeginTime = TimeSpan.FromSeconds(1),
            AutoReverse = true,
            RepeatBehavior = new(Multiplier),
            SpeedRatio = Multiplier,
        });
        timeline.Children.Add(new DoubleAnimation { BeginTime = null, Duration = Duration.Forever });
        timeline.BeginTime = null;
        var clock = timeline.CreateClock(false);
        await Assert.That(clock.NaturalDuration).IsEqualTo(new(TimeSpan.FromSeconds(Seconds + Seconds + 1)));
        await Assert.That(clock.Controller).IsNull();
        await Assert.That(((ClockGroup)clock).Children[0].HasControllableRoot).IsFalse();
    }

    /// <summary>Unresolved children yield Automatic, with Forever taking precedence.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnresolvedAndForeverPrecedence()
    {
        ParallelTimeline timeline = new();
        timeline.Children.Add(new UnresolvedTimeline());
        var clock = timeline.CreateClock();
        try
        {
            await Assert.That(clock.NaturalDuration).IsEqualTo(Duration.Automatic);
        }
        finally
        {
            clock.Controller!.Remove();
        }

        timeline.Children.Add(new DoubleAnimation { Duration = Duration.Forever });
        clock = timeline.CreateClock();
        try
        {
            await Assert.That(clock.NaturalDuration).IsEqualTo(Duration.Forever);
        }
        finally
        {
            clock.Controller!.Remove();
        }

        timeline.Children = null!;
        clock = timeline.CreateClock();
        await Assert.That(clock.Children.Count).IsEqualTo(0);
        clock.Controller!.Remove();
    }

    /// <summary>Leaves its content-dependent duration unresolved.</summary>
    private sealed class UnresolvedTimeline : Timeline
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new UnresolvedTimeline();
    }
}
