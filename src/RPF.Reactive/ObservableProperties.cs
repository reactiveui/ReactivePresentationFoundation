// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Reactive;

/// <summary>Typed dependency property observation for the generated observable members.</summary>
internal static class ObservableProperties
{
    /// <summary>Observes the effective value of a dependency property as its declared type: the current value, then each change.</summary>
    /// <typeparam name="T">The declared type of the property.</typeparam>
    /// <param name="source">The dependency object.</param>
    /// <param name="property">The dependency property.</param>
    /// <returns>The current value followed by its changes.</returns>
    internal static IObservable<T> Observe<T>(DependencyObject source, DependencyProperty property) =>
        new TypedValues<T>(DependencyObjectExtensions.ObserveValue(source, property));

    /// <summary>The effective values of a property, cast to its declared type.</summary>
    /// <typeparam name="T">The declared type of the property.</typeparam>
    /// <param name="values">The untyped values.</param>
    private sealed class TypedValues<T>(IObservable<object?> values) : IObservable<T>
    {
        /// <inheritdoc/>
        public IDisposable Subscribe(IObserver<T> observer)
        {
            ArgumentNullException.ThrowIfNull(observer);
            var subscription = new TypedSubscription<T>(observer);
            subscription.Attach(values.Subscribe(subscription));
            return subscription;
        }
    }

    /// <summary>One typed subscription: casts each value until disposed, then drops the observer and the underlying subscription.</summary>
    /// <typeparam name="T">The declared type of the property.</typeparam>
    /// <param name="observer">The observer.</param>
    /// <remarks>Dropping the underlying subscription keeps a disposed subscription that is still referenced from holding the source.</remarks>
    private sealed class TypedSubscription<T>(IObserver<T> observer) : IObserver<object?>, IDisposable
    {
        /// <summary>The observer, or null once disposed.</summary>
        private IObserver<T>? _observer = observer;

        /// <summary>The underlying subscription, or null before it is attached and once disposed.</summary>
        private IDisposable? _inner;

        /// <summary>Keeps the underlying subscription, or disposes it at once when this subscription was disposed while it was made.</summary>
        /// <param name="inner">The underlying subscription.</param>
        public void Attach(IDisposable inner)
        {
            Volatile.Write(ref _inner, inner);
            if (Volatile.Read(ref _observer) is null)
            {
                Interlocked.Exchange(ref _inner, null)?.Dispose();
            }
        }

        /// <inheritdoc/>
        public void OnNext(object? value) => Volatile.Read(ref _observer)?.OnNext((T)value!);

        /// <inheritdoc/>
        public void OnError(Exception error) => Volatile.Read(ref _observer)?.OnError(error);

        /// <inheritdoc/>
        public void OnCompleted() => Volatile.Read(ref _observer)?.OnCompleted();

        /// <inheritdoc/>
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _observer, null) is not null)
            {
                Interlocked.Exchange(ref _inner, null)?.Dispose();
            }
        }
    }
}
