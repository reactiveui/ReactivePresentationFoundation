// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks enumeration against real animation attachments without creating local origins from animation flags.</summary>
public sealed class LocalValueAnimationEnumerationTests
{
    /// <summary>Animation attachments preserve assigned base values and do not promote an unassigned default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ActualAnimationFlagsDoNotBecomeLocalEntries()
    {
        const double LocalBase = 5;
        const double AnimatedValue = 100;
        var assigned = new AnimatedOwner();
        var unassigned = new AnimatedOwner();
        assigned.SetValue(AnimatedOwner.ValueProperty, LocalBase);
        bool assignedAnimated;
        bool unassignedAnimated;
        bool assignedCanFreeze;
        bool unassignedCanFreeze;
        int assignedCount;
        int unassignedCount;
        object? capturedValue;
        bool sameLocalIdentity;
        bool unsetDefault;
        try
        {
            assigned.BeginAnimation(AnimatedOwner.ValueProperty, new DoubleAnimation(AnimatedValue, AnimatedValue, TimeSpan.FromSeconds(1)));
            unassigned.BeginAnimation(AnimatedOwner.ValueProperty, new DoubleAnimation(AnimatedValue, AnimatedValue, TimeSpan.FromSeconds(1)));
            assignedAnimated = assigned.HasAnimatedProperties;
            unassignedAnimated = unassigned.HasAnimatedProperties;
            assignedCanFreeze = assigned.CanFreeze;
            unassignedCanFreeze = unassigned.CanFreeze;
            var entries = assigned.GetLocalValueEnumerator();
            assignedCount = entries.Count;
            if (!entries.MoveNext())
            {
                throw new InvalidOperationException("The assigned base value was absent from the local snapshot.");
            }

            capturedValue = entries.Current.Value;
            sameLocalIdentity = ReferenceEquals(capturedValue, assigned.ReadLocalValue(AnimatedOwner.ValueProperty));
            unassignedCount = unassigned.GetLocalValueEnumerator().Count;
            unsetDefault = ReferenceEquals(unassigned.ReadLocalValue(AnimatedOwner.ValueProperty), DependencyProperty.UnsetValue);
        }
        finally
        {
            assigned.BeginAnimation(AnimatedOwner.ValueProperty, null);
            unassigned.BeginAnimation(AnimatedOwner.ValueProperty, null);
        }

        await Assert.That(assignedAnimated && unassignedAnimated).IsTrue();
        await Assert.That(assignedCanFreeze || unassignedCanFreeze).IsFalse();
        await Assert.That(assignedCount).IsEqualTo(1);
        await Assert.That(capturedValue).IsEqualTo(LocalBase);
        await Assert.That(sameLocalIdentity && unsetDefault).IsTrue();
        await Assert.That(unassignedCount).IsEqualTo(0);
    }

    /// <summary>Provides a real Animatable owner with a scalar animation property.</summary>
    private sealed class AnimatedOwner : Animatable
    {
        /// <summary>Identifies the scalar dependency property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("LocalEnumerationAnimatedValue", typeof(double), typeof(AnimatedOwner), new(0D));

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new AnimatedOwner();
    }
}
