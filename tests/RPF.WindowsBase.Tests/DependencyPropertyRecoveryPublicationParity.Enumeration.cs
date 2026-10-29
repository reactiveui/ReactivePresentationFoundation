// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Data;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks local enumeration when a deferred current value changes another property.</summary>
public sealed partial class DependencyPropertyRecoveryPublicationParity
{
    /// <summary>The current value before deferred resolution.</summary>
    private const string Current = "current";

    /// <summary>The value installed by the deferred factory.</summary>
    private const string Replacement = "replaced";

    /// <summary>The deferred factory's value.</summary>
    private const string Deferred = "deferred";

    /// <summary>The deferred property, registered before the independently modified property.</summary>
    private static readonly DependencyProperty DeferredProperty = DependencyProperty.RegisterAttached(
        "EnumerationDeferred",
        typeof(string),
        typeof(DependencyPropertyRecoveryPublicationParity),
        new("default"));

    /// <summary>The property replaced while deferred enumeration is in progress.</summary>
    private static readonly DependencyProperty OtherProperty = DependencyProperty.RegisterAttached(
        "EnumerationOther",
        typeof(string),
        typeof(DependencyPropertyRecoveryPublicationParity),
        new("default"));

    /// <summary>Enumeration observes the replacement when a deferred factory reenters another local source.</summary>
    /// <param name="binding">Whether the original source is a binding rather than a current value.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EnumerationObservesReentrantReplacement(bool binding)
    {
        var owner = new FrameworkElement();
        if (binding)
        {
            _ = BindingOperations.SetBinding(owner, OtherProperty, new Binding { Source = "bound" });
        }
        else
        {
            owner.SetCurrentValue(OtherProperty, Current);
        }

        var calls = 0;
        owner.InstallDeferredCurrentValueRequest(DeferredProperty, () =>
        {
            calls++;
            owner.SetValue(OtherProperty, Replacement);
            return Deferred;
        });

        var snapshot = owner.GetLocalValueEnumerator();
        object? observed = null;
        var otherEntries = 0;
        while (snapshot.MoveNext())
        {
            if (snapshot.Current.Property == OtherProperty)
            {
                observed = snapshot.Current.Value;
                otherEntries++;
            }
        }

        var local = owner.ReadLocalValue(OtherProperty);
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(otherEntries).IsEqualTo(1);
        await Assert.That(observed).IsEqualTo(Replacement);
        await Assert.That(local).IsEqualTo(Replacement);
    }
}
