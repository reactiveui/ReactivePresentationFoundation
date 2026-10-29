// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.WindowsBase.Tests;

/// <summary>Checks no-authority-leak behavior across rejected preparations and postacceptance failures.</summary>
public sealed partial class FrameworkCoercionAuthorityTests
{
    /// <summary>Unwinding preserves original failures and public guards before a separately admitted retry.</summary>
    /// <param name="initialize">Whether the explicit initialization path is under test.</param>
    /// <param name="stage">The actual throwing callback.</param>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    [Arguments(false, CallbackStage.Resolve)]
    [Arguments(false, CallbackStage.Getter)]
    [Arguments(false, CallbackStage.Evaluate)]
    [Arguments(false, CallbackStage.Coerce)]
    [Arguments(false, CallbackStage.Begin)]
    [Arguments(false, CallbackStage.Changed)]
    [Arguments(false, CallbackStage.End)]
    [Arguments(true, CallbackStage.Resolve)]
    [Arguments(true, CallbackStage.Evaluate)]
    [Arguments(true, CallbackStage.Coerce)]
    public async Task ExceptionUnwindCannotLeakFrameworkAuthority(bool initialize, CallbackStage stage)
    {
        var failure = new InvalidOperationException("Original framework callback failure.");
        var owner = new Owner { RejectPublicWrites = true, Transform = true, Stage = stage, Callback = () => throw failure };
        var error = Capture(() =>
        {
            if (initialize)
            {
                _ = owner.TryInitializeFrameworkValue(Owner.ValueProperty, static () => true);
            }
            else
            {
                _ = owner.TryCoerceFrameworkValue(Owner.ValueProperty, static () => true);
            }
        });
        var errorsAfterUnwind = owner.TryPublicAdversaries();
        var acceptedBeforeRetry = owner.Accepted.Count;
        var retained = owner.Value;
        owner.Stage = null;
        owner.Transform = false;
        var retry = owner.TryCoerceFrameworkValue(Owner.ValueProperty, static () => true);
        var afterRetry = owner.Value;
        var postAcceptanceFailure = stage is CallbackStage.Changed or CallbackStage.End;

        await Assert.That(error).IsSameReferenceAs(failure);
        foreach (var rejected in errorsAfterUnwind)
        {
            await Assert.That(rejected is InvalidOperationException).IsTrue();
        }

        await Assert.That(acceptedBeforeRetry).IsEqualTo(postAcceptanceFailure ? 1 : 0);
        await Assert.That(retained).IsEqualTo(postAcceptanceFailure ? Initial + 1 : Initial);
        await Assert.That(retry).IsTrue();
        await Assert.That(afterRetry).IsEqualTo(Initial);
    }

    /// <summary>UnsetValue retains prior state through a real accepted constraint without manufacturing a raw value.</summary>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    public async Task UnsetPreparationRetainsNativeAcceptedConstraint()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, Initial);
        var before = owner.Accepted.Count;
        owner.RejectPublicWrites = true;
        owner.ReturnUnset = true;
        var accepted = owner.TryCoerceFrameworkValue(Owner.ValueProperty, static () => true);
        var value = owner.Value;
        var after = owner.Accepted.Count;
        var raw = owner.ReadLocalValue(Owner.ValueProperty);

        await Assert.That(accepted).IsTrue();
        await Assert.That(value).IsEqualTo(Initial);
        await Assert.That(raw).IsEqualTo(Initial);
        await Assert.That(after).IsEqualTo(before + 1);
    }

    /// <summary>A predicate failure unwinds the private capability before a fresh attempt can run.</summary>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    public async Task ThrowingAdmissionPredicateCannotLeakOrBlockLaterEntry()
    {
        var owner = new Owner { RejectPublicWrites = true, Transform = true };
        var failure = new InvalidOperationException("Original route admission failure.");
        var error = Capture(() => owner.TryCoerceFrameworkValue(Owner.ValueProperty, () => throw failure));
        var publicError = Capture(() => owner.CoerceValue(Owner.ValueProperty));
        var retry = owner.TryCoerceFrameworkValue(Owner.ValueProperty, static () => true);
        var value = owner.Value;

        await Assert.That(error).IsSameReferenceAs(failure);
        await Assert.That(publicError is InvalidOperationException).IsTrue();
        await Assert.That(retry).IsTrue();
        await Assert.That(value).IsEqualTo(Initial + 1);
    }

    /// <summary>A later structural predicate failure preserves actual acceptance and unwinds before a fresh admission.</summary>
    /// <param name="initialize">Whether initialization owns the attempt.</param>
    /// <param name="stage">The real callback after which the predicate throws.</param>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    [Arguments(false, CallbackStage.Resolve)]
    [Arguments(false, CallbackStage.Evaluate)]
    [Arguments(false, CallbackStage.Coerce)]
    [Arguments(false, CallbackStage.Changed)]
    [Arguments(false, CallbackStage.End)]
    [Arguments(true, CallbackStage.Resolve)]
    [Arguments(true, CallbackStage.Evaluate)]
    [Arguments(true, CallbackStage.Coerce)]
    public async Task LateThrowingPredicatePreservesAcceptanceAndCannotLeakAuthority(bool initialize, CallbackStage stage)
    {
        var failure = new InvalidOperationException("Original late route admission failure.");
        var armed = false;
        var owner = new Owner
        {
            RejectPublicWrites = true,
            Transform = true,
            Stage = stage,
            Callback = () => armed = true,
        };
        bool Admit() => armed ? throw failure : true;

        var error = Capture(() =>
        {
            if (initialize)
            {
                _ = owner.TryInitializeFrameworkValue(Owner.ValueProperty, Admit);
            }
            else
            {
                _ = owner.TryCoerceFrameworkValue(Owner.ValueProperty, Admit);
            }
        });
        var callbacks = owner.CallbackCalls;
        var acceptedBeforeRetry = owner.Accepted.Count;
        var valueBeforeRetry = owner.Value;
        var errorsAfterUnwind = owner.TryPublicAdversaries();
        owner.Transform = false;
        var retry = owner.TryCoerceFrameworkValue(Owner.ValueProperty, static () => true);
        var valueAfterRetry = owner.Value;
        var postAcceptanceFailure = stage is CallbackStage.Changed or CallbackStage.End;

        await Assert.That(error).IsSameReferenceAs(failure);
        await Assert.That(callbacks).IsEqualTo(1);
        await Assert.That(acceptedBeforeRetry).IsEqualTo(postAcceptanceFailure ? 1 : 0);
        await Assert.That(valueBeforeRetry).IsEqualTo(postAcceptanceFailure ? Initial + 1 : Initial);
        foreach (var rejected in errorsAfterUnwind)
        {
            await Assert.That(rejected is InvalidOperationException).IsTrue();
        }

        await Assert.That(retry).IsTrue();
        await Assert.That(valueAfterRetry).IsEqualTo(Initial);
    }
}
