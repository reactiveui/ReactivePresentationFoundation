// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Checks owner-thread source access without claiming cross-thread notification support.</summary>
public sealed class CollectionViewSourceAccessTests
{
    /// <summary>The first fixture item.</summary>
    private const string FirstItem = "first";

    /// <summary>The second fixture item.</summary>
    private const string SecondItem = "second";

    /// <summary>The third fixture item.</summary>
    private const string ThirdItem = "third";

    /// <summary>The source enumeration access kind.</summary>
    private const string EnumeratorAccess = "enumerator";

    /// <summary>The source removal access kind.</summary>
    private const string RemoveAccess = "remove";

    /// <summary>The number of items or actions in a pair.</summary>
    private const int PairCount = 2;

    /// <summary>The number of items in a triple.</summary>
    private const int TripleCount = 3;

    /// <summary>The maximum fixture thread coordination duration.</summary>
    private const int WorkerTimeoutSeconds = 10;

    /// <summary>Construction and refresh enumerate an ordinary enumerable while holding its real monitor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnumerableConstructionAndRefreshHoldTheRegisteredMonitor()
    {
        var gate = new object();
        var storage = new GuardedList(gate, FirstItem);
        var source = new EnumerableSource(storage);
        CollectionView view;
        BindingOperations.EnableCollectionSynchronization(source, gate);
        try
        {
            view = new(source);
            storage.Append(SecondItem);
            view.Refresh();
        }
        finally
        {
            BindingOperations.DisableCollectionSynchronization(source);
        }

        await Assert.That(view.Count).IsEqualTo(PairCount);
        await Assert.That(view.CurrentItem).IsEqualTo(FirstItem);
        await Assert.That(storage.Accesses.Contains(EnumeratorAccess)).IsTrue();
        await Assert.That(storage.Accesses.Contains("count")).IsTrue();
        await Assert.That(storage.Accesses.Contains("index")).IsTrue();
        await Assert.That(storage.AllAccessesHeldMonitor).IsTrue();
    }

    /// <summary>Enumerable views supply exact callback references and only request reads.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnumerableCallbacksUseExactReferencesAndReadFlags()
    {
        var gate = new object();
        var storage = new GuardedList(gate, FirstItem);
        var source = new EnumerableSource(storage);
        var policy = new AccessPolicy(gate);
        var context = new object();
        CollectionView view;
        BindingOperations.EnableCollectionSynchronization(source, context, policy.Invoke);
        try
        {
            view = new(source);
            view.Refresh();
        }
        finally
        {
            BindingOperations.DisableCollectionSynchronization(source);
        }

        await Assert.That(view.Count).IsEqualTo(1);
        await Assert.That(policy.Calls.Count).IsEqualTo(PairCount);
        await Assert.That(policy.Calls.TrueForAll(static call => !call.Write)).IsTrue();
        await Assert.That(policy.AllSources.TrueForAll(item => ReferenceEquals(item, source))).IsTrue();
        await Assert.That(policy.AllContexts.TrueForAll(item => ReferenceEquals(item, context))).IsTrue();
        GC.KeepAlive(policy);
        GC.KeepAlive(context);
    }

    /// <summary>All live source reads and complete editable writes use the same monitor.</summary>
    /// <param name="observable">Whether the list raises synchronous collection notifications.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ListReadsAndEditableWritesHoldTheRegisteredMonitor(bool observable)
    {
        var gate = new object();
        var storage = new GuardedList(gate, FirstItem) { ReturnInvalidAddIndex = true };
        IList source = observable ? NotifyingList.Create(storage) : storage;
        ListCollectionView view;
        BindingOperations.EnableCollectionSynchronization(source, gate);
        try
        {
            view = new(source);
            view.Refresh();
            _ = view.CanAddNew;
            _ = view.AddNewItem(SecondItem);
            view.CommitNew();
            view.RemoveAt(0);
            _ = view.AddNewItem("canceled");
            view.CancelNew();
            storage.Append("reset");
            if (source is NotifyingList notifying)
            {
                notifying.Reset();
            }
            else
            {
                view.Refresh();
            }
        }
        finally
        {
            BindingOperations.DisableCollectionSynchronization(source);
        }

        await Assert.That(view.Count).IsEqualTo(PairCount);
        await Assert.That(view.GetItemAt(0)).IsEqualTo(SecondItem);
        await Assert.That(view.GetItemAt(1)).IsEqualTo("reset");
        await Assert.That(storage.AllAccessesHeldMonitor).IsTrue();
        await Assert.That(storage.Accesses.Contains("add")).IsTrue();
        await Assert.That(storage.Accesses.Contains(RemoveAccess)).IsTrue();
        await Assert.That(observable || storage.Accesses.Contains("indexof")).IsTrue();
    }

