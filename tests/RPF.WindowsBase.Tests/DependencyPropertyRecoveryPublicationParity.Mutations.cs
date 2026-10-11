// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks local enumeration when a deferred current value changes another property.</summary>
public sealed partial class DependencyPropertyRecoveryPublicationParity
{
    /// <summary>The original local value in mutation cases.</summary>
    private const string Original = "original";

    /// <summary>The later property's coerced value.</summary>
    private const string Coerced = "coerced";

    /// <summary>The deferred entry when it is the only local value.</summary>
    private const string DeferredOnly = "MutationDeferred=deferred";

    /// <summary>The factory call count when the deferred entry is visited twice.</summary>
    private const int TwoFactoryCalls = 2;

    /// <summary>Tests how insertion shifts the remaining indexed entries while enumeration is created.</summary>
    /// <param name="before">Whether the inserted property is registered before the deferred property.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task DeferredEnumerationUsesCurrentIndexedEntriesAfterInsertion(bool before)
    {
        var owner = new MutationOwner();
        owner.SetValue(before ? MutationOwner.After : MutationOwner.Later, Original);
        var calls = 0;
        owner.InstallDeferredCurrentValueRequest(MutationOwner.DeferredEntry, () =>
        {
            calls++;
            owner.SetValue(before ? MutationOwner.Before : MutationOwner.After, "added");
            return Deferred;
        });

        var entries = CaptureEntries(owner);
        await Assert.That(calls).IsEqualTo(before ? TwoFactoryCalls : 1);
        await Assert.That(entries).IsEqualTo(before ? "MutationDeferred=deferred,MutationDeferred=deferred" : "MutationDeferred=deferred,MutationAfter=added");
    }

    /// <summary>Removing a later entry during projection exhausts the initially counted indexed entries.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task DeferredEnumerationThrowsWhenLaterEntryIsRemoved()
    {
        var owner = new MutationOwner();
        owner.SetValue(MutationOwner.After, Original);
        var calls = 0;
        owner.InstallDeferredCurrentValueRequest(MutationOwner.DeferredEntry, () =>
        {
            calls++;
            owner.ClearValue(MutationOwner.After);
            return Deferred;
        });

        Exception? failure = null;
        try
        {
            _ = owner.GetLocalValueEnumerator();
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(failure is IndexOutOfRangeException).IsTrue();
    }

    /// <summary>A guarded nested enumeration resolves the deferred factory for both snapshots.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task DeferredEnumerationAllowsGuardedReentry()
    {
        var owner = new MutationOwner();
        var calls = 0;
        string? nested = null;
        owner.InstallDeferredCurrentValueRequest(MutationOwner.DeferredEntry, () =>
        {
            calls++;
            if (calls == 1)
            {
                nested = CaptureEntries(owner);
            }

            return Deferred;
        });

        var outer = CaptureEntries(owner);
        await Assert.That(calls).IsEqualTo(TwoFactoryCalls);
        await Assert.That(nested).IsEqualTo(DeferredOnly);
        await Assert.That(outer).IsEqualTo(DeferredOnly);
    }

    /// <summary>Coercing a later property during projection leaves its local base in the snapshot.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task DeferredEnumerationRetainsCoercedLocalBase()
    {
        var owner = new MutationOwner();
        owner.SetValue(MutationOwner.Later, Original);
        var calls = 0;
        owner.InstallDeferredCurrentValueRequest(MutationOwner.DeferredEntry, () =>
        {
            calls++;
            owner.Coercion = true;
            owner.CoerceValue(MutationOwner.Later);
            return Deferred;
        });

        var entries = CaptureEntries(owner);
        var local = owner.ReadLocalValue(MutationOwner.Later);
        var effective = owner.GetValue(MutationOwner.Later);
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(entries).IsEqualTo("MutationDeferred=deferred,MutationLater=original");
        await Assert.That(local).IsEqualTo(Original);
        await Assert.That(effective).IsEqualTo(Coerced);
    }

    /// <summary>Nonlocal coercion contributes to the scan bound without becoming a local entry.</summary>
    /// <param name="insert">Whether the factory adds a property before the nonlocal entry.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DeferredEnumerationCountsNonlocalCoercion(bool insert)
    {
        var owner = new MutationOwner { Coercion = true };
        owner.CoerceValue(MutationOwner.Later);
        var calls = 0;
        owner.InstallDeferredCurrentValueRequest(MutationOwner.DeferredEntry, () =>
        {
            calls++;
            if (insert)
            {
                owner.SetValue(MutationOwner.After, "added");
            }

            return Deferred;
        });

        var entries = CaptureEntries(owner);
        var local = owner.ReadLocalValue(MutationOwner.Later);
        var effective = owner.GetValue(MutationOwner.Later);
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(entries).IsEqualTo(insert ? "MutationDeferred=deferred,MutationAfter=added" : DeferredOnly);
        await Assert.That(ReferenceEquals(local, DependencyProperty.UnsetValue)).IsTrue();
        await Assert.That(effective).IsEqualTo(Coerced);
    }

    /// <summary>Captures the public enumeration in its returned order.</summary>
    /// <param name="owner">The owner whose local values are enumerated.</param>
    /// <returns>The property names and values in order.</returns>
    private static string CaptureEntries(DependencyObject owner)
    {
        var cursor = owner.GetLocalValueEnumerator();
        var entries = new List<string>();
        while (cursor.MoveNext())
        {
            entries.Add($"{cursor.Current.Property.Name}={cursor.Current.Value}");
        }

        return string.Join(",", entries);
    }

    /// <summary>Registers the mutation properties in the native probe's index order.</summary>
    private sealed class MutationOwner : DependencyObject
    {
        /// <summary>The property before the deferred entry.</summary>
        internal static readonly DependencyProperty Before = DependencyProperty.RegisterAttached("MutationBefore", typeof(string), typeof(MutationOwner), new("default"));

        /// <summary>The deferred entry.</summary>
        internal static readonly DependencyProperty DeferredEntry = DependencyProperty.RegisterAttached("MutationDeferred", typeof(string), typeof(MutationOwner), new("default"));

        /// <summary>The property immediately after the deferred entry.</summary>
        internal static readonly DependencyProperty After = DependencyProperty.RegisterAttached("MutationAfter", typeof(string), typeof(MutationOwner), new("default"));

        /// <summary>The later entry with optional coercion.</summary>
        internal static readonly DependencyProperty Later = DependencyProperty.RegisterAttached(
            "MutationLater",
            typeof(string),
            typeof(MutationOwner),
            new("default", null, static (owner, value) => ((MutationOwner)owner).Coercion ? Coerced : value));

        /// <summary>Gets or sets whether the later property's coercion is enabled.</summary>
        internal bool Coercion { get; set; }
    }
}
