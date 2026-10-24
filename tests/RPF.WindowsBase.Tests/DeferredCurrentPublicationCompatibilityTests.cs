// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks compatibility publication overloads preserve omitted and explicit observer history.</summary>
public sealed class DeferredCurrentPublicationCompatibilityTests
{
    /// <summary>Legacy overloads recover the Core cache while explicit null remains an actual prior value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LegacyAndExplicitPreviousValuesRemainDistinct()
    {
        var explicitOwner = new Owner();
        explicitOwner.SetValue(Owner.TextProperty, "stale-explicit");
        var explicitChanges = new List<RPF.Core.ReactivePropertyChange<object?>>();
        using var explicitSubscription = explicitOwner.ObserveChanges(Owner.TextProperty).Subscribe(new Observer<RPF.Core.ReactivePropertyChange<object?>>(explicitChanges.Add));
        explicitOwner.PublishAcceptedDeferredMutationWithHistory(Owner.TextProperty, explicitOwner.CaptureDeferredCurrentValue(Owner.TextProperty), static () => "explicit-current", null);

        await Assert.That(explicitChanges.Count).IsEqualTo(1);
        await Assert.That(explicitChanges[0].OldValue).IsNull();

        var legacyOwner = new Owner();
        legacyOwner.SetValue(Owner.TextProperty, "stale-legacy");
        var legacyChanges = new List<RPF.Core.ReactivePropertyChange<object?>>();
        using var legacySubscription = legacyOwner.ObserveChanges(Owner.TextProperty).Subscribe(new Observer<RPF.Core.ReactivePropertyChange<object?>>(legacyChanges.Add));
        legacyOwner.PublishAcceptedDeferredMutation(Owner.TextProperty, legacyOwner.CaptureDeferredCurrentValue(Owner.TextProperty), static () => "legacy-current");

        await Assert.That(legacyChanges.Count).IsEqualTo(1);
        await Assert.That(legacyChanges[0].OldValue).IsEqualTo("stale-legacy");
    }

    /// <summary>The legacy physical overload also samples the typed cache after acceptance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LegacyPhysicalOverloadUsesTypedCache()
    {
        var owner = new Owner();
        owner.SetValue(Owner.TextProperty, "stale-physical");
        var changes = new List<RPF.Core.ReactivePropertyChange<object?>>();
        using var subscription = owner.ObserveChanges(Owner.TextProperty).Subscribe(new Observer<RPF.Core.ReactivePropertyChange<object?>>(changes.Add));

        owner.PublishPhysicalCurrentValue(
            Owner.TextProperty,
            owner.CaptureDeferredCurrentValue(Owner.TextProperty),
            "physical-current",
            static () => "physical-current",
            Owner.TrustedCoerce);

        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].OldValue).IsEqualTo("stale-physical");
    }

    /// <summary>Provides one identity-coerced property for compatibility tests.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>The property's trusted identity coercer.</summary>
        internal static readonly CoerceValueCallback TrustedCoerce = static (_, value) => value;

        /// <summary>The property used by the tests.</summary>
        internal static readonly DependencyProperty TextProperty = DependencyProperty.Register(
            "PublicationCompatibilityText",
            typeof(string),
            typeof(Owner),
            new("default", null, TrustedCoerce));
    }

    /// <summary>Records typed observer emissions.</summary>
    /// <typeparam name="T">The observed notification type.</typeparam>
    /// <param name="next">The emission callback.</param>
    private sealed class Observer<T>(Action<T> next) : IObserver<T>
    {
        /// <inheritdoc />
        public void OnNext(T value) => next(value);

        /// <inheritdoc />
        public void OnError(Exception error) => throw error;

        /// <inheritdoc />
        public void OnCompleted() { }
    }
}