    /// <summary>Each view phase supplies exact source/context references and the correct access flag.</summary>
    /// <param name="observable">Whether source writes raise synchronous notifications.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CallbackArgumentsAndOperationFlagsMatchTheSource(bool observable)
    {
        var gate = new object();
        var storage = new GuardedList(gate, FirstItem);
        IList source = observable ? NotifyingList.Create(storage) : storage;
        var policy = new AccessPolicy(gate);
        var context = new object();
        bool constructorReads;
        bool refreshReads;
        bool inferenceReads;
        bool addWrites;
        bool removeWrites;
        BindingOperations.EnableCollectionSynchronization(source, context, policy.Invoke);
        try
        {
            var view = new ListCollectionView(source);
            constructorReads = policy.Calls.Count > 0 && policy.Calls.TrueForAll(static call => !call.Write);
            policy.Calls.Clear();
            view.Refresh();
            refreshReads = policy.Calls.Count > 0 && policy.Calls.TrueForAll(static call => !call.Write);
            policy.Calls.Clear();
            _ = view.CanAddNew;
            inferenceReads = policy.Calls.Count > 0 && policy.Calls.TrueForAll(static call => !call.Write);
            policy.Calls.Clear();
            _ = view.AddNewItem(SecondItem);
            addWrites = policy.Calls.Exists(static call => call.Write);
            view.CommitNew();
            policy.Calls.Clear();
            view.RemoveAt(0);
            removeWrites = policy.Calls.Exists(static call => call.Write);
        }
        finally
        {
            BindingOperations.DisableCollectionSynchronization(source);
        }

        await Assert.That(constructorReads).IsTrue();
        await Assert.That(refreshReads).IsTrue();
        await Assert.That(inferenceReads).IsTrue();
        await Assert.That(addWrites).IsTrue();
        await Assert.That(removeWrites).IsTrue();
        await Assert.That(policy.AllSources.TrueForAll(item => ReferenceEquals(item, source))).IsTrue();
        await Assert.That(policy.AllContexts.TrueForAll(item => ReferenceEquals(item, context))).IsTrue();
        await Assert.That(storage.AllAccessesHeldMonitor).IsTrue();
        GC.KeepAlive(policy);
        GC.KeepAlive(context);
    }

    /// <summary>Declining access does not publish an unobserved projection or invent an add transaction.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeclinedAccessPreservesProjectionAndTransactionState()
    {
        var gate = new object();
        var source = new GuardedList(gate, FirstItem);
        var policy = new AccessPolicy(gate);
        ListCollectionView view;
        object? returned;
        BindingOperations.EnableCollectionSynchronization(source, gate, policy.Invoke);
        try
        {
            view = new(source);
            source.Append("unread");
            policy.Repetitions = 0;
            view.Refresh();
            returned = view.AddNewItem("declined");
            view.RemoveAt(0);
        }
        finally
        {
            BindingOperations.DisableCollectionSynchronization(source);
        }

        await Assert.That(returned).IsEqualTo("declined");
        await Assert.That(view.Count).IsEqualTo(1);
        await Assert.That(view.CurrentItem).IsNull();
        await Assert.That(view.CurrentPosition).IsEqualTo(-1);
        await Assert.That(view.IsAddingNew).IsFalse();
        await Assert.That(source.Values).IsEqualTo("first,unread");
        GC.KeepAlive(policy);
    }

