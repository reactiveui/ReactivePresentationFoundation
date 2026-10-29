// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks explicit framework recoercion and initialization against real application mutation guards.</summary>
[NotInParallel]
public sealed partial class FrameworkCoercionAuthorityTests
{
    /// <summary>A fresh guarded owner accepts a framework constraint without manufacturing a local assignment.</summary>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    public async Task FreshGuardedOwnerAcceptsFrameworkRecoercion()
    {
        var owner = new Owner { RejectPublicWrites = true, Transform = true };
        var accepted = owner.TryCoerceFrameworkValue(Owner.ValueProperty, static () => true);
        var value = owner.Value;
        var raw = owner.ReadLocalValue(Owner.ValueProperty);
        var current = owner.HasCurrentValueModifier(Owner.ValueProperty);
        var coerced = owner.HasCoercedValueModifier(Owner.ValueProperty);
        var guardCalls = owner.GuardCalls;
        var acceptedValues = owner.Accepted.ToArray();
        var changes = owner.Changes.ToArray();
        var publicErrors = owner.TryPublicAdversaries();

        await Assert.That(accepted).IsTrue();
        await Assert.That(value).IsEqualTo(Initial + 1);
        await Assert.That(raw).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(current).IsFalse();
        await Assert.That(coerced).IsTrue();
        await Assert.That(guardCalls).IsEqualTo(0);
        await Assert.That(acceptedValues.Length).IsEqualTo(1);
        await Assert.That(acceptedValues[0]).IsEqualTo(Initial + 1);
        await Assert.That(changes.Length).IsEqualTo(1);
        await Assert.That(changes[0].Old).IsEqualTo(Initial);
        await Assert.That(changes[0].New).IsEqualTo(Initial + 1);
        foreach (var error in publicErrors)
        {
            await Assert.That(error is InvalidOperationException).IsTrue();
        }
    }

    /// <summary>The separate explicit initialization path passes the nested private guard and remains silent.</summary>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    public async Task FreshGuardedInitializationUsesOnlyExplicitCapability()
    {
        var owner = new Owner { RejectPublicWrites = true, Transform = true };
        var initialized = owner.TryInitializeFrameworkValue(Owner.ValueProperty, static () => true);
        var initializedAgain = owner.TryInitializeFrameworkValue(Owner.ValueProperty, static () => true);
        var value = owner.Value;
        var raw = owner.ReadLocalValue(Owner.ValueProperty);
        var guardCalls = owner.GuardCalls;
        var acceptances = owner.Accepted.Count;
        var notifications = owner.Changes.Count;
        var publicErrors = owner.TryPublicAdversaries();

        await Assert.That(initialized).IsTrue();
        await Assert.That(initializedAgain).IsFalse();
        await Assert.That(value).IsEqualTo(Initial + 1);
        await Assert.That(raw).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(guardCalls).IsEqualTo(0);
        await Assert.That(acceptances).IsEqualTo(1);
        await Assert.That(notifications).IsEqualTo(0);
        foreach (var error in publicErrors)
        {
            await Assert.That(error is InvalidOperationException).IsTrue();
        }
    }

    /// <summary>No application callback can borrow framework mutation or ordinary initialization rights.</summary>
    /// <param name="operation">The exact admitted operation.</param>
    /// <param name="stage">The actual callback stage.</param>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    [Arguments("coerce", CallbackStage.Resolve)]
    [Arguments("coerce", CallbackStage.Getter)]
    [Arguments("coerce", CallbackStage.Evaluate)]
    [Arguments("coerce", CallbackStage.Coerce)]
    [Arguments("coerce", CallbackStage.Begin)]
    [Arguments("coerce", CallbackStage.Changed)]
    [Arguments("coerce", CallbackStage.End)]
    [Arguments("initialize", CallbackStage.Resolve)]
    [Arguments("initialize", CallbackStage.Evaluate)]
    [Arguments("initialize", CallbackStage.Coerce)]
    public async Task CallbackPublicMutationRemainsRejected(string operation, CallbackStage stage)
    {
        const int PublicAdversaryCount = 3;
        var owner = new Owner { RejectPublicWrites = true, Transform = true, Stage = stage };
        Exception?[]? callbackErrors = null;
        owner.Callback = () => callbackErrors = owner.TryPublicAdversaries();
        var accepted = operation == "initialize"
            ? owner.TryInitializeFrameworkValue(Owner.ValueProperty, static () => true)
            : owner.TryCoerceFrameworkValue(Owner.ValueProperty, static () => true);
        var value = owner.Value;
        var entries = owner.GetLocalValueEnumerator().Count;
        var calls = owner.CallbackCalls;
        var guardCalls = owner.GuardCalls;

        await Assert.That(accepted).IsTrue();
        await Assert.That(value).IsEqualTo(Initial + 1);
        await Assert.That(entries).IsEqualTo(0);
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(guardCalls).IsEqualTo(PublicAdversaryCount);
        await Assert.That(callbackErrors is { Length: PublicAdversaryCount }).IsTrue();
        foreach (var error in callbackErrors ?? [])
        {
            await Assert.That(error is InvalidOperationException).IsTrue();
        }
    }

    /// <summary>A genuine added owner receives its own metadata and the same original property identity.</summary>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    public async Task AddedOwnerUsesExactSharedIdentity()
    {
        var owner = new AddedOwner();
        var property = AddedOwner.ValueProperty;
        var accepted = owner.TryCoerceFrameworkValue(property, static () => true);
        var value = owner.GetValue(property);
        var error = Capture(() => owner.CoerceValue(property));

        await Assert.That(property).IsSameReferenceAs(Owner.ValueProperty);
        await Assert.That(accepted).IsTrue();
        await Assert.That(value).IsEqualTo(Initial + 1);
        await Assert.That(error is InvalidOperationException).IsTrue();
    }
}
