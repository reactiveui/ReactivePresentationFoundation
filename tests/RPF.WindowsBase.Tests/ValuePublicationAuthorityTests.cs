// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks observable ordering of ordinary dependency-property publication attempts.</summary>
[NotInParallel]
public sealed partial class ValuePublicationAuthorityTests
{
    /// <summary>A later accepted same-property mutation prevents an older refresh from publishing.</summary>
    /// <param name="stage">The callback boundary that accepts the nested assignment.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments("coerce")]
    [Arguments("evaluate")]
    [Arguments("resolve")]
    [Arguments("begin")]
    public Task NestedAcceptedWriteSupersedesRefresh(string stage)
    {
        var owner = new Owner();
        if (stage != "resolve")
        {
            owner.SetValue(Owner.ValueProperty, 1);
        }
        else
        {
            owner.CoerceValue(Owner.ValueProperty);
        }

        owner.SetCallback(stage, () => owner.SetValue(Owner.ValueProperty, NestedValue));
        owner.CoerceValue(Owner.ValueProperty);
        Check(
            Equals(owner.ReadLocalValue(Owner.ValueProperty), NestedValue) && Equals(owner.GetValue(Owner.ValueProperty), NestedValue),
            "A stale effective continuation cannot replace the nested accepted value.");
        return Task.CompletedTask;
    }

    /// <summary>Initialization must preserve a nested accepted value before the later outer raw assignment.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task InitializationUsesActualPreviousValue()
    {
        var owner = new Owner();
        owner.Coercing = value =>
        {
            owner.SetValue(Owner.ValueProperty, NestedValue);
            return value;
        };
        owner.SetValue(Owner.ValueProperty, 1);
        Check(owner.Transitions.SequenceEqual([(0, NestedValue), (NestedValue, 1)]), "Initialization must report the actual nested 0→2 then later accepted 2→1 raw assignment.");
        Check(Equals(owner.ReadLocalValue(Owner.ValueProperty), 1) && Equals(owner.GetValue(Owner.ValueProperty), 1), "A legitimate later raw assignment must still commit.");
        return Task.CompletedTask;
    }