    /// <summary>Repeated snapshot actions do not replay source notifications.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RepeatedSnapshotActionsDoNotReplaySourceNotifications()
    {
        var gate = new object();
        var storage = new GuardedList(gate, FirstItem);
        var source = NotifyingList.Create(storage);
        var policy = new AccessPolicy(gate) { Repetitions = PairCount };
        ListCollectionView view;
        BindingOperations.EnableCollectionSynchronization(source, gate, policy.Invoke);
        try
        {
            view = new(source);
            lock (gate)
            {
                _ = source.Add(SecondItem);
            }

            source.Reset();
            view.Refresh();
        }
        finally
        {
            BindingOperations.DisableCollectionSynchronization(source);
        }

        await Assert.That(view.Count).IsEqualTo(PairCount);
        await Assert.That(view.GetItemAt(1)).IsEqualTo(SecondItem);
        GC.KeepAlive(policy);
    }

    /// <summary>Positioned source notifications retain their incremental path without enumerating the source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PositionedNotificationsDoNotEnumerateTheSourceAgain()
    {
        var gate = new object();
        var storage = new GuardedList(gate, FirstItem, SecondItem);
        var source = NotifyingList.Create(storage);
        var policy = new AccessPolicy(gate);
        ListCollectionView view;
        int initialEnumerations;
        int finalEnumerations;
        int notificationAccesses;
        BindingOperations.EnableCollectionSynchronization(source, gate, policy.Invoke);
        try
        {
            view = new(source);
            initialEnumerations = CountEnumerations(storage.Accesses);
            policy.Calls.Clear();
            lock (gate)
            {
                _ = source.Add(ThirdItem);
                source[1] = "changed";
                source.Move(PairCount, 0);
                source.RemoveAt(1);
            }

            finalEnumerations = CountEnumerations(storage.Accesses);
            notificationAccesses = policy.Calls.Count;
        }
        finally
        {
            BindingOperations.DisableCollectionSynchronization(source);
        }

        await Assert.That(finalEnumerations).IsEqualTo(initialEnumerations);
        await Assert.That(notificationAccesses).IsEqualTo(0);
        await Assert.That(view.Count).IsEqualTo(PairCount);
        await Assert.That(view.GetItemAt(0)).IsEqualTo(ThirdItem);
        await Assert.That(view.GetItemAt(1)).IsEqualTo("changed");
        GC.KeepAlive(policy);
    }

    /// <summary>Write callbacks retain control over repeated source additions.</summary>
    /// <param name="observable">Whether source additions raise notifications.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RepeatedWriteActionPerformsRepeatedSourceAdditions(bool observable)
    {
        var gate = new object();
        var storage = new GuardedList(gate, FirstItem);
        IList source = observable ? NotifyingList.Create(storage) : storage;
        var policy = new AccessPolicy(gate) { WriteRepetitions = PairCount };
        ListCollectionView view;
        BindingOperations.EnableCollectionSynchronization(source, gate, policy.Invoke);
        try
        {
            view = new(source);
            _ = view.AddNewItem(SecondItem);
            view.CommitNew();
        }
        finally
        {
            BindingOperations.DisableCollectionSynchronization(source);
        }

        await Assert.That(storage.Values).IsEqualTo("first,second,second");
        await Assert.That(view.Count).IsEqualTo(TripleCount);
        await Assert.That(view.IsAddingNew).IsFalse();
        GC.KeepAlive(policy);
    }

