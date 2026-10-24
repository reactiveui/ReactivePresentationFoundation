// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.Media.Tests;

/// <summary>Verifies the canonical slot, ownership, and enumeration contracts.</summary>
public sealed class VisualCollectionTests
{
    /// <summary>Expected child slot and collection counts in the focused examples.</summary>
    private const int Two = 2;

    /// <summary>Expected child slot count including the empty slot.</summary>
    private const int Three = 3;

    /// <summary>Child slots and retained drawing order agree while empty slots remain observable.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ChildrenRetainParentsOrderAndEmptySlots()
    {
        var owner = new ContainerVisual();
        var first = new ContainerVisual();
        var second = new ContainerVisual();
        var firstIndex = owner.Children.Add(first);
        owner.Children.Insert(0, null!);
        var secondIndex = owner.Children.Add(second);

        await Assert.That(firstIndex).IsEqualTo(0);
        await Assert.That(secondIndex).IsEqualTo(Two);
        await Assert.That(owner.Children.Count).IsEqualTo(Three);
        await Assert.That(owner.VisualChildren.Count).IsEqualTo(Two);
        await Assert.That(owner.Children[0]).IsNull();
        await Assert.That(owner.Children[1]).IsSameReferenceAs(first);
        await Assert.That(owner.Children[2]).IsSameReferenceAs(second);
        await Assert.That(VisualTreeHelper.GetChildrenCount(owner)).IsEqualTo(Three);
        await Assert.That(VisualTreeHelper.GetChild(owner, 1)).IsSameReferenceAs(first);
        await Assert.That(VisualTreeHelper.GetParent(first)).IsSameReferenceAs(owner);
        await Assert.That(second.Parent).IsSameReferenceAs(owner);
        await Assert.That(owner.VisualChildren[0]).IsSameReferenceAs(first);
        await Assert.That(owner.VisualChildren[1]).IsSameReferenceAs(second);
    }

    /// <summary>The indexer fills empty entries and requires explicit clearing before replacement.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task IndexerRequiresEmptyEntryAndPublishesRetainedOwnership()
    {
        var owner = new ContainerVisual();
        var first = new ContainerVisual();
        var second = new ContainerVisual();
        _ = owner.Children.Add(null!);
        owner.Children[0] = first;
        await Assert.That(() => owner.Children[0] = second).ThrowsExactly<ArgumentException>();
        await Assert.That(() => owner.Children[0] = first).ThrowsExactly<ArgumentException>();
        await Assert.That(second.Parent).IsNull();
        owner.Children[0] = null!;
        await Assert.That(first.Parent).IsNull();
        await Assert.That(owner.Children.Count).IsEqualTo(1);
        await Assert.That(owner.VisualChildren.Count).IsEqualTo(0);
        owner.Children[0] = second;
        await Assert.That(second.Parent).IsSameReferenceAs(owner);
        await Assert.That(owner.Children[0]).IsSameReferenceAs(second);
    }

