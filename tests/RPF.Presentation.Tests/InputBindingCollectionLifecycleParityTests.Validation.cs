// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks typed and untyped validation and copying.</summary>
public sealed partial class InputBindingCollectionLifecycleParityTests
{
    /// <summary>The number of registrations left by the ordered mutation scenario.</summary>
    private const int OrderedRegistrationCount = 4;

    /// <summary>The typed setter accepts null, while null lookup and removal retain their WPF special cases.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypedNullAssignmentDiffersFromUntypedAssignmentLookupAndRemoval()
    {
        var binding = new KeyBinding();
        var collection = new InputBindingCollection(new[] { binding });
        IList list = collection;
        collection[0] = null!;
        await Assert.That(collection[0]).IsNull();
        await Assert.That(list[0]).IsNull();
        await Assert.That(collection.IndexOf(null!)).IsEqualTo(0);
        await Assert.That(collection.Contains(null!)).IsFalse();
        await Assert.That(list.IndexOf(null)).IsEqualTo(-1);
        await Assert.That(list.Contains(null)).IsFalse();
        collection.Remove(null!);
        list.Remove(null);
        await Assert.That(collection.Count).IsEqualTo(1);
        await Assert.That(() => list[0] = null).Throws<NotSupportedException>();
        await Assert.That(() => list[0] = new()).Throws<NotSupportedException>();
        await Assert.That(collection[0]).IsNull();
        var copy = new InputBinding[1];
        collection.CopyTo(copy, 0);
        var enumerator = collection.GetEnumerator();
        await Assert.That(copy[0]).IsNull();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current).IsNull();
        collection.RemoveAt(0);
        await Assert.That(collection.Count).IsEqualTo(0);
    }

    /// <summary>Untyped value validation precedes index validation on every allocation state.</summary>
    /// <param name="allocated">Whether an underlying list exists.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ValueAndIndexFailuresHaveWpfPrecedence(bool allocated)
    {
        var collection = new InputBindingCollection();
        IList list = collection;
        if (allocated)
        {
            _ = collection.Add(new KeyBinding());
        }

        await Assert.That(() => collection.Add(null!)).Throws<NotSupportedException>();
        await Assert.That(() => collection.Insert(-1, null!)).Throws<NotSupportedException>();
        await Assert.That(() => list.Add(null)).Throws<NotSupportedException>();
        await Assert.That(() => list.Add(new())).Throws<NotSupportedException>();
        await Assert.That(() => list.Insert(-1, null)).Throws<NotSupportedException>();
        await Assert.That(() => list.Insert(-1, new())).Throws<NotSupportedException>();
        await Assert.That(() => list[-1] = null).Throws<NotSupportedException>();
        await Assert.That(() => list[-1] = new()).Throws<NotSupportedException>();
        var typed = await Assert.That(() => collection[-1] = null!).Throws<ArgumentOutOfRangeException>();
        var untyped = await Assert.That(() => list[-1] = new KeyBinding()).Throws<ArgumentOutOfRangeException>();
        await Assert.That(typed!.ParamName).IsEqualTo(IndexParameter);
        await Assert.That(untyped!.ParamName).IsEqualTo(IndexParameter);
        await Assert.That(collection.Count).IsEqualTo(allocated ? 1 : 0);
        if (allocated)
        {
            return;
        }

        collection.CopyTo(null!, -1);
        collection.RemoveAt(-1);
        await Assert.That(collection.Count).IsEqualTo(0);
    }

    /// <summary>Registration indices, duplicates, replacement and copying preserve collection order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OrderedMutationsAndCopyOffsetsPreserveDuplicateReferences()
    {
        var first = new KeyBinding();
        var second = new KeyBinding();
        var third = new KeyBinding();
        var collection = new InputBindingCollection(new[] { first, second });
        IList list = collection;
        await Assert.That(collection.Add(first)).IsEqualTo(0);
        await Assert.That(list.Add(third)).IsEqualTo(0);
        collection.Insert(1, third);
        list[2] = first;
        collection.Remove(first);
        await Assert.That(collection.Count).IsEqualTo(OrderedRegistrationCount);
        await Assert.That(collection.IndexOf(first)).IsEqualTo(1);
        await Assert.That(list.IndexOf(first)).IsEqualTo(1);
        await Assert.That(collection.Contains(first)).IsTrue();
        await Assert.That(list.Contains(first)).IsTrue();
        await Assert.That(list.Contains(new())).IsFalse();
        await Assert.That(list.IndexOf(new())).IsEqualTo(-1);
        var typed = new InputBinding[6];
        var untyped = new object[6];
        collection.CopyTo(typed, 1);
        ((ICollection)collection).CopyTo(untyped, 1);
        await Assert.That(typed[0]).IsNull();
        await Assert.That(typed[1]).IsSameReferenceAs(third);
        await Assert.That(typed[2]).IsSameReferenceAs(first);
        await Assert.That(typed[3]).IsSameReferenceAs(first);
        await Assert.That(typed[4]).IsSameReferenceAs(third);
        await Assert.That(typed[5]).IsNull();
        for (var index = 0; index < typed.Length; index++)
        {
            await Assert.That(untyped[index]).IsSameReferenceAs(typed[index]);
        }
    }

    /// <summary>Allocated CopyTo delegates array validation and error ordering to the underlying list.</summary>
    /// <param name="empty">Whether the allocated collection has no bindings.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AllocatedCopyToUsesListArrayValidation(bool empty)
    {
        var collection = new InputBindingCollection(new[] { new KeyBinding() });
        if (empty)
        {
            collection.RemoveAt(0);
        }

        ICollection untyped = collection;
        var typedNull = await Assert.That(() => collection.CopyTo(null!, -1)).Throws<ArgumentNullException>();
        var untypedNull = await Assert.That(() => untyped.CopyTo(null!, -1)).Throws<ArgumentNullException>();
        var typedIndex = await Assert.That(() => collection.CopyTo(new InputBinding[1], -1)).Throws<ArgumentOutOfRangeException>();
        var untypedIndex = await Assert.That(() => untyped.CopyTo(new object[1], -1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(typedNull!.ParamName).IsEqualTo(CopyDestinationParameter);
        await Assert.That(untypedNull!.ParamName).IsEqualTo(CopyDestinationParameter);
        await Assert.That(typedIndex!.ParamName).IsEqualTo("destinationIndex");
        await Assert.That(untypedIndex!.ParamName).IsEqualTo("destinationIndex");
        await Assert.That(() => untyped.CopyTo(Array.CreateInstance(typeof(object), 1, 1), -1)).Throws<ArgumentException>();
        await Assert.That(() => untyped.CopyTo(Array.CreateInstance(typeof(object), [1], [1]), 0)).Throws<ArgumentException>();
        await Assert.That(() => untyped.CopyTo(new int[1], 0)).Throws<ArgumentException>();
        await Assert.That(() => collection.CopyTo([], 1)).Throws<ArgumentException>();
        await Assert.That(() => untyped.CopyTo(Array.Empty<object>(), 1)).Throws<ArgumentException>();
    }

    /// <summary>The public type remains sealed, implements IList and exposes the WPF constructor and method shapes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicCollectionApiRetainsWpfShapes()
    {
        var type = typeof(InputBindingCollection);
        await Assert.That(type.IsSealed).IsTrue();
        await Assert.That(type.GetInterfaces()).Contains(typeof(IList));
        await Assert.That(type.GetConstructor(Type.EmptyTypes)).IsNotNull();
        await Assert.That(type.GetConstructor([typeof(IList)])).IsNotNull();
        await Assert.That(type.GetMethod(nameof(InputBindingCollection.Add), [typeof(InputBinding)])!.ReturnType).IsEqualTo(typeof(int));
        await Assert.That(type.GetMethod(nameof(InputBindingCollection.AddRange), [typeof(ICollection)])!.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(type.GetMethod(nameof(InputBindingCollection.GetEnumerator), Type.EmptyTypes)!.ReturnType).IsEqualTo(typeof(IEnumerator));
        await Assert.That(type.GetProperty("Item")!.PropertyType).IsEqualTo(typeof(InputBinding));
    }
}
