// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Core;

/// <summary>Stores local property values and synchronous change hooks on its creating thread.</summary>
/// <remarks>This composition primitive does not implement WPF dependency-property precedence, inheritance, binding, or metadata.</remarks>
public sealed class ReactivePropertyStore
{
    /// <summary>Stores the owner thread.</summary>
    private readonly Thread _ownerThread = Thread.CurrentThread;

    /// <summary>Stores the values.</summary>
    private readonly Dictionary<object, object?> _values = [];

    /// <summary>Notifies subscribers when the changed changes.</summary>
    private Action<object, object>? _changed;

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
        return _values.TryGetValue(property, out var value) ? (T)value! : property.DefaultValue;
    }

    /// <summary>Reports whether a local assignment exists, including an assignment equal to the default.</summary>
    /// <typeparam name = "T">The property's value type.</typeparam>
    /// <param name = "property">The property identity.</param>
    /// <returns>Whether a local value is stored.</returns>
    public bool HasLocalValue<T>(ReactiveProperty<T> property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        return _values.ContainsKey(property);
    }

    /// <summary>Validates and commits a local value, then synchronously notifies effective-value changes.</summary>
    /// <typeparam name = "T">The property's value type.</typeparam>
    /// <param name = "property">The property identity.</param>
    /// <param name = "value">The new local value.</param>
    /// <remarks>Observer exceptions propagate after the value has committed. Equal values do not notify.</remarks>
    public void SetValue<T>(ReactiveProperty<T> property, T value)
    {
        var previous = GetValue(property);
        property.Validate(value);
        _values[property] = value;
        Notify(property, previous, value);
    }

    /// <summary>Removes a local value and synchronously notifies when the default changes the effective value.</summary>
    /// <typeparam name = "T">The property's value type.</typeparam>
    /// <param name = "property">The property identity.</param>
    public void ClearValue<T>(ReactiveProperty<T> property)
    {
        var previous = GetValue(property);
        if (!_values.Remove(property))
        {
            return;
        }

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
            var gate = new object();
            var disposed = false;
            void Handle(object key, object change)
            {
                lock (gate)
                {
                    if (!disposed && ReferenceEquals(property, key))
                    {
                        observer.OnNext((ReactivePropertyChange<T>)change);
                    }
                }
            }

            _changed += Handle;
            return new ActionDisposable(() =>
            {
                lock (gate)
                {
                    disposed = true;
                    _changed -= Handle;
                }
            });
        });
    }

    /// <summary>Observes the current value followed by effective-value changes.</summary>
    /// <typeparam name = "T">The T value type.</typeparam>
    /// <param name = "property">The property value.</param>
    /// <returns>The operation result.</returns>
    public IObservable<T> ObserveValue<T>(ReactiveProperty<T> property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        return new AnonymousSignal<T>(observer =>
        {
            VerifyAccess();
            var subscription = ObserveChanges(property).Subscribe(new ValueObserver<T>(observer));
            try
            {
                observer.OnNext(GetValue(property));
            }
            catch
            {
                subscription.Dispose();
                throw;
            }

            return subscription;
        });
    }

    /// <summary>Performs the notify operation.</summary>
    /// <typeparam name = "T">The T value type.</typeparam>
    /// <param name = "property">The property value.</param>
    /// <param name = "previous">The previous value.</param>
    /// <param name = "current">The current value.</param>
    private void Notify<T>(ReactiveProperty<T> property, T previous, T current)
    {
        if (EqualityComparer<T>.Default.Equals(previous, current))
        {
            return;
        }

        _changed?.Invoke(property, new ReactivePropertyChange<T>(property, previous, current));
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