    /// <summary>Declined construction starts with safe empty currency and can refresh after access is enabled.</summary>
    /// <param name="listView">Whether to create the list-based view.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DeclinedConstructionHasSafeInitialCurrency(bool listView)
    {
        var gate = new object();
        var source = new GuardedList(gate, FirstItem);
        var policy = new AccessPolicy(gate) { Repetitions = 0 };
        CollectionView view;
        bool initiallyEmpty;
        bool initiallyBefore;
        BindingOperations.EnableCollectionSynchronization(source, gate, policy.Invoke);
        try
        {
            view = listView ? new ListCollectionView(source) : new CollectionView(source);
            initiallyEmpty = view.IsEmpty;
            initiallyBefore = view.IsCurrentBeforeFirst;
            policy.Repetitions = 1;
            view.Refresh();
        }
        finally
        {
            BindingOperations.DisableCollectionSynchronization(source);
        }

        await Assert.That(initiallyEmpty).IsTrue();
        await Assert.That(initiallyBefore).IsTrue();
        await Assert.That(view.Count).IsEqualTo(1);
        await Assert.That(view.CurrentItem).IsNull();
        await Assert.That(view.CurrentPosition).IsEqualTo(-1);
        GC.KeepAlive(policy);
    }

    /// <summary>A failed snapshot leaves the published projection and its occurrence identities usable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SnapshotFailureDoesNotLeavePartialProjectionOrCurrency()
    {
        var gate = new object();
        var source = new GuardedList(gate, FirstItem, SecondItem);
        var expected = new InvalidOperationException("enumeration failure");
        ListCollectionView view;
        Exception? failure;
        BindingOperations.EnableCollectionSynchronization(source, gate);
        try
        {
            view = new(source);
            _ = view.MoveCurrentToPosition(1);
            source.EnumerationFailure = expected;
            failure = Capture(view.Refresh);
            source.EnumerationFailure = null;
            view.RemoveAt(0);
        }
        finally
        {
            BindingOperations.DisableCollectionSynchronization(source);
        }

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(view.Count).IsEqualTo(1);
        await Assert.That(view.CurrentItem).IsEqualTo(SecondItem);
        await Assert.That(view.CurrentPosition).IsEqualTo(0);
        await Assert.That(source.Values).IsEqualTo(SecondItem);
    }

    /// <summary>A failed fallback lookup does not replace occurrence identities before the addition is validated.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedAddLookupPreservesThePreviouslyPublishedOccurrenceIdentities()
    {
        var gate = new object();
        var source = new GuardedList(gate, FirstItem, SecondItem) { ReturnInvalidAddIndex = true };
        var expected = new InvalidOperationException("lookup failure");
        ListCollectionView view;
        Exception? failure;
        bool transactionEnded;
        object? previousCurrent;
        int previousCount;
        BindingOperations.EnableCollectionSynchronization(source, gate);
        try
        {
            view = new(source);
            _ = view.MoveCurrentToPosition(1);
            source.IndexOfFailure = expected;
            failure = Capture(() => view.AddNewItem(ThirdItem));
            source.IndexOfFailure = null;
            transactionEnded = !view.IsAddingNew;
            previousCurrent = view.CurrentItem;
            previousCount = view.Count;
            view.RemoveAt(0);
        }
        finally
        {
            BindingOperations.DisableCollectionSynchronization(source);
        }

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(transactionEnded).IsTrue();
        await Assert.That(previousCurrent).IsEqualTo(SecondItem);
        await Assert.That(previousCount).IsEqualTo(PairCount);
        await Assert.That(source.Values).IsEqualTo("second,third");
        await Assert.That(view.CurrentItem).IsEqualTo(SecondItem);
        await Assert.That(view.CurrentPosition).IsEqualTo(0);
    }

    /// <summary>A declined later addition uses canonical item matching rather than a previous transaction's identity.</summary>
    /// <param name="requestedItem">The item passed to the declined addition.</param>
    /// <param name="expectedPosition">The canonical currency position after item matching.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("declined", -1)]
    [Arguments(FirstItem, 0)]
    public async Task DeclinedAddDoesNotReuseAnEarlierTransactionIdentity(string requestedItem, int expectedPosition)
    {
        var gate = new object();
        var source = new GuardedList(gate, FirstItem);
        var policy = new AccessPolicy(gate);
        ListCollectionView view;
        BindingOperations.EnableCollectionSynchronization(source, gate, policy.Invoke);
        try
        {
            view = new(source);
            _ = view.AddNewItem(SecondItem);
            view.CommitNew();
            _ = view.MoveCurrentToFirst();
            policy.Repetitions = 0;
            _ = view.AddNewItem(requestedItem);
        }
        finally
        {
            BindingOperations.DisableCollectionSynchronization(source);
        }

        await Assert.That(source.Values).IsEqualTo("first,second");
        await Assert.That(view.CurrentItem).IsEqualTo(expectedPosition < 0 ? null : (object?)FirstItem);
        await Assert.That(view.CurrentPosition).IsEqualTo(expectedPosition);
        await Assert.That(view.IsAddingNew).IsFalse();
        GC.KeepAlive(policy);
    }

