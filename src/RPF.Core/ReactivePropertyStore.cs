// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Core;

/// <summary>Stores local property values and synchronous change hooks on its creating thread.</summary>
/// <remarks>This composition primitive does not implement WPF dependency-property precedence, inheritance, binding, or metadata.</remarks>
public sealed partial class ReactivePropertyStore
{
    /// <summary>Stores the owner thread.</summary>
    private readonly Thread _ownerThread = Thread.CurrentThread;

    /// <summary>Certifies each accepted storage write before post-storage application equality or observer delivery.</summary>
    private readonly Action<object, object?, object?>? _acceptedStorage;

    /// <summary>Stores the values.</summary>
    private Dictionary<object, object?>? _values;

    /// <summary>Stores immutable snapshots of change subscribers.</summary>
    private IChangeSubscriber[] _subscribers = [];

    /// <summary>Initializes a new instance of the <see cref="ReactivePropertyStore"/> class.</summary>
    public ReactivePropertyStore()
        : this(null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ReactivePropertyStore"/> class with a trusted owner callback.</summary>
    /// <param name="acceptedStorage">Receives the exact storage key and the values immediately before and after acceptance.</param>
    /// <remarks>The callback must not throw, reenter, or invoke application code. It reports writes, including equal assignments, not effective-value changes.</remarks>
    internal ReactivePropertyStore(Action<object, object?, object?>? acceptedStorage) => _acceptedStorage = acceptedStorage;

    /// <summary>Dispatches changes while preserving their value type.</summary>
    private interface IChangeSubscriber
    {
        /// <summary>Notifies the subscriber when its property changes.</summary>
        /// <typeparam name = "TValue">The changed property's value type.</typeparam>
        /// <param name = "property">The changed property identity.</param>
        /// <param name = "previous">The previous effective value.</param>
        /// <param name = "current">The current effective value.</param>
        void Notify<TValue>(ReactiveProperty<TValue> property, TValue previous, TValue current);

        /// <summary>Clears observer references without invoking user callbacks.</summary>
        void Detach();

        /// <summary>Checks exact subscribed property identity.</summary>
        /// <param name="candidate">The candidate identity.</param>
        /// <returns>Whether this subscription matches.</returns>
        bool Matches(object candidate);
    }

    /// <summary>Gets whether the caller is on the creating thread.</summary>
    /// <returns>The operation result.</returns>
    public bool CheckAccess() => ReferenceEquals(_ownerThread, Thread.CurrentThread);

    /// <summary>Rejects access from another thread.</summary>
    public void VerifyAccess()
    {
        if (CheckAccess())
        {
            return;
        }

        throw new InvalidOperationException("Reactive property access requires the creating thread.");
    }

    /// <summary>Gets the local value or the property's default.</summary>
    /// <typeparam name = "T">The property's value type.</typeparam>
    /// <param name = "property">The property identity.</param>
    /// <returns>The current effective value.</returns>
    public T GetValue<T>(ReactiveProperty<T> property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        return _values is { } values && values.TryGetValue(property, out var value) ? (T)value! : property.DefaultValue;
    }

    /// <summary>Reports whether a local assignment exists, including an assignment equal to the default.</summary>
    /// <typeparam name = "T">The property's value type.</typeparam>
    /// <param name = "property">The property identity.</param>
    /// <returns>Whether a local value is stored.</returns>
    public bool HasLocalValue<T>(ReactiveProperty<T> property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        return _values?.ContainsKey(property) == true;
    }

    /// <summary>Validates and commits a local value, then synchronously notifies effective-value changes.</summary>
    /// <typeparam name = "T">The property's value type.</typeparam>
    /// <param name = "property">The property identity.</param>
    /// <param name = "value">The new local value.</param>
    /// <remarks>Observer exceptions propagate after the value has committed. Equal values do not notify.</remarks>
    public void SetValue<T>(ReactiveProperty<T> property, T value)
    {
        var committed = false;
        SetValue(property, value, ref committed);
    }

    /// <summary>Removes a local value and synchronously notifies when the default changes the effective value.</summary>
    /// <typeparam name = "T">The property's value type.</typeparam>
    /// <param name = "property">The property identity.</param>
    public void ClearValue<T>(ReactiveProperty<T> property)
    {
        var previous = GetValue(property);
        if (_values?.Remove(property) != true)
        {
            return;
        }

        _acceptedStorage?.Invoke(property, previous, property.DefaultValue);
        Notify(property, previous, property.DefaultValue);
    }

    /// <summary>Observes future changes on the owner thread without replaying the current value.</summary>
    /// <typeparam name = "T">The property's value type.</typeparam>
    /// <param name = "property">The property identity.</param>
    /// <returns>A Primitives observable; dispose subscriptions to detach the hook.</returns>
    /// <remarks>Creating and subscribing require the owner thread. Subscription disposal may occur on any thread.</remarks>
    public IObservable<ReactivePropertyChange<T>> ObserveChanges<T>(ReactiveProperty<T> property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        return new AnonymousSignal<ReactivePropertyChange<T>>(observer =>
        {
            VerifyAccess();
            var subscriber = new ChangeSubscriber<T>(property, observer);
            AddSubscriber(subscriber);
            return new ActionDisposable(() =>
            {
                subscriber.Detach();
                RemoveSubscriber(subscriber);
            });
        });
    }

    /// <summary>Observes the current value followed by effective-value changes.</summary>
    /// <typeparam name = "T">The T value type.</typeparam>
    /// <param name = "property">The property value.</param>
    /// <returns>The operation result.</returns>
    public IObservable<T> ObserveValue<T>(ReactiveProperty<T> property)
        => ObserveValue(property, null);

    /// <summary>Observes changes and replays the current value using its effective-value reader.</summary>
    /// <typeparam name="T">The property value type.</typeparam>
    /// <param name="property">The property whose changes are observed.</param>
    /// <param name="readCurrentValue">The reader for the initial replay.</param>
    /// <returns>The observable value stream.</returns>
    internal IObservable<T> ObserveValue<T>(ReactiveProperty<T> property, Func<T>? readCurrentValue)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        return new AnonymousSignal<T>(observer =>
        {
            VerifyAccess();
            var subscription = ObserveChanges(property).Subscribe(new ValueObserver<T>(observer));
            try
            {
                observer.OnNext(readCurrentValue is null ? GetValue(property) : readCurrentValue());
            }
            catch
            {
                subscription.Dispose();
                throw;
            }

            return subscription;
        });
    }