    /// <summary>Ownership and cycle validation leave both source and destination trees intact.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task RejectedOwnershipLeavesBothTreesUnchanged()
    {
        var first = new ContainerVisual();
        var second = new ContainerVisual();
        var child = new ContainerVisual();
        _ = first.Children.Add(child);
        await Assert.That(() => second.Children.Add(child)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => first.Children.Add(first)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => child.Children.Add(first)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(first.Children.Count).IsEqualTo(1);
        await Assert.That(second.Children.Count).IsEqualTo(0);
        await Assert.That(child.Children.Count).IsEqualTo(0);
        await Assert.That(child.Parent).IsSameReferenceAs(first);
    }

    /// <summary>Identity lookups, null removal, and range removal preserve the remaining order.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task RemovalAndLookupUseIdentityAndPreserveCapacity()
    {
        var owner = new ContainerVisual();
        var first = new ContainerVisual();
        var second = new ContainerVisual();
        _ = owner.Children.Add(first);
        _ = owner.Children.Add(null!);
        _ = owner.Children.Add(second);
        _ = owner.Children.Add(null!);
        var capacity = owner.Children.Capacity;

        await Assert.That(owner.Children.IndexOf(second)).IsEqualTo(Two);
        await Assert.That(owner.Children.IndexOf(null!)).IsEqualTo(1);
        await Assert.That(owner.Children.Contains(new ContainerVisual())).IsFalse();
        owner.Children.Remove(first);
        await Assert.That(first.VisualParent).IsNull();
        await Assert.That(owner.Children.IndexOf(second)).IsEqualTo(1);
        owner.Children.Remove(null!);
        await Assert.That(owner.Children.Count).IsEqualTo(Two);
        await Assert.That(owner.Children[0]).IsSameReferenceAs(second);
        owner.Children.RemoveRange(0, 1);
        await Assert.That(second.VisualParent).IsNull();
        await Assert.That(owner.Children.Count).IsEqualTo(1);
        await Assert.That(owner.Children[0]).IsNull();
        owner.Children.Clear();
        await Assert.That(owner.Children.Count).IsEqualTo(0);
        await Assert.That(owner.Children.Capacity).IsEqualTo(capacity);
    }

    /// <summary>Both copying overloads preserve slots and validate destination bounds.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task CopyingPreservesEmptySlotsAndCollectionInterface()
    {
        var owner = new ContainerVisual();
        var child = new ContainerVisual();
        _ = owner.Children.Add(child);
        _ = owner.Children.Add(null!);
        var visuals = new Visual[3];
        var objects = new object[3];
        owner.Children.CopyTo(visuals, 1);
        ((ICollection)owner.Children).CopyTo(objects, 1);
        await Assert.That(visuals[1]).IsSameReferenceAs(child);
        await Assert.That(visuals[2]).IsNull();
        await Assert.That(objects[1]).IsSameReferenceAs(child);
        await Assert.That(objects[2]).IsNull();
        await Assert.That(owner.Children.IsReadOnly).IsFalse();
        await Assert.That(owner.Children.IsSynchronized).IsFalse();
        await Assert.That(owner.Children.SyncRoot).IsSameReferenceAs(owner.Children);
        await Assert.That(() => owner.Children.CopyTo(new Visual[1], 0)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => owner.Children.CopyTo(Array.CreateInstance(typeof(Visual), [1, 1]), 0)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => owner.Children.Capacity = 1).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>The struct enumerator observes null slots and rejects structural visual mutations.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task EnumeratorPreservesCurrentResetAndVersionRules()
    {
        var owner = new ContainerVisual();
        var child = new ContainerVisual();
        _ = owner.Children.Add(null!);
        _ = owner.Children.Add(child);
        var enumerator = owner.Children.GetEnumerator();
        await Assert.That(() => enumerator.Current).ThrowsExactly<InvalidOperationException>();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current).IsNull();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current).IsSameReferenceAs(child);
        await Assert.That(enumerator.MoveNext()).IsFalse();
        await Assert.That(enumerator.MoveNext()).IsFalse();
        await Assert.That(() => enumerator.Current).ThrowsExactly<InvalidOperationException>();
        enumerator.Reset();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        owner.Children.Capacity++;
        await Assert.That(enumerator.MoveNext()).IsTrue();
        owner.Children[1] = null!;
        await Assert.That(() => enumerator.MoveNext()).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => enumerator.Reset()).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Removing an empty selected slot follows WPF's first-empty-entry removal behavior.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task RemovingEmptySlotRemovesFirstEmptyEntry()
    {
        var owner = new ContainerVisual();
        var child = new ContainerVisual();
        _ = owner.Children.Add(null!);
        _ = owner.Children.Add(child);
        _ = owner.Children.Add(null!);
        owner.Children.RemoveAt(Two);
        await Assert.That(owner.Children.Count).IsEqualTo(Two);
        await Assert.That(owner.Children[0]).IsSameReferenceAs(child);
        await Assert.That(owner.Children[1]).IsNull();
        await Assert.That(child.Parent).IsSameReferenceAs(owner);
    }
}
