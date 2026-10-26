// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks replacement snapshots against independent native WPF controls.</summary>
[NotInParallel]
public sealed class AnimationReplacement297Tests
{
    /// <summary>The unmodified local base used by the native probe.</summary>
    private const double Raw = 10;

    /// <summary>The current proposal before a first animation is attached.</summary>
    private const double Current = 20;

    /// <summary>The animation's independently specified endpoint.</summary>
    private const double Endpoint = 100;

    /// <summary>The native old animation value at its midpoint.</summary>
    private const double OldMidpoint = 50;

    /// <summary>The native identity replacement value at its midpoint.</summary>
    private const double ReplacementMidpoint = 75;

    /// <summary>The native constrained replacement value at its midpoint.</summary>
    private const double ConstrainedMidpoint = 76.5;

    /// <summary>The native first animation midpoint after discarding a current proposal.</summary>
    private const double FirstMidpoint = 55;

    /// <summary>The independently selected aligned midpoint.</summary>
    private const int MidpointMilliseconds = 500;

    /// <summary>A cold replacement retains the effective snapshot before it first produces a value.</summary>
    /// <param name="distinct">Whether metadata adds one to every input.</param>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ColdReplacementRetainsEffectiveSnapshot(bool distinct)
    {
        var offset = distinct ? 1D : 0D;
        var target = new ReplacementOwner(offset);
        target.SetValue(ReplacementOwner.ValueProperty, Raw);
        var old = new DoubleAnimation(0, Endpoint, TimeSpan.FromSeconds(1)).CreateClock();
        target.ApplyAnimationClock(ReplacementOwner.ValueProperty, old);
        old.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(MidpointMilliseconds), TimeSeekOrigin.BeginTime);
        var replacement = ApplyReplacement(target);
        var pending = (Read(target), target.GetAnimationBaseValue(ReplacementOwner.ValueProperty), target.LastInput, replacement.CurrentState);
        old.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        var afterOldSeek = Read(target);
        replacement.Controller!.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        var first = Read(target);
        replacement.Controller.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(MidpointMilliseconds), TimeSeekOrigin.BeginTime);
        var midpoint = Read(target);
        target.ApplyAnimationClock(ReplacementOwner.ValueProperty, null);
        old.Controller.Remove();
        replacement.Controller.Remove();

        var expectedSnapshot = OldMidpoint + offset + offset;
        await Assert.That(pending.Item1).IsEqualTo(expectedSnapshot);
        await Assert.That(pending.Item2).IsEqualTo(distinct ? expectedSnapshot : Raw);
        await Assert.That(pending.LastInput).IsEqualTo(OldMidpoint + offset);
        await Assert.That(pending.CurrentState).IsEqualTo(ClockState.Stopped);
        await Assert.That(afterOldSeek).IsEqualTo(expectedSnapshot);
        await Assert.That(first).IsEqualTo(expectedSnapshot);
        await Assert.That(midpoint).IsEqualTo(distinct ? ConstrainedMidpoint : ReplacementMidpoint);
    }

    /// <summary>A first animation uses its real base rather than a discarded current modifier.</summary>
    /// <param name="distinct">Whether metadata adds one to every input.</param>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FirstAnimationDoesNotCaptureCurrentAsOrigin(bool distinct)
    {
        var offset = distinct ? 1D : 0D;
        var target = new ReplacementOwner(offset);
        target.SetValue(ReplacementOwner.ValueProperty, Raw);
        target.SetCurrentValue(ReplacementOwner.ValueProperty, Current);
        var clock = ApplyReplacement(target);
        var pending = Read(target);
        clock.Controller!.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        var first = Read(target);
        clock.Controller.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(MidpointMilliseconds), TimeSeekOrigin.BeginTime);
        var midpoint = Read(target);
        target.ApplyAnimationClock(ReplacementOwner.ValueProperty, null);
        clock.Controller.Remove();

        await Assert.That(pending).IsEqualTo(Raw + offset);
        await Assert.That(first).IsEqualTo(Raw + offset);
        await Assert.That(midpoint).IsEqualTo(FirstMidpoint + offset);
    }

    /// <summary>Removing a pending replacement publishes removal on the next actual frame.</summary>
    /// <param name="distinct">Whether metadata adds one to every input.</param>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PendingReplacementRemovalRestoresBase(bool distinct)
    {
        var offset = distinct ? 1D : 0D;
        double pending;
        double removed;
        double afterOldSeek;
        bool animated;
        using (var timing = new ClockTestTiming())
        {
            var target = new ReplacementOwner(offset);
            target.SetValue(ReplacementOwner.ValueProperty, Raw);
            var old = new DoubleAnimation(0, Endpoint, TimeSpan.FromSeconds(1)).CreateClock();
            target.ApplyAnimationClock(ReplacementOwner.ValueProperty, old);
            old.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(MidpointMilliseconds), TimeSeekOrigin.BeginTime);
            var replacement = ApplyReplacement(target);
            replacement.Controller!.Remove();
            pending = Read(target);
            timing.Frame();
            removed = Read(target);
            animated = target.HasAnimatedProperties;
            old.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
            afterOldSeek = Read(target);
            old.Controller.Remove();
            timing.Frame();
        }

        await Assert.That(pending).IsEqualTo(OldMidpoint + offset + offset);
        await Assert.That(removed).IsEqualTo(Raw + offset);
        await Assert.That(animated).IsFalse();
        await Assert.That(afterOldSeek).IsEqualTo(Raw + offset);
    }

    /// <summary>An obsolete pending clock cannot detach the replacement that owns the property.</summary>
    /// <param name="distinct">Whether metadata adds one to every input.</param>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ObsoleteReplacementRemovalPreservesLatest(bool distinct)
    {
        var offset = distinct ? 1D : 0D;
        double beforeRemoval;
        double afterObsoleteRemoval;
        double removed;
        bool stillAnimated;
        using (var timing = new ClockTestTiming())
        {
            var target = new ReplacementOwner(offset);
            target.SetValue(ReplacementOwner.ValueProperty, Raw);
            var old = new DoubleAnimation(0, Endpoint, TimeSpan.FromSeconds(1)).CreateClock();
            target.ApplyAnimationClock(ReplacementOwner.ValueProperty, old);
            old.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(MidpointMilliseconds), TimeSeekOrigin.BeginTime);
            var obsolete = ApplyReplacement(target);
            var latest = ApplyReplacement(target);
            beforeRemoval = Read(target);
            obsolete.Controller!.Remove();
            timing.Frame();
            afterObsoleteRemoval = Read(target);
            stillAnimated = target.HasAnimatedProperties;
            latest.Controller!.Remove();
            timing.Frame();
            removed = Read(target);
            old.Controller.Remove();
            timing.Frame();
        }

        await Assert.That(afterObsoleteRemoval).IsEqualTo(beforeRemoval);
        await Assert.That(stillAnimated).IsTrue();
        await Assert.That(removed).IsEqualTo(Raw + offset);
    }

    /// <summary>Attaches an actual cold To-only clock.</summary>
    /// <param name="target">The property owner.</param>
    /// <returns>The actual replacement clock.</returns>
    private static AnimationClock ApplyReplacement(ReplacementOwner target)
    {
        var clock = new DoubleAnimation(Endpoint, TimeSpan.FromSeconds(1)).CreateClock();
        target.ApplyAnimationClock(ReplacementOwner.ValueProperty, clock, HandoffBehavior.SnapshotAndReplace);
        return clock;
    }

    /// <summary>Reads the actual effective property value.</summary>
    /// <param name="target">The property owner.</param>
    /// <returns>The effective scalar.</returns>
    private static double Read(ReplacementOwner target) => (double)target.GetValue(ReplacementOwner.ValueProperty)!;

    /// <summary>Supplies independent identity or non-idempotent metadata.</summary>
    /// <param name="offset">The native-calibrated coercion offset.</param>
    private sealed class ReplacementOwner(double offset) : Animatable
    {
        /// <summary>The independently registered scalar property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Replacement297Value",
            typeof(double),
            typeof(ReplacementOwner),
            new(Raw, null, static (owner, value) => ((ReplacementOwner)owner).Coerce((double)value)));

        /// <summary>Gets the last actual metadata input.</summary>
        internal double LastInput { get; private set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new ReplacementOwner(offset);

        /// <summary>Records and constrains an actual effective input.</summary>
        /// <param name="value">The actual metadata input.</param>
        /// <returns>The constrained value.</returns>
        private double Coerce(double value)
        {
            LastInput = value;
            return value + offset;
        }
    }
}
