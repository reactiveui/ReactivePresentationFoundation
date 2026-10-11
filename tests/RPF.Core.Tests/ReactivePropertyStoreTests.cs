namespace RPF.Core.Tests;

/// <summary>Verifies portable property identity, local values, and synchronous hooks.</summary>
public sealed class ReactivePropertyStoreTests
{
    /// <summary>Verifies equal names remain distinct typed identities.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PropertyIdentitiesRemainIndependent()
    {
        var store = new ReactivePropertyStore();
        var first = new ReactiveProperty<int>("Count", 1);
        var second = new ReactiveProperty<int>("Count", 2);
        var before = store.GetValue(first);
        store.SetValue(first, 3);
        var firstValue = store.GetValue(first);
        var secondValue = store.GetValue(second);
        await Assert.That(before).IsEqualTo(1);
        await Assert.That(firstValue).IsEqualTo(3);
        await Assert.That(secondValue).IsEqualTo(2);
        await Assert.That(first.Name).IsEqualTo("Count");
    }

    /// <summary>Verifies changes are delivered after committing state and equal writes do not notify.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChangesAreSynchronousAndSuppressEqualValues()
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>("Count", 0);
        var other = new ReactiveProperty<int>("Other", 0);
        var observed = new List<ReactivePropertyChange<int>>();
        var committed = new List<int>();
        using var subscription = store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(change =>
        {
            observed.Add(change);
            committed.Add(store.GetValue(property));
        }));
        store.SetValue(other, 5);
        store.SetValue(property, 0);
        var localDefault = store.HasLocalValue(property);
        store.ClearValue(property);
        store.SetValue(property, 2);
        store.SetValue(property, 2);
        store.ClearValue(property);
        store.ClearValue(property);
        var localAfterClear = store.HasLocalValue(property);
        await Assert.That(observed.Count).IsEqualTo(2);
        await Assert.That(observed[0]).IsEqualTo(new ReactivePropertyChange<int>(property, 0, 2));
        await Assert.That(observed[1]).IsEqualTo(new ReactivePropertyChange<int>(property, 2, 0));
        await Assert.That(committed[0]).IsEqualTo(2);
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
        var property = new ReactiveProperty<int>("Count", 0, static value => value >= 0);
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
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>("Count", 0);
        var count = 0;
        var subscription = store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(_ => count++));
        store.SetValue(property, 1);
        subscription.Dispose();
        subscription.Dispose();
        store.SetValue(property, 2);
        await Assert.That(count).IsEqualTo(1);
    }

    /// <summary>Verifies a subscription can detach on another thread without accessing store values.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SubscriptionDisposalAllowsForeignThreads()
    {
        var count = await Task.Factory.StartNew(() =>
        {
            var store = new ReactivePropertyStore();
            var property = new ReactiveProperty<int>("Count", 0);
            var observed = 0;
            using var subscription = store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(_ => observed++));
            var disposalThread = new Thread(subscription.Dispose);
            disposalThread.Start();
            disposalThread.Join();
            store.SetValue(property, 1);
            return observed;
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        await Assert.That(count).IsEqualTo(0);
    }

    /// <summary>Verifies observer failures propagate after committing the effective value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserverFailureDoesNotRollBackCommittedValue()
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>("Count", 0);
        using var subscription = store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(static _ => throw new InvalidOperationException("Observer failed")));
        InvalidOperationException? error = null;
        try
        {
            store.SetValue(property, 4);
        }
        catch (InvalidOperationException exception)
        {
            error = exception;
        }

        var value = store.GetValue(property);
        await Assert.That(error).IsNotNull();
        await Assert.That(value).IsEqualTo(4);
    }

    /// <summary>Verifies reentrant callbacks read and modify committed state synchronously.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReentrantChangesRunSynchronously()
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>("Count", 0);
        var values = new List<int>();
        using var subscription = store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(change =>
        {
            values.Add(change.NewValue);
            if (change.NewValue == 1)
            {
                store.SetValue(property, 2);
            }
        }));
        store.SetValue(property, 1);
        var value = store.GetValue(property);
        await Assert.That(values.Count).IsEqualTo(2);
        await Assert.That(values[0]).IsEqualTo(1);
        await Assert.That(values[1]).IsEqualTo(2);
        await Assert.That(value).IsEqualTo(2);
    }

    /// <summary>Verifies all store operations reject access from another thread.</summary>
    /// <param name="operation">The operation invoked on the foreign thread.</param>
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
        var property = new ReactiveProperty<int>("Count", 0);
        var observable = store.ObserveChanges(property);
        await Assert.That(async () => await Task.Factory.StartNew(() =>
        {
            switch (operation)
            {
                case 0: store.GetValue(property); break;
                case 1: store.SetValue(property, 1); break;
                case 2: store.ClearValue(property); break;
                case 3: store.HasLocalValue(property); break;
                case 4: store.ObserveChanges(property); break;
                case 5:
                    using (observable.Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(static _ => { })))
                    {
                    }

                    break;
            }
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default)).Throws<InvalidOperationException>();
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
        await Assert.That(() => store.SetValue<int>(null!, 1)).Throws<ArgumentNullException>();
        await Assert.That(() => store.ClearValue<int>(null!)).Throws<ArgumentNullException>();
    }

    private sealed class RecordingObserver<T>(Action<T> onNext) : IObserver<T>
    {
        public void OnNext(T value) => onNext(value);

        public void OnError(Exception error) => throw error;

        public void OnCompleted() { }
    }
}
