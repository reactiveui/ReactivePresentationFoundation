// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Verifies item sources do not retain abandoned owners through notification subscriptions.</summary>
[NotInParallel]
public sealed class ItemSourceLifetimeTests
{
    /// <summary>The available extent for realizing a control's visual subtree.</summary>
    private const double Extent = 100;

    /// <summary>The single source subscription owned by a shared default view.</summary>
    private const int SourceViewSubscriptionCount = 1;

    /// <summary>The number of items after a source insertion.</summary>
    private const int UpdatedItemCount = 2;

    /// <summary>A live source releases an abandoned visual tree and continues notifying a retained owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceDoesNotRetainAbandonedOwnerAndStillNotifiesLiveOwner()
    {
        var item = new object();
        var addedItem = new object();
        var source = new NullSenderSource { item };
        var abandonedOwner = CreateAbandonedOwner(source);
        var liveOwner = new ItemsControl { ItemsSource = source };
        await Assert.That(source.SubscriberCount).IsEqualTo(SourceViewSubscriptionCount);

        CollectAbandonedOwners();
        var ownerSurvived = abandonedOwner.TryGetTarget(out _);
        source.Add(addedItem);

        await Assert.That(ownerSurvived).IsFalse();
        await Assert.That(source.SubscriberCount).IsEqualTo(SourceViewSubscriptionCount);
        await Assert.That(liveOwner.Items.Count).IsEqualTo(UpdatedItemCount);
        await Assert.That(liveOwner.Items[1]).IsSameReferenceAs(addedItem);
        GC.KeepAlive(source);
        GC.KeepAlive(liveOwner);
    }

    /// <summary>Replacing a live owner's source stops observing the previous shared view while each view retains its source subscription.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacingSourceStopsObservingOldSharedViewAndReceivesNewChanges()
    {
        var firstSource = new NullSenderSource { new object() };
        var secondItem = new object();
        var secondSource = new NullSenderSource { secondItem };
        var owner = new ItemsControl { ItemsSource = firstSource };

        owner.ItemsSource = secondSource;
        firstSource.Add(new());
        var countAfterPreviousSourceChange = owner.Items.Count;
        var addedItem = new object();
        secondSource.Add(addedItem);

        await Assert.That(firstSource.SubscriberCount).IsEqualTo(SourceViewSubscriptionCount);
        await Assert.That(secondSource.SubscriberCount).IsEqualTo(SourceViewSubscriptionCount);
        await Assert.That(countAfterPreviousSourceChange).IsEqualTo(1);
        await Assert.That(owner.Items.Count).IsEqualTo(UpdatedItemCount);
        await Assert.That(owner.Items[0]).IsSameReferenceAs(secondItem);
        await Assert.That(owner.Items[1]).IsSameReferenceAs(addedItem);
    }

    /// <summary>Checks suspended pending requests release a detached subtree after the dispatcher drains.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SuspendedQueueDoesNotRetainDetachedVisualSubtree()
    {
        var root = new StackPanel();
        var references = CreateDetachedSubtree(root);
        root.UpdateLayout();
        CollectAbandonedOwners();
        var branchSurvived = references.Branch.TryGetTarget(out _);
        var leafSurvived = references.Leaf.TryGetTarget(out _);
        await Assert.That(branchSurvived).IsFalse();
        await Assert.That(leafSurvived).IsFalse();
        GC.KeepAlive(root);
    }

    /// <summary>Queues a dirty descendant, detaches its subtree and returns only weak references.</summary>
    /// <param name="root">The root retained by the caller.</param>
    /// <returns>The detached subtree's weak references.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference<FrameworkElement> Branch, WeakReference<FrameworkElement> Leaf) CreateDetachedSubtree(StackPanel root)
    {
        var leaf = new Border { Width = Extent, Height = Extent };
        var branch = new Border { Child = leaf };
        _ = root.Children.Add(branch);
        root.Measure(new(Extent, Extent));
        root.Arrange(new(0, 0, Extent, Extent));
        leaf.InvalidateMeasure();
        root.Children.Remove(branch);
        return (new(branch), new(leaf));
    }

    /// <summary>Creates a realized owner whose only returned reference is weak.</summary>
    /// <param name="source">The source kept alive by the caller.</param>
    /// <returns>The weak owner reference.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<ItemsControl> CreateAbandonedOwner(NullSenderSource source)
    {
        var owner = new ItemsControl
        {
            ItemsSource = source,
            ItemTemplate = new DataTemplate { Factory = static _ => new Border() }
        };
        owner.Measure(new(Extent, Extent));
        owner.UpdateLayout();
        return new(owner);
    }

    /// <summary>Collects unreachable owners independently of the allocation helper's stack frame.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [SuppressMessage("Performance", "PSH1021", Justification = "Canonical WPF contract: deterministic collection proves abandoned ItemsControl owners are not retained by weak source subscriptions.")]
    private static void CollectAbandonedOwners()
    {
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
    }

    /// <summary>Exposes subscriptions and supplies null event senders to exercise weak detachment.</summary>
    private sealed class NullSenderSource : ObservableCollection<object>, INotifyCollectionChanged
    {
        /// <summary>Stores the source notification subscribers.</summary>
        private NotifyCollectionChangedEventHandler? _handlers;

        /// <summary>Occurs when the source contents change.</summary>
        public new event NotifyCollectionChangedEventHandler? CollectionChanged
        {
            add => _handlers += value;
            remove => _handlers -= value;
        }

        /// <summary>Gets the number of active source notification subscriptions.</summary>
        internal int SubscriberCount => _handlers?.GetInvocationList().Length ?? 0;

        /// <inheritdoc/>
        protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e) => _handlers?.Invoke(null, e);
    }
}
