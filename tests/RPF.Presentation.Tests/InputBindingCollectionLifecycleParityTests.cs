// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks observable WPF input-binding collection allocation and reset behavior.</summary>
[NotInParallel]
public sealed partial class InputBindingCollectionLifecycleParityTests
{
    /// <summary>The constructor state with an empty source list.</summary>
    private const int EmptyConstructorState = 2;

    /// <summary>The state after clearing an allocated collection.</summary>
    private const int ClearedState = 3;

    /// <summary>The state after adding an empty range.</summary>
    private const int EmptyRangeState = 4;

    /// <summary>The index validation parameter name.</summary>
    private const string IndexParameter = "index";

    /// <summary>The null destination parameter reported by the delegated array copy.</summary>
    private const string CopyDestinationParameter = "destinationArray";

    /// <summary>Unallocated collections ignore insertion indices, removal indices and copy arguments.</summary>
    /// <param name="state">The operation that leaves the collection unallocated.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    public async Task UnallocatedCollectionsSkipStorageDependentValidation(int state)
    {
        var collection = CreateUnallocated(state);
        IList list = collection;
        var binding = new KeyBinding();
        collection.Insert(-1, binding);
        collection.Insert(int.MaxValue, binding);
        list.Insert(-1, binding);
        collection.RemoveAt(-1);
        collection.RemoveAt(int.MaxValue);
        collection.CopyTo(null!, -1);
        collection.CopyTo([], int.MaxValue);
        ((ICollection)collection).CopyTo(null!, -1);
        ((ICollection)collection).CopyTo(Array.CreateInstance(typeof(object), 1, 1), -1);
        ((ICollection)collection).CopyTo(new int[1], int.MaxValue);

        await Assert.That(collection.Count).IsEqualTo(0);
        await Assert.That(collection.IsReadOnly).IsFalse();
        await Assert.That(collection.IsFixedSize).IsFalse();
        await Assert.That(collection.IsSynchronized).IsFalse();
        await Assert.That(collection.SyncRoot).IsSameReferenceAs(collection);
        await Assert.That(collection.GetEnumerator().MoveNext()).IsFalse();
        var get = await Assert.That(() => collection[0]).Throws<ArgumentOutOfRangeException>();
        var set = await Assert.That(() => collection[0] = null!).Throws<ArgumentOutOfRangeException>();
        await Assert.That(get!.ParamName).IsEqualTo(IndexParameter);
        await Assert.That(set!.ParamName).IsEqualTo(IndexParameter);
    }

    /// <summary>Removing the final registration preserves allocated-list validation until Clear resets it.</summary>
    /// <param name="removeAt">Whether to remove by index.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RemovingFinalBindingRetainsValidationUntilClear(bool removeAt)
    {
        var binding = new KeyBinding();
        var collection = new InputBindingCollection(new[] { binding });
        if (removeAt)
        {
            collection.RemoveAt(0);
        }
        else
        {
            collection.Remove(binding);
        }

        var insert = await Assert.That(() => collection.Insert(-1, binding)).Throws<ArgumentOutOfRangeException>();
        var remove = await Assert.That(() => collection.RemoveAt(0)).Throws<ArgumentOutOfRangeException>();
        var typedCopy = await Assert.That(() => collection.CopyTo(null!, -1)).Throws<ArgumentNullException>();
        var copy = await Assert.That(() => ((ICollection)collection).CopyTo(null!, -1)).Throws<ArgumentNullException>();
        await Assert.That(insert!.ParamName).IsEqualTo(IndexParameter);
        await Assert.That(remove!.ParamName).IsEqualTo(IndexParameter);
        await Assert.That(typedCopy!.ParamName).IsEqualTo(CopyDestinationParameter);
        await Assert.That(copy!.ParamName).IsEqualTo(CopyDestinationParameter);

        collection.Insert(0, binding);
        await Assert.That(collection[0]).IsSameReferenceAs(binding);
        collection.Clear();
        collection.Insert(-1, binding);
        collection.RemoveAt(-1);
        collection.CopyTo(null!, -1);
        await Assert.That(collection.Count).IsEqualTo(0);
    }

