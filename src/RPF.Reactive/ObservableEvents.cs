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
    /// <remarks>Disposal on a thread that does not own a dispatcher-bound source removes the handler on the owner's dispatcher.</remarks>
    internal static IObservable<TArgs> Create<TSource, THandler, TArgs>(
        TSource source,
        Func<IObserver<TArgs>, THandler> create,
        Action<TSource, THandler> add,
        Action<TSource, THandler> remove)
        where TSource : class
        where THandler : Delegate
    {
        ArgumentNullException.ThrowIfNull(source);
        return new EventSignal<TSource, THandler, TArgs>(source, create, add, remove, isStatic: false);
    }

    /// <summary>Observes a static event; each subscription adds one handler and disposal removes it.</summary>
    /// <typeparam name="THandler">The handler delegate type.</typeparam>
    /// <typeparam name="TArgs">The observed value type.</typeparam>
    /// <param name="create">Creates a handler that forwards to an observer.</param>
    /// <param name="add">Adds the handler.</param>
    /// <param name="remove">Removes the handler.</param>
    /// <returns>An observable of the event values.</returns>
    /// <remarks>
    /// Many static WPF events, such as <c>ComponentDispatcher.ThreadIdle</c> and <c>CompositionTarget.Rendering</c>, keep their handlers per
    /// thread, so disposal on another thread removes the handler on the dispatcher of the thread that subscribed, when that thread has one.
    /// </remarks>
    internal static IObservable<TArgs> CreateStatic<THandler, TArgs>(Func<IObserver<TArgs>, THandler> create, Action<THandler> add, Action<THandler> remove)
        where THandler : Delegate =>
        new EventSignal<Action<THandler>, THandler, TArgs>(remove, create, (_, handler) => add(handler), static (removeHandler, handler) => removeHandler(handler), isStatic: true);

    /// <summary>The observable of one event of one source.</summary>
    /// <typeparam name="TSource">The type of the source.</typeparam>
    /// <typeparam name="THandler">The handler delegate type.</typeparam>
    /// <typeparam name="TArgs">The observed value type.</typeparam>
    /// <param name="source">The source that raises the event.</param>
    /// <param name="create">Creates a handler that forwards to an observer.</param>
    /// <param name="add">Adds a handler to the source.</param>
    /// <param name="remove">Removes a handler from the source.</param>
    /// <param name="isStatic">Whether the event is static and its handlers belong to the subscribing thread.</param>
    private sealed class EventSignal<TSource, THandler, TArgs>(
        TSource source,
        Func<IObserver<TArgs>, THandler> create,
        Action<TSource, THandler> add,
        Action<TSource, THandler> remove,
        bool isStatic) : IObservable<TArgs>
        where TSource : class
        where THandler : Delegate
    {
        /// <inheritdoc/>
        public IDisposable Subscribe(IObserver<TArgs> observer)
        {
            ArgumentNullException.ThrowIfNull(observer);
            var owner = isStatic ? Dispatcher.FromThread(Thread.CurrentThread) : null;
            var subscription = new Subscription<TSource, THandler, TArgs>(source, observer, remove, owner);
            subscription.Attach(create(subscription), add);
            return subscription;
        }
    }

    /// <summary>One event subscription: forwards values until disposed, then removes its handler on the thread that owns the source.</summary>
    /// <typeparam name="TSource">The type of the source.</typeparam>
    /// <typeparam name="THandler">The handler delegate type.</typeparam>
    /// <typeparam name="TArgs">The observed value type.</typeparam>
    /// <param name="source">The source that raises the event.</param>
    /// <param name="observer">The observer.</param>
    /// <param name="remove">Removes a handler from the source.</param>
    /// <param name="owner">The dispatcher of the thread that subscribed to a static event, or null.</param>
    /// <remarks>Disposal drops the source, the observer and the handler, so a disposed subscription that is still referenced keeps none of them alive.</remarks>
    private sealed class Subscription<TSource, THandler, TArgs>(TSource source, IObserver<TArgs> observer, Action<TSource, THandler> remove, Dispatcher? owner)
        : IObserver<TArgs>, IDisposable
        where TSource : class
        where THandler : Delegate
    {
        /// <summary>Removes a handler from the source.</summary>
        private readonly Action<TSource, THandler> _remove = remove;

        /// <summary>The dispatcher of the thread that subscribed to a static event, or null.</summary>
        private readonly Dispatcher? _owner = owner;

        /// <summary>The source that raises the event, or null once disposed.</summary>
        private TSource? _source = source;

        /// <summary>The observer, or null once disposed.</summary>
        private IObserver<TArgs>? _observer = observer;

        /// <summary>The handler added to the source, or null once removed.</summary>
        private THandler? _handler;

        /// <summary>Starts the subscription by adding its handler.</summary>
        /// <param name="handler">The handler that forwards to this subscription.</param>
        /// <param name="add">Adds a handler to the source.</param>
        public void Attach(THandler handler, Action<TSource, THandler> add)
        {
            _handler = handler;
            add(_source!, handler);
        }

        /// <inheritdoc/>
        public void OnNext(TArgs value) => Volatile.Read(ref _observer)?.OnNext(value);

        /// <inheritdoc/>
        public void OnError(Exception error) => Volatile.Read(ref _observer)?.OnError(error);

        /// <inheritdoc/>
        public void OnCompleted() => Volatile.Read(ref _observer)?.OnCompleted();

        /// <inheritdoc/>
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _observer, null) is null)
            {
                return;
            }

            var source = _source;
            var handler = _handler;
            _source = null;
            _handler = null;
            if (source is null || handler is null)
            {
                return;
            }

            var dispatcher = _owner ?? (source as DispatcherObject)?.Dispatcher;
            if (dispatcher is not null && !dispatcher.CheckAccess())
            {
                if (!dispatcher.HasShutdownStarted)
                {
                    var remove = _remove;
                    _ = dispatcher.BeginInvoke(() => remove(source, handler));
                }

                return;
            }

            _remove(source, handler);
        }
    }
}
