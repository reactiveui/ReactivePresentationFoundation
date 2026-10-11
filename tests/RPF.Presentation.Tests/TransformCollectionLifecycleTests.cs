// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks the owned-child lifecycle specified by WPF's generated TransformCollection.</summary>
public sealed class TransformCollectionLifecycleTests
{
    /// <summary>Distinguishes the original translation from its subsequent base value.</summary>
    private const double InitialOffset = 7;

    /// <summary>Distinguishes a changed base value from the held current value.</summary>
    private const double UpdatedOffset = 13;

    /// <summary>Counts two independently observable ownership edges.</summary>
    private const int PairCount = 2;

    /// <summary>Constructed, inserted, replaced, and removed entries maintain graph notifications.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildOwnershipFollowsEveryMutation()
    {
        var original = new TranslateTransform();
        var replacement = new TranslateTransform();
        var collection = new TransformCollection([original]);
        var group = new TransformGroup { Children = collection };
        var collectionChanges = 0;
        var groupChanges = 0;
        collection.Changed += (_, _) => collectionChanges++;
        group.Changed += (_, _) => groupChanges++;
        original.X = InitialOffset;
        await Assert.That(collectionChanges).IsEqualTo(1);
        await Assert.That(groupChanges).IsEqualTo(1);
        collection[0] = replacement;
        collectionChanges = 0;
        groupChanges = 0;
        original.X = UpdatedOffset;
        await Assert.That(collectionChanges).IsEqualTo(0);
        await Assert.That(groupChanges).IsEqualTo(0);
        replacement.X = InitialOffset;
        await Assert.That(collectionChanges).IsEqualTo(1);
        await Assert.That(groupChanges).IsEqualTo(1);
        collection.RemoveAt(0);
        collectionChanges = 0;
        groupChanges = 0;
        replacement.X = UpdatedOffset;
        await Assert.That(collectionChanges).IsEqualTo(0);
        await Assert.That(groupChanges).IsEqualTo(0);
        collection.Insert(0, original);
        collectionChanges = 0;
        groupChanges = 0;
        original.Y = InitialOffset;
        await Assert.That(collectionChanges).IsEqualTo(1);
        await Assert.That(groupChanges).IsEqualTo(1);
        collection.Clear();
        collectionChanges = 0;
        groupChanges = 0;
        original.Y = UpdatedOffset;
        await Assert.That(collectionChanges).IsEqualTo(0);
        await Assert.That(groupChanges).IsEqualTo(0);
    }

    /// <summary>Duplicate entries retain one live ownership edge until their last occurrence is removed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DuplicateAndSharedChildrenRetainIndependentOwners()
    {
        var child = new TranslateTransform();
        var first = new TransformCollection { child, child };
        var second = new TransformCollection { child };
        var firstChanges = 0;
        var secondChanges = 0;
        first.Changed += (_, _) => firstChanges++;
        second.Changed += (_, _) => secondChanges++;
        child.X = InitialOffset;
        await Assert.That(firstChanges).IsEqualTo(1);
        await Assert.That(secondChanges).IsEqualTo(1);
        await Assert.That(first.Remove(child)).IsTrue();
        await Assert.That(first.Count).IsEqualTo(1);
        firstChanges = 0;
        secondChanges = 0;
        child.X = UpdatedOffset;
        await Assert.That(firstChanges).IsEqualTo(1);
        await Assert.That(secondChanges).IsEqualTo(1);
        first.Clear();
        firstChanges = 0;
        secondChanges = 0;
        child.Y = InitialOffset;
        await Assert.That(firstChanges).IsEqualTo(0);
        await Assert.That(secondChanges).IsEqualTo(1);
        second.Clear();
        firstChanges = 0;
        secondChanges = 0;
        child.Y = UpdatedOffset;
        await Assert.That(firstChanges).IsEqualTo(0);
        await Assert.That(secondChanges).IsEqualTo(0);
    }