    /// <summary>Certifies the actual storage write before equality and observer callbacks can fail or reenter.</summary>
    /// <typeparam name="T">The property's value type.</typeparam>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The new local value.</param>
    /// <param name="committed">Whether this invocation wrote its local value, independently of later replacement.</param>
    internal void SetValue<T>(ReactiveProperty<T> property, T value, ref bool committed)
    {
        committed = false;
        var previous = GetValue(property);
        SetValue(property, value, previous, ref committed);
    }

    /// <summary>Commits storage while retaining a genuinely projected prior value for typed observer delivery.</summary>
    /// <typeparam name="T">The property's value type.</typeparam>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The accepted new value.</param>
    /// <param name="previous">The prior typed projection, without installing it into effective storage.</param>
    /// <param name="committed">Whether the actual storage write occurred.</param>
    /// <param name="compare">Optional owner comparison after storage; null results require a separate typed comparison.</param>
    internal void SetValue<T>(ReactiveProperty<T> property, T value, T previous, ref bool committed, Func<bool?>? compare = null) =>
        SetValue(property, value, previous, ref committed, ref compare, static (ref Func<bool?>? comparison) => comparison?.Invoke());

    /// <summary>Commits storage and compares the accepted owner pair through a caller-owned state, without allocating a closure.</summary>
    /// <typeparam name="T">The property's value type.</typeparam>
    /// <typeparam name="TState">The caller state passed to the comparison.</typeparam>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The accepted new value.</param>
    /// <param name="previous">The prior typed projection, without installing it into effective storage.</param>
    /// <param name="committed">Whether the actual storage write occurred.</param>
    /// <param name="state">The state the comparison reads and updates.</param>
    /// <param name="compare">The owner comparison after storage; null results require a separate typed comparison.</param>
    internal void SetValue<T, TState>(ReactiveProperty<T> property, T value, T previous, ref bool committed, ref TState state, OwnerComparison<TState> compare)
    {
        committed = false;
        VerifyAccess();
        property.Validate(value);

        // Validation may have reentered this store. Preserve public notification history while certifying the actual replaced value.
        var acceptedPrevious = _acceptedStorage is null ? previous : GetValue(property);
        (_values ??= [])[property] = value;
        committed = true;
        _acceptedStorage?.Invoke(property, acceptedPrevious, value);
        Notify(property, previous, value, ref state, compare);
    }

