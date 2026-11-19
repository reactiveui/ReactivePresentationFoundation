// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Reactive;

/// <summary>Turns events into observables without reflection, for the generated observable members.</summary>
internal static class ObservableEvents
{
    /// <summary>Observes an instance or attached event of a source; each subscription adds one handler and disposal removes it.</summary>
    /// <typeparam name="TSource">The type of the source.</typeparam>
    /// <typeparam name="THandler">The handler delegate type.</typeparam>
    /// <typeparam name="TArgs">The observed value type.</typeparam>
    /// <param name="source">The source that raises the event.</param>
    /// <param name="create">Creates a handler that forwards to an observer.</param>
    /// <param name="add">Adds the handler to the source.</param>
    /// <param name="remove">Removes the handler from the source.</param>
    /// <returns>An observable of the event values.</returns>
    internal static IObservable<TArgs> Create<TSource, THandler, TArgs>(
        TSource source,
        Func<IObserver<TArgs>, THandler> create,
        Action<TSource, THandler> add,
        Action<TSource, THandler> remove)
        where TSource : class
        where THandler : Delegate
    {
        ArgumentNullException.ThrowIfNull(source);
        return new AnonymousSignal<TArgs>(observer =>
        {
            var subscription = new Subscription<TSource, THandler, TArgs>(source, observer, remove);
            subscription.Attach(create(subscription), add);
            return subscription;
        });
    }

    /// <summary>Observes a static event; each subscription adds one handler and disposal removes it.</summary>
    /// <typeparam name="THandler">The handler delegate type.</typeparam>
    /// <typeparam name="TArgs">The observed value type.</typeparam>
    /// <param name="create">Creates a handler that forwards to an observer.</param>
    /// <param name="add">Adds the handler.</param>
    /// <param name="remove">Removes the handler.</param>
    /// <returns>An observable of the event values.</returns>
    internal static IObservable<TArgs> CreateStatic<THandler, TArgs>(Func<IObserver<TArgs>, THandler> create, Action<THandler> add, Action<THandler> remove)
        where THandler : Delegate =>
        Create(remove, create, (_, handler) => add(handler), static (removeHandler, handler) => removeHandler(handler));

    /// <summary>One event subscription: forwards values until disposed, then removes its handler on the thread that owns the source.</summary>
    /// <typeparam name="TSource">The type of the source.</typeparam>
    /// <typeparam name="THandler">The handler delegate type.</typeparam>
    /// <typeparam name="TArgs">The observed value type.</typeparam>
    /// <param name="source">The source that raises the event.</param>
    /// <param name="observer">The observer.</param>
    /// <param name="remove">Removes the handler from the source.</param>
    private sealed class Subscription<TSource, THandler, TArgs>(TSource source, IObserver<TArgs> observer, Action<TSource, THandler> remove) : IObserver<TArgs>, IDisposable
        where TSource : class
        where THandler : Delegate
    {
        /// <summary>The handler added to the source, or null once removed.</summary>
        private THandler? _handler;

        /// <summary>Whether the subscription was disposed (0 or 1).</summary>
        private int _disposed;

        /// <summary>Starts the subscription by adding its handler.</summary>
        /// <param name="handler">The handler that forwards to this subscription.</param>
        /// <param name="add">Adds a handler to the source.</param>
        public void Attach(THandler handler, Action<TSource, THandler> add)
        {
            _handler = handler;
            add(source, handler);
        }

        /// <inheritdoc/>
        public void OnNext(TArgs value)
        {
            if (Volatile.Read(ref _disposed) != 0)
            {
                return;
            }

            observer.OnNext(value);
        }

        /// <inheritdoc/>
        public void OnError(Exception error) => observer.OnError(error);

        /// <inheritdoc/>
        public void OnCompleted() => observer.OnCompleted();

        /// <inheritdoc/>
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0 || _handler is not { } handler)
            {
                return;
            }

            _handler = null;
            if (source is DispatcherObject owner && !owner.CheckAccess())
            {
                _ = owner.Dispatcher.BeginInvoke(() => remove(source, handler));
                return;
            }

            remove(source, handler);
        }
    }
}
