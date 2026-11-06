// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Reflection;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Checks physical source notifications, owner-thread queues and synchronized shadow replay.</summary>
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed partial class CollectionViewCrossThreadChangesTests
{
    /// <summary>Names the InitialItem fixture value.</summary>
    private const string InitialItem = "initial";

    /// <summary>Names the WorkerItem fixture value.</summary>
    private const string WorkerItem = "worker";

    /// <summary>Names the FirstAddedItem fixture value.</summary>
    private const string FirstAddedItem = "a";

    /// <summary>Names the SecondAddedItem fixture value.</summary>
    private const string SecondAddedItem = "b";

    /// <summary>Names the ThirdAddedItem fixture value.</summary>
    private const string ThirdAddedItem = "c";

    /// <summary>Names the OwnerItem fixture value.</summary>
    private const string OwnerItem = "owner";

    /// <summary>Names the TailItem fixture value.</summary>
    private const string TailItem = "tail";

    /// <summary>Names the NewItem fixture value.</summary>
    private const string NewItem = "new";

    /// <summary>Names the Separator fixture value.</summary>
    private const string Separator = ",";

    /// <summary>Names the CompleteBurst fixture value.</summary>
    private const string CompleteBurst = "initial,a,b,c";

    /// <summary>Names the ShortBurst fixture value.</summary>
    private const string ShortBurst = "initial,a,b";

    /// <summary>Names the ReorderedBurst fixture value.</summary>
    private const string ReorderedBurst = "d,A,c";

    /// <summary>Names the WorkerBeforeInitial fixture value.</summary>
    private const string WorkerBeforeInitial = "worker,initial";

    /// <summary>Names the RefreshAction fixture value.</summary>
    private const string RefreshAction = "refresh";

    /// <summary>Names the RegistrationAction fixture value.</summary>
    private const string RegistrationAction = "registration";

    /// <summary>Names the DetachAction fixture value.</summary>
    private const string DetachAction = "detach";

    /// <summary>Names the CallbackItem fixture value.</summary>
    private const string CallbackItem = "callback";

    /// <summary>Names the PendingItem fixture value.</summary>
    private const string PendingItem = "pending";

    /// <summary>Names the CancelResult fixture value.</summary>
    private const string CancelResult = "tail,pending,callback";

    /// <summary>Names the RefreshedSnapshot fixture value.</summary>
    private const string RefreshedSnapshot = "initial,pending,callback";

    /// <summary>The number of elements in a pair.</summary>
    private const int PairCount = 2;

    /// <summary>The maximum fixture thread coordination duration.</summary>
    private const int WorkerTimeoutSeconds = 10;

    /// <summary>Without registered allowance, a foreign notification reports WPF's canonical failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnregisteredViewRejectsPhysicalWorkerNotification()
    {
        var source = new ObservableCollection<object> { InitialItem };
        var view = new ListCollectionView(source);
        var failure = RunWorker(() => source.Add(WorkerItem));
        view.DetachFromSourceCollection();
        await Assert.That(failure?.GetType()).IsEqualTo(typeof(NotSupportedException));
        await Assert.That(failure?.Message).IsEqualTo(
            "This type of CollectionView does not support changes to its SourceCollection from a thread different from the Dispatcher thread.");
        await Assert.That(view.Count).IsEqualTo(1);
    }

    /// <summary>A worker burst is replayed in order on the owner without rereading its live source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WorkerAddRemoveReplaceMoveBurstPublishesOnTheOwner()
    {
        var gate = new object();
        var source = new ObservableCollection<object> { FirstAddedItem, SecondAddedItem, ThirdAddedItem };
        var policy = new AccessPolicy(gate);
        BindingOperations.EnableCollectionSynchronization(source, gate, policy.Invoke);
        var view = new ListCollectionView(source);
        var owner = Environment.CurrentManagedThreadId;
        var threads = new List<int>();
        var actions = new List<NotifyCollectionChangedAction>();
        var posts = new List<DispatcherPriority>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) =>
        {
            threads.Add(Environment.CurrentManagedThreadId);
            actions.Add(args.Action);
        };
        void Posted(object? _, DispatcherHookEventArgs args) => posts.Add(args.Operation.Priority);
        view.Dispatcher.Hooks.OperationPosted += Posted;
        policy.Calls.Clear();
        Exception? failure;
        int countBeforePump;
        int postsBeforePump;
        try
        {
            failure = RunWorker(() => ApplyReorderedBurst(source, gate));
            countBeforePump = actions.Count;
            postsBeforePump = posts.Count;
            view.Dispatcher.Pump();
        }
        finally
        {
            view.Dispatcher.Hooks.OperationPosted -= Posted;
            view.DetachFromSourceCollection();
            BindingOperations.DisableCollectionSynchronization(source);
        }

        await Assert.That(failure).IsNull();
        await Assert.That(countBeforePump).IsEqualTo(0);
        await Assert.That(postsBeforePump).IsEqualTo(1);
        await Assert.That(actions).IsEquivalentTo(
            [NotifyCollectionChangedAction.Add, NotifyCollectionChangedAction.Remove, NotifyCollectionChangedAction.Replace, NotifyCollectionChangedAction.Move],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(threads.TrueForAll(thread => thread == owner)).IsTrue();
        await Assert.That(posts.TrueForAll(static priority => priority == DispatcherPriority.ContextIdle)).IsTrue();
        await Assert.That(policy.Calls.Count).IsEqualTo(0);
        await Assert.That(Items(view)).IsEqualTo(ReorderedBurst);
        await Assert.That(ShadowItems(view)).IsEqualTo(ReorderedBurst);
        GC.KeepAlive(policy);
    }

    /// <summary>An owner-thread notification waits behind an already queued worker notification.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnerNotificationRemainsAfterOlderWorkerNotification()
    {
        var gate = new object();
        var source = new ObservableCollection<object> { InitialItem };
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var view = new ListCollectionView(source);
        var published = new List<object?>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => published.Add(args.NewItems?[0]);
        var failure = RunWorker(() =>
        {
            lock (gate)
            {
                source.Add(WorkerItem);
            }
        });
        lock (gate)
        {
            source.Add(OwnerItem);
        }

        var before = published.Count;
        view.Dispatcher.Pump();
        view.DetachFromSourceCollection();
        BindingOperations.DisableCollectionSynchronization(source);
        await Assert.That(failure).IsNull();
        await Assert.That(before).IsEqualTo(0);
        await Assert.That(string.Join(Separator, published)).IsEqualTo("worker,owner");
        await Assert.That(Items(view)).IsEqualTo("initial,worker,owner");
    }

    /// <summary>Pending changes drain under registered write access before the selected duplicate is mapped.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PendingRemovalPreservesTheSelectedDuplicateOccurrence()
    {
        var gate = new object();
        var duplicate = new object();
        var source = new ObservableCollection<object> { duplicate, duplicate, TailItem };
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var view = new ListCollectionView(source);
        _ = view.MoveCurrentToPosition(1);
        var owned = new List<bool>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, _) => owned.Add(Monitor.IsEntered(gate));
        var failure = RunWorker(() =>
        {
            lock (gate)
            {
                source.RemoveAt(0);
            }
        });
        view.RemoveAt(1);
        view.Dispatcher.Pump();
        view.DetachFromSourceCollection();
        BindingOperations.DisableCollectionSynchronization(source);
        await Assert.That(failure).IsNull();
        await Assert.That(Items(view)).IsEqualTo(TailItem);
        await Assert.That(source.Count).IsEqualTo(1);
        await Assert.That(source[0]).IsEqualTo(TailItem);
        await Assert.That(owned.TrueForAll(static held => held)).IsTrue();
        await Assert.That(view.CurrentPosition).IsEqualTo(0);
    }

    /// <summary>An equal visible duplicate remains removable after the selected occurrence is removed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PendingRemovalFallsBackToAnEqualVisibleOccurrence()
    {
        var gate = new object();
        var duplicate = new object();
        var source = new ObservableCollection<object> { duplicate, duplicate };
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var view = new ListCollectionView(source);
        var failure = RunWorker(() =>
        {
            lock (gate)
            {
                source.RemoveAt(0);
            }
        });
        view.RemoveAt(0);
        view.Dispatcher.Pump();
        view.DetachFromSourceCollection();
        BindingOperations.DisableCollectionSynchronization(source);
        await Assert.That(failure).IsNull();
        await Assert.That(source.Count).IsEqualTo(0);
        await Assert.That(view.Count).IsEqualTo(0);
    }

    /// <summary>A synchronization callback retains control over repeated duplicate removals.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RepeatedWriteActionCanRemoveTwoEqualOccurrences()
    {
        var gate = new object();
        var duplicate = new object();
        var source = new ObservableCollection<object> { duplicate, duplicate };
        var policy = new AccessPolicy(gate) { WriteRepetitions = PairCount };
        BindingOperations.EnableCollectionSynchronization(source, gate, policy.Invoke);
        var view = new ListCollectionView(source);
        view.RemoveAt(0);
        view.DetachFromSourceCollection();
        BindingOperations.DisableCollectionSynchronization(source);
        await Assert.That(source.Count).IsEqualTo(0);
        await Assert.That(view.Count).IsEqualTo(0);
        GC.KeepAlive(policy);
    }

    /// <summary>A reset snapshot supersedes older notifications and later notifications included in it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WorkerResetAndFurtherAddsDoNotReplaySnapshotContentsTwice()
    {
        var gate = new object();
        var source = new ObservableCollection<object> { InitialItem };
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var view = new ListCollectionView(source);
        var actions = new List<NotifyCollectionChangedAction>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => actions.Add(args.Action);
        var failure = RunWorker(() =>
        {
            lock (gate)
            {
                source.Add("obsolete");
                source.Clear();
                source.Add("x");
                source.Add("y");
            }
        });
        view.Dispatcher.Pump();
        var first = Items(view);
        var firstActions = string.Join(Separator, actions);
        var laterFailure = RunWorker(() =>
        {
            lock (gate)
            {
                source.Add("z");
            }
        });
        view.Dispatcher.Pump();
        view.DetachFromSourceCollection();
        BindingOperations.DisableCollectionSynchronization(source);
        await Assert.That(failure).IsNull();
        await Assert.That(laterFailure).IsNull();
        await Assert.That(first).IsEqualTo("x,y");
        await Assert.That(firstActions).IsEqualTo("Reset");
        await Assert.That(Items(view)).IsEqualTo("x,y,z");
    }

    /// <summary>A refresh inside publication invalidates the active batch's remaining authority.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RefreshDuringReplayDiscardsTheActiveBatchTail()
    {
        var gate = new object();
        var source = new ObservableCollection<object> { InitialItem };
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var view = new ListCollectionView(source);
        var refreshed = false;
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) =>
        {
            if (refreshed || args.Action != NotifyCollectionChangedAction.Add)
            {
                return;
            }

            refreshed = true;
            view.Refresh();
        };
        var failure = RunWorker(() =>
        {
            lock (gate)
            {
                source.Add(FirstAddedItem);
                source.Add(SecondAddedItem);
                source.Add(ThirdAddedItem);
            }
        });
        var replayFailure = Capture(view.Dispatcher.Pump);
        view.DetachFromSourceCollection();
        BindingOperations.DisableCollectionSynchronization(source);
        await Assert.That(failure).IsNull();
        await Assert.That(replayFailure).IsNull();
        await Assert.That(refreshed).IsTrue();
        await Assert.That(Items(view)).IsEqualTo(CompleteBurst);
        await Assert.That(ShadowItems(view)).IsEqualTo(CompleteBurst);
    }

    /// <summary>Detaching from a callback cancels the active replay tail and all later source observations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DetachDuringReplayDiscardsTheActiveBatchTail()
    {
        var gate = new object();
        var source = new ObservableCollection<object> { InitialItem };
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var view = new ListCollectionView(source);
        ((INotifyCollectionChanged)view).CollectionChanged += (_, _) => view.DetachFromSourceCollection();
        var failure = RunWorker(() =>
        {
            lock (gate)
            {
                source.Add(FirstAddedItem);
                source.Add(SecondAddedItem);
                source.Add(ThirdAddedItem);
            }
        });
        view.Dispatcher.Pump();
        var laterFailure = RunWorker(() =>
        {
            lock (gate)
            {
                source.Add("detached");
            }
        });
        view.Dispatcher.Pump();
        BindingOperations.DisableCollectionSynchronization(source);
        await Assert.That(failure).IsNull();
        await Assert.That(laterFailure).IsNull();
        await Assert.That(Items(view)).IsEqualTo("initial,a");
    }

    /// <summary>A failing subscriber consumes its change once and preserves its tail and later arrivals.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicationFailurePreservesQueuedTailAndLaterArrivals()
    {
        var gate = new object();
        var source = new ObservableCollection<object> { InitialItem };
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var view = new ListCollectionView(source);
        var expected = new InvalidOperationException("subscriber failure");
        void Fail(object? sender, NotifyCollectionChangedEventArgs args) => throw expected;
        ((INotifyCollectionChanged)view).CollectionChanged += Fail;
        var failure = RunWorker(() =>
        {
            lock (gate)
            {
                source.Add(FirstAddedItem);
                source.Add(SecondAddedItem);
            }
        });
        var replayFailure = Capture(view.Dispatcher.Pump);
        ((INotifyCollectionChanged)view).CollectionChanged -= Fail;
        var laterFailure = RunWorker(() =>
        {
            lock (gate)
            {
                source.Add(ThirdAddedItem);
            }
        });
        view.Dispatcher.Pump();
        view.DetachFromSourceCollection();
        BindingOperations.DisableCollectionSynchronization(source);
        await Assert.That(failure).IsNull();
        await Assert.That(replayFailure).IsSameReferenceAs(expected);
        await Assert.That(laterFailure).IsNull();
        await Assert.That(Items(view)).IsEqualTo(CompleteBurst);
    }

    /// <summary>Owner writes from a subscriber remain after the older batch tail.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantOwnerNotificationFollowsTheOlderBatchTail()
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
        view.Dispatcher.Pump();
        view.DetachFromSourceCollection();
        BindingOperations.DisableCollectionSynchronization(source);
        await Assert.That(failure).IsNull();
        await Assert.That(string.Join(Separator, published)).IsEqualTo("a,b,owner");
        await Assert.That(Items(view)).IsEqualTo("initial,a,b,owner");
    }

    /// <summary>An owner AddNew drains queued inserts under the write lock and retains its new-item identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AddNewDrainsPendingChangesInsideRegisteredWriteAccess()
    {
        var gate = new object();
        var source = new ObservableCollection<object> { InitialItem };
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var view = new ListCollectionView(source);
        var owned = new List<bool>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, _) => owned.Add(Monitor.IsEntered(gate));
        var failure = RunWorker(() =>
        {
            lock (gate)
            {
                source.Insert(0, WorkerItem);
            }
        });
        _ = view.AddNewItem(NewItem);
        var pendingItem = view.CurrentAddItem;
        view.CancelNew();
        view.Dispatcher.Pump();
        view.DetachFromSourceCollection();
        BindingOperations.DisableCollectionSynchronization(source);
        await Assert.That(failure).IsNull();
        await Assert.That(pendingItem).IsEqualTo(NewItem);
        await Assert.That(view.IsAddingNew).IsFalse();
        await Assert.That(Items(view)).IsEqualTo(WorkerBeforeInitial);
        await Assert.That(string.Join(Separator, source)).IsEqualTo(WorkerBeforeInitial);
        await Assert.That(owned.TrueForAll(static held => held)).IsTrue();
    }

    /// <summary>Re-registration updates cached views while direct views retain their construction flag.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegistrationChangesOnlyCachedViewsAfterConstruction()
    {
        var gate = new object();
        var replacement = new object();
        var source = new ObservableCollection<object> { InitialItem };
        var direct = new ProbeListView(source);
        var cached = (CollectionView)CollectionViewSource.GetDefaultView(source);
        var configuredSource = new CollectionViewSource { Source = source };
        var configured = (CollectionView)configuredSource.View;
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var enabledDefault = Allows(cached);
        var enabledConfigured = Allows(configured);
        var directAfterEnable = direct.CrossThreadChanges;
        var initializedDirect = new ProbeListView(source);
        BindingOperations.EnableCollectionSynchronization(source, replacement);
        var enabledReplacement = Allows(cached);
        BindingOperations.DisableCollectionSynchronization(source);
        var disabledDefault = Allows(cached);
        var disabledConfigured = Allows(configured);
        direct.DetachFromSourceCollection();
        initializedDirect.DetachFromSourceCollection();
        cached.DetachFromSourceCollection();
        configured.DetachFromSourceCollection();
        await Assert.That(enabledDefault).IsTrue();
        await Assert.That(enabledConfigured).IsTrue();
        await Assert.That(directAfterEnable).IsFalse();
        await Assert.That(initializedDirect.CrossThreadChanges).IsTrue();
        await Assert.That(initializedDirect.FlagChanges).IsEqualTo(0);
        await Assert.That(enabledReplacement).IsTrue();
        await Assert.That(disabledDefault).IsFalse();
        await Assert.That(disabledConfigured).IsFalse();
        await Assert.That(ShadowItems(cached)).IsEqualTo(string.Empty);
    }

    /// <summary>Changing allowance in a callback invalidates its batch and installs the source snapshot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisablingCachedViewDuringReplayInvalidatesItsActiveTail()
    {
        var gate = new object();
        var source = new ObservableCollection<object> { InitialItem };
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var view = (CollectionView)CollectionViewSource.GetDefaultView(source);
        var disabled = false;
        ((INotifyCollectionChanged)view).CollectionChanged += (_, _) =>
        {
            if (disabled)
            {
                return;
            }

            disabled = true;
            BindingOperations.DisableCollectionSynchronization(source);
        };
        var failure = RunWorker(() =>
        {
            lock (gate)
            {
                source.Add(FirstAddedItem);
                source.Add(SecondAddedItem);
            }
        });
        view.Dispatcher.Pump();
        var laterFailure = RunWorker(() => source.Add("rejected"));
        view.DetachFromSourceCollection();
        await Assert.That(failure).IsNull();
        await Assert.That(disabled).IsTrue();
        await Assert.That(Allows(view)).IsFalse();
        await Assert.That(Items(view)).IsEqualTo(ShortBurst);
        await Assert.That(laterFailure?.GetType()).IsEqualTo(typeof(NotSupportedException));
    }

    /// <summary>A post hook failure does not strand its reservation or lose the queued notifications.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PostingFailureAllowsTheNextWorkerToRescheduleTheQueue()
    {
        var gate = new object();
        var source = new ObservableCollection<object> { InitialItem };
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var view = new ListCollectionView(source);
        var expected = new InvalidOperationException("posting hook failure");
        var failOnce = true;
        void Posted(object? _, DispatcherHookEventArgs args)
        {
            if (!failOnce || args.Operation.Priority != DispatcherPriority.ContextIdle)
            {
                return;
            }

            failOnce = false;
            throw expected;
        }

        view.Dispatcher.Hooks.OperationPosted += Posted;
        Exception? failure;
        Exception? laterFailure;
        try
        {
            failure = RunWorker(() =>
            {
                lock (gate)
                {
                    source.Add(FirstAddedItem);
                }
            });
            laterFailure = RunWorker(() =>
            {
                lock (gate)
                {
                    source.Add(SecondAddedItem);
                }
            });
            view.Dispatcher.Pump();
        }
        finally
        {
            view.Dispatcher.Hooks.OperationPosted -= Posted;
            view.DetachFromSourceCollection();
            BindingOperations.DisableCollectionSynchronization(source);
        }

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(laterFailure).IsNull();
        await Assert.That(Items(view)).IsEqualTo(ShortBurst);
    }

    /// <summary>A completed callback cannot publish its late-returning operation over a newer reservation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InFlightPostCannotReplaceANewerTicketAfterOwnerReplay()
    {
        var source = new ArrayList();
        BindingOperations.EnableCollectionSynchronization(source, new());
        var view = new QueueProbe(source);
        using var posted = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var firstPost = true;
        void Posted(object? _, DispatcherHookEventArgs args)
        {
            if (!firstPost || args.Operation.Priority != DispatcherPriority.ContextIdle)
            {
                return;
            }

            firstPost = false;
            posted.Set();
            Wait(release);
        }

        Exception? firstFailure = null;
        Exception? secondFailure = null;
        var worker = new Thread(() => firstFailure = Capture(() => view.Notify("first")));
        view.Dispatcher.Hooks.OperationPosted += Posted;
        try
        {
            worker.Start();
            Wait(posted);
            view.Dispatcher.Pump();
            secondFailure = RunWorker(() => view.Notify("second"));
        }
        finally
        {
            release.Set();
            Join(worker);
            view.Dispatcher.Hooks.OperationPosted -= Posted;
        }

        view.Dispatcher.Pump();
        view.DetachFromSourceCollection();
        BindingOperations.DisableCollectionSynchronization(source);
        await Assert.That(firstFailure).IsNull();
        await Assert.That(secondFailure).IsNull();
        await Assert.That(string.Join(Separator, view.Processed)).IsEqualTo("first,second");
    }

    /// <summary>Shutdown posting failures preserve synchronized notifications without throwing to the source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShutdownPostingFailureLeavesNotificationsUnpublished()
    {
        Exception? notificationFailure = null;
        var finalCount = -1;
        var ownerFailure = RunWorker(() =>
        {
            var gate = new object();
            var source = new ObservableCollection<object> { InitialItem };
            BindingOperations.EnableCollectionSynchronization(source, gate);
            var view = new ListCollectionView(source);
            view.Dispatcher.InvokeShutdown();
            notificationFailure = RunWorker(() =>
            {
                lock (gate)
                {
                    source.Add(WorkerItem);
                }
            });
            finalCount = view.Count;
            view.DetachFromSourceCollection();
            BindingOperations.DisableCollectionSynchronization(source);
        });
        await Assert.That(ownerFailure).IsNull();
        await Assert.That(notificationFailure).IsNull();
        await Assert.That(finalCount).IsEqualTo(1);
    }

    /// <summary>Snapshot authority spans application code run after its supplied access action.</summary>
    /// <param name="callbackAction">The callback's reentrant action.</param>
    /// <param name="listView">Whether to exercise the list shadow path or the base enumerable view.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(RefreshAction, false)]
    [Arguments(RegistrationAction, false)]
    [Arguments(DetachAction, false)]
    [Arguments(RefreshAction, true)]
    [Arguments(RegistrationAction, true)]
    [Arguments(DetachAction, true)]
    public async Task SnapshotReturnCannotOverwriteAReentrantNewerState(string callbackAction, bool listView)
    {
        var gate = new object();
        var storage = new ArrayList { InitialItem };
        IEnumerable source = listView ? storage : new EnumerableOnly(storage);
        var policy = new AccessPolicy(gate);
        BindingOperations.EnableCollectionSynchronization(source, gate, policy.Invoke);
        var view = (CollectionView)CollectionViewSource.GetDefaultView(source);
        _ = storage.Add(PendingItem);
        policy.AfterRead = () =>
        {
            if (callbackAction == DetachAction)
            {
                view.DetachFromSourceCollection();
                _ = storage.Add(CallbackItem);
            }
            else
            {
                _ = storage.Add(CallbackItem);
                if (callbackAction == RefreshAction)
                {
                    view.Refresh();
                }
                else
                {
                    BindingOperations.DisableCollectionSynchronization(source);
                    view.Refresh();
                }
            }
        };
        view.Refresh();
        var items = Items(view);
        view.DetachFromSourceCollection();
        BindingOperations.DisableCollectionSynchronization(source);
        await Assert.That(items).IsEqualTo(callbackAction == DetachAction ? InitialItem : RefreshedSnapshot);
        GC.KeepAlive(policy);
    }

    /// <summary>A cached base enumerable view retains its queued work when synchronization is disabled.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisablingCachedEnumerableViewPreservesItsPendingNotification()
    {
        var gate = new object();
        var source = new NotifyingEnumerable(InitialItem);
        var view = (CollectionView)CollectionViewSource.GetDefaultView(source);
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var failure = RunWorker(() =>
        {
            lock (gate)
            {
                source.Add(WorkerItem);
            }
        });
        BindingOperations.DisableCollectionSynchronization(source);
        view.Dispatcher.Pump();
        view.DetachFromSourceCollection();
        await Assert.That(failure).IsNull();
        await Assert.That(Items(view)).IsEqualTo("initial,worker");
        await Assert.That(Allows(view)).IsFalse();
    }

    /// <summary>Missing indices are ignored without snapshotting future state or erasing later changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnpositionedReplacementsDoNotEraseALaterPositionedNotification()
    {
        var gate = new object();
        var source = new UnpositionedReplaceSource { InitialItem };
        var policy = new AccessPolicy(gate);
        BindingOperations.EnableCollectionSynchronization(source, gate, policy.Invoke);
        var view = new ListCollectionView(source);
        policy.Calls.Clear();
        var published = new List<NotifyCollectionChangedAction>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => published.Add(args.Action);
        var failure = RunWorker(() =>
        {
            lock (gate)
            {
                foreach (var replacement in new[] { "unpositioned-one", "unpositioned-two" })
                {
                    source[0] = replacement;
                }

                source.Add("positioned");
            }
        });
        view.Dispatcher.Pump();
        var items = Items(view);
        var accesses = policy.Calls.Count;
        view.Refresh();
        view.DetachFromSourceCollection();
        BindingOperations.DisableCollectionSynchronization(source);
        await Assert.That(failure).IsNull();
        await Assert.That(accesses).IsEqualTo(0);
        await Assert.That(string.Join(Separator, published)).IsEqualTo("Add,Reset");
        await Assert.That(items).IsEqualTo("initial,positioned");
        await Assert.That(Items(view)).IsEqualTo("unpositioned-two,positioned");
        GC.KeepAlive(policy);
    }

    /// <summary>Internal source accesses retain the owner's registry even on a differently registered worker.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceAccessUsesTheCapturedOwnerRegistryOnAForeignThread()
    {
        var ownerGate = new object();
        var workerGate = new object();
        var source = new ArrayList();
        BindingOperations.EnableCollectionSynchronization(source, ownerGate);
        var view = new CollectionView(source);
        var ownerHeld = false;
        var workerHeld = false;
        var method = typeof(CollectionView).GetMethod("AccessSourceCollection", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var failure = RunWorker(() =>
        {
            BindingOperations.EnableCollectionSynchronization(source, workerGate);
            try
            {
                Action access = () =>
                {
                    ownerHeld = Monitor.IsEntered(ownerGate);
                    workerHeld = Monitor.IsEntered(workerGate);
                };
                _ = method.Invoke(view, [access, false]);
            }
            finally
            {
                BindingOperations.DisableCollectionSynchronization(source);
            }
        });
        view.DetachFromSourceCollection();
        BindingOperations.DisableCollectionSynchronization(source);
        await Assert.That(failure).IsNull();
        await Assert.That(ownerHeld).IsTrue();
        await Assert.That(workerHeld).IsFalse();
    }

    /// <summary>Edit cancellation may reenter source writes or refresh without replaying a stale mutation.</summary>
    /// <param name="refresh">Whether cancellation also takes a fresh source snapshot.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task QueuedEditCancellationCanReenterSourceChangesAndRefresh(bool refresh)
    {
        var gate = new object();
        var edited = new EditableCallbackItem();
        var source = new ObservableCollection<object> { edited, TailItem };
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var view = new ListCollectionView(source);
        edited.OnCancel = () =>
        {
            lock (gate)
            {
                source.Add(CallbackItem);
            }

            if (!refresh)
            {
                return;
            }

            view.Refresh();
        };
        view.EditItem(edited);
        var failure = RunWorker(() =>
        {
            lock (gate)
            {
                source.RemoveAt(0);
                source.Add(PendingItem);
            }
        });
        var replayFailure = Capture(view.Dispatcher.Pump);
        view.DetachFromSourceCollection();
        BindingOperations.DisableCollectionSynchronization(source);
        await Assert.That(failure).IsNull();
        await Assert.That(replayFailure).IsNull();
        await Assert.That(view.IsEditingItem).IsFalse();
        await Assert.That(edited.IsEditing).IsFalse();
        await Assert.That(Items(view)).IsEqualTo(CancelResult);
        await Assert.That(ShadowItems(view)).IsEqualTo(CancelResult);
    }

    /// <summary>A filter refresh during a queued proposal prevents publication of stale source occurrences.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FilterRefreshDuringReplayRejectsTheOuterProposal()
    {
        var gate = new object();
        var source = new ObservableCollection<object> { InitialItem };
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var view = new ListCollectionView(source);
        var refreshed = false;
        view.Filter = item =>
        {
            if (refreshed || !Equals(item, FirstAddedItem))
            {
                return true;
            }

            refreshed = true;
            view.Refresh();
            return true;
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
        view.DetachFromSourceCollection();
        BindingOperations.DisableCollectionSynchronization(source);
        await Assert.That(failure).IsNull();
        await Assert.That(replayFailure).IsNull();
        await Assert.That(refreshed).IsTrue();
        await Assert.That(Items(view)).IsEqualTo(ShortBurst);
        await Assert.That(ShadowItems(view)).IsEqualTo(ShortBurst);
    }

    /// <summary>The protected entry point forwards an owner null notification to a derived processor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProtectedOwnerEntryPointDoesNotInventANullGuard()
    {
        var view = new QueueProbe(new ArrayList());
        var failure = Capture(view.NotifyNull);
        view.DetachFromSourceCollection();
        await Assert.That(failure).IsNull();
        await Assert.That(view.NullNotifications).IsEqualTo(1);
    }

    /// <summary>The canonical protected drain does not add a dispatcher access guard to a derived caller.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProtectedPendingDrainDoesNotInventAnAccessGuard()
    {
        var view = new QueueProbe(new ArrayList());
        var failure = RunWorker(view.Drain);
        view.DetachFromSourceCollection();
        await Assert.That(failure).IsNull();
    }

    /// <summary>A synchronous source event after a read action supersedes its older returned snapshot.</summary>
    /// <param name="replace">Whether the source event replaces an item instead of changing its count.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SnapshotReturnCannotOverwriteASynchronousSourceNotification(bool replace)
    {
        var gate = new object();
        var source = new ObservableCollection<object> { InitialItem };
        var policy = new AccessPolicy(gate);
        BindingOperations.EnableCollectionSynchronization(source, gate, policy.Invoke);
        var view = new ListCollectionView(source);
        policy.AfterRead = () =>
        {
            if (replace)
            {
                source[0] = CallbackItem;
            }
            else
            {
                source.Add(CallbackItem);
            }
        };
        view.Refresh();
        var items = Items(view);
        var shadow = ShadowItems(view);
        view.DetachFromSourceCollection();
        BindingOperations.DisableCollectionSynchronization(source);
        await Assert.That(items).IsEqualTo(replace ? CallbackItem : "initial,callback");
        await Assert.That(shadow).IsEqualTo(items);
        GC.KeepAlive(policy);
    }

    /// <summary>Applies a mixed source change burst under the registered synchronization monitor.</summary>
    /// <param name="source">The synchronized source.</param>
    /// <param name="gate">The application monitor.</param>
    private static void ApplyReorderedBurst(ObservableCollection<object> source, object gate)
    {
        lock (gate)
        {
            source.Add("d");
            source.RemoveAt(1);
            source[0] = "A";
            source.Move(PairCount, 0);
        }
    }

    /// <summary>Reads the public projection in a compact order-sensitive form.</summary>
    /// <param name="view">The view.</param>
    /// <returns>The projected values.</returns>
    private static string Items(CollectionView view)
    {
        var items = new List<object?>();
        for (var index = 0; index < view.Count; index++)
        {
            items.Add(view.GetItemAt(index));
        }

        return string.Join(Separator, items);
    }

    /// <summary>Reads the internal shadow without expanding the public WPF contract.</summary>
    /// <param name="view">The list view.</param>
    /// <returns>The shadow values, or an empty string when shadowing is disabled.</returns>
    private static string ShadowItems(CollectionView view)
    {
        if (typeof(ListCollectionView).GetField("_shadowCollection", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(view) is not IEnumerable shadow)
        {
            return string.Empty;
        }

        var items = new List<object?>();
        foreach (var item in shadow)
        {
            items.Add(item);
        }

        return string.Join(Separator, items);
    }

    /// <summary>Reads the canonical protected synchronization allowance on cached concrete views.</summary>
    /// <param name="view">The view.</param>
    /// <returns>The view's allowance flag.</returns>
    private static bool Allows(CollectionView view) =>
        (bool)typeof(CollectionView).GetProperty("AllowsCrossThreadChanges", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(view)!;

    /// <summary>Runs one operation on a physical worker and returns its original failure.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The captured failure, or null.</returns>
    private static Exception? RunWorker(Action action)
    {
        Exception? failure = null;
        var worker = new Thread(() => failure = Capture(action));
        worker.Start();
        Join(worker);
        return failure;
    }

    /// <summary>Captures a failure without an assertion framework running on the physical worker.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The original failure, or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Bounds deterministic fixture coordination.</summary>
    /// <param name="signal">The signal.</param>
    private static void Wait(ManualResetEventSlim signal)
    {
        if (signal.Wait(TimeSpan.FromSeconds(WorkerTimeoutSeconds)))
        {
            return;
        }

        throw new TimeoutException("Collection view queue fixture did not signal completion.");
    }

    /// <summary>Bounds physical fixture thread completion.</summary>
    /// <param name="worker">The worker.</param>
    private static void Join(Thread worker)
    {
        if (worker.Join(TimeSpan.FromSeconds(WorkerTimeoutSeconds)))
        {
            return;
        }

        throw new TimeoutException("Collection view queue fixture worker did not complete.");
    }

    /// <summary>Records source access and holds the application monitor around each access action.</summary>
    /// <param name="gate">The application monitor.</param>
    private sealed class AccessPolicy(object gate)
    {
        /// <summary>Gets the access flags in invocation order.</summary>
        internal List<bool> Calls { get; } = [];

        /// <summary>Gets or sets the number of repetitions for source writes.</summary>
        internal int WriteRepetitions { get; set; } = 1;

        /// <summary>Gets or sets a one-shot action run after a supplied read action returns.</summary>
        internal Action? AfterRead { get; set; }

        /// <summary>Runs the application's synchronization policy.</summary>
        /// <param name="collection">The collection identity.</param>
        /// <param name="context">The callback context.</param>
        /// <param name="accessMethod">The source action.</param>
        /// <param name="writeAccess">Whether the access is a write.</param>
        internal void Invoke(IEnumerable collection, object context, Action accessMethod, bool writeAccess)
        {
            _ = collection;
            _ = context;
            Calls.Add(writeAccess);
            lock (gate)
            {
                for (var index = 0; index < (writeAccess ? WriteRepetitions : 1); index++)
                {
                    accessMethod();
                }

                if (!writeAccess && AfterRead is { } afterRead)
                {
                    AfterRead = null;
                    afterRead();
                }
            }
        }
    }

    /// <summary>Exposes canonical protected allowance and hook calls for direct construction checks.</summary>
    /// <param name="source">The list source.</param>
    private sealed class ProbeListView(IList source) : ListCollectionView(source)
    {
        /// <summary>Gets the canonical protected allowance.</summary>
        internal bool CrossThreadChanges => AllowsCrossThreadChanges;

        /// <summary>Gets the number of later registration-driven flag changes.</summary>
        internal int FlagChanges { get; private set; }

        /// <inheritdoc/>
        protected override void OnAllowsCrossThreadChangesChanged()
        {
            FlagChanges++;
            base.OnAllowsCrossThreadChangesChanged();
        }
    }

    /// <summary>Exercises protected queue APIs independently of source locks during a post-return race.</summary>
    /// <param name="source">The inert enumerable source.</param>
    private sealed class QueueProbe(IEnumerable source) : CollectionView(source)
    {
        /// <summary>Gets notifications consumed on the owner thread.</summary>
        internal List<object?> Processed { get; } = [];

        /// <summary>Gets or sets an optional callback invoked during processing.</summary>
        internal Action<object?>? Processing { get; set; }

        /// <summary>Gets the number of null notifications forwarded by the base entry point.</summary>
        internal int NullNotifications { get; private set; }

        /// <summary>Feeds the canonical protected source-notification entry point.</summary>
        /// <param name="item">The notification payload.</param>
        internal void Notify(object item) => OnCollectionChanged(SourceCollection, new(NotifyCollectionChangedAction.Add, item, 0));

        /// <summary>Supplies a null notification to a derived processor that deliberately accepts it.</summary>
        internal void NotifyNull() => OnCollectionChanged(SourceCollection, null!);

        /// <summary>Exposes the canonical pending drain without adding a fixture-side access guard.</summary>
        internal void Drain() => ProcessPendingChanges();

        /// <inheritdoc/>
        protected override void ProcessCollectionChanged(NotifyCollectionChangedEventArgs args)
        {
            if (args is null)
            {
                NullNotifications++;
                return;
            }

            Processing?.Invoke(args.NewItems?[0]);
            Processed.Add(args.NewItems?[0]);
        }
    }

    /// <summary>Supplies an enumerable snapshot source without exposing the backing IList contract.</summary>
    /// <param name="source">The backing enumerable.</param>
    private sealed class EnumerableOnly(IEnumerable source) : IEnumerable
    {
        /// <inheritdoc/>
        public IEnumerator GetEnumerator() => source.GetEnumerator();
    }

    /// <summary>Supplies dynamic enumerable notifications without an IList contract.</summary>
    private sealed class NotifyingEnumerable : IEnumerable, INotifyCollectionChanged
    {
        /// <summary>Stores the concrete collection behind the enumerable adapter.</summary>
        private readonly ObservableCollection<object> _items;

        /// <summary>Initializes a new instance of the <see cref="NotifyingEnumerable"/> class.</summary>
        /// <param name="initial">The initial item.</param>
        internal NotifyingEnumerable(object initial) => _items = [initial];

        /// <inheritdoc/>
        public event NotifyCollectionChangedEventHandler? CollectionChanged
        {
            add => _items.CollectionChanged += value;
            remove => _items.CollectionChanged -= value;
        }

        /// <inheritdoc/>
        public IEnumerator GetEnumerator() => _items.GetEnumerator();

        /// <summary>Adds a real item and raises its source notification.</summary>
        /// <param name="item">The inserted item.</param>
        internal void Add(object item) => _items.Add(item);
    }

    /// <summary>Raises replacements with omitted indices while preserving ordinary positioned additions.</summary>
    private sealed class UnpositionedReplaceSource : ObservableCollection<object>
    {
        /// <inheritdoc/>
        protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Replace)
            {
                e = new(NotifyCollectionChangedAction.Replace, e.NewItems!, e.OldItems!);
            }

            base.OnCollectionChanged(e);
        }
    }

    /// <summary>Allows an edit cancellation to exercise source and refresh callbacks.</summary>
    private sealed class EditableCallbackItem : IEditableObject
    {
        /// <summary>Gets or sets the cancellation callback.</summary>
        internal Action? OnCancel { get; set; }

        /// <summary>Gets whether the fixture has an active edit.</summary>
        internal bool IsEditing { get; private set; }

        /// <inheritdoc/>
        public void BeginEdit() => IsEditing = true;

        /// <inheritdoc/>
        public void EndEdit() => IsEditing = false;

        /// <inheritdoc/>
        public void CancelEdit()
        {
            IsEditing = false;
            OnCancel?.Invoke();
        }
    }
}
