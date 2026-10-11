// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks genuine custom coercion acceptance over independent physical references.</summary>
public sealed class DeferredCurrentPhysicalCoercionTests
{
    /// <summary>The physical base.</summary>
    private const string Physical = "XYZ";

    /// <summary>The original raw assignment.</summary>
    private const string Original = "original";

    /// <summary>The later raw assignment.</summary>
    private const string Replacement = "replacement";

    /// <summary>The transformed effective value.</summary>
    private const string Coerced = "CXYZ";

    /// <summary>The known accepted base callback, distinct from custom metadata.</summary>
    private static readonly CoerceValueCallback TrustedBase = static (_, value) => value;

    /// <summary>Identity coercion preserves a live current entry; transformation owns a distinct coercion result.</summary>
    /// <param name="transform">Whether actual metadata changes the physical base.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PhysicalAcceptanceTracksActualModifierOwnership(bool transform)
    {
        var owner = new Owner();
        owner.SetValue(Owner.TextProperty, Original);
        var physical = Physical;
        var calls = 0;
        var coerces = 0;
        owner.Coercing = value =>
        {
            coerces++;
            return transform ? $"C{value}" : value;
        };
        owner.PublishPhysicalCurrentValue(
            Owner.TextProperty,
            owner.CaptureDeferredCurrentValue(Owner.TextProperty),
            Physical,
            () =>
        {
            calls++;
            return physical;
        },
            TrustedBase);
        var change = owner.LastChange;
        var source = owner.ReadValueSource(Owner.TextProperty, out var flags);
        await Assert.That(source).IsEqualTo(BaseValueSourceInternal.Local);
        await Assert.That(flags).IsEqualTo((false, false, true, !transform));
        await Assert.That(coerces).IsEqualTo(1);
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(owner.HasCurrentValueModifier(Owner.TextProperty)).IsEqualTo(!transform);
        await Assert.That(owner.HasCoercedValueModifier(Owner.TextProperty)).IsTrue();
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(transform ? Coerced : Physical);
        await Assert.That(owner.ReadLocalValue(Owner.TextProperty)).IsEqualTo(Physical);
        physical = Replacement;
        await Assert.That(change.NewValue).IsEqualTo(transform ? Coerced : Physical);
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(transform ? Coerced : Physical);
        await Assert.That(owner.ReadLocalValue(Owner.TextProperty)).IsEqualTo(transform ? Replacement : Physical);
        owner.SetValue(Owner.TextProperty, Replacement);
        await Assert.That(owner.HasCurrentValueModifier(Owner.TextProperty)).IsFalse();
        await Assert.That(owner.HasCoercedValueModifier(Owner.TextProperty)).IsEqualTo(transform);
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(transform ? $"C{Replacement}" : Replacement);
        await Assert.That(owner.ReadLocalValue(Owner.TextProperty)).IsEqualTo(Replacement);
    }

    /// <summary>An actual physical continuation accepts a fresh entry after a nested typed source mutation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ActualPhysicalContinuationAcceptsFreshRequestAfterCoercionReentry()
    {
        var owner = new Owner();
        owner.SetValue(Owner.TextProperty, Original);
        owner.Coercing = value =>
        {
            owner.Coercing = null;
            owner.SetValue(Owner.TextProperty, Replacement);
            return value;
        };
        owner.PublishPhysicalCurrentValue(Owner.TextProperty, owner.CaptureDeferredCurrentValue(Owner.TextProperty), Physical, static () => Physical, TrustedBase);
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(Physical);
        await Assert.That(owner.HasCurrentValueModifier(Owner.TextProperty)).IsTrue();
        await Assert.That(owner.HasCoercedValueModifier(Owner.TextProperty)).IsTrue();
    }

    /// <summary>Physical identity coercion does not cache merely because metadata reads retained arguments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IdentityCoercionPublishesIndependentLiveOldAndNewReferences()
    {
        var owner = new Owner();
        owner.SetValue(Owner.TextProperty, Original);
        var physical = Physical;
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, () => physical);
        var previous = owner.CaptureDeferredCurrentValue(Owner.TextProperty);
        owner.PublishPhysicalCurrentValue(Owner.TextProperty, previous, Physical, () => physical, TrustedBase);
        var change = owner.LastChange;
        await Assert.That(change.NewValue).IsEqualTo(Physical);
        physical = Replacement;
        await Assert.That(change.OldValue).IsEqualTo(Replacement);
        await Assert.That(change.NewValue).IsEqualTo(Replacement);
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(Replacement);
    }

    /// <summary>Only a real effective getter accepts an identity-coerced event reference cache.</summary>
    /// <param name="readFirst">Whether the first empty publication is materialized.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task IdentityCoercionReferenceTracksActualEffectiveCache(bool readFirst)
    {
        var owner = new Owner();
        owner.SetValue(Owner.TextProperty, Original);
        var physical = Physical;
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, () => physical);
        var previous = owner.CaptureDeferredCurrentValue(Owner.TextProperty);
        physical = string.Empty;
        owner.PublishPhysicalCurrentValue(Owner.TextProperty, previous, physical, () => physical, TrustedBase);
        var first = owner.LastChange;
        if (readFirst)
        {
            _ = owner.GetValue(Owner.TextProperty);
        }

        previous = owner.CaptureDeferredCurrentValue(Owner.TextProperty);
        physical = Physical;
        owner.PublishPhysicalCurrentValue(Owner.TextProperty, previous, physical, () => physical, TrustedBase);
        var second = owner.LastChange;
        await Assert.That(first.OldValue).IsEqualTo(Physical);
        await Assert.That(first.NewValue).IsEqualTo(readFirst ? string.Empty : Physical);
        await Assert.That(second.OldValue).IsEqualTo(readFirst ? string.Empty : Physical);
        await Assert.That(second.NewValue).IsEqualTo(Physical);
    }

    /// <summary>Failed physical acceptance preserves the old unresolved entry or its actual getter cache.</summary>
    /// <param name="readOld">Whether coercion reads the still-selected prior provider.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PhysicalCoercionFailurePreservesActualPriorCache(bool readOld)
    {
        var owner = new Owner();
        owner.SetValue(Owner.TextProperty, Original);
        var physical = Physical;
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, () => physical);
        owner.Coercing = _ =>
        {
            if (readOld)
            {
                _ = owner.GetValue(Owner.TextProperty);
            }

            throw new InvalidOperationException("physical coercion");
        };
        Exception? failure = null;
        try
        {
            owner.PublishPhysicalCurrentValue(Owner.TextProperty, owner.CaptureDeferredCurrentValue(Owner.TextProperty), physical, () => physical, TrustedBase);
        }
        catch (InvalidOperationException exception)
        {
            failure = exception;
        }

        physical = Replacement;
        await Assert.That(failure).IsNotNull();
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(readOld ? Physical : Replacement);
    }

    /// <summary>Owns actual metadata callbacks without reading their arguments.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>The physical property.</summary>
        internal static readonly DependencyProperty TextProperty = DependencyProperty.Register(
            "PhysicalCoercionText",
            typeof(string),
            typeof(Owner),
            new(
            string.Empty,
            static (owner, change) => ((Owner)owner).LastChange = change,
            static (owner, value) => ((Owner)owner).Coercing?.Invoke(value) ?? value));

        /// <summary>Gets or sets custom coercion.</summary>
        internal Func<object?, object?>? Coercing { get; set; }

        /// <summary>Gets or sets the last metadata arguments.</summary>
        internal DependencyPropertyChangedEventArgs LastChange { get; set; }
    }
}
