// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using RPF.Core;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks prepared ownership cleanup around real public publication callbacks.</summary>
[NotInParallel]
public sealed partial class PreparedPropertyPublicationTests
{
    /// <summary>The pending outer effective value.</summary>
    private const int OuterValue = 1;

    /// <summary>The newer value committed by a nested callback.</summary>
    private const int NestedValue = 2;

    /// <summary>A failed public begin releases its prepared token without a public end or a storage certificate.</summary>
    /// <returns>The completed owner-thread assertions.</returns>
    [Test]
    public Task BeginFailureReleasesPreparedScopeWithoutEnding()
    {
        var owner = WarmOwner();
        var expected = new InvalidOperationException("Begin failure");
        owner.BeginAction = () => throw expected;
        owner.ReleaseFailure = new InvalidOperationException("Later release failure");
        var error = Capture(() => owner.SetValue(PublicationOwner.ValueProperty, OuterValue));
        var state = owner.Snapshot();
        Check(ReferenceEquals(error, expected), "Release failure must not replace the original public Begin exception.");
        Check(
            state.Depth == 0 && state.PrepareCount == 1 && state.BeginCount == 1 && state.EndCount == 0,
            "A Begin that did not return still owns exactly one balanced internal cleanup, without public End.");
        Check(
            state.Releases.Length == 1 && !state.Releases[0].Committed && state.EnteredValues.Length == 0 && Equals(owner.GetValue(PublicationOwner.ValueProperty), 0),
            "Failed Begin must release with false, never enter a raw write, and leave effective storage unchanged.");
        return Task.CompletedTask;
    }

    /// <summary>A store observer fails after writing while later End and release failures preserve the earliest error.</summary>
    /// <returns>The completed owner-thread assertions.</returns>
    [Test]
    public Task ObserverFailurePreservesCertificateAndFirstError()
    {
        var owner = WarmOwner();
        var expected = new InvalidOperationException("Early observer failure");
        using var subscription = owner.ObserveChanges(PublicationOwner.ValueProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(_ => throw expected));
        owner.EndFailure = new InvalidOperationException("Later End failure");
        owner.ReleaseFailure = new InvalidOperationException("Latest release failure");
        var error = Capture(() => owner.SetValue(PublicationOwner.ValueProperty, OuterValue));
        var state = owner.Snapshot();
        Check(
            ReferenceEquals(error, expected) && Equals(owner.GetValue(PublicationOwner.ValueProperty), OuterValue),
            "The original observer error and exact written value must survive later cleanup failures.");
        Check(state.Depth == 0 && state.BeginCount == 1 && state.EndCount == 1 && state.EffectiveCount == 1, "Observer failure cannot skip completion, public End or prepared cleanup.");
        Check(state.Releases.Length == 1 && state.Releases[0].Committed, "An observer failure occurs after this publication's actual store write.");
        return Task.CompletedTask;
    }

    /// <summary>A public End error still releases a committed token and remains the first error.</summary>
    /// <returns>The completed owner-thread assertions.</returns>
    [Test]
    public Task EndFailureStillReleasesCommittedScope()
    {
        var owner = WarmOwner();
        var expected = new InvalidOperationException("End failure");
        owner.EndFailure = expected;
        owner.ReleaseFailure = new InvalidOperationException("Later release failure");
        var error = Capture(() => owner.SetValue(PublicationOwner.ValueProperty, OuterValue));
        var state = owner.Snapshot();
        Check(
            ReferenceEquals(error, expected) && Equals(owner.GetValue(PublicationOwner.ValueProperty), OuterValue),
            "A later release failure must preserve the End exception and committed value.");
        Check(state.Depth == 0 && state.EndCount == 1 && state.Releases.Length == 1 && state.Releases[0].Committed, "End failure cannot bypass committed token release.");
        return Task.CompletedTask;
    }

