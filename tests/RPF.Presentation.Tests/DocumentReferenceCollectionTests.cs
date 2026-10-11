// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the document reference collection contract.</summary>
public sealed class DocumentReferenceCollectionTests
{
    /// <summary>The expected count after two additions.</summary>
    private const int TwoItems = 2;

    /// <summary>The index of the third item.</summary>
    private const int ThirdIndex = 2;

    /// <summary>The index of the fourth item.</summary>
    private const int FourthIndex = 3;

    /// <summary>The expected count after four additions.</summary>
    private const int FourItems = 4;

    /// <summary>Checks the collection's public shape and restricted construction.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionHasExpectedPublicShape()
    {
        var type = typeof(DocumentReferenceCollection);
        await Assert.That(type.IsSealed).IsTrue();
        await Assert.That(type.GetConstructors().Length).IsEqualTo(0);
        await Assert.That(type.GetCustomAttribute<CLSCompliantAttribute>() is { IsCompliant: false }).IsTrue();
        await Assert.That(typeof(IEnumerable<DocumentReference>).IsAssignableFrom(type)).IsTrue();
        await Assert.That(typeof(IEnumerable).IsAssignableFrom(type)).IsTrue();
        await Assert.That(typeof(INotifyCollectionChanged).IsAssignableFrom(type)).IsTrue();
    }

    /// <summary>Checks that additions preserve order, duplicates, and null values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AddPreservesOrderDuplicatesAndNull()
    {
        var collection = CreateCollection();
        var first = new DocumentReference();
        var second = new DocumentReference();
        collection.Add(first);
        collection.Add(null!);
        collection.Add(first);
        collection.Add(second);
        await Assert.That(collection.Count).IsEqualTo(FourItems);
        await Assert.That(collection[0]).IsSameReferenceAs(first);
        await Assert.That(collection[1]).IsNull();
        await Assert.That(collection[ThirdIndex]).IsSameReferenceAs(first);
        await Assert.That(collection[FourthIndex]).IsSameReferenceAs(second);
        await Assert.That(() => collection[-1]).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => collection[FourItems]).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks notifications observe the completed insertion and carry its item and index.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AddRaisesCollectionChangedAfterInsertion()
    {
        var collection = CreateCollection();
        var first = new DocumentReference();
        var notifications = new List<(object? Sender, NotifyCollectionChangedEventArgs Args, int Count)>();
        ((INotifyCollectionChanged)collection).CollectionChanged +=
            (sender, args) => notifications.Add((sender, args, collection.Count));
        collection.Add(first);
        collection.Add(null!);
        await Assert.That(notifications.Count).IsEqualTo(TwoItems);
        await Assert.That(notifications[0].Sender).IsSameReferenceAs(collection);
        await Assert.That(notifications[0].Args.Action).IsEqualTo(NotifyCollectionChangedAction.Add);
        await Assert.That(notifications[0].Args.NewStartingIndex).IsEqualTo(0);
        await Assert.That(notifications[0].Args.NewItems!.Count).IsEqualTo(1);
        await Assert.That(notifications[0].Args.NewItems![0]).IsSameReferenceAs(first);
        await Assert.That(notifications[0].Args.OldItems).IsNull();
        await Assert.That(notifications[0].Count).IsEqualTo(1);
        await Assert.That(notifications[1].Args.Action).IsEqualTo(NotifyCollectionChangedAction.Add);
        await Assert.That(notifications[1].Args.NewStartingIndex).IsEqualTo(1);
        await Assert.That(notifications[1].Args.NewItems!.Count).IsEqualTo(1);
        await Assert.That(notifications[1].Args.NewItems![0]).IsNull();
        await Assert.That(notifications[1].Count).IsEqualTo(TwoItems);
    }

