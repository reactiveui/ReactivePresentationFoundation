// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Data;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises real newer accepted sources and captured structural revisions.</summary>
public sealed partial class FrameworkCoercionAuthorityTests
{
    /// <summary>Observer reentry retains genuine metadata history while rejecting stale framework continuation.</summary>
    /// <param name="replace">Whether the observer accepts a newer value rather than invalidating the captured route.</param>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TypedObserverInvalidationRetainsAcceptedMetadataHistory(bool replace)
    {
        const int NestedAcceptanceCount = 2;
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, Initial);
        var acceptedBefore = owner.Accepted.Count;
        ulong revision = 1;
        var capturedRevision = revision;
        var observed = false;
        using var subscription = owner.ObserveChanges(Owner.ValueProperty).Subscribe(new ChangeObserver(() =>
        {
            if (observed)
            {
                return;
            }

            observed = true;
            if (!replace)
            {
                revision++;
                return;
            }

            owner.Transform = false;
            owner.RejectPublicWrites = false;
            try
            {
                owner.SetValue(Owner.ValueProperty, Replacement);
            }
            finally
            {
                owner.RejectPublicWrites = true;
            }
        }));
        owner.Transform = true;
        owner.RejectPublicWrites = true;
        var mayContinue = owner.TryCoerceFrameworkValue(Owner.ValueProperty, () => revision == capturedRevision);
        var value = owner.Value;
        var metadata = owner.MetadataChanges.ToArray();
        var virtualChanges = owner.Changes.Count;
        var accepted = owner.Accepted.Count - acceptedBefore;
        var publicError = Capture(() => owner.CoerceValue(Owner.ValueProperty));

        await Assert.That(observed).IsTrue();
        await Assert.That(mayContinue).IsFalse();
        await Assert.That(value).IsEqualTo(replace ? Replacement : Initial + 1);
        await Assert.That(accepted).IsEqualTo(replace ? NestedAcceptanceCount : 1);
        await Assert.That(virtualChanges).IsEqualTo(replace ? 1 : 0);
        await Assert.That(metadata.Length).IsEqualTo(replace ? NestedAcceptanceCount : 1);
        await Assert.That(metadata[^1].Old).IsEqualTo(Initial);
        await Assert.That(metadata[^1].New).IsEqualTo(Initial + 1);
        if (replace)
        {
            await Assert.That(metadata[0].Old).IsEqualTo(Initial + 1);
            await Assert.That(metadata[0].New).IsEqualTo(Replacement);
        }

