// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Core.Tests;

/// <summary>Verifies reactive property store tests.</summary>
public sealed class ReactivePropertyStoreTests
{
    /// <summary>The diagnostic name shared by independent test properties.</summary>
    private const string CountPropertyName = "Count";

    /// <summary>Verifies equal names remain distinct typed identities.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PropertyIdentitiesRemainIndependent()
    {
        const int secondDefault = 2;
        const int assignedValue = 3;
        var store = new ReactivePropertyStore();
        var first = new ReactiveProperty<int>(CountPropertyName, 1);
        var second = new ReactiveProperty<int>(CountPropertyName, secondDefault);
        var before = store.GetValue(first);
        store.SetValue(first, assignedValue);
        var firstValue = store.GetValue(first);
        var secondValue = store.GetValue(second);
        await Assert.That(before).IsEqualTo(1);
        await Assert.That(firstValue).IsEqualTo(assignedValue);
        await Assert.That(secondValue).IsEqualTo(secondDefault);
        await Assert.That(first.Name).IsEqualTo(CountPropertyName);
    }

    /// <summary>Verifies changes are delivered after committing state and equal writes do not notify.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChangesAreSynchronousAndSuppressEqualValues()
    {
        const int unrelatedValue = 5;
        const int changedValue = 2;
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>(CountPropertyName, 0);
        var other = new ReactiveProperty<int>("Other", 0);
        var observed = new List<ReactivePropertyChange<int>>();
        var committed = new List<int>();
        using var subscription = store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(change =>
        {
            observed.Add(change);
            committed.Add(store.GetValue(property));
        }));
        store.SetValue(other, unrelatedValue);
        store.SetValue(property, 0);
        var localDefault = store.HasLocalValue(property);
        store.ClearValue(property);
        store.SetValue(property, changedValue);
        store.SetValue(property, changedValue);
        store.ClearValue(property);
        store.ClearValue(property);
        var localAfterClear = store.HasLocalValue(property);
        await Assert.That(observed.Count).IsEqualTo(changedValue);
        await Assert.That(observed[0]).IsEqualTo(new(property, 0, changedValue));
        await Assert.That(observed[1]).IsEqualTo(new(property, changedValue, 0));
        await Assert.That(committed[0]).IsEqualTo(changedValue);
        await Assert.That(committed[1]).IsEqualTo(0);
        await Assert.That(localDefault).IsTrue();
        await Assert.That(localAfterClear).IsFalse();
    }

    /// <summary>Verifies null local values can be stored and cleared.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NullValuesAreLocalAssignments()
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<string?>("Text", "Default");
        store.SetValue(property, null);
        var value = store.GetValue(property);
        var hasLocal = store.HasLocalValue(property);
        store.ClearValue(property);
        var restored = store.GetValue(property);
        await Assert.That(value).IsNull();
        await Assert.That(hasLocal).IsTrue();
        await Assert.That(restored).IsEqualTo("Default");
    }

    /// <summary>Verifies rejected values leave state and observers unchanged.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InvalidValuesDoNotMutateState()
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>(CountPropertyName, 0, static value => value >= 0);
        var count = 0;
        using var subscription = store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(_ => count++));
        ArgumentException? error = null;
        try
        {
            store.SetValue(property, -1);
        }
        catch (ArgumentException exception)
        {
            error = exception;
        }

        var current = store.GetValue(property);
        var local = store.HasLocalValue(property);
        await Assert.That(error).IsNotNull();
        await Assert.That(current).IsEqualTo(0);
        await Assert.That(local).IsFalse();
        await Assert.That(count).IsEqualTo(0);
    }

    /// <summary>Verifies disposed subscriptions detach their change hook.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisposedSubscriptionStopsReceivingChanges()
    {
        const int valueAfterDisposal = 2;
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>(CountPropertyName, 0);
        var count = 0;
        var subscription = store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(_ => count++));
        store.SetValue(property, 1);
        subscription.Dispose();
        subscription.Dispose();
        store.SetValue(property, valueAfterDisposal);
        await Assert.That(count).IsEqualTo(1);
    }

    /// <summary>Verifies a subscription can detach on another thread without accessing store values.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SubscriptionDisposalAllowsForeignThreads()
    {
        var count = await Task.Factory.StartNew(
            () =>
        {
            var store = new ReactivePropertyStore();
            var property = new ReactiveProperty<int>(CountPropertyName, 0);
            var observed = 0;
            using var subscription = store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(_ => observed++));
            var disposalThread = new Thread(subscription.Dispose);
            disposalThread.Start();
            disposalThread.Join();
            store.SetValue(property, 1);
            return observed;
        },
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);
        await Assert.That(count).IsEqualTo(0);
    }

    /// <summary>Verifies observer failures propagate after committing the effective value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserverFailureDoesNotRollBackCommittedValue()
    {
        const int committedValue = 4;
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>(CountPropertyName, 0);
        using var subscription = store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(static _ => throw new InvalidOperationException("Observer failed")));
        InvalidOperationException? error = null;
        try
        {
            store.SetValue(property, committedValue);
        }
        catch (InvalidOperationException exception)
        {
            error = exception;
        }

        var value = store.GetValue(property);
        await Assert.That(error).IsNotNull();
        await Assert.That(value).IsEqualTo(committedValue);
    }

    /// <summary>Verifies reentrant callbacks read and modify committed state synchronously.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReentrantChangesRunSynchronously()
    {
        const int reentrantValue = 2;
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>(CountPropertyName, 0);
        var values = new List<int>();
        using var subscription = store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(change =>
        {
            values.Add(change.NewValue);
            if (change.NewValue != 1)
            {
                return;
            }

            store.SetValue(property, reentrantValue);
        }));
        store.SetValue(property, 1);
        var value = store.GetValue(property);
        await Assert.That(values.Count).IsEqualTo(reentrantValue);
        await Assert.That(values[0]).IsEqualTo(1);
        await Assert.That(values[1]).IsEqualTo(reentrantValue);
        await Assert.That(value).IsEqualTo(reentrantValue);
    }

    /// <summary>Verifies all store operations reject access from another thread.</summary>
    /// <param name = "operation">The operation invoked on the foreign thread.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    [Arguments(5)]
    public async Task ForeignThreadAccessIsRejected(int operation)
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>(CountPropertyName, 0);
        var observable = store.ObserveChanges(property);
        await Assert.That(async () => await Task.Factory.StartNew(
            static state =>
        {
            var (store, property, observable, operation) = ((ReactivePropertyStore Store, ReactiveProperty<int> Property, IObservable<ReactivePropertyChange<int>> Observable, int Operation))state!;
            const int clearOperation = 2;
            const int localValueOperation = 3;
            const int observeOperation = 4;
            const int subscribeOperation = 5;
            if (operation == 0)
            {
                _ = store.GetValue(property);
            }
            else if (operation == 1)
            {
                store.SetValue(property, 1);
            }
            else if (operation == clearOperation)
            {
                store.ClearValue(property);
            }
            else if (operation == localValueOperation)
            {
                _ = store.HasLocalValue(property);
            }
            else if (operation == observeOperation)
            {
                _ = store.ObserveChanges(property);
            }
            else if (operation == subscribeOperation)
            {
                using var subscription = observable.Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(static _ => { }));
            }
        },
            (store, property, observable, operation),
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default)).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies null property identities are rejected at public boundaries.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NullPropertyIdentitiesAreRejected()
    {
        var store = new ReactivePropertyStore();
        await Assert.That(() => store.GetValue<int>(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => store.HasLocalValue<int>(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => store.ObserveChanges<int>(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => store.SetValue(null!, 1)).Throws<ArgumentNullException>();
        await Assert.That(() => store.ClearValue<int>(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Forwards observable values to a test callback.</summary>
    /// <typeparam name = "T">The observed value type.</typeparam>
    private sealed class RecordingObserver<T> : IObserver<T>
    {
        /// <summary>The callback receiving observed values.</summary>
        private readonly Action<T> _onNext;

        /// <summary>Initializes a new instance of the <see cref="RecordingObserver{T}"/> class.</summary>
        /// <param name = "onNext">The callback receiving observed values.</param>
        public RecordingObserver(Action<T> onNext)
        {
            ArgumentNullException.ThrowIfNull(onNext);
            _onNext = onNext;
        }

        /// <summary>Forwards the next observed value.</summary>
        /// <param name = "value">The value supplied to the operation.</param>
        public void OnNext(T value) => _onNext(value);

        /// <summary>Propagates the observed error.</summary>
        /// <param name = "error">The error supplied to the operation.</param>
        public void OnError(Exception error) => throw error;

        /// <summary>Accepts completion without additional work.</summary>
        public void OnCompleted()
        {
        }
    }
}