    /// <summary>A callback failure preserves only transaction state established by an executed source write.</summary>
    /// <param name="afterWrite">Whether the callback throws after performing its access action.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CallbackFailurePreservesOnlyExecutedAddState(bool afterWrite)
    {
        var gate = new object();
        var source = new GuardedList(gate, FirstItem);
        var policy = new AccessPolicy(gate);
        var expected = new InvalidOperationException("callback failure");
        ListCollectionView view;
        Exception? failure;
        var changes = new List<string?>();
        BindingOperations.EnableCollectionSynchronization(source, gate, policy.Invoke);
        try
        {
            view = new(source);
            ((INotifyPropertyChanged)view).PropertyChanged += (_, args) => changes.Add(args.PropertyName);
            policy.Failure = afterWrite ? null : expected;
            policy.FailureAfterAccess = afterWrite ? expected : null;
            failure = Capture(() => view.AddNewItem(SecondItem));
        }
        finally
        {
            BindingOperations.DisableCollectionSynchronization(source);
        }

        await Assert.That(failure?.GetType()).IsEqualTo(typeof(TargetInvocationException));
        await Assert.That(failure?.InnerException).IsSameReferenceAs(expected);
        await Assert.That(view.Count).IsEqualTo(afterWrite ? PairCount : 1);
        await Assert.That(view.CurrentItem).IsEqualTo(FirstItem);
        await Assert.That(view.IsAddingNew).IsEqualTo(afterWrite);
        await Assert.That(view.CurrentAddItem).IsEqualTo(afterWrite ? SecondItem : null);
        await Assert.That(source.Values).IsEqualTo(afterWrite ? $"{FirstItem},{SecondItem}" : FirstItem);
        await Assert.That(changes.Exists(static name => name == nameof(ListCollectionView.IsAddingNew))).IsEqualTo(afterWrite);
        GC.KeepAlive(policy);
    }

    /// <summary>A second thread's view does not inherit a source registration from the first thread.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ViewConstructionUsesOnlyTheCallingThreadsRegistration()
    {
        var gate = new object();
        var source = new GuardedList(gate, FirstItem) { RequireMonitor = false };
        Exception? failure = null;
        BindingOperations.EnableCollectionSynchronization(source, gate);
        try
        {
            var worker = new Thread(() => failure = Capture(() => _ = new ListCollectionView(source)));
            worker.Start();
            Join(worker);
        }
        finally
        {
            BindingOperations.DisableCollectionSynchronization(source);
        }

        await Assert.That(failure).IsNull();
        await Assert.That(source.AllAccessesHeldMonitor).IsFalse();
    }

    /// <summary>Registering synchronization still rejects background notifications before view publication.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BackgroundSourceNotificationsStillRequireTheOwningDispatcher()
    {
        var gate = new object();
        var storage = new GuardedList(gate, FirstItem);
        var source = NotifyingList.Create(storage);
        ListCollectionView view;
        Exception? failure = null;
        BindingOperations.EnableCollectionSynchronization(source, gate);
        try
        {
            view = new(source);
            var worker = new Thread(() => failure = Capture(() =>
            {
                lock (gate)
                {
                    _ = source.Add("worker");
                }
            }));
            worker.Start();
            Join(worker);
        }
        finally
        {
            BindingOperations.DisableCollectionSynchronization(source);
        }

        await Assert.That(failure?.GetType()).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(view.Count).IsEqualTo(1);
        await Assert.That(view.CurrentItem).IsEqualTo(FirstItem);
    }

