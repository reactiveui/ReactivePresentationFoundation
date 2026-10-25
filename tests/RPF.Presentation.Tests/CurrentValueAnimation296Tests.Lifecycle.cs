// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks native clock refresh and metadata coercion composition.</summary>
public sealed partial class CurrentValueAnimation296Tests
{
    /// <summary>The independent replacing raw source.</summary>
    private const double Replacement = 0.9;

    /// <summary>The independent non-idempotent metadata offset.</summary>
    private const double CoercionOffset = 0.01;

    /// <summary>Coercion preserves current, while clock/source lifecycle changes consume it.</summary>
    /// <param name="action">The public lifecycle operation.</param>
    /// <param name="expected">The independently observed effective value.</param>
    /// <param name="expectedBase">The independently observed base/local value.</param>
    /// <returns>The asynchronous assertions after capturing native-equivalent synchronous operations.</returns>
    [Test]
    [Arguments("coerce", Proposed, Proposed)]
    [Arguments("invalidate", Animated, Raw)]
    [Arguments("tick", Animated, Raw)]
    [Arguments("remove", Raw, Raw)]
    [Arguments("setraw", Animated, Replacement)]
    public async Task CurrentFollowsAnimationLifecycle(string action, double expected, double expectedBase)
    {
        var target = new SolidColorBrush { Opacity = Raw };
        var clock = AttachConstantAnimation(target, Brush.OpacityProperty);
        target.SetCurrentValue(Brush.OpacityProperty, Proposed);
        if (action == "coerce")
        {
            target.CoerceValue(Brush.OpacityProperty);
        }
        else if (action == "invalidate")
        {
            target.InvalidateProperty(Brush.OpacityProperty);
        }
        else if (action == "tick")
        {
            clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(SeekMilliseconds + SeekMilliseconds), TimeSeekOrigin.BeginTime);
        }
        else if (action == "remove")
        {
            target.ApplyAnimationClock(Brush.OpacityProperty, null);
        }
        else if (action == "setraw")
        {
            target.SetValue(Brush.OpacityProperty, Replacement);
        }

        var effective = target.Opacity;
        var baseValue = target.GetAnimationBaseValue(Brush.OpacityProperty);
        var local = target.ReadLocalValue(Brush.OpacityProperty);
        target.ApplyAnimationClock(Brush.OpacityProperty, null);
        await Assert.That(effective).IsEqualTo(expected);
        await Assert.That(baseValue).IsEqualTo(expectedBase);
        await Assert.That(local).IsEqualTo(expectedBase);
    }

    /// <summary>Animation-base queries include actual metadata coercion without reevaluating it.</summary>
    /// <param name="distinct">Whether metadata changes the input.</param>
    /// <returns>The asynchronous assertions over captured entry composition.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AnimationBaseIncludesAcceptedCoercion(bool distinct)
    {
        var offset = distinct ? CoercionOffset : Zero;
        var target = new CoercionTarget(offset);
        target.SetValue(CoercionTarget.ValueProperty, Raw);
        _ = AttachConstantAnimation(target, CoercionTarget.ValueProperty);
        target.Coercions = 0;
        target.SetCurrentValue(CoercionTarget.ValueProperty, Proposed);
        var current = target.GetValue(CoercionTarget.ValueProperty);
        var currentBase = target.GetAnimationBaseValue(CoercionTarget.ValueProperty);
        var currentLocal = target.ReadLocalValue(CoercionTarget.ValueProperty);
        var currentCalls = target.Coercions;
        var currentInput = target.LastInput;
        target.Coercions = 0;
        target.CoerceValue(CoercionTarget.ValueProperty);
        var refreshed = target.GetValue(CoercionTarget.ValueProperty);
        var refreshedBase = target.GetAnimationBaseValue(CoercionTarget.ValueProperty);
        var refreshedLocal = target.ReadLocalValue(CoercionTarget.ValueProperty);
        var refreshCalls = target.Coercions;
        var refreshInput = target.LastInput;
        target.Coercions = 0;
        target.InvalidateProperty(CoercionTarget.ValueProperty);
        var invalidated = target.GetValue(CoercionTarget.ValueProperty);
        var invalidatedBase = target.GetAnimationBaseValue(CoercionTarget.ValueProperty);
        var invalidatedLocal = target.ReadLocalValue(CoercionTarget.ValueProperty);
        var invalidatedCalls = target.Coercions;
        target.ApplyAnimationClock(CoercionTarget.ValueProperty, null);

        await Assert.That(current).IsEqualTo(Proposed + offset);
        await Assert.That(currentBase).IsEqualTo(Proposed + offset);
        await Assert.That(currentLocal).IsEqualTo(distinct ? Raw : Proposed);
        await Assert.That(currentCalls).IsEqualTo(1);
        await Assert.That(currentInput).IsEqualTo(Proposed);
        await Assert.That(refreshed).IsEqualTo((distinct ? Animated : Proposed) + offset);
        await Assert.That(refreshedBase).IsEqualTo((distinct ? Animated : Proposed) + offset);
        await Assert.That(refreshedLocal).IsEqualTo(distinct ? Raw : Proposed);
        await Assert.That(refreshCalls).IsEqualTo(1);
        await Assert.That(refreshInput).IsEqualTo(distinct ? Animated : Proposed);
        await Assert.That(invalidated).IsEqualTo(Animated + offset);
        await Assert.That(invalidatedBase).IsEqualTo(distinct ? Animated + offset : Raw);
        await Assert.That(invalidatedLocal).IsEqualTo(Raw);
        await Assert.That(invalidatedCalls).IsEqualTo(1);
    }

    /// <summary>Reading the default animation base does not create a coerced entry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultAnimationBaseDoesNotInvokeMetadata()
    {
        var target = new CoercionTarget(CoercionOffset);
        var value = target.GetAnimationBaseValue(CoercionTarget.ValueProperty);
        var calls = target.Coercions;
        var local = target.ReadLocalValue(CoercionTarget.ValueProperty);
        await Assert.That(value).IsEqualTo(Zero);
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(local).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Attaches and synchronously activates an independently specified constant clock.</summary>
    /// <param name="target">The actual animated owner.</param>
    /// <param name="property">The actual property identity.</param>
    /// <returns>The controllable clock.</returns>
    private static AnimationClock AttachConstantAnimation(Animatable target, DependencyProperty property)
    {
        var clock = new DoubleAnimation(Animated, Animated, new Duration(TimeSpan.FromMinutes(DurationMinutes))).CreateClock();
        target.ApplyAnimationClock(property, clock);
        clock.Controller!.Begin();
        clock.Controller.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(SeekMilliseconds), TimeSeekOrigin.BeginTime);
        return clock;
    }

    /// <summary>Supplies actual instance metadata with a recorded non-idempotent coercer.</summary>
    /// <param name="offset">The independently selected metadata offset.</param>
    private sealed class CoercionTarget(double offset) : Animatable
    {
        /// <summary>The real animated scalar property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Animation296Value",
            typeof(double),
            typeof(CoercionTarget),
            new(Zero, null, static (owner, value) => ((CoercionTarget)owner).Coerce((double)value)));

        /// <summary>Gets or sets the observed metadata invocation count.</summary>
        internal int Coercions { get; set; }

        /// <summary>Gets the most recent uncoerced input.</summary>
        internal double LastInput { get; private set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new CoercionTarget(offset);

        /// <summary>Records the actual metadata input without changing its source.</summary>
        /// <param name="value">The actual input.</param>
        /// <returns>The constrained value.</returns>
        private double Coerce(double value)
        {
            Coercions++;
            LastInput = value;
            return value + offset;
        }
    }
}
