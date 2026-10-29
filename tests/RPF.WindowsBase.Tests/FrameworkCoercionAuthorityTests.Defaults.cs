// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises the real Freezable default factory and ordinary read-initialization boundary.</summary>
public sealed partial class FrameworkCoercionAuthorityTests
{
    /// <summary>A factory callback can read normally but cannot borrow mutation or initialization authority.</summary>
    /// <param name="initialize">Whether explicit initialization invokes the factory.</param>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FactoryReentryCannotBorrowFrameworkCapability(bool initialize)
    {
        const int PublicAdversaryCount = 4;
        var owner = new FactoryOwner { RejectWrites = true };
        Exception?[]? errors = null;
        object? ordinaryRead = null;
        owner.FactoryAction = () =>
        {
            ordinaryRead = owner.GetValue(FactoryOwner.OtherProperty);
            errors =
            [
                Capture(() => owner.SetValue(FactoryOwner.OtherProperty, Replacement)),
                Capture(() => owner.CoerceValue(FactoryOwner.ValueProperty)),
                Capture(() => owner.ObserveChanges(FactoryOwner.OtherProperty)),
                Capture(() => owner.ReadOrdinaryInitialized()),
            ];
        };

        var accepted = initialize
            ? owner.TryInitializeFrameworkValue(FactoryOwner.ValueProperty, static () => true)
            : owner.TryCoerceFrameworkValue(FactoryOwner.ValueProperty, static () => true);
        var value = owner.GetValue(FactoryOwner.ValueProperty);
        var raw = owner.ReadLocalValue(FactoryOwner.ValueProperty);
        var callbacks = owner.FactoryCallbacks;
        var guards = owner.Guards;

        await Assert.That(accepted).IsTrue();
        await Assert.That(value is FactoryValue { IsFrozen: false }).IsTrue();
        await Assert.That(raw).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(ordinaryRead).IsEqualTo(Initial);
        await Assert.That(callbacks).IsEqualTo(1);
        await Assert.That(guards).IsEqualTo(PublicAdversaryCount);
        await Assert.That(errors is { Length: PublicAdversaryCount }).IsTrue();
        foreach (var error in errors ?? [])
        {
            await Assert.That(error is InvalidOperationException).IsTrue();
        }
    }

    /// <summary>A legitimate newer source written by a factory wins over the old unresolved default attempt.</summary>
    /// <param name="initialize">Whether initialization owns the old attempt.</param>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FactorySourceReplacementRejectsStaleDefault(bool initialize)
    {
        var owner = new FactoryOwner { RejectWrites = true };
        var replacement = new FactoryValue();
        owner.FactoryAction = () =>
        {
            owner.RejectWrites = false;
            try
            {
                owner.SetValue(FactoryOwner.ValueProperty, replacement);
            }
            finally
            {
                owner.RejectWrites = true;
            }
        };

        var accepted = initialize
            ? owner.TryInitializeFrameworkValue(FactoryOwner.ValueProperty, static () => true)
            : owner.TryCoerceFrameworkValue(FactoryOwner.ValueProperty, static () => true);
        var value = owner.GetValue(FactoryOwner.ValueProperty);
        var raw = owner.ReadLocalValue(FactoryOwner.ValueProperty);
        var publicError = Capture(() => owner.CoerceValue(FactoryOwner.ValueProperty));

        await Assert.That(accepted).IsFalse();
        await Assert.That(value).IsSameReferenceAs(replacement);
        await Assert.That(raw).IsSameReferenceAs(replacement);
        await Assert.That(publicError is InvalidOperationException).IsTrue();
    }

    /// <summary>Runs a real per-owner default factory without allowing its application callbacks to inherit privilege.</summary>
    private sealed class FactoryOwner : DependencyObject
    {
        /// <summary>Identifies the real per-owner mutable factory default.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "FrameworkAuthorityFactory",
            typeof(FactoryValue),
            typeof(FactoryOwner),
            CreateFactoryMetadata());

        /// <summary>Identifies a different ordinary value and ordinary initialization target.</summary>
        internal static readonly DependencyProperty OtherProperty = DependencyProperty.Register(
            "FrameworkAuthorityFactoryOther",
            typeof(int),
            typeof(FactoryOwner),
            new(Initial));

        /// <summary>Gets or sets whether ordinary application mutations are rejected.</summary>
        internal bool RejectWrites { get; set; }

        /// <summary>Gets or sets a one-shot real factory action.</summary>
        internal Action? FactoryAction { get; set; }

        /// <summary>Gets actual factory callback entries.</summary>
        internal int FactoryCallbacks { get; private set; }

        /// <summary>Gets actual ordinary virtual verifier entries.</summary>
        internal int Guards { get; private set; }

        /// <summary>Invokes the ordinary protected read-initialization path from an application callback.</summary>
        internal void ReadOrdinaryInitialized() => _ = GetInitializedEffectiveValue(OtherProperty);

        /// <inheritdoc/>
        internal override Freezable GetFactoryDefault(DependencyProperty property, Freezable prototype)
        {
            var callback = FactoryAction;
            FactoryAction = null;
            if (callback is not null)
            {
                FactoryCallbacks++;
                callback();
            }

            return base.GetFactoryDefault(property, prototype);
        }

        /// <inheritdoc/>
        protected override void VerifyMutationAccess()
        {
            base.VerifyMutationAccess();
            Guards++;
            if (!RejectWrites)
            {
                return;
            }

            throw new InvalidOperationException("Application factory owner policy rejected mutation.");
        }

        /// <summary>Creates actual frozen prototype metadata without changing its public default identity.</summary>
        /// <returns>The real internal Freezable factory metadata.</returns>
        private static System.Windows.PropertyMetadata CreateFactoryMetadata()
        {
            var prototype = new FactoryValue();
            prototype.Freeze();
            return System.Windows.PropertyMetadata.CreateFreezableDefault(prototype);
        }
    }

    /// <summary>Supplies genuine Freezable clone/default behavior.</summary>
    private sealed class FactoryValue : Freezable
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new FactoryValue();
    }
}