    /// <summary>Enumerators obtained before allocation stay empty when bindings are subsequently added.</summary>
    /// <param name="clearFirst">Whether Clear restored the unallocated state.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnallocatedEnumeratorsStayIndependentOfLaterAllocation(bool clearFirst)
    {
        var collection = CreateUnallocated(clearFirst ? ClearedState : 0);
        var enumerator = collection.GetEnumerator();
        var other = collection.GetEnumerator();
        _ = collection.Add(new KeyBinding());
        await Assert.That(enumerator.MoveNext()).IsFalse();
        await Assert.That(other.MoveNext()).IsFalse();
        enumerator.Reset();
        await Assert.That(enumerator.MoveNext()).IsFalse();
        await Assert.That(() => enumerator.Current).Throws<InvalidOperationException>();
        await Assert.That(collection.GetEnumerator().MoveNext()).IsTrue();
    }

    /// <summary>Allocated enumerators are invalidated by each storage mutation, including Clear.</summary>
    /// <param name="mutation">The mutation to apply.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    [Arguments(5)]
    public async Task AllocatedEnumeratorsDetectMutations(int mutation)
    {
        var binding = new KeyBinding();
        var collection = new InputBindingCollection(new[] { binding });
        var enumerator = collection.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        Action[] mutations =
        [
            () => collection.Add(new KeyBinding()),
            () => collection.Insert(0, new KeyBinding()),
            () => collection[0] = binding,
            () => collection.Remove(binding),
            () => collection.RemoveAt(0),
            collection.Clear,
        ];
        mutations[mutation]();

        await Assert.That(enumerator.Current).IsSameReferenceAs(binding);
        await Assert.That(() => enumerator.MoveNext()).Throws<InvalidOperationException>();
        await Assert.That(enumerator.Reset).Throws<InvalidOperationException>();
    }

    /// <summary>Null and absent removals and rejected mutations leave existing enumerators usable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectedAndNoOpMutationsPreserveEnumeratorVersion()
    {
        var binding = new KeyBinding();
        var collection = new InputBindingCollection(new[] { binding });
        IList list = collection;
        var enumerator = collection.GetEnumerator();
        collection.Remove(null!);
        collection.Remove(new KeyBinding());
        list.Remove(null);
        list.Remove(new());
        collection.AddRange(Array.Empty<object>());
        await Assert.That(() => collection.Add(null!)).Throws<NotSupportedException>();
        await Assert.That(() => collection.Insert(-1, null!)).Throws<NotSupportedException>();
        await Assert.That(() => list[0] = null).Throws<NotSupportedException>();
        await Assert.That(() => collection.RemoveAt(-1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current).IsSameReferenceAs(binding);
        await Assert.That(enumerator.MoveNext()).IsFalse();
        enumerator.Reset();
        await Assert.That(enumerator.MoveNext()).IsTrue();
    }

    /// <summary>An enumerator from an allocated empty list is invalidated even by Clear on that empty list.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearInvalidatesAllocatedEmptyEnumeratorsBeforeResettingStorage()
    {
        var collection = new InputBindingCollection(new[] { new KeyBinding() });
        collection.RemoveAt(0);
        var allocated = collection.GetEnumerator();
        collection.Clear();
        var unallocated = collection.GetEnumerator();
        _ = collection.Add(new KeyBinding());
        await Assert.That(() => allocated.MoveNext()).Throws<InvalidOperationException>();
        await Assert.That(unallocated.MoveNext()).IsFalse();
    }

    /// <summary>Creates each public route to an unallocated collection.</summary>
    /// <param name="state">The state setup to use.</param>
    /// <returns>The unallocated collection.</returns>
    private static InputBindingCollection CreateUnallocated(int state)
    {
        if (state == 1)
        {
            return new(null);
        }

        if (state == EmptyConstructorState)
        {
            return new(Array.Empty<InputBinding>());
        }

        var collection = new InputBindingCollection();
        if (state == ClearedState)
        {
            _ = collection.Add(new KeyBinding());
            collection.Clear();
        }
        else if (state == EmptyRangeState)
        {
            collection.AddRange(Array.Empty<object>());
        }

        return collection;
    }
}
