// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Data;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks expression snapshots when a live physical projection changes another local owner.</summary>
public sealed class BindingLocalEnumerationSnapshotTests
{
    /// <summary>Identifies the original physical source.</summary>
    private const string Original = "original";

    /// <summary>Identifies the accepted live physical source.</summary>
    private const string Physical = "physical";

    /// <summary>Identifies the new literal owner.</summary>
    private const string Replacement = "replacement";

    /// <summary>Marks the trusted physical base independently of custom metadata.</summary>
    private static readonly CoerceValueCallback TrustedBase = static (_, value) => value;

    /// <summary>Every binding identity is captured before the first deferred provider can replace another slot.</summary>
    /// <returns>The asynchronous assertions after owner-thread observations.</returns>
    [Test]
    public async Task DeferredProviderCannotReplaceCapturedBindingIdentity()
    {
        var owner = new Owner();
        owner.SetValue(Owner.PhysicalProperty, Original);
        var expression = BindingOperations.SetBinding(owner, Owner.BoundProperty, new Binding { Source = "bound" });
        owner.Coerce = true;
        var calls = 0;
        owner.PublishPhysicalCurrentValue(
            Owner.PhysicalProperty,
            owner.CaptureDeferredCurrentValue(Owner.PhysicalProperty),
            Physical,
            () =>
            {
                calls++;
                owner.SetValue(Owner.BoundProperty, Replacement);
                return Physical;
            },
            TrustedBase);
        var callsBeforeEnumeration = calls;
        var snapshot = owner.GetLocalValueEnumerator();
        object? captured = null;
        while (snapshot.MoveNext())
        {
            if (snapshot.Current.Property != Owner.BoundProperty)
            {
                continue;
            }

            captured = snapshot.Current.Value;
        }

        var local = owner.ReadLocalValue(Owner.BoundProperty);
        var totalCalls = calls;

        await Assert.That(callsBeforeEnumeration).IsEqualTo(0);
        await Assert.That(totalCalls).IsEqualTo(1);
        await Assert.That(captured).IsSameReferenceAs(expression);
        await Assert.That(local).IsEqualTo(Replacement);
    }

    /// <summary>Combines a genuine physical publication with a separate local binding.</summary>
    private sealed class Owner : FrameworkElement
    {
        /// <summary>Identifies the live physical value, registered before the binding slot.</summary>
        internal static readonly DependencyProperty PhysicalProperty = DependencyProperty.Register(
            "SnapshotPhysical",
            typeof(string),
            typeof(Owner),
            new(Original, null, static (owner, value) => ((Owner)owner).Coerce ? "coerced" : value));

        /// <summary>Identifies the independently owned local binding.</summary>
        internal static readonly DependencyProperty BoundProperty = DependencyProperty.Register("SnapshotBound", typeof(string), typeof(Owner));

        /// <summary>Gets or sets whether metadata consumes the current physical input.</summary>
        internal bool Coerce { get; set; }
    }
}