    /// <summary>Checks nested additions are accepted and retain their own indices.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AddAllowsReentrantNotifications()
    {
        var collection = CreateCollection();
        var first = new DocumentReference();
        var nested = new DocumentReference();
        var indices = new List<int>();
        ((INotifyCollectionChanged)collection).CollectionChanged += (_, args) =>
        {
            indices.Add(args.NewStartingIndex);
            if (args.NewStartingIndex != 0)
            {
                return;
            }

            collection.Add(nested);
        };
        collection.Add(first);
        await Assert.That(collection.Count).IsEqualTo(TwoItems);
        await Assert.That(collection[0]).IsSameReferenceAs(first);
        await Assert.That(collection[1]).IsSameReferenceAs(nested);
        await Assert.That(indices.Count).IsEqualTo(TwoItems);
        await Assert.That(indices[0]).IsEqualTo(0);
        await Assert.That(indices[1]).IsEqualTo(1);
    }

    /// <summary>Checks a throwing notification does not roll back insertion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AddPropagatesHandlerExceptionAfterInsertion()
    {
        var collection = CreateCollection();
        var item = new DocumentReference();
        var exception = new InvalidOperationException("handler");
        ((INotifyCollectionChanged)collection).CollectionChanged += (_, _) => throw exception;
        var thrown = await Assert.That(() => collection.Add(item)).Throws<InvalidOperationException>();
        await Assert.That(thrown).IsSameReferenceAs(exception);
        await Assert.That(collection.Count).IsEqualTo(1);
        await Assert.That(collection[0]).IsSameReferenceAs(item);
    }

    /// <summary>Checks copy order, offsets, and list-compatible argument validation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CopyToHonorsOffsetAndValidatesArguments()
    {
        var collection = CreateCollection();
        var first = new DocumentReference();
        var second = new DocumentReference();
        collection.Add(first);
        collection.Add(second);
        var destination = new DocumentReference[FourItems];
        collection.CopyTo(destination, 1);
        await Assert.That(destination[0]).IsNull();
        await Assert.That(destination[1]).IsSameReferenceAs(first);
        await Assert.That(destination[ThirdIndex]).IsSameReferenceAs(second);
        await Assert.That(destination[FourthIndex]).IsNull();
        await Assert.That(() => collection.CopyTo(null!, 0)).Throws<ArgumentNullException>();
        await Assert.That(() => collection.CopyTo(destination, -1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => collection.CopyTo(destination, FourthIndex)).Throws<ArgumentException>();
    }

    /// <summary>Checks generic and nongeneric enumeration and enumerator invalidation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnumeratorsFollowInsertionOrderAndDetectMutation()
    {
        var collection = CreateCollection();
        var first = new DocumentReference();
        var second = new DocumentReference();
        collection.Add(first);
        collection.Add(second);
        using var generic = ((IEnumerable<DocumentReference>)collection).GetEnumerator();
        var nongeneric = ((IEnumerable)collection).GetEnumerator();
        await Assert.That(generic.MoveNext()).IsTrue();
        await Assert.That(generic.Current).IsSameReferenceAs(first);
        await Assert.That(nongeneric.MoveNext()).IsTrue();
        await Assert.That(nongeneric.Current).IsSameReferenceAs(first);
        await Assert.That(generic.MoveNext()).IsTrue();
        await Assert.That(generic.Current).IsSameReferenceAs(second);
        await Assert.That(nongeneric.MoveNext()).IsTrue();
        await Assert.That(nongeneric.Current).IsSameReferenceAs(second);
        await Assert.That(generic.MoveNext()).IsFalse();
        await Assert.That(nongeneric.MoveNext()).IsFalse();
        collection.Add(first);
        await Assert.That(generic.MoveNext).Throws<InvalidOperationException>();
        await Assert.That(nongeneric.MoveNext).Throws<InvalidOperationException>();
    }

    /// <summary>Creates a collection through its nonpublic constructor.</summary>
    /// <returns>An empty collection.</returns>
    private static DocumentReferenceCollection CreateCollection() =>
        (DocumentReferenceCollection)Activator.CreateInstance(typeof(DocumentReferenceCollection), nonPublic: true)!;
}
