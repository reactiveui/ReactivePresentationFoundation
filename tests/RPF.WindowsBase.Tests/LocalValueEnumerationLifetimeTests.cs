// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the actual owner and payload lifetimes of local assignment snapshots.</summary>
[NotInParallel]
public sealed class LocalValueEnumerationLifetimeTests
{
    /// <summary>Identifies a local reference whose payload can optionally refer to its owner.</summary>
    private static readonly DependencyProperty PayloadProperty = DependencyProperty.RegisterAttached("LocalEnumerationLifetimePayload", typeof(object), typeof(DependencyObject));

    /// <summary>A snapshot retains its captured payload after clearing, without directly retaining its owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SnapshotRetainsClearedPayloadWithoutRetainingOwner()
    {
        var observed = ObserveRetainedSnapshot(ownerAsPayload: false);
        FreezableRetentionTests.CollectOwners();
        var payloadReleased = !IsAlive(observed.Payload);
        await Assert.That(observed.OwnerAlive).IsFalse();
        await Assert.That(observed.PayloadAlive).IsTrue();
        await Assert.That(payloadReleased).IsTrue();
    }

    /// <summary>A captured payload that is the owner keeps that owner alive until the snapshot is released.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OwnerPayloadRemainsAliveOnlyWhileSnapshotIsRetained()
    {
        var observed = ObserveRetainedSnapshot(ownerAsPayload: true);
        FreezableRetentionTests.CollectOwners();
        var ownerReleased = !IsAlive(observed.Owner);
        await Assert.That(observed.OwnerAlive && observed.PayloadAlive).IsTrue();
        await Assert.That(ownerReleased).IsTrue();
    }

    /// <summary>Observes lifetimes while keeping the snapshot alive, then returns only weak references.</summary>
    /// <param name="ownerAsPayload">Whether the assigned payload is the owner itself.</param>
    /// <returns>The weak identities and observations before releasing the snapshot.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference<object> Owner, WeakReference<object> Payload, bool OwnerAlive, bool PayloadAlive) ObserveRetainedSnapshot(bool ownerAsPayload)
    {
        var captured = CreateClearedSnapshot(ownerAsPayload);
        FreezableRetentionTests.CollectOwners();
        var ownerAlive = IsAlive(captured.Owner);
        var payloadAlive = IsAlive(captured.Payload);
        GC.KeepAlive(captured.Snapshot);
        return (captured.Owner, captured.Payload, ownerAlive, payloadAlive);
    }

    /// <summary>Captures a local reference, clears it from the owner and leaves no strong root except the snapshot.</summary>
    /// <param name="ownerAsPayload">Whether the assigned payload is the owner itself.</param>
    /// <returns>The snapshot and weak identities.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (LocalValueEnumerator Snapshot, WeakReference<object> Owner, WeakReference<object> Payload) CreateClearedSnapshot(bool ownerAsPayload)
    {
        var owner = new DependencyObject();
        object payload = ownerAsPayload ? owner : new object();
        owner.SetValue(PayloadProperty, payload);
        var snapshot = owner.GetLocalValueEnumerator();
        owner.ClearValue(PayloadProperty);
        return (snapshot, new(owner), new(payload));
    }

    /// <summary>Checks a weak target without allowing the observation to retain it in the caller.</summary>
    /// <param name="reference">The weak identity.</param>
    /// <returns>Whether the target is alive.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsAlive(WeakReference<object> reference) => reference.TryGetTarget(out _);
}