    /// <summary>Counts source enumeration operations without a LINQ traversal.</summary>
    /// <param name="accesses">The observed source operations.</param>
    /// <returns>The number of enumerations.</returns>
    private static int CountEnumerations(List<string> accesses)
    {
        var count = 0;
        foreach (var access in accesses)
        {
            if (access == EnumeratorAccess)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Captures the operation's original failure.</summary>
    /// <param name="operation">The operation.</param>
    /// <returns>The failure or null.</returns>
    private static Exception? Capture(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception failure)
        {
            return failure;
        }
    }

    /// <summary>Bounds fixture coordination without timing-based assertions.</summary>
    /// <param name="worker">The fixture thread.</param>
    private static void Join(Thread worker)
    {
        if (worker.Join(TimeSpan.FromSeconds(WorkerTimeoutSeconds)))
        {
            return;
        }

        throw new TimeoutException("Source access fixture thread did not complete.");
    }

    /// <summary>Records exact callback arguments and holds the same monitor around each access.</summary>
    /// <param name="gate">The monitor guarding source access.</param>
    private sealed class AccessPolicy(object gate)
    {
        /// <summary>Gets all calls since the last fixture phase.</summary>
        internal List<(IEnumerable Source, object Context, bool Write)> Calls { get; } = [];

        /// <summary>Gets every observed source reference.</summary>
        internal List<IEnumerable> AllSources { get; } = [];

        /// <summary>Gets every observed context reference.</summary>
        internal List<object> AllContexts { get; } = [];

        /// <summary>Gets or sets the default action repetition count.</summary>
        internal int Repetitions { get; set; } = 1;

        /// <summary>Gets or sets an optional write-specific repetition count.</summary>
        internal int? WriteRepetitions { get; set; }

        /// <summary>Gets or sets a callback failure thrown before access.</summary>
        internal Exception? Failure { get; set; }

        /// <summary>Gets or sets a callback failure thrown after completed access.</summary>
        internal Exception? FailureAfterAccess { get; set; }

        /// <summary>Runs the callback policy.</summary>
        /// <param name="source">The exact source.</param>
        /// <param name="context">The supplied context.</param>
        /// <param name="access">The access action.</param>
        /// <param name="write">Whether access modifies the source.</param>
        public void Invoke(IEnumerable source, object context, Action access, bool write)
        {
            Calls.Add((source, context, write));
            AllSources.Add(source);
            AllContexts.Add(context);
            if (Failure is { } failure)
            {
                throw failure;
            }

            lock (gate)
            {
                var repetitions = write ? WriteRepetitions ?? Repetitions : Repetitions;
                for (var index = 0; index < repetitions; index++)
                {
                    access();
                }
            }

            if (FailureAfterAccess is not { } completedFailure)
            {
                return;
            }

            throw completedFailure;
        }
    }

    /// <summary>Exposes only IEnumerable while using the checked source enumeration.</summary>
    /// <param name="storage">The checked source storage.</param>
    private sealed class EnumerableSource(GuardedList storage) : IEnumerable
    {
        /// <inheritdoc/>
        public IEnumerator GetEnumerator() => storage.GetEnumerator();
    }

    /// <summary>Composes notifications with the same checked nonobservable list implementation.</summary>
    private sealed class NotifyingList : IList, INotifyCollectionChanged
    {
        /// <summary>Stores the underlying checked list.</summary>
        private readonly GuardedList _storage;

        /// <summary>Initializes a new instance of the <see cref="NotifyingList"/> class.</summary>
        /// <param name="storage">The checked source storage.</param>
        private NotifyingList(GuardedList storage)
        {
            _storage = storage;
        }

        /// <inheritdoc/>
        public event NotifyCollectionChangedEventHandler? CollectionChanged;

        /// <inheritdoc/>
        public int Count => _storage.Count;

        /// <inheritdoc/>
        public bool IsFixedSize => false;

        /// <inheritdoc/>
        public bool IsReadOnly => false;

        /// <inheritdoc/>
        public bool IsSynchronized => false;

        /// <inheritdoc/>
        public object SyncRoot => _storage.SyncRoot;

        /// <inheritdoc/>
        public object? this[int index]
        {
            get => _storage[index];
            set => _storage[index] = value;
        }

        /// <inheritdoc/>
        public int Add(object? value) => _storage.Add(value);

        /// <inheritdoc/>
        public void Clear() => _storage.Clear();

        /// <inheritdoc/>
        public bool Contains(object? value) => _storage.Contains(value);

        /// <inheritdoc/>
        public int IndexOf(object? value) => _storage.IndexOf(value);

        /// <inheritdoc/>
        public void Insert(int index, object? value) => _storage.Insert(index, value);

        /// <inheritdoc/>
        public void Remove(object? value) => _storage.Remove(value);

        /// <inheritdoc/>
        public void RemoveAt(int index) => _storage.RemoveAt(index);

        /// <inheritdoc/>
        public void CopyTo(Array array, int index) => _storage.CopyTo(array, index);

        /// <inheritdoc/>
        public IEnumerator GetEnumerator() => _storage.GetEnumerator();

        /// <summary>Creates a list and connects its notification sink after construction.</summary>
        /// <param name="storage">The checked source storage.</param>
        /// <returns>The connected notifying list.</returns>
        internal static NotifyingList Create(GuardedList storage)
        {
            var source = new NotifyingList(storage);
            storage.Changed = source.Publish;
            return source;
        }

        /// <summary>Moves one source occurrence and publishes a positioned notification.</summary>
        /// <param name="oldIndex">The old source position.</param>
        /// <param name="newIndex">The new source position.</param>
        internal void Move(int oldIndex, int newIndex) => _storage.Move(oldIndex, newIndex);

        /// <summary>Raises a reset whose source enumeration must be synchronized by the view.</summary>
        internal void Reset() => Publish(new(NotifyCollectionChangedAction.Reset));

        /// <summary>Publishes an underlying storage change.</summary>
        /// <param name="args">The source change.</param>
        private void Publish(NotifyCollectionChangedEventArgs args) => CollectionChanged?.Invoke(this, args);
    }

    /// <summary>Checks enumeration, count, index, lookup and mutations against the actual registered monitor.</summary>
    /// <param name="gate">The monitor guarding source access.</param>
    /// <param name="items">The initial fixture values.</param>
    private sealed class GuardedList(object gate, params object[] items) : IList
    {
        /// <summary>Stores source values outside the view's projected storage.</summary>
        private readonly ArrayList _items = new(items);

        /// <inheritdoc/>
        public int Count
        {
            get
            {
                Check("count");
                return _items.Count;
            }
        }

        /// <inheritdoc/>
        public bool IsFixedSize => false;

        /// <inheritdoc/>
        public bool IsReadOnly => false;

        /// <inheritdoc/>
        public bool IsSynchronized => false;

        /// <inheritdoc/>
        public object SyncRoot => gate;

        /// <summary>Gets all source access kinds.</summary>
        internal List<string> Accesses { get; } = [];

        /// <summary>Gets whether every checked source access owned the monitor.</summary>
        internal bool AllAccessesHeldMonitor { get; private set; } = true;

        /// <summary>Gets or sets whether an unprotected access fails the fixture immediately.</summary>
        internal bool RequireMonitor { get; set; } = true;

        /// <summary>Gets or sets whether IList.Add deliberately returns an unusable index.</summary>
        internal bool ReturnInvalidAddIndex { get; set; }

        /// <summary>Gets or sets a source enumeration failure.</summary>
        internal Exception? EnumerationFailure { get; set; }

        /// <summary>Gets or sets a fallback source lookup failure.</summary>
        internal Exception? IndexOfFailure { get; set; }

        /// <summary>Gets or sets the composed notification sink.</summary>
        internal Action<NotifyCollectionChangedEventArgs>? Changed { get; set; }

        /// <summary>Gets a fixture-only summary without calling the public source API.</summary>
        internal string Values => string.Join(',', _items.ToArray());

        /// <inheritdoc/>
        public object? this[int index]
        {
            get
            {
                Check("index");
                return _items[index];
            }
            set
            {
                Check("set");
                var previous = _items[index];
                _items[index] = value;
                Changed?.Invoke(new(NotifyCollectionChangedAction.Replace, value, previous, index));
            }
        }

        /// <inheritdoc/>
        public int Add(object? value)
        {
            Check("add");
            var index = _items.Add(value);
            Changed?.Invoke(new(NotifyCollectionChangedAction.Add, value, index));
            return ReturnInvalidAddIndex ? -1 : index;
        }

        /// <inheritdoc/>
        public void Clear()
        {
            Check("clear");
            _items.Clear();
            Changed?.Invoke(new(NotifyCollectionChangedAction.Reset));
        }

        /// <inheritdoc/>
        public bool Contains(object? value)
        {
            Check("contains");
            return _items.Contains(value);
        }

        /// <inheritdoc/>
        public int IndexOf(object? value)
        {
            Check("indexof");
            if (IndexOfFailure is { } failure)
            {
                throw failure;
            }

            return _items.IndexOf(value);
        }

        /// <inheritdoc/>
        public void Insert(int index, object? value)
        {
            Check("insert");
            _items.Insert(index, value);
            Changed?.Invoke(new(NotifyCollectionChangedAction.Add, value, index));
        }

        /// <inheritdoc/>
        public void Remove(object? value)
        {
            Check(RemoveAccess);
            RemoveAt(_items.IndexOf(value));
        }

        /// <inheritdoc/>
        public void RemoveAt(int index)
        {
            Check(RemoveAccess);
            var item = _items[index];
            _items.RemoveAt(index);
            Changed?.Invoke(new(NotifyCollectionChangedAction.Remove, item, index));
        }

        /// <inheritdoc/>
        public void CopyTo(Array array, int index)
        {
            Check("copy");
            _items.CopyTo(array, index);
        }

        /// <inheritdoc/>
        public IEnumerator GetEnumerator()
        {
            Check(EnumeratorAccess);
            return new SourceEnumerator(this);
        }

        /// <summary>Moves one source occurrence without enumerating the source.</summary>
        /// <param name="oldIndex">The old source position.</param>
        /// <param name="newIndex">The new source position.</param>
        internal void Move(int oldIndex, int newIndex)
        {
            Check("moveitem");
            var item = _items[oldIndex];
            _items.RemoveAt(oldIndex);
            _items.Insert(newIndex, item);
            Changed?.Invoke(new(NotifyCollectionChangedAction.Move, item, newIndex, oldIndex));
        }

        /// <summary>Changes fixture storage without publishing so a refresh/reset must read it.</summary>
        /// <param name="item">The item to append.</param>
        internal void Append(object item) => _ = _items.Add(item);

        /// <summary>Verifies real monitor ownership for one live source operation.</summary>
        /// <param name="kind">The operation kind.</param>
        private void Check(string kind)
        {
            Accesses.Add(kind);
            var held = Monitor.IsEntered(gate);
            AllAccessesHeldMonitor &= held;
            if (!RequireMonitor || held)
            {
                return;
            }

            throw new InvalidOperationException($"Source {kind} did not own the registered monitor.");
        }

        /// <summary>Checks the entire enumeration lifetime including count, indexed reads and disposal.</summary>
        /// <param name="owner">The checked source being enumerated.</param>
        private sealed class SourceEnumerator(GuardedList owner) : IEnumerator, IDisposable
        {
            /// <summary>Stores the current source index.</summary>
            private int _index = -1;

            /// <inheritdoc/>
            public object Current => owner[_index]!;

            /// <inheritdoc/>
            public bool MoveNext()
            {
                owner.Check("move");
                if (owner.EnumerationFailure is { } failure)
                {
                    throw failure;
                }

                _index++;
                return _index < owner.Count;
            }

            /// <inheritdoc/>
            public void Reset() => _index = -1;

            /// <inheritdoc/>
            public void Dispose() => owner.Check("dispose");
        }
    }
}
