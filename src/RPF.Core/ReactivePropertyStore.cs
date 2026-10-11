namespace RPF.Core;

/// <summary>Stores local property values and synchronous change hooks on its creating thread.</summary>
/// <remarks>This composition primitive does not implement WPF dependency-property precedence, inheritance, binding, or metadata.</remarks>
public sealed class ReactivePropertyStore
{
    private readonly Thread _ownerThread = Thread.CurrentThread;
    private readonly Dictionary<object, object?> _values = [];
    private event Action<object, object>? Changed;

    /// <summary>Gets whether the caller is on the creating thread.</summary>
    public bool CheckAccess() => ReferenceEquals(_ownerThread, Thread.CurrentThread);

    /// <summary>Rejects access from another thread.</summary>
    public void VerifyAccess()
    {
        if (!CheckAccess())
        {
            throw new InvalidOperationException("Reactive property access requires the creating thread.");
        }
    }

    /// <summary>Gets the local value or the property's default.</summary>
    /// <typeparam name="T">The property's value type.</typeparam>
    /// <param name="property">The property identity.</param>
    /// <returns>The current effective value.</returns>
    public T GetValue<T>(ReactiveProperty<T> property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        return _values.TryGetValue(property, out var value) ? (T)value! : property.DefaultValue;
    }

    /// <summary>Reports whether a local assignment exists, including an assignment equal to the default.</summary>
    /// <typeparam name="T">The property's value type.</typeparam>
    /// <param name="property">The property identity.</param>
    /// <returns>Whether a local value is stored.</returns>
    public bool HasLocalValue<T>(ReactiveProperty<T> property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        return _values.ContainsKey(property);
    }

    /// <summary>Validates and commits a local value, then synchronously notifies effective-value changes.</summary>
    /// <typeparam name="T">The property's value type.</typeparam>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The new local value.</param>
    /// <remarks>Observer exceptions propagate after the value has committed. Equal values do not notify.</remarks>
    public void SetValue<T>(ReactiveProperty<T> property, T value)
    {
        var previous = GetValue(property);
        property.Validate(value);
        _values[property] = value;
        Notify(property, previous, value);
    }

    /// <summary>Removes a local value and synchronously notifies when the default changes the effective value.</summary>
    /// <typeparam name="T">The property's value type.</typeparam>
    /// <param name="property">The property identity.</param>
    public void ClearValue<T>(ReactiveProperty<T> property)
    {
        var previous = GetValue(property);
        if (_values.Remove(property))
        {
            Notify(property, previous, property.DefaultValue);
        }
    }

    /// <summary>Observes future changes on the owner thread without replaying the current value.</summary>
    /// <typeparam name="T">The property's value type.</typeparam>
    /// <param name="property">The property identity.</param>
    /// <returns>A Primitives observable; dispose subscriptions to detach the hook.</returns>
    /// <remarks>Creating and subscribing require the owner thread. Subscription disposal may occur on any thread.</remarks>
    public IObservable<ReactivePropertyChange<T>> ObserveChanges<T>(ReactiveProperty<T> property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        return new AnonymousSignal<ReactivePropertyChange<T>>(observer =>
        {
            VerifyAccess();
            var gate = new object();
            var disposed = false;
            void Handle(object key, object change)
            {
                lock (gate)
                {
                    if (!disposed && ReferenceEquals(property, key))
                        observer.OnNext((ReactivePropertyChange<T>)change);
                }
            }

            Changed += Handle;
            return new ActionDisposable(() =>
            {
                lock (gate) { disposed = true; Changed -= Handle; }
            });
        });
    }

    /// <summary>Observes the current value followed by effective-value changes.</summary>
    public IObservable<T> ObserveValue<T>(ReactiveProperty<T> property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        return new AnonymousSignal<T>(observer =>
        {
            VerifyAccess();
            var subscription = ObserveChanges(property).Subscribe(new ValueObserver<T>(observer));
            try { observer.OnNext(GetValue(property)); }
            catch { subscription.Dispose(); throw; }
            return subscription;
        });
    }

    private sealed class ValueObserver<T>(IObserver<T> observer) : IObserver<ReactivePropertyChange<T>>
    {
        public void OnNext(ReactivePropertyChange<T> value) => observer.OnNext(value.NewValue);
        public void OnError(Exception error) => observer.OnError(error);
        public void OnCompleted() => observer.OnCompleted();
    }

    private void Notify<T>(ReactiveProperty<T> property, T previous, T current)
    {
        if (!EqualityComparer<T>.Default.Equals(previous, current))
        {
            Changed?.Invoke(property, new ReactivePropertyChange<T>(property, previous, current));
        }
    }
}