    /// <summary>Owners that request no internal token retain normal public callbacks without a release call.</summary>
    /// <returns>The completed owner-thread assertions.</returns>
    [Test]
    public Task NullPreparationTokenDoesNotCallRelease()
    {
        var owner = WarmOwner();
        owner.UseNullToken = true;
        owner.SetValue(PublicationOwner.ValueProperty, OuterValue);
        var state = owner.Snapshot();
        Check(state.PrepareCount == 1 && state.BeginCount == 1 && state.EndCount == 1 && state.EffectiveCount == 1, "The null-token path must preserve the ordinary public lifecycle.");
        Check(state.Depth == 0 && state.Releases.Length == 0 && state.EnteredValues.Length == 0, "Null preparation must not enter or release a synthetic ownership scope.");
        return Task.CompletedTask;
    }

    /// <summary>Equal distinct instances receive a true raw-write certificate without new public callbacks.</summary>
    /// <returns>The completed owner-thread assertions.</returns>
    [Test]
    public Task EqualDistinctStorageWriteHasNoPublicBeginOrEnd()
    {
        var owner = new PublicationOwner();
        object first = default(EqualValue);
        object next = default(EqualValue);
        owner.SetValue(PublicationOwner.EqualProperty, first);
        owner.Reset();
        owner.SetValue(PublicationOwner.EqualProperty, next);
        var state = owner.Snapshot();
        Check(ReferenceEquals(owner.GetValue(PublicationOwner.EqualProperty), next), "Equal notification semantics must not retain the old raw object identity.");
        Check(
            state.PrepareCount == 1 && state.Depth == 0 && state.BeginCount == 0 && state.EndCount == 0 && state.EffectiveCount == 0,
            "The equal branch must not introduce public Begin, End or effective-value notifications.");
        Check(state.Releases.Length == 1 && state.Releases[0].Committed, "The equal branch still certifies its actual storage write.");
        Check(state.EnteredValues.Length == 1 && ReferenceEquals(state.EnteredValues[0], next), "Equal raw storage must enter with the exact new object before writing.");
        return Task.CompletedTask;
    }

    /// <summary>A real expression request canceled by the public Begin callback releases without certifying storage.</summary>
    /// <returns>The completed owner-thread assertions.</returns>
    [Test]
    public Task CanceledExpressionRequestReleasesWithoutWrite()
    {
        var owner = WarmOwner();
        var expression = new Expression(owner);
        var request = expression.BeginValueRequest();
        owner.BeginAction = expression.InvalidateValueRequest;
        owner.SetExpressionValue(PublicationOwner.ValueProperty, OuterValue, expression, request, false);
        var state = owner.Snapshot();
        Check(
            Equals(owner.GetValue(PublicationOwner.ValueProperty), 0) && ReferenceEquals(owner.ReadLocalValue(PublicationOwner.ValueProperty), DependencyProperty.UnsetValue),
            "A canceled expression cannot publish its staged base or effective value.");
        Check(state.Depth == 0 && state.BeginCount == 1 && state.EndCount == 1 && state.EffectiveCount == 0, "Canceled publication balances only the Begin that actually returned.");
        Check(state.Releases.Length == 1 && !state.Releases[0].Committed && state.EnteredValues.Length == 0, "A canceled expression never entered the raw store write.");
        return Task.CompletedTask;
    }

