// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Core.Tests;

/// <summary>Verifies typed reactive property notification contracts.</summary>
public sealed class ReactivePropertyNotificationTests
{
    /// <summary>Names the independent counter properties used by notification tests.</summary>
    private const string CountPropertyName = "Count";

    /// <summary>Verifies equal names do not mix notifications across property types or identities.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EqualNamesAndDifferentTypesNotifyOnlyMatchingProperty()
    {
        var store = new ReactivePropertyStore();
        var count = new ReactiveProperty<int>("Value", 0);
        var text = new ReactiveProperty<string>("Value", "initial");
        var countChanges = new List<ReactivePropertyChange<int>>();
        var textChanges = new List<ReactivePropertyChange<string>>();
        using var countSubscription = store.ObserveChanges(count).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(countChanges.Add));
        using var textSubscription = store.ObserveChanges(text).Subscribe(new RecordingObserver<ReactivePropertyChange<string>>(textChanges.Add));

        store.SetValue(count, 1);
        store.SetValue(text, "updated");
        var observedCount = countChanges.ToArray();
        var observedText = textChanges.ToArray();

        await Assert.That(observedCount.Length).IsEqualTo(1);
        await Assert.That(observedCount[0]).IsEqualTo(new(count, 0, 1));
        await Assert.That(observedText.Length).IsEqualTo(1);
        await Assert.That(observedText[0]).IsEqualTo(new(text, "initial", "updated"));
    }

    /// <summary>Verifies value observers replay the initial value and receive subsequent changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ValuesReplayAndFollowEffectiveChanges()
    {
        const int expectedCount = 3;
        const int finalIndex = 2;
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>(CountPropertyName, 0);
        var values = new List<int>();
        using var subscription = store.ObserveValue(property).Subscribe(new RecordingObserver<int>(values.Add));
        store.SetValue(property, 1);
        store.ClearValue(property);
        var observed = values.ToArray();

        await Assert.That(observed.Length).IsEqualTo(expectedCount);
        await Assert.That(observed[0]).IsEqualTo(0);
        await Assert.That(observed[1]).IsEqualTo(1);
        await Assert.That(observed[finalIndex]).IsEqualTo(0);
    }

    /// <summary>Verifies a failed replay detaches its registered change subscription.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReplayFailureDetachesChangeObserver()
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>(CountPropertyName, 0);
        var calls = 0;
        InvalidOperationException? error = null;
        try
        {
            using var subscription = store.ObserveValue(property).Subscribe(new RecordingObserver<int>(_ =>
            {
                calls++;
                throw new InvalidOperationException("Replay failed");
            }));
        }
        catch (InvalidOperationException exception)
        {
            error = exception;
        }

        store.SetValue(property, 1);
        var committed = store.GetValue(property);
        var observedCalls = calls;
        await Assert.That(error).IsNotNull();
        await Assert.That(committed).IsEqualTo(1);
        await Assert.That(observedCalls).IsEqualTo(1);
    }

    /// <summary>Verifies subscribers are called in the order they subscribed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserversAreNotifiedInSubscriptionOrder()
    {
        const int secondObserver = 2;
        const int thirdObserver = 3;
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>(CountPropertyName, 0);
        var order = new List<int>();
        using var first = store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(_ => order.Add(1)));
        using var second = store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(_ => order.Add(secondObserver)));
        using var third = store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(_ => order.Add(thirdObserver)));

        store.SetValue(property, 1);
        var observedOrder = order.ToArray();

        await Assert.That(observedOrder.Length).IsEqualTo(thirdObserver);
        await Assert.That(observedOrder[0]).IsEqualTo(1);
        await Assert.That(observedOrder[1]).IsEqualTo(secondObserver);
        await Assert.That(observedOrder[secondObserver]).IsEqualTo(thirdObserver);
    }

    /// <summary>Verifies a subscriber added during a callback starts with the next change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserverAddedDuringCallbackStartsWithNextChange()
    {
        const int scale = 10;
        const int secondValue = 2;
        const int callbackCount = 3;
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>(CountPropertyName, 0);
        var values = new List<int>();
        IDisposable? addedSubscription = null;
        using var first = store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(_ =>
            addedSubscription ??= store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(change => values.Add(change.NewValue)))));
        using var second = store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(change => values.Add(change.NewValue * scale)));

        try
        {
            store.SetValue(property, 1);
            var afterFirstChange = values.ToArray();
            store.SetValue(property, secondValue);
            var afterSecondChange = values.ToArray();

            await Assert.That(afterFirstChange.Length).IsEqualTo(1);
            await Assert.That(afterFirstChange[0]).IsEqualTo(scale);
            await Assert.That(afterSecondChange.Length).IsEqualTo(callbackCount);
            await Assert.That(afterSecondChange[0]).IsEqualTo(scale);
            await Assert.That(afterSecondChange[1]).IsEqualTo(secondValue * scale);
            await Assert.That(afterSecondChange[secondValue]).IsEqualTo(secondValue);
        }
        finally
        {
            addedSubscription?.Dispose();
        }
    }

    /// <summary>Verifies reentrant disposal suppresses a later callback in the captured snapshot.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisposingAnotherObserverDuringCallbackSuppressesItsSnapshotCallback()
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>(CountPropertyName, 0);
        var callbacks = new List<string>();
        IDisposable? secondSubscription = null;
        using var first = store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(_ =>
        {
            callbacks.Add("first");
            secondSubscription?.Dispose();
        }));
        secondSubscription = store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(_ => callbacks.Add("second")));

        store.SetValue(property, 1);
        var observedCallbacks = callbacks.ToArray();
        secondSubscription.Dispose();

        await Assert.That(observedCallbacks.Length).IsEqualTo(1);
        await Assert.That(observedCallbacks[0]).IsEqualTo("first");
    }

    /// <summary>Verifies an observer failure leaves the value committed and stops later callbacks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThrowingObserverStopsLaterCallbacksAfterValueCommit()
    {
        const int committedValue = 4;
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>(CountPropertyName, 0);
        var laterCallbacks = 0;
        using var throwing = store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(static _ => throw new InvalidOperationException("Observer failed")));
        using var later = store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(_ => laterCallbacks++));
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
        var observedLaterCallbacks = laterCallbacks;
        await Assert.That(error).IsNotNull();
        await Assert.That(value).IsEqualTo(committedValue);
        await Assert.That(observedLaterCallbacks).IsEqualTo(0);
    }

    /// <summary>Verifies simultaneous foreign-thread disposal leaves the remaining observer active.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SimultaneousForeignDisposalsPreserveRemainingObserver()
    {
        const int participants = 3;
        const int timeoutSeconds = 5;
        var timeout = TimeSpan.FromSeconds(timeoutSeconds);
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>(CountPropertyName, 0);
        var firstCalls = 0;
        var secondCalls = 0;
        var remainingCalls = 0;
        using var first = store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(_ => firstCalls++));
        using var second = store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(_ => secondCalls++));
        using var remaining = store.ObserveChanges(property).Subscribe(new RecordingObserver<ReactivePropertyChange<int>>(_ => remainingCalls++));
        using var barrier = new Barrier(participants);
        var firstReleased = false;
        var secondReleased = false;
        var firstDisposal = new Thread(() =>
        {
            firstReleased = barrier.SignalAndWait(timeout);
            if (!firstReleased)
            {
                return;
            }

            first.Dispose();
        })
        { IsBackground = true };
        var secondDisposal = new Thread(() =>
        {
            secondReleased = barrier.SignalAndWait(timeout);
            if (!secondReleased)
            {
                return;
            }

            second.Dispose();
        })
        { IsBackground = true };

        firstDisposal.Start();
        secondDisposal.Start();
        var released = barrier.SignalAndWait(timeout);
        var firstJoined = firstDisposal.Join(timeout);
        var secondJoined = secondDisposal.Join(timeout);
        var completed = firstJoined && secondJoined;
        var synchronizedDisposals = completed && firstReleased && secondReleased;
        store.SetValue(property, 1);
        var observedCalls = (firstCalls, secondCalls, remainingCalls);

        await Assert.That(released).IsTrue();
        await Assert.That(completed).IsTrue();
        await Assert.That(synchronizedDisposals).IsTrue();
        await Assert.That(observedCalls).IsEqualTo((0, 0, 1));
    }

    /// <summary>Forwards observable values to a test callback.</summary>
    /// <typeparam name="T">The observed value type.</typeparam>
    private sealed class RecordingObserver<T> : IObserver<T>
    {
        /// <summary>The callback receiving observed values.</summary>
        private readonly Action<T> _onNext;

        /// <summary>Initializes a new instance of the <see cref="RecordingObserver{T}"/> class.</summary>
        /// <param name="onNext">The callback receiving observed values.</param>
        public RecordingObserver(Action<T> onNext)
        {
            ArgumentNullException.ThrowIfNull(onNext);
            _onNext = onNext;
        }

        /// <summary>Forwards the next observed value.</summary>
        /// <param name="value">The value supplied to the operation.</param>
        public void OnNext(T value) => _onNext(value);

        /// <summary>Propagates the observed error.</summary>
        /// <param name="error">The error supplied to the operation.</param>
        public void OnError(Exception error) => throw error;

        /// <summary>Accepts completion without additional work.</summary>
        public void OnCompleted()
        {
        }
    }
}
