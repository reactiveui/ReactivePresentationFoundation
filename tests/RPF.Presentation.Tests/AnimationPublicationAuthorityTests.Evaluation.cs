// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks callback-bearing evaluation before enumerator advance or validation interpretation.</summary>
public sealed partial class AnimationPublicationAuthorityTests
{
    /// <summary>Accepted Compose changes the same list; rejected and unrelated work must preserve the outer evaluation.</summary>
    /// <param name="mode">The nested producer identity and acceptance.</param>
    [Test]
    [Arguments("accepted")]
    [Arguments("rejected")]
    [Arguments("unrelated-owner")]
    [Arguments("unrelated-property")]
    public void ComposeCallbackChecksAuthorityBeforeEnumeratorAdvance(string mode) => Run(() =>
    {
        var owner = new Owner();
        var other = new Owner();
        owner.ApplyAnimationClock(Owner.ValueProperty, Clock(OldValue));
        SetValueHook(() => ApplyNestedComposition(owner, other, mode));
        owner.InvalidateProperty(Owner.ValueProperty);
        Check(Equal(owner.Value, mode == "accepted" ? NewValue : OldValue), "Only an accepted matching producer must stop the outer enumeration.");
    });

    /// <summary>Removed bindings must not invoke further custom callbacks from the obsolete list.</summary>
    /// <param name="remove">Whether to remove the chain instead of replacing it.</param>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public void DetachedEvaluationDoesNotVisitAnotherOldBinding(bool remove) => Run(() =>
    {
        var owner = new Owner();
        owner.ApplyAnimationClock(Owner.ValueProperty, Clock(OldValue));
        owner.ApplyAnimationClock(Owner.ValueProperty, Clock(InnerValue), HandoffBehavior.Compose);
        SetValueHook(() =>
        {
            owner.ApplyAnimationClock(Owner.ValueProperty, remove ? null : Clock(NewValue));
            SetCompletedValueHook(static value =>
            {
                if (!Equal(value, InnerValue))
                {
                    return;
                }

                throw new ProbeFailure();
            });
        });
        owner.InvalidateProperty(Owner.ValueProperty);
        Check(Equal(owner.Value, remove ? BaseValue : NewValue), "An obsolete chain must stop before the next detached custom callback.");
    });

    /// <summary>A validation result must only be interpreted while its enclosing evaluation remains current.</summary>
    /// <param name="reject">Whether nested composition fails before acceptance.</param>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public void ValidationChecksAuthorityBeforeThrowing(bool reject) => Run(() =>
    {
        var owner = new ValidatedOwner();
        owner.ApplyAnimationClock(ValidatedOwner.ValueProperty, Clock(OldValue));
        SetValueHook(() => SetValidationHook(() =>
        {
            if (reject)
            {
                Expect<ArgumentException>(() => owner.ApplyAnimationClock(ValidatedOwner.ValueProperty, new StringAnimation().CreateClock(), HandoffBehavior.Compose));
            }
            else
            {
                owner.ApplyAnimationClock(ValidatedOwner.ValueProperty, Clock(NewValue), HandoffBehavior.Compose);
            }

            return reject;
        }));
        owner.InvalidateProperty(ValidatedOwner.ValueProperty);
        Check(Equal(owner.Value, reject ? OldValue : NewValue), "An obsolete false validation result must not throw over an accepted inner producer.");
    });

    /// <summary>Original exceptions raised inside custom callbacks remain visible.</summary>
    [Test]
    public void OriginalCustomCallbackExceptionIsNotSuppressed() => Run(static () =>
    {
        var owner = new Owner();
        owner.ApplyAnimationClock(Owner.ValueProperty, Clock(OldValue));
        SetValueHook(() =>
        {
            owner.ApplyAnimationClock(Owner.ValueProperty, Clock(NewValue));
            throw new ProbeFailure();
        });
        Expect<ProbeFailure>(() => owner.InvalidateProperty(Owner.ValueProperty));
        Check(Equal(owner.Value, NewValue), "An original callback failure must preserve the accepted inner producer.");
    });

    /// <summary>Performs one accepted, rejected or unrelated nested composition.</summary>
    /// <param name="owner">The evaluated owner.</param>
    /// <param name="other">The unrelated owner.</param>
    /// <param name="mode">The admission control.</param>
    private static void ApplyNestedComposition(Owner owner, Owner other, string mode)
    {
        if (mode == "rejected")
        {
            Expect<ArgumentException>(() => owner.ApplyAnimationClock(Owner.ValueProperty, new StringAnimation().CreateClock(), HandoffBehavior.Compose));
            return;
        }

        var target = mode == "unrelated-owner" ? other : owner;
        var property = mode == "unrelated-property" ? FrameworkElement.WidthProperty : Owner.ValueProperty;
        target.ApplyAnimationClock(property, Clock(NewValue), HandoffBehavior.Compose);
    }

    /// <summary>Provides a real public validation callback after custom animation evaluation.</summary>
    private sealed class ValidatedOwner : Animatable
    {
        /// <summary>Identifies the validated animated value.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("AnimationAuthorityValidated", typeof(double), typeof(ValidatedOwner), new(BaseValue), Validate);

        /// <summary>Gets the effective animated value.</summary>
        internal double Value => (double)GetValue(ValueProperty);

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new ValidatedOwner();

        /// <summary>Consumes one application validation callback.</summary>
        /// <param name="value">The candidate under validation.</param>
        /// <returns>The application decision.</returns>
        private static bool Validate(object value)
        {
            var hook = _validationHook;
            _validationHook = null;
            return hook?.Invoke() ?? true;
        }
    }
}
