// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Core.Tests;

/// <summary>Verifies exact-property typed notification composition independently of storage acceptance.</summary>
public sealed class ReactivePropertyStoreNotificationTransactionTests
{
    /// <summary>The shared diagnostic property name.</summary>
    private const string PropertyName = "Value";

    /// <summary>The second accepted value and expected pair count.</summary>
    private const int Second = 2;

    /// <summary>The third accepted value.</summary>
    private const int Third = 3;

    /// <summary>The final accepted value.</summary>
    private const int Final = 4;

    /// <summary>Nested lifetimes coalesce only the selected identity while other properties publish immediately.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedTransactionsCoalesceExactIdentityAndKeepOtherPropertiesSynchronous()
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>(PropertyName, 0);
        var other = new ReactiveProperty<int>(PropertyName, 0);
        var changes = new List<ReactivePropertyChange<int>>();
        var others = new List<int>();
        using var subscription = store.ObserveChanges(property).Subscribe(new Observer<ReactivePropertyChange<int>>(changes.Add));
        using var otherSubscription = store.ObserveValue(other).Subscribe(new Observer<int>(others.Add));
        using (store.BeginNotificationTransaction(property))
        {
            store.SetValue(property, 1);
            using (store.BeginNotificationTransaction(property))
            {
                store.SetValue(property, Second);
                store.SetValue(other, Third);
            }

            await Assert.That(changes.Count).IsEqualTo(0);
            await Assert.That(store.GetValue(property)).IsEqualTo(Second);
            await Assert.That(others[^1]).IsEqualTo(Third);
            store.ClearValue(property);
            store.SetValue(property, Final);
        }

        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0]).IsEqualTo(new(property, 0, Final));
    }

    /// <summary>Disposal removes its transaction before a callback opens and completes another operation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeliveryReentryUsesIndependentTransaction()
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>(PropertyName, 0);
        var changes = new List<ReactivePropertyChange<int>>();
        using var subscription = store.ObserveChanges(property).Subscribe(new Observer<ReactivePropertyChange<int>>(change =>
        {
            changes.Add(change);
            if (change.NewValue != 1)
            {
                return;
            }

            using var nested = store.BeginNotificationTransaction(property);
            store.SetValue(property, Second);
            store.SetValue(property, Third);
        }));
        using (store.BeginNotificationTransaction(property))
        {
            store.SetValue(property, 1);
        }

        await Assert.That(changes.Count).IsEqualTo(Second);
        await Assert.That(changes[0]).IsEqualTo(new(property, 0, 1));
        await Assert.That(changes[1]).IsEqualTo(new(property, 1, Third));
    }

    /// <summary>Disposed subscriptions receive no queued notification and net unchanged edits do not publish.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisposedSubscribersAndNetUnchangedTransactionsDoNotPublish()
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>(PropertyName, 0);
        var changes = new List<int>();
        var subscription = store.ObserveValue(property).Subscribe(new Observer<int>(changes.Add));
        using (store.BeginNotificationTransaction(property))
        {
            store.SetValue(property, 1);
            store.ClearValue(property);
        }

        using (store.BeginNotificationTransaction(property))
        {
            store.SetValue(property, Second);
            subscription.Dispose();
        }

        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(store.GetValue(property)).IsEqualTo(Second);
    }

    /// <summary>Only explicitly requested physical publications deliver equal typed values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MaterializedEqualValuesPublishOnlyWhenRequested()
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>(PropertyName, 0);
        var changes = new List<ReactivePropertyChange<int>>();
        using var subscription = store.ObserveChanges(property).Subscribe(new Observer<ReactivePropertyChange<int>>(changes.Add));

        store.MaterializeValue(property, 0);
        store.PublishMaterializedChange(property, 0, 0);
        store.SetValue(property, 0);
        await Assert.That(changes.Count).IsEqualTo(0);

        store.PublishMaterializedChange(property, 0, 0, publishEqualValues: true);
        store.PublishMaterializedChange(property, 0, 0, publishEqualValues: true);
        await Assert.That(changes.Count).IsEqualTo(Second);
        await Assert.That(changes[0]).IsEqualTo(new(property, 0, 0));
        await Assert.That(changes[1]).IsEqualTo(new(property, 0, 0));
        await Assert.That(store.GetValue(property)).IsEqualTo(0);
    }

    /// <summary>A nested physical publication survives net-equal transaction coalescing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EqualPhysicalPublicationSurvivesNestedTransaction()
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>(PropertyName, 0);
        var changes = new List<ReactivePropertyChange<int>>();
        using var subscription = store.ObserveChanges(property).Subscribe(new Observer<ReactivePropertyChange<int>>(changes.Add));

        using (store.BeginNotificationTransaction(property))
        {
            store.SetValue(property, 1);
            using (store.BeginNotificationTransaction(property))
            {
                store.PublishMaterializedChange(property, 1, 1, publishEqualValues: true);
            }

            store.SetValue(property, 0);
            await Assert.That(changes.Count).IsEqualTo(0);
        }

        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0]).IsEqualTo(new(property, 0, 0));
        using (store.BeginNotificationTransaction(property))
        {
            store.SetValue(property, 1);
            store.SetValue(property, 0);
        }

        await Assert.That(changes.Count).IsEqualTo(1);
    }

    /// <summary>A forced transaction is released before callback reentry and does not force later transactions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EqualPhysicalTransactionReentryHasIndependentLifetime()
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>(PropertyName, 0);
        var changes = new List<ReactivePropertyChange<int>>();
        using var subscription = store.ObserveChanges(property).Subscribe(new Observer<ReactivePropertyChange<int>>(change =>
        {
            changes.Add(change);
            if (changes.Count != 1)
            {
                return;
            }

            using (store.BeginNotificationTransaction(property))
            {
                store.SetValue(property, 1);
                store.SetValue(property, 0);
            }

            using (store.BeginNotificationTransaction(property))
            {
                store.SetValue(property, Second);
            }
        }));

        using (store.BeginNotificationTransaction(property))
        {
            store.PublishMaterializedChange(property, 0, 0, publishEqualValues: true);
        }

        await Assert.That(changes.Count).IsEqualTo(Second);
        await Assert.That(changes[0]).IsEqualTo(new(property, 0, 0));
        await Assert.That(changes[1]).IsEqualTo(new(property, 0, Second));
        await Assert.That(store.GetValue(property)).IsEqualTo(Second);
    }

    /// <summary>A throwing flush leaves storage committed and releases the transaction for later edits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingObserverReleasesTransactionAfterAcceptedStorage()
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>(PropertyName, 0);
        using var throwing = store.ObserveChanges(property).Subscribe(new Observer<ReactivePropertyChange<int>>(static _ => throw new InvalidOperationException("observer")));
        var transaction = store.BeginNotificationTransaction(property);
        store.SetValue(property, 1);
        await Assert.That(transaction.Dispose).Throws<InvalidOperationException>();
        await Assert.That(store.GetValue(property)).IsEqualTo(1);
        throwing.Dispose();
        var changes = new List<int>();
        using var subscription = store.ObserveChanges(property).Subscribe(new Observer<ReactivePropertyChange<int>>(change => changes.Add(change.NewValue)));
        store.SetValue(property, Second);
        transaction.Dispose();
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0]).IsEqualTo(Second);
    }

    /// <summary>Acquisition invokes no validation or equality, and accepted writes keep their existing comparison cadence.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AcquisitionDoesNotReadValidateOrCompareValues()
    {
        var store = new ReactivePropertyStore();
        var original = new ComparedValue();
        var validations = 0;
        var property = new ReactiveProperty<ComparedValue>(PropertyName, original, _ =>
        {
            validations++;
            return true;
        });
        var baseline = validations;
        var transaction = store.BeginNotificationTransaction(property);
        await Assert.That(original.Comparisons).IsEqualTo(0);
        await Assert.That(validations).IsEqualTo(baseline);
        var replacement = new ComparedValue();
        store.SetValue(property, replacement);
        await Assert.That(original.Comparisons).IsEqualTo(1);
        transaction.Dispose();
        await Assert.That(original.Comparisons).IsEqualTo(Second);
        await Assert.That(validations).IsEqualTo(baseline + 1);
    }

    /// <summary>Empty lifetimes do not project, compare, validate or deliver any value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyTransactionDoesNotInvokeValueCallbacks()
    {
        var store = new ReactivePropertyStore();
        var original = new ComparedValue();
        var property = new ReactiveProperty<ComparedValue>(PropertyName, original);
        var changes = new List<ComparedValue>();
        using var subscription = store.ObserveChanges(property).Subscribe(new Observer<ReactivePropertyChange<ComparedValue>>(change => changes.Add(change.NewValue)));
        store.BeginNotificationTransaction(property).Dispose();
        await Assert.That(original.Comparisons).IsEqualTo(0);
        await Assert.That(changes.Count).IsEqualTo(0);
    }

    /// <summary>A comparison-triggered accepted write remains the final coalesced transition.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EqualityReentryRetainsActualAcceptedWriteOrder()
    {
        var store = new ReactivePropertyStore();
        var original = new ComparedValue();
        var first = new ComparedValue();
        var final = new ComparedValue();
        var property = new ReactiveProperty<ComparedValue>(PropertyName, original);
        var changes = new List<ReactivePropertyChange<ComparedValue>>();
        using var subscription = store.ObserveChanges(property).Subscribe(new Observer<ReactivePropertyChange<ComparedValue>>(changes.Add));
        original.Comparing = () => store.SetValue(property, final);
        using (store.BeginNotificationTransaction(property))
        {
            store.SetValue(property, first);
        }

        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(changes[0].OldValue, original)).IsTrue();
        await Assert.That(ReferenceEquals(changes[0].NewValue, final)).IsTrue();
        await Assert.That(ReferenceEquals(store.GetValue(property), final)).IsTrue();
    }

    /// <summary>A comparison failure cannot discard accepted storage or poison later transactions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingEqualityRetainsAcceptedTransitionAndReleasesLifetime()
    {
        var store = new ReactivePropertyStore();
        var original = new ComparedValue();
        var replacement = new ComparedValue();
        var property = new ReactiveProperty<ComparedValue>(PropertyName, original);
        var changes = new List<ComparedValue>();
        using var subscription = store.ObserveChanges(property).Subscribe(new Observer<ReactivePropertyChange<ComparedValue>>(change => changes.Add(change.NewValue)));
        original.Comparing = static () => throw new InvalidOperationException("comparison");
        var transaction = store.BeginNotificationTransaction(property);
        await Assert.That(() => store.SetValue(property, replacement)).Throws<InvalidOperationException>();
        transaction.Dispose();
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(changes[0], replacement)).IsTrue();
        await Assert.That(ReferenceEquals(store.GetValue(property), replacement)).IsTrue();
        using (store.BeginNotificationTransaction(property))
        {
            store.SetValue(property, original);
        }

        await Assert.That(changes.Count).IsEqualTo(Second);
    }

    /// <summary>Known deferred prior projections affect only typed notification history, not actual acceptance records.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProjectedPreviousValueDoesNotInstallAnEffectiveCacheEntry()
    {
        object? acceptedPrevious = null;
        var store = new ReactivePropertyStore((_, previous, _) => acceptedPrevious = previous);
        var property = new ReactiveProperty<int>(PropertyName, 0);
        var changes = new List<ReactivePropertyChange<int>>();
        using var subscription = store.ObserveChanges(property).Subscribe(new Observer<ReactivePropertyChange<int>>(changes.Add));
        using (store.BeginNotificationTransaction(property))
        {
            var committed = false;
            store.SetValue(property, 0, Second, ref committed);
            await Assert.That(committed).IsTrue();
        }

        await Assert.That(acceptedPrevious).IsEqualTo(0);
        await Assert.That(store.GetValue(property)).IsEqualTo(0);
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0]).IsEqualTo(new(property, Second, 0));
    }

    /// <summary>A failed off-thread release leaves the owning thread able to complete notification delivery.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrongThreadDisposalDoesNotConsumePendingLifetime()
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>(PropertyName, 0);
        var changes = new List<int>();
        using var subscription = store.ObserveChanges(property).Subscribe(new Observer<ReactivePropertyChange<int>>(change => changes.Add(change.NewValue)));
        var transaction = store.BeginNotificationTransaction(property);
        store.SetValue(property, 1);
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                transaction.Dispose();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        thread.Join();
        transaction.Dispose();
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0]).IsEqualTo(1);
    }

    /// <summary>Counts comparisons without changing reference identity semantics.</summary>
    private sealed class ComparedValue : IEquatable<ComparedValue>
    {
        /// <summary>Gets the number of equality callbacks.</summary>
        internal int Comparisons { get; private set; }

        /// <summary>Gets or sets the one-shot callback invoked by the next comparison.</summary>
        internal Action? Comparing { get; set; }

        /// <inheritdoc/>
        public bool Equals(ComparedValue? other)
        {
            Comparisons++;
            var comparing = Comparing;
            Comparing = null;
            comparing?.Invoke();
            return ReferenceEquals(this, other);
        }

        /// <inheritdoc/>
        public override bool Equals(object? obj) => Equals(obj as ComparedValue);

        /// <inheritdoc/>
        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
    }

    /// <summary>Forwards typed observer notifications.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="receive">The notification callback.</param>
    private sealed class Observer<T>(Action<T> receive) : IObserver<T>
    {
        /// <inheritdoc/>
        public void OnNext(T value) => receive(value);

        /// <inheritdoc/>
        public void OnError(Exception error) => throw error;

        /// <inheritdoc/>
        public void OnCompleted()
        {
        }
    }
}
