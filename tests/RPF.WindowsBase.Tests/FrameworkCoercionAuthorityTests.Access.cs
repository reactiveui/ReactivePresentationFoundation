// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks intrinsic admission restrictions before any optional or application callback.</summary>
public sealed partial class FrameworkCoercionAuthorityTests
{
    /// <summary>Framework admission cannot write read-only identities or properties owned by an unrelated type.</summary>
    /// <param name="initialize">Whether the initialization path is exercised.</param>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RejectsReadOnlyAndUnownedProperties(bool initialize)
    {
        var owner = new Owner();
        var unrelated = new DependencyObject();
        var predicateCalls = 0;
        bool Admit()
        {
            predicateCalls++;
            return true;
        }

        var readOnly = Capture(() =>
        {
            if (initialize)
            {
                _ = owner.TryInitializeFrameworkValue(Owner.ReadOnlyKey.DependencyProperty, Admit);
            }
            else
            {
                _ = owner.TryCoerceFrameworkValue(Owner.ReadOnlyKey.DependencyProperty, Admit);
            }
        });
        var unowned = Capture(() =>
        {
            if (initialize)
            {
                _ = unrelated.TryInitializeFrameworkValue(Owner.ValueProperty, Admit);
            }
            else
            {
                _ = unrelated.TryCoerceFrameworkValue(Owner.ValueProperty, Admit);
            }
        });
        var getterCalls = owner.GetterCalls;
        var evaluationCalls = owner.EvaluationCalls;

        await Assert.That(readOnly is InvalidOperationException).IsTrue();
        await Assert.That(unowned is ArgumentException).IsTrue();
        await Assert.That(predicateCalls).IsEqualTo(0);
        await Assert.That(getterCalls).IsEqualTo(0);
        await Assert.That(evaluationCalls).IsEqualTo(0);
    }

    /// <summary>Even a virtual verifier omitting its base cannot authorize frozen framework storage.</summary>
    /// <param name="initialize">Whether the explicit initialization path is exercised.</param>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FrozenOwnerIsRejectedBeforePredicate(bool initialize)
    {
        var owner = new FrozenOwner();
        owner.Freeze();
        var before = owner.CoercerCalls;
        var predicateCalls = 0;
        bool Admit()
        {
            predicateCalls++;
            return true;
        }

        var error = Capture(() =>
        {
            if (initialize)
            {
                _ = owner.TryInitializeFrameworkValue(FrozenOwner.ValueProperty, Admit);
            }
            else
            {
                _ = owner.TryCoerceFrameworkValue(FrozenOwner.ValueProperty, Admit);
            }
        });
        var finalCalls = owner.CoercerCalls;

        await Assert.That(error is InvalidOperationException).IsTrue();
        await Assert.That(predicateCalls).IsEqualTo(0);
        await Assert.That(finalCalls).IsEqualTo(before);
    }

    /// <summary>Framework entry enforces the private physical owner before all predicate and application hooks.</summary>
    /// <param name="initialize">Whether initialization is attempted.</param>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ForeignThreadCannotEnterFrameworkOperation(bool initialize)
    {
        var owner = new Owner { RejectPublicWrites = true };
        var predicateCalls = 0;
        Exception? error = null;
        bool Admit()
        {
            predicateCalls++;
            return true;
        }

        const int ThreadJoinTimeoutSeconds = 10;
        var thread = new Thread(() => error = Capture(() =>
        {
            if (initialize)
            {
                _ = owner.TryInitializeFrameworkValue(Owner.ValueProperty, Admit);
            }
            else
            {
                _ = owner.TryCoerceFrameworkValue(Owner.ValueProperty, Admit);
            }
        })) { IsBackground = true };
        thread.Start();
        var joined = thread.Join(TimeSpan.FromSeconds(ThreadJoinTimeoutSeconds));
        var getters = owner.GetterCalls;
        var evaluations = owner.EvaluationCalls;
        var guards = owner.GuardCalls;
        var accepted = owner.Accepted.Count;

        await Assert.That(joined).IsTrue();
        await Assert.That(error is InvalidOperationException).IsTrue();
        await Assert.That(predicateCalls).IsEqualTo(0);
        await Assert.That(getters).IsEqualTo(0);
        await Assert.That(evaluations).IsEqualTo(0);
        await Assert.That(guards).IsEqualTo(0);
        await Assert.That(accepted).IsEqualTo(0);
    }

    /// <summary>A freeze committed by a coercion callback invalidates the outer write and preserves the frozen snapshot.</summary>
    /// <param name="initialize">Whether initialization owns the outer attempt.</param>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FreezeDuringCoercionStopsOuterAcceptance(bool initialize)
    {
        var owner = new FrozenOwner { Transform = true, FreezeDuringCoercion = true };
        var accepted = initialize
            ? owner.TryInitializeFrameworkValue(FrozenOwner.ValueProperty, static () => true)
            : owner.TryCoerceFrameworkValue(FrozenOwner.ValueProperty, static () => true);
        var frozen = owner.IsFrozen;
        var value = owner.GetValue(FrozenOwner.ValueProperty);

        await Assert.That(accepted).IsFalse();
        await Assert.That(frozen).IsTrue();
        await Assert.That(value).IsEqualTo(Initial);
    }

    /// <summary>Recoercion materializes an accepted deferred input before freeze captures its immutable effective value.</summary>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    public async Task FreezeDuringDeferredRecoercionPreservesMaterializedSnapshot()
    {
        var owner = new FrozenOwner();
        owner.SetValue(FrozenOwner.ValueProperty, Initial);
        var physical = Replacement;
        var providerCalls = 0;
        owner.InstallDeferredCurrentValueRequest(FrozenOwner.ValueProperty, () =>
        {
            providerCalls++;
            return physical;
        });
        var callsBeforeRecoercion = providerCalls;
        owner.Transform = true;
        owner.FreezeDuringCoercion = true;
        var accepted = owner.TryCoerceFrameworkValue(FrozenOwner.ValueProperty, static () => true);
        var callsAfterRecoercion = providerCalls;
        var frozen = owner.IsFrozen;
        physical = Replacement + 1;
        var value = owner.GetValue(FrozenOwner.ValueProperty);
        var callsAfterFrozenRead = providerCalls;

        await Assert.That(callsBeforeRecoercion).IsEqualTo(0);
        await Assert.That(callsAfterRecoercion).IsEqualTo(1);
        await Assert.That(accepted).IsFalse();
        await Assert.That(frozen).IsTrue();
        await Assert.That(value).IsEqualTo(Replacement);
        await Assert.That(callsAfterFrozenRead).IsEqualTo(1);
    }
}