    /// <summary>A stale owner getter must not fabricate the old value in a later accepted raw transition.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task GetterUsesActualCommittedPreviousValue()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, 0);
        owner.Transitions.Clear();
        owner.Getting = () => owner.SetValue(Owner.ValueProperty, NestedValue);
        owner.SetValue(Owner.ValueProperty, 1);
        Check(owner.Transitions.SequenceEqual([(0, NestedValue), (NestedValue, 1)]), "After getter reentry the previous payload must be the actual committed NestedValue.");
        Check(Equals(owner.GetValue(Owner.ValueProperty), 1), "Later raw acceptance remains permitted.");
        return Task.CompletedTask;
    }

    /// <summary>A rejected request cannot obsolete an attempt or resurrect an attempt already superseded.</summary>
    /// <param name="acceptedFirst">Whether the nested callback first accepts a real assignment.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task RejectionDoesNotRestoreOrReplaceAuthority(bool acceptedFirst)
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, 1);
        owner.Coercing = _ =>
        {
            if (acceptedFirst)
            {
                owner.SetValue(Owner.ValueProperty, NestedValue);
            }

            Check(Capture(() => owner.SetValue(Owner.ValueProperty, -1)) is ArgumentException, "The negative nested request must actually be rejected.");
            return StaleValue;
        };
        owner.CoerceValue(Owner.ValueProperty);
        Check(Equals(owner.GetValue(Owner.ValueProperty), acceptedFirst ? NestedValue : StaleValue), "Only an accepted mutation can invalidate an older effective attempt.");
        return Task.CompletedTask;
    }

    /// <summary>Nested work for another owner or property does not obsolete the enclosing attempt.</summary>
    /// <param name="differentOwner">Whether to change the target instead of its other property.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task UnrelatedNestedPublicationPreservesAuthority(bool differentOwner)
    {
        var owner = new Owner();
        var other = new Owner();
        owner.SetValue(Owner.ValueProperty, 1);
        owner.Coercing = _ =>
        {
            (differentOwner ? other : owner).SetValue(differentOwner ? Owner.ValueProperty : Owner.OtherProperty, NestedValue);
            return StaleValue;
        };
        owner.CoerceValue(Owner.ValueProperty);
        Check(Equals(owner.GetValue(Owner.ValueProperty), StaleValue), "Authority matches both owner and property, independent of the nested frame at the head.");
        Check(Equals((differentOwner ? other : owner).GetValue(differentOwner ? Owner.ValueProperty : Owner.OtherProperty), NestedValue), "Unrelated nested work must also remain accepted.");
        return Task.CompletedTask;
    }

    /// <summary>Accepted raw changes invalidate refreshes even when their later coercion fails.</summary>
    /// <param name="layer">The actual raw source layer.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments("local")]
    [Arguments("parent-template-trigger")]
    [Arguments("template")]
    [Arguments("style-trigger")]
    [Arguments("template-trigger")]
    [Arguments("style")]
    [Arguments("inherited")]
    public Task AcceptedRawSourceSurvivesFailedEffectivePreparation(string layer)
    {
        var owner = new Owner();
        owner.Assign(layer, 1);
        owner.SetCurrentValue(Owner.ValueProperty, NestedValue);
        var expected = new InvalidOperationException("Nested preparation failed after raw acceptance.");
        var errors = new List<Exception>();
        owner.Coercing = _ =>
        {
            owner.Coercing = _ => throw expected;
            errors.Add(Capture(() => owner.Assign(layer, ReplacementValue)) ?? throw new InvalidOperationException("The nested request did not fail."));
            return StaleValue;
        };
        owner.CoerceValue(Owner.ValueProperty);
        Check(
            errors.Count == 1 && ReferenceEquals(errors[0], expected) && Equals(owner.GetValue(Owner.ValueProperty), NestedValue),
            "The first error and last accepted effective value must survive the obsolete outer attempt.");
        owner.CoerceValue(Owner.ValueProperty);
        Check(Equals(owner.GetValue(Owner.ValueProperty), ReplacementValue), "A later explicit refresh must reveal the accepted raw source.");
        return Task.CompletedTask;
    }

    /// <summary>Accepting a current modifier invalidates older attempts before its own preparation can fail.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task AcceptedCurrentSourceSurvivesFailedEffectivePreparation()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, 1);
        var expected = new InvalidOperationException("Nested current preparation failed.");
        var errors = new List<Exception>();
        owner.Coercing = _ =>
        {
            owner.Coercing = _ => throw expected;
            errors.Add(Capture(() => owner.SetCurrentValue(Owner.ValueProperty, ReplacementValue)) ?? throw new InvalidOperationException("The nested request did not fail."));
            return StaleValue;
        };
        owner.CoerceValue(Owner.ValueProperty);
        Check(
            errors.Count == 1 && ReferenceEquals(errors[0], expected) && Equals(owner.GetValue(Owner.ValueProperty), 1),
            "An obsolete outer attempt must not overwrite accepted current authority after its preparation fails.");
        owner.CoerceValue(Owner.ValueProperty);
        Check(
            Equals(owner.ReadLocalValue(Owner.ValueProperty), ReplacementValue) &&
            Equals(owner.GetValue(Owner.ValueProperty), ReplacementValue) && owner.CaptureRawSourceValues().Contains(1),
            "Current authority projects its accepted value while preserving the independent raw local source.");
        return Task.CompletedTask;
    }

    /// <summary>An ordinary payload comparison can reenter without allowing the stale payload to publish.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task PayloadEqualityNestedWriteSupersedesAttempt()
    {
        var owner = new DependencyObject();
        var previous = new Payload();
        var requested = new Payload();
        var winner = new Payload();
        owner.SetValue(PayloadProperty, previous);
        previous.Comparing = () => owner.SetValue(PayloadProperty, winner);
        owner.SetValue(PayloadProperty, requested);
        Check(
            ReferenceEquals(owner.GetValue(PayloadProperty), winner) && ReferenceEquals(owner.ReadLocalValue(PayloadProperty), winner),
            "Ordinary payload Equals cannot authorize an obsolete candidate after its nested write.");
        return Task.CompletedTask;
    }

    /// <summary>The internal expression protocol preserves a local attempt across a hidden template raw acceptance.</summary>
    /// <param name="unset">Whether the hidden template takes the raw-only Unset completion branch.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task HiddenTemplateRawProtocolPreservesHigherLocalAttempt(bool unset)
    {
        var owner = new Owner();
        var local = new Expression(owner);
        var template = new Expression(owner);
        owner.SetExpressionValue(Owner.ValueProperty, 1, local, local.BeginValueRequest(), false);
        owner.SetExpressionValue(Owner.ValueProperty, NestedValue, template, template.BeginValueRequest(), true);
        var callbacks = new List<object?>();
        owner.Coercing = candidate =>
        {
            callbacks.Add(candidate);
            if (unset)
            {
                owner.Coercing = static _ => DependencyProperty.UnsetValue;
            }

            owner.SetExpressionValue(Owner.ValueProperty, NestedValue, template, template.BeginValueRequest(), true);
            return candidate;
        };
        owner.SetExpressionValue(Owner.ValueProperty, ReplacementValue, local, local.BeginValueRequest(), false);
        Check(callbacks.Count == 1 && Equals(callbacks[0], ReplacementValue), "The actual local coercer must run once on its pending candidate without a retry.");
        Check(
            Equals(owner.ReadLocalValue(Owner.ValueProperty), ReplacementValue) && Equals(owner.GetValue(Owner.ValueProperty), ReplacementValue),
            "A hidden template raw or Unset acceptance cannot cancel the still-owned higher local expression protocol.");
        return Task.CompletedTask;
    }
}