        await Assert.That(publicError is InvalidOperationException).IsTrue();
    }

    /// <summary>A newer legitimate public source acceptance supersedes the captured framework candidate.</summary>
    /// <param name="stage">The actual callback boundary replacing the source.</param>
    /// <param name="current">Whether the newer source is an actual current assignment.</param>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    [Arguments(CallbackStage.Getter, false)]
    [Arguments(CallbackStage.Evaluate, false)]
    [Arguments(CallbackStage.Coerce, false)]
    [Arguments(CallbackStage.Begin, false)]
    [Arguments(CallbackStage.Getter, true)]
    [Arguments(CallbackStage.Coerce, true)]
    public async Task NewerAcceptedSourceSupersedesFrameworkCandidate(CallbackStage stage, bool current)
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, Initial);
        owner.RejectPublicWrites = true;
        owner.Transform = true;
        owner.Stage = stage;
        owner.Callback = () =>
        {
            owner.Transform = false;
            owner.RejectPublicWrites = false;
            try
            {
                if (current)
                {
                    owner.SetCurrentValue(Owner.ValueProperty, Replacement);
                }
                else
                {
                    owner.SetValue(Owner.ValueProperty, Replacement);
                }
            }
            finally
            {
                owner.RejectPublicWrites = true;
            }
        };

        var accepted = owner.TryCoerceFrameworkValue(Owner.ValueProperty, static () => true);
        var value = owner.Value;
        var local = owner.ReadLocalValue(Owner.ValueProperty);
        var calls = owner.CallbackCalls;
        var latest = owner.Accepted[^1];
        var publicError = Capture(() => owner.CoerceValue(Owner.ValueProperty));

        await Assert.That(accepted).IsFalse();
        await Assert.That(value).IsEqualTo(Replacement);
        await Assert.That(local).IsEqualTo(Replacement);
        await Assert.That(latest).IsEqualTo(Replacement);
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(publicError is InvalidOperationException).IsTrue();
    }

    /// <summary>Binding replacement in a real metadata callback owns both expression identity and effective state.</summary>
    /// <param name="replace">Whether the callback replaces the binding or updates its same source.</param>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReentrantBindingTransferRetainsLatestAcceptedOwner(bool replace)
    {
        const int NewSourceIncrement = 2;
        var owner = new Owner();
        var oldSource = new Source();
        var newSource = new Source { Value = Replacement };
        var original = BindingOperations.SetBinding(owner, Owner.ValueProperty, new Binding(nameof(Source.Value)) { Source = oldSource });
        BindingExpressionBase latestExpression = original;
        owner.RejectPublicWrites = true;
        owner.Transform = true;
        owner.Stage = CallbackStage.Coerce;
        owner.Callback = () =>
        {
            owner.Transform = false;
            owner.RejectPublicWrites = false;
            try
            {
                if (replace)
                {
                    latestExpression = BindingOperations.SetBinding(owner, Owner.ValueProperty, new Binding(nameof(Source.Value)) { Source = newSource });
                }
                else
                {
                    oldSource.Value = Replacement;
                }
            }
            finally
            {
                owner.RejectPublicWrites = true;
            }
        };

        var accepted = owner.TryCoerceFrameworkValue(Owner.ValueProperty, static () => true);
        var valueAfterCallback = owner.Value;
        var expressionAfterCallback = BindingOperations.GetBindingExpression(owner, Owner.ValueProperty);
        var currentAfterCallback = owner.HasCurrentValueModifier(Owner.ValueProperty);
        owner.RejectPublicWrites = false;
        oldSource.Value = Replacement + 1;
        var valueAfterOldSource = owner.Value;
        if (replace)
        {
            newSource.Value = Replacement + NewSourceIncrement;
        }

        var finalValue = owner.Value;
        var finalExpression = BindingOperations.GetBindingExpression(owner, Owner.ValueProperty);

        await Assert.That(accepted).IsFalse();
        await Assert.That(valueAfterCallback).IsEqualTo(Replacement);
        await Assert.That(expressionAfterCallback).IsSameReferenceAs(latestExpression);
        await Assert.That(currentAfterCallback).IsFalse();
        await Assert.That(valueAfterOldSource).IsEqualTo(replace ? Replacement : Replacement + 1);
        await Assert.That(finalValue).IsEqualTo(replace ? Replacement + NewSourceIncrement : Replacement + 1);
        await Assert.That(finalExpression).IsSameReferenceAs(latestExpression);
        await Assert.That(ReferenceEquals(original, latestExpression)).IsEqualTo(!replace);
    }

    /// <summary>Repeated framework constraints preserve the actual live binding rather than installing local/current values.</summary>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    public async Task FrameworkRecoercionPreservesBindingAndOriginalRawInput()
    {
        var owner = new Owner();
        var source = new Source();
        var expression = BindingOperations.SetBinding(owner, Owner.ValueProperty, new Binding(nameof(Source.Value)) { Source = source });
        owner.RejectPublicWrites = true;
        owner.Transform = true;
        var constrained = owner.TryCoerceFrameworkValue(Owner.ValueProperty, static () => true);
        var constrainedValue = owner.Value;
        var constrainedBinding = BindingOperations.GetBindingExpression(owner, Owner.ValueProperty);
        owner.Transform = false;
        var restored = owner.TryCoerceFrameworkValue(Owner.ValueProperty, static () => true);
        var restoredValue = owner.Value;
        var restoredBinding = BindingOperations.GetBindingExpression(owner, Owner.ValueProperty);
        var current = owner.HasCurrentValueModifier(Owner.ValueProperty);
        owner.RejectPublicWrites = false;
        source.Value = Replacement;
        var transferred = owner.Value;

        await Assert.That(constrained).IsTrue();
        await Assert.That(constrainedValue).IsEqualTo(Initial + 1);
        await Assert.That(constrainedBinding).IsSameReferenceAs(expression);
        await Assert.That(restored).IsTrue();
        await Assert.That(restoredValue).IsEqualTo(Initial);
        await Assert.That(restoredBinding).IsSameReferenceAs(expression);
        await Assert.That(current).IsFalse();
        await Assert.That(transferred).IsEqualTo(Replacement);
    }

    /// <summary>The captured route revision rejects detach-and-reattach even when final owner identity is unchanged.</summary>
    /// <param name="initialize">Whether initialization is under test.</param>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task StaleStructuralRevisionCannotPublish(bool initialize)
    {
        var owner = new Owner { RejectPublicWrites = true, Transform = true, Stage = CallbackStage.Coerce };
        const ulong DetachAndReattachRevisionIncrement = 2;
        ulong membershipRevision = 1;
        var capturedRevision = membershipRevision;
        owner.Callback = () => membershipRevision += DetachAndReattachRevisionIncrement;
        var accepted = initialize
            ? owner.TryInitializeFrameworkValue(Owner.ValueProperty, () => membershipRevision == capturedRevision)
            : owner.TryCoerceFrameworkValue(Owner.ValueProperty, () => membershipRevision == capturedRevision);
        var beforeRetry = owner.Value;
        var oldAcceptances = owner.Accepted.Count;
        capturedRevision = membershipRevision;
        var retryAccepted = initialize
            ? owner.TryInitializeFrameworkValue(Owner.ValueProperty, () => membershipRevision == capturedRevision)
            : owner.TryCoerceFrameworkValue(Owner.ValueProperty, () => membershipRevision == capturedRevision);
        var afterRetry = owner.Value;

        await Assert.That(accepted).IsFalse();
        await Assert.That(beforeRetry).IsEqualTo(Initial);
        await Assert.That(oldAcceptances).IsEqualTo(0);
        await Assert.That(retryAccepted).IsTrue();
        await Assert.That(afterRetry).IsEqualTo(Initial + 1);
    }

    /// <summary>A rejected entry never invokes a source, getter or coercer and cannot leave privilege behind.</summary>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    public async Task RejectedEntryDoesNotAcceptOrInvokeCallbacks()
    {
        var owner = new Owner { RejectPublicWrites = true, Transform = true, Stage = CallbackStage.Coerce, Callback = static () => throw new InvalidOperationException("Must not enter.") };
        var accepted = owner.TryCoerceFrameworkValue(Owner.ValueProperty, static () => false);
        var initialized = owner.TryInitializeFrameworkValue(Owner.ValueProperty, static () => false);
        var getters = owner.GetterCalls;
        var evaluations = owner.EvaluationCalls;
        var callbacks = owner.CallbackCalls;
        var storageWrites = owner.Accepted.Count;
        var publicError = Capture(() => owner.SetValue(Owner.ValueProperty, Replacement));

        await Assert.That(accepted).IsFalse();
        await Assert.That(initialized).IsFalse();
        await Assert.That(getters).IsEqualTo(0);
        await Assert.That(evaluations).IsEqualTo(0);
        await Assert.That(callbacks).IsEqualTo(0);
        await Assert.That(storageWrites).IsEqualTo(0);
        await Assert.That(publicError is InvalidOperationException).IsTrue();
    }

    /// <summary>Postacceptance route changes stop expansion while retaining the already committed effective value.</summary>
    /// <param name="stage">The postacceptance application callback.</param>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    [Arguments(CallbackStage.Changed)]
    [Arguments(CallbackStage.End)]
    public async Task PostAcceptanceRouteChangeReportsNoContinuation(CallbackStage stage)
    {
        var owner = new Owner { RejectPublicWrites = true, Transform = true, Stage = stage };
        ulong revision = 1;
        var captured = revision;
        owner.Callback = () => revision++;
        var mayContinue = owner.TryCoerceFrameworkValue(Owner.ValueProperty, () => revision == captured);
        var value = owner.Value;
        var storageWrites = owner.Accepted.Count;
        var publicError = Capture(() => owner.CoerceValue(Owner.ValueProperty));

        await Assert.That(mayContinue).IsFalse();
        await Assert.That(value).IsEqualTo(Initial + 1);
        await Assert.That(storageWrites).IsEqualTo(1);
        await Assert.That(publicError is InvalidOperationException).IsTrue();
    }
}
