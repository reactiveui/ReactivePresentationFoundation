// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies cached animation reads without adding timeline callbacks.</summary>
public sealed partial class CurrentValueAnimation296Tests
{
    /// <summary>Current assignment and explicit coercion do not reevaluate a cached timeline.</summary>
    /// <param name="fault">Whether reevaluation would throw.</param>
    /// <returns>The asynchronous assertions over synchronous observations.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CurrentAndCoercionReadCachedAnimation(bool fault)
    {
        var target = new SolidColorBrush { Opacity = Raw };
        AttachCountingAnimation(target);
        var failure = fault ? new InvalidOperationException("animation-evaluation-sentinel") : null;
        CountingAnimation.Evaluations = 0;
        CountingAnimation.Failure = failure;
        AnimationSnapshot current;
        AnimationSnapshot coercedCurrent;
        AnimationSnapshot equal;
        AnimationSnapshot coercedEqual;
        AnimationSnapshot invalidated;
        try
        {
            current = ObserveAnimation(target, () => target.SetCurrentValue(Brush.OpacityProperty, Proposed));
            coercedCurrent = ObserveAnimation(target, () => target.CoerceValue(Brush.OpacityProperty));
            equal = ObserveAnimation(target, () => target.SetCurrentValue(Brush.OpacityProperty, Animated));
            coercedEqual = ObserveAnimation(target, () => target.CoerceValue(Brush.OpacityProperty));
            invalidated = ObserveAnimation(target, () => target.InvalidateProperty(Brush.OpacityProperty));
        }
        finally
        {
            CountingAnimation.Failure = null;
            target.ApplyAnimationClock(Brush.OpacityProperty, null);
        }

        foreach (var snapshot in new[] { current, coercedCurrent, equal, coercedEqual })
        {
            await Assert.That(snapshot.Error).IsNull();
            await Assert.That(snapshot.Evaluations).IsEqualTo(0);
            await Assert.That(snapshot.ReadEvaluations).IsEqualTo(0);
        }

        await Assert.That(current.Effective).IsEqualTo(Proposed);
        await Assert.That(current.BaseValue).IsEqualTo(Proposed);
        await Assert.That(current.Local).IsEqualTo(Proposed);
        await Assert.That(coercedCurrent.Effective).IsEqualTo(Proposed);
        await Assert.That(coercedCurrent.BaseValue).IsEqualTo(Proposed);
        await Assert.That(coercedCurrent.Local).IsEqualTo(Proposed);
        await Assert.That(equal.Effective).IsEqualTo(Animated);
        await Assert.That(equal.BaseValue).IsEqualTo(Raw);
        await Assert.That(equal.Local).IsEqualTo(Raw);
        await Assert.That(coercedEqual.Effective).IsEqualTo(Animated);
        await Assert.That(coercedEqual.BaseValue).IsEqualTo(Raw);
        await Assert.That(coercedEqual.Local).IsEqualTo(Raw);
        await Assert.That(invalidated.Error).IsSameReferenceAs(failure);
        await Assert.That(invalidated.Evaluations).IsEqualTo(1);
        await Assert.That(invalidated.ReadEvaluations).IsEqualTo(0);
        await Assert.That(invalidated.Effective).IsEqualTo(Animated);
        await Assert.That(invalidated.BaseValue).IsEqualTo(Raw);
        await Assert.That(invalidated.Local).IsEqualTo(Raw);
    }

    /// <summary>Activates the independently specified counted clock before observations begin.</summary>
    /// <param name="target">The actual animated target.</param>
    private static void AttachCountingAnimation(SolidColorBrush target)
    {
        var clock = new CountingAnimation
        {
            From = Animated,
            To = Animated,
            Duration = new(TimeSpan.FromMinutes(DurationMinutes)),
        }.CreateClock();
        target.ApplyAnimationClock(Brush.OpacityProperty, clock);
        clock.Controller!.Begin();
        clock.Controller.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(SeekMilliseconds), TimeSeekOrigin.BeginTime);
    }

    /// <summary>Captures action and read callback counts separately.</summary>
    /// <param name="target">The actual animated target.</param>
    /// <param name="action">The public operation.</param>
    /// <returns>The completed observation.</returns>
    private static AnimationSnapshot ObserveAnimation(SolidColorBrush target, Action action)
    {
        var before = CountingAnimation.Evaluations;
        Exception? error = null;
        try
        {
            action();
        }
        catch (Exception failure)
        {
            error = failure;
        }

        var evaluations = CountingAnimation.Evaluations - before;
        var beforeRead = CountingAnimation.Evaluations;
        var effective = target.Opacity;
        var baseValue = target.GetAnimationBaseValue(Brush.OpacityProperty);
        var local = target.ReadLocalValue(Brush.OpacityProperty);
        return new(error, evaluations, CountingAnimation.Evaluations - beforeRead, effective, baseValue, local);
    }

    /// <summary>Records the actual observation without consulting a diagnostic facade.</summary>
    /// <param name="Error">The original action failure.</param>
    /// <param name="Evaluations">The action timeline calls.</param>
    /// <param name="ReadEvaluations">The subsequent read timeline calls.</param>
    /// <param name="Effective">The effective value.</param>
    /// <param name="BaseValue">The public animation-base value.</param>
    /// <param name="Local">The public local projection.</param>
    private readonly record struct AnimationSnapshot(Exception? Error, int Evaluations, int ReadEvaluations, double Effective, object? BaseValue, object? Local);

    /// <summary>Provides real counted and failing timeline evaluation.</summary>
    private sealed class CountingAnimation : DoubleAnimation
    {
        /// <summary>Gets or sets the actual evaluation count.</summary>
        internal static int Evaluations { get; set; }

        /// <summary>Gets or sets the exact evaluation failure.</summary>
        internal static Exception? Failure { get; set; }

        /// <inheritdoc/>
        protected override double GetCurrentValueCore(double defaultOriginValue, double defaultDestinationValue, AnimationClock animationClock)
        {
            Evaluations++;
            if (Failure is { } failure)
            {
                throw failure;
            }

            return base.GetCurrentValueCore(defaultOriginValue, defaultDestinationValue, animationClock);
        }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new CountingAnimation();
    }
}