    /// <summary>A newer real inherited assignment made by Begin cancels only the outer request.</summary>
    /// <returns>The completed owner-thread assertions.</returns>
    [Test]
    public Task NestedInheritedAssignmentSeparatesWriteCertificates()
    {
        var owner = WarmOwner();
        owner.BeginAction = () => owner.AssignInherited(NestedValue);
        owner.AssignInherited(OuterValue);
        var state = owner.Snapshot();
        Check(Equals(owner.GetValue(PublicationOwner.ValueProperty), NestedValue), "A stale outer inherited continuation must preserve the newer completed inherited assignment.");
        Check(
            state.Depth == 0 && state.BeginCount == NestedValue && state.EndCount == NestedValue && state.EffectiveCount == 1,
            "Both returned Begin callbacks require End and LIFO cleanup, but only the current request publishes effective completion.");
        Check(
            state.Releases.Length == NestedValue && state.Releases[0].Committed && Equals(state.Releases[0].Value, NestedValue) &&
            !state.Releases[1].Committed && Equals(state.Releases[1].Value, OuterValue),
            "Nested and canceled outer inherited requests must receive independent certificates.");
        Check(state.EnteredValues.Length == 1 && Equals(state.EnteredValues[0], NestedValue), "Only the actual current inherited request may enter its raw write.");
        return Task.CompletedTask;
    }

    /// <summary>A completed nested write obsoletes the enclosing effective attempt while preserving balanced cleanup.</summary>
    /// <returns>The completed owner-thread assertions.</returns>
    [Test]
    public Task NestedPublicBeginEntersInActualWriteOrder()
    {
        var owner = WarmOwner();
        var written = new List<object?>();
        using var subscription = owner.ObserveChanges(PublicationOwner.ValueProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(change => written.Add(change.NewValue)));
        owner.BeginAction = () => owner.SetValue(PublicationOwner.ValueProperty, NestedValue);
        owner.SetValue(PublicationOwner.ValueProperty, OuterValue);
        var state = owner.Snapshot();
        Check(
            written.Count == 1 && Equals(written[0], NestedValue),
            "Real subscribers must observe the nested write without an obsolete enclosing effective write.");
        Check(
            state.EnteredValues.Length == 1 && Equals(state.EnteredValues[0], NestedValue),
            "Only the still-current nested attempt may enter its actual store write.");
        Check(
            state.Releases.Length == NestedValue && state.Releases[0].Committed && Equals(state.Releases[0].Value, NestedValue),
            "The nested scope must report its exact accepted value and committed certificate first.");
        Check(
            !state.Releases[1].Committed && Equals(state.Releases[1].Value, OuterValue),
            "The obsolete enclosing scope must release its own uncommitted token second.");
        Check(
            state.PrepareCount == NestedValue && state.BeginCount == NestedValue && state.EndCount == NestedValue && state.EffectiveCount == 1,
            "Nested completion and canceled enclosing completion retain independent certificates and balanced LIFO cleanup.");
        Check(state.Depth == 0, "Every prepared token must be released after both returned Begin callbacks.");
        Check(
            Equals(owner.ReadLocalValue(PublicationOwner.ValueProperty), NestedValue) && Equals(owner.GetValue(PublicationOwner.ValueProperty), NestedValue),
            "The nested accepted raw and effective values must survive the obsolete enclosing continuation.");
        return Task.CompletedTask;
    }

    /// <summary>A real Freezable child mutation preserves synthetic completion while certifying no owner store write.</summary>
    /// <returns>The completed owner-thread assertions.</returns>
    [Test]
    public Task FreezableSubpropertyBalancesScopeWithoutOwnerWrite()
    {
        var owner = new PublicationOwner();
        var child = new MutableChild();
        owner.SetValue(PublicationOwner.ValueProperty, child);
        owner.Reset();
        child.SetValue(MutableChild.ValueProperty, OuterValue);
        var state = owner.Snapshot();
        Check(ReferenceEquals(owner.GetValue(PublicationOwner.ValueProperty), child), "A subproperty change must preserve the owner's exact child value.");
        Check(
            state.Depth == 0 && state.PrepareCount == 1 && state.BeginCount == 1 && state.EndCount == 1 && state.EffectiveCount == 1,
            "Real child publication preserves the existing synthetic effective callback and balanced lifecycle.");
        Check(
            state.Releases.Length == 1 && !state.Releases[0].Committed && state.EnteredValues.Length == 0,
            "Synthetic child notification must not enter or certify an effective storage write by its owner.");
        return Task.CompletedTask;
    }
}