    /// <summary>An animated descendant vetoes recursive freezing until the animation is removed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnimatedChildVetoesFreezeWithoutPartiallyFreezingSiblings()
    {
        var sibling = new TranslateTransform();
        var animated = new TranslateTransform(InitialOffset, 0);
        animated.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation { BeginTime = null });
        var collection = new TransformCollection { sibling, animated };
        var group = new TransformGroup { Children = collection };
        await Assert.That(animated.HasAnimatedProperties).IsTrue();
        await Assert.That(collection.CanFreeze).IsFalse();
        await Assert.That(group.CanFreeze).IsFalse();
        ThrowsExactly<InvalidOperationException>(group.Freeze);
        await Assert.That(group.IsFrozen).IsFalse();
        await Assert.That(collection.IsFrozen).IsFalse();
        await Assert.That(sibling.IsFrozen).IsFalse();
        await Assert.That(animated.IsFrozen).IsFalse();
        animated.BeginAnimation(TranslateTransform.XProperty, null);
        await Assert.That(group.CanFreeze).IsTrue();
        group.Freeze();
        await Assert.That(group.IsFrozen).IsTrue();
        await Assert.That(collection.IsFrozen).IsTrue();
        await Assert.That(sibling.IsFrozen).IsTrue();
        await Assert.That(animated.IsFrozen).IsTrue();
        await Assert.That(group.Dispatcher is null).IsTrue();
        await Assert.That(collection.Dispatcher is null).IsTrue();
        await Assert.That(animated.Dispatcher is null).IsTrue();
    }

    /// <summary>All mutation routes reject a frozen collection while its interface flags describe immutability.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenCollectionRejectsTypedAndUntypedMutations()
    {
        var child = new TranslateTransform();
        var collection = new TransformCollection { child };
        collection.Freeze();
        var list = (IList)collection;
        await Assert.That(list.IsReadOnly).IsTrue();
        await Assert.That(list.IsFixedSize).IsTrue();
        await Assert.That(((ICollection<Transform>)collection).IsReadOnly).IsTrue();
        await Assert.That(((ICollection)collection).IsSynchronized).IsTrue();
        await Assert.That(ReferenceEquals(((ICollection)collection).SyncRoot, collection)).IsTrue();
        ThrowsExactly<InvalidOperationException>(() => collection.Add(child));
        ThrowsExactly<InvalidOperationException>(() => collection.Insert(0, child));
        ThrowsExactly<InvalidOperationException>(() => collection[0] = child);
        ThrowsExactly<InvalidOperationException>(() => collection.Remove(child));
        ThrowsExactly<InvalidOperationException>(() => collection.Remove(null!));
        ThrowsExactly<InvalidOperationException>(() => collection.RemoveAt(0));
        ThrowsExactly<InvalidOperationException>(collection.Clear);
        ThrowsExactly<InvalidOperationException>(() => list.Remove(new()));
        ThrowsExactly<InvalidOperationException>(() => list.Add(child));
        ThrowsExactly<InvalidOperationException>(() => list.Insert(0, child));
        ThrowsExactly<InvalidOperationException>(() => list[0] = child);
        ThrowsExactly<InvalidOperationException>(() => child.X = InitialOffset);
        ThrowsExactly<ArgumentException>(() => collection.Add(null!));
        ThrowsExactly<ArgumentNullException>(() => list.Add(null));
    }

    /// <summary>All four clone modes copy values deeply and frozen modes reuse frozen children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FourCloneModesPreserveTheirValueAndSharingContracts()
    {
        var child = new TranslateTransform(InitialOffset, 0);
        child.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation { BeginTime = null });
        child.X = UpdatedOffset;
        var source = new TransformCollection { child, child };
        var clone = source.Clone();
        var current = source.CloneCurrentValue();
        var frozenCurrent = (TransformCollection)source.GetCurrentValueAsFrozen();
        await Assert.That(clone.IsFrozen).IsFalse();
        await Assert.That(current.IsFrozen).IsFalse();
        await Assert.That(frozenCurrent.IsFrozen).IsTrue();
        await Assert.That(Math.Abs(((TranslateTransform)clone[0]).X - UpdatedOffset) < double.Epsilon).IsTrue();
        await Assert.That(Math.Abs(((TranslateTransform)current[0]).X - InitialOffset) < double.Epsilon).IsTrue();
        await Assert.That(Math.Abs(((TranslateTransform)frozenCurrent[0]).X - InitialOffset) < double.Epsilon).IsTrue();
        await Assert.That(frozenCurrent[0].IsFrozen).IsTrue();
        await Assert.That(ReferenceEquals(clone[0], child)).IsFalse();
        await Assert.That(ReferenceEquals(current[0], child)).IsFalse();
        await Assert.That(ReferenceEquals(clone[0], clone[1])).IsFalse();
        await Assert.That(ReferenceEquals(current[0], current[1])).IsFalse();
        await Assert.That(ReferenceEquals(frozenCurrent[0], frozenCurrent[1])).IsFalse();
        await Assert.That(clone[0].HasAnimatedProperties).IsFalse();
        await Assert.That(current[0].HasAnimatedProperties).IsFalse();
        child.BeginAnimation(TranslateTransform.XProperty, null);
        var frozenBase = (TransformCollection)source.GetAsFrozen();
        await Assert.That(frozenBase.IsFrozen).IsTrue();
        await Assert.That(frozenBase[0].IsFrozen).IsTrue();
        await Assert.That(ReferenceEquals(frozenBase[0], child)).IsFalse();
        await Assert.That(Math.Abs(((TranslateTransform)frozenBase[0]).X - UpdatedOffset) < double.Epsilon).IsTrue();
        child.Freeze();
        frozenBase = (TransformCollection)source.GetAsFrozen();
        frozenCurrent = (TransformCollection)source.GetCurrentValueAsFrozen();
        await Assert.That(ReferenceEquals(frozenBase[0], child)).IsTrue();
        await Assert.That(ReferenceEquals(frozenBase[1], child)).IsTrue();
        await Assert.That(ReferenceEquals(frozenCurrent[0], child)).IsTrue();
        await Assert.That(ReferenceEquals(frozenCurrent[1], child)).IsTrue();
        await Assert.That(ReferenceEquals(source.Clone()[0], child)).IsFalse();
        await Assert.That(source.Clone()[0].IsFrozen).IsFalse();
    }

    /// <summary>Changes to a deep clone notify its own graph without reaching the original graph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloneOwnsIndependentNestedTransformGraph()
    {
        var leaf = new TranslateTransform(InitialOffset, 0);
        var nested = new TransformGroup { Children = new TransformCollection { leaf } };
        var source = new TransformCollection { nested };
        var clone = source.Clone();
        var copiedGroup = (TransformGroup)clone[0];
        var copiedLeaf = (TranslateTransform)copiedGroup.Children[0];
        await Assert.That(ReferenceEquals(copiedGroup, nested)).IsFalse();
        await Assert.That(ReferenceEquals(copiedGroup.Children, nested.Children)).IsFalse();
        await Assert.That(ReferenceEquals(copiedLeaf, leaf)).IsFalse();
        var originalChanges = 0;
        var copyChanges = 0;
        source.Changed += (_, _) => originalChanges++;
        clone.Changed += (_, _) => copyChanges++;
        copiedLeaf.X = UpdatedOffset;
        await Assert.That(originalChanges).IsEqualTo(0);
        await Assert.That(copyChanges).IsEqualTo(1);
        await Assert.That(Math.Abs(leaf.X - InitialOffset) < double.Epsilon).IsTrue();
        clone.Freeze();
        await Assert.That(copiedGroup.IsFrozen).IsTrue();
        await Assert.That(copiedGroup.Children.IsFrozen).IsTrue();
        await Assert.That(copiedLeaf.IsFrozen).IsTrue();
        await Assert.That(source.IsFrozen).IsFalse();
        await Assert.That(leaf.IsFrozen).IsFalse();
    }

    /// <summary>Enumerator copies retain independent positions and current entries across structural mutation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratorUsesWpfVersionAndCurrentSemantics()
    {
        var child = new TranslateTransform();
        var collection = new TransformCollection { child };
        var enumerator = collection.GetEnumerator();
        ThrowsExactly<InvalidOperationException>(() => _ = enumerator.Current);
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(ReferenceEquals(enumerator.Current, child)).IsTrue();
        var copy = enumerator;
        await Assert.That(copy.MoveNext()).IsFalse();
        ThrowsExactly<InvalidOperationException>(() => _ = copy.Current);
        await Assert.That(ReferenceEquals(enumerator.Current, child)).IsTrue();
        ((IDisposable)enumerator).Dispose();
        await Assert.That(ReferenceEquals(enumerator.Current, child)).IsTrue();
        collection[0] = child;
        await Assert.That(ReferenceEquals(enumerator.Current, child)).IsTrue();
        ThrowsExactly<InvalidOperationException>(() => enumerator.MoveNext());
        ThrowsExactly<InvalidOperationException>(enumerator.Reset);
        var stable = collection.GetEnumerator();
        await Assert.That(collection.Remove(new TranslateTransform())).IsFalse();
        child.X = InitialOffset;
        await Assert.That(stable.MoveNext()).IsTrue();
        stable.Reset();
        ThrowsExactly<InvalidOperationException>(() => _ = stable.Current);
        await Assert.That(stable.MoveNext()).IsTrue();
        await Assert.That(stable.MoveNext()).IsFalse();
        await Assert.That(stable.MoveNext()).IsFalse();
        var empty = new TransformCollection();
        var emptyEnumerator = empty.GetEnumerator();
        empty.Clear();
        ThrowsExactly<InvalidOperationException>(() => emptyEnumerator.MoveNext());
    }

    /// <summary>Mutable access checks its dispatcher while recursively frozen groups are readable on another thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenGroupCanBeReadAcrossThreads()
    {
        var child = new TranslateTransform(InitialOffset, UpdatedOffset);
        var collection = new TransformCollection { child };
        var group = new TransformGroup { Children = collection };
        var enumerator = collection.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        RunOnWorker(() =>
        {
            ThrowsExactly<InvalidOperationException>(() => _ = collection.Count);
            ThrowsExactly<InvalidOperationException>(() => _ = ((IList)collection).IsReadOnly);
            ThrowsExactly<InvalidOperationException>(() => _ = ((IList)collection).IsFixedSize);
            ThrowsExactly<InvalidOperationException>(() => _ = ((ICollection)collection).IsSynchronized);
            ThrowsExactly<InvalidOperationException>(() => _ = ((ICollection)collection).SyncRoot);
            ThrowsExactly<InvalidOperationException>(() => ((IList)collection).Contains(new()));
            ThrowsExactly<InvalidOperationException>(() => ((IList)collection).IndexOf(new()));
            ThrowsExactly<InvalidOperationException>(() => ((IList)collection).Remove(new()));
            ThrowsExactly<InvalidOperationException>(() => enumerator.MoveNext());
            ThrowsExactly<InvalidOperationException>(enumerator.Reset);
            Require(ReferenceEquals(enumerator.Current, child));
        });
        group.Freeze();
        RunOnWorker(() =>
        {
            Require(collection.Count == 1 && ReferenceEquals(collection[0], child));
            Require(Math.Abs(group.Value.OffsetX - InitialOffset) < double.Epsilon && Math.Abs(group.Value.OffsetY - UpdatedOffset) < double.Epsilon);
            Require(((ICollection)collection).IsSynchronized && ((IList)collection).IsReadOnly);
            var array = new Transform[1];
            collection.CopyTo(array, 0);
            Require(ReferenceEquals(array[0], child));
            var frozenEnumerator = collection.GetEnumerator();
            Require(frozenEnumerator.MoveNext() && ReferenceEquals(frozenEnumerator.Current, child));
            Require(!frozenEnumerator.MoveNext());
        });
    }

    /// <summary>IList.Add returns the captured insertion index even if Changed clears the collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UntypedAddCapturesIndexBeforeChangedReentrancy()
    {
        var collection = new TransformCollection { new TranslateTransform(), new TranslateTransform() };
        var handled = false;
        collection.Changed += (_, _) =>
        {
            if (handled)
            {
                return;
            }

            handled = true;
            collection.Clear();
        };
        await Assert.That(((IList)collection).Add(new TranslateTransform())).IsEqualTo(PairCount);
        await Assert.That(collection.Count).IsEqualTo(0);
    }

    /// <summary>Runs assertions on a separate thread and preserves any failure for the test runner.</summary>
    /// <param name="action">The assertions to run.</param>
    private static void RunOnWorker(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        thread.Join();
        if (failure is null)
        {
            return;
        }

        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }

    /// <summary>Requires the exact WPF exception type rather than accepting derived exceptions.</summary>
    /// <typeparam name="TException">The expected exception type.</typeparam>
    /// <param name="action">The operation expected to fail.</param>
    private static void ThrowsExactly<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (Exception exception) when (exception.GetType() == typeof(TException))
        {
            return;
        }

        throw new InvalidOperationException("The operation did not throw the expected exception type.");
    }

    /// <summary>Requires an observable lifecycle invariant.</summary>
    /// <param name="condition">Whether the invariant holds.</param>
    private static void Require(bool condition)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException("The TransformCollection lifecycle differs from the pinned WPF contract.");
    }
}
