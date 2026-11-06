// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Exercises nested queue ownership.</summary>
public sealed partial class CollectionViewCrossThreadChangesTests
{
    /// <summary>A nested drain cannot consume the enclosing dispatcher's detached batch.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedPendingDrainLeavesEnclosingBatchWithItsOwner()
    {
        var source = new ObservableCollection<object>();
        var gate = new object();
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var view = new QueueProbe(source);
        var order = new List<string>();
        view.Processing = item =>
        {
            order.Add($"begin:{item}");
            if (Equals(item, FirstAddedItem))
            {
                view.Drain();
            }

            order.Add($"end:{item}");
        };
        try
        {
            var failure = RunWorker(() =>
            {
                view.Notify(FirstAddedItem);
                view.Notify(SecondAddedItem);
            });
            view.Dispatcher.Pump();
            await Assert.That(failure).IsNull();
            await Assert.That(string.Join(Separator, order)).IsEqualTo("begin:a,end:a,begin:b,end:b");
        }
        finally
        {
            view.DetachFromSourceCollection();
            BindingOperations.DisableCollectionSynchronization(source);
        }
    }

    /// <summary>A nested drain processes newer pending work without taking the enclosing batch's tail.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedPendingDrainProcessesOnlyNewlyQueuedChanges()
    {
        var source = new ObservableCollection<object>();
        var gate = new object();
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var view = new QueueProbe(source);
        var order = new List<string>();
        Exception? nestedFailure = null;
        view.Processing = item =>
        {
            order.Add($"begin:{item}");
            if (Equals(item, FirstAddedItem))
            {
                nestedFailure = RunWorker(() => view.Notify(ThirdAddedItem));
                view.Drain();
            }

            order.Add($"end:{item}");
        };
        try
        {
            var failure = RunWorker(() =>
            {
                view.Notify(FirstAddedItem);
                view.Notify(SecondAddedItem);
            });
            view.Dispatcher.Pump();
            await Assert.That(failure).IsNull();
            await Assert.That(nestedFailure).IsNull();
            await Assert.That(string.Join(Separator, order)).IsEqualTo("begin:a,begin:c,end:c,end:a,begin:b,end:b");
        }
        finally
        {
            view.DetachFromSourceCollection();
            BindingOperations.DisableCollectionSynchronization(source);
        }
    }

    /// <summary>An owner notification runs inline while an older detached batch is being replayed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnerNotificationRunsInlineDuringDetachedReplay()
    {
        var source = new ObservableCollection<object>();
        var gate = new object();
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var view = new QueueProbe(source);
        var order = new List<string>();
        view.Processing = item =>
        {
            order.Add($"begin:{item}");
            if (Equals(item, FirstAddedItem))
            {
                view.Notify(OwnerItem);
            }

            order.Add($"end:{item}");
        };
        try
        {
            var failure = RunWorker(() =>
            {
                view.Notify(FirstAddedItem);
                view.Notify(SecondAddedItem);
            });
            view.Dispatcher.Pump();
            await Assert.That(failure).IsNull();
            await Assert.That(string.Join(Separator, order)).IsEqualTo("begin:a,begin:owner,end:owner,end:a,begin:b,end:b");
        }
        finally
        {
            view.DetachFromSourceCollection();
            BindingOperations.DisableCollectionSynchronization(source);
        }
    }

    /// <summary>An inline owner insertion beyond the replay shadow reports the native range failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantOwnerNotificationWithUnreplayedTailThrows()
    {
        var gate = new object();
        var source = new ObservableCollection<object> { InitialItem };
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var view = new ListCollectionView(source);
        var published = new List<object?>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) =>
        {
            published.Add(args.NewItems?[0]);
            if (published.Count != 1)
            {
                return;
            }

            lock (gate)
            {
                source.Add(OwnerItem);
            }
        };
        var failure = RunWorker(() =>
        {
            lock (gate)
            {
                source.Add(FirstAddedItem);
                source.Add(SecondAddedItem);
            }
        });
        var replayFailure = Capture(view.Dispatcher.Pump);
        var items = Items(view);
        view.DetachFromSourceCollection();
        BindingOperations.DisableCollectionSynchronization(source);
        await Assert.That(failure).IsNull();
        await Assert.That(replayFailure?.GetType()).IsEqualTo(typeof(ArgumentOutOfRangeException));
        await Assert.That(string.Join(Separator, published)).IsEqualTo("a");
        await Assert.That(items).IsEqualTo("initial,a");
        await Assert.That(string.Join(Separator, source)).IsEqualTo("initial,a,b,owner");
    }
}