    /// <summary>Caches an already accepted deferred value without publishing a new change.</summary>
    /// <typeparam name="T">The property's value type.</typeparam>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The materialized value.</param>
    /// <remarks>The owner is responsible for deferred request authority. This write invokes the trusted acceptance hook, but no equality or observer callbacks.</remarks>
    internal void MaterializeValue<T>(ReactiveProperty<T> property, T value)
    {
        _ = GetValue(property);
        property.Validate(value);
        var previous = GetValue(property);
        (_values ??= [])[property] = value;
        _acceptedStorage?.Invoke(property, previous, value);
    }

    /// <summary>Checks exact subscription identity without reading any value.</summary>
    /// <typeparam name="T">The property type.</typeparam>
    /// <param name="property">The property identity.</param>
    /// <returns>Whether a matching subscriber exists.</returns>
    internal bool HasObservers<T>(ReactiveProperty<T> property)
    {
        foreach (var subscriber in Volatile.Read(ref _subscribers))
        {
            if (subscriber.Matches(property))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Publishes an already materialized typed transition.</summary>
    /// <typeparam name="T">The property type.</typeparam>
    /// <param name="property">The property identity.</param>
    /// <param name="previous">The previous typed value.</param>
    /// <param name="current">The current typed value.</param>
    /// <param name="publishEqualValues">Whether an accepted physical change must notify even when its typed values are equal.</param>
    internal void PublishMaterializedChange<T>(ReactiveProperty<T> property, T previous, T current, bool publishEqualValues = false)
    {
        VerifyAccess();
        Notify(property, previous, current, publishEqualValues: publishEqualValues);
    }

    /// <summary>Releases all observers when the owning dependency object becomes immutable.</summary>
    /// <remarks>Does not complete observers or invoke caller-owned disposal callbacks.</remarks>
    internal void ReleaseSubscriptions()
    {
        VerifyAccess();
        foreach (var subscriber in Interlocked.Exchange(ref _subscribers, []))
        {
            subscriber.Detach();
        }
    }

    /// <summary>Appends a subscriber without losing concurrent removals.</summary>
    /// <param name = "subscriber">The subscriber to append.</param>
    private void AddSubscriber(IChangeSubscriber subscriber)
    {
        IChangeSubscriber[] snapshot;
        IChangeSubscriber[] updated;
        do
        {
            snapshot = Volatile.Read(ref _subscribers);
            updated = new IChangeSubscriber[snapshot.Length + 1];
            Array.Copy(snapshot, updated, snapshot.Length);
            updated[snapshot.Length] = subscriber;
        }
        while (!ReferenceEquals(Interlocked.CompareExchange(ref _subscribers, updated, snapshot), snapshot));
    }

    /// <summary>Removes a subscriber without losing concurrent subscription changes.</summary>
    /// <param name = "subscriber">The subscriber to remove.</param>
    private void RemoveSubscriber(IChangeSubscriber subscriber)
    {
        IChangeSubscriber[] snapshot;
        IChangeSubscriber[] updated;
        do
        {
            snapshot = Volatile.Read(ref _subscribers);
            var index = Array.IndexOf(snapshot, subscriber);
            if (index < 0)
            {
                return;
            }

            updated = snapshot.Length == 1 ? [] : new IChangeSubscriber[snapshot.Length - 1];
            Array.Copy(snapshot, 0, updated, 0, index);
            Array.Copy(snapshot, index + 1, updated, index, snapshot.Length - index - 1);
        }
        while (!ReferenceEquals(Interlocked.CompareExchange(ref _subscribers, updated, snapshot), snapshot));
    }

    /// <summary>Notifies a captured subscriber snapshot of an effective-value change.</summary>
    /// <typeparam name = "T">The T value type.</typeparam>
    /// <param name = "property">The property value.</param>
    /// <param name = "previous">The previous value.</param>
    /// <param name = "current">The current value.</param>
    /// <param name="compare">An optional comparison for the accepted owner pair.</param>
    /// <param name="publishEqualValues">Whether this explicit publication includes equal typed values.</param>
    private void Notify<T>(ReactiveProperty<T> property, T previous, T current, Func<bool?>? compare = null, bool publishEqualValues = false) =>
        Notify(property, previous, current, ref compare, static (ref Func<bool?>? comparison) => comparison?.Invoke(), publishEqualValues);

    /// <summary>Notifies a captured subscriber snapshot of an effective-value change, comparing the owner pair through a caller state.</summary>
    /// <typeparam name="T">The property type.</typeparam>
    /// <typeparam name="TState">The caller state passed to the comparison.</typeparam>
    /// <param name="property">The property value.</param>
    /// <param name="previous">The previous value.</param>
    /// <param name="current">The current value.</param>
    /// <param name="state">The state the comparison reads and updates.</param>
    /// <param name="compare">The comparison for the accepted owner pair.</param>
    /// <param name="publishEqualValues">Whether this explicit publication includes equal typed values.</param>
    private void Notify<T, TState>(ReactiveProperty<T> property, T previous, T current, ref TState state, OwnerComparison<TState> compare, bool publishEqualValues = false)
    {
        var transaction = _notificationTransactions?.GetValueOrDefault(property) as NotificationTransaction<T>;
        transaction?.Record(previous, current, publishEqualValues);
        if (!publishEqualValues && (compare(ref state) ?? property.Comparer.Equals(previous, current)))
        {
            return;
        }

        if (transaction is not null)
        {
            return;
        }

        foreach (var subscriber in Volatile.Read(ref _subscribers))
        {
            subscriber.Notify(property, previous, current);
        }
    }

    /// <summary>Synchronizes typed observer callbacks with subscription disposal.</summary>
    /// <typeparam name = "T">The observed property's value type.</typeparam>
    /// <param name = "property">The observed property identity.</param>
    /// <param name = "observer">The change observer.</param>
    private sealed class ChangeSubscriber<T>(ReactiveProperty<T> property, IObserver<ReactivePropertyChange<T>> observer) : IChangeSubscriber
    {
        /// <summary>Serializes callbacks and detachment.</summary>
        private readonly ReactiveChangeLock _gate = new();

        /// <summary>Stores the observed property until detachment.</summary>
        private ReactiveProperty<T>? _property = property;

        /// <summary>Stores the observer until detachment.</summary>
        private IObserver<ReactivePropertyChange<T>>? _observer = observer;

        /// <summary>Releases observer references after any in-flight callback finishes.</summary>
        public void Detach()
        {
            lock (_gate)
            {
                _property = null;
                _observer = null;
            }
        }

        /// <summary>Checks identity synchronized with disposal.</summary>
        /// <param name="candidate">The candidate identity.</param>
        /// <returns>Whether the attached subscription matches.</returns>
        public bool Matches(object candidate)
        {
            lock (_gate)
            {
                return _observer is not null && ReferenceEquals(_property, candidate);
            }
        }

        /// <summary>Notifies matching properties without boxing the change value.</summary>
        /// <typeparam name = "TValue">The changed property's value type.</typeparam>
        /// <param name = "property">The changed property identity.</param>
        /// <param name = "previous">The previous effective value.</param>
        /// <param name = "current">The current effective value.</param>
        public void Notify<TValue>(ReactiveProperty<TValue> property, TValue previous, TValue current)
        {
            lock (_gate)
            {
                if (_observer is { } observer && ReferenceEquals(_property, property))
                {
                    // A property instance has one value type, so matching identities prove T and TValue are identical.
                    var typedObserver = (IObserver<ReactivePropertyChange<TValue>>)observer;
                    typedObserver.OnNext(new(property, previous, current));
                }
            }
        }
    }

    /// <summary>Provides value observer behavior.</summary>
    /// <typeparam name = "T">The T value type.</typeparam>
    /// <param name = "observer">The observer value.</param>
    private sealed class ValueObserver<T>(IObserver<T> observer) : IObserver<ReactivePropertyChange<T>>
    {
        /// <summary>Performs the on next operation.</summary>
        /// <param name = "value">The value.</param>
        public void OnNext(ReactivePropertyChange<T> value) => observer.OnNext(value.NewValue);

        /// <summary>Performs the on error operation.</summary>
        /// <param name = "error">The error value.</param>
        public void OnError(Exception error) => observer.OnError(error);

        /// <summary>Performs the on completed operation.</summary>
        public void OnCompleted() => observer.OnCompleted();
    }
}
