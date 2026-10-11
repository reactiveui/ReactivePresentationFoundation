// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Windows.Threading;

namespace System.Windows.Data;

/// <summary>
/// The source of a binding whose path starts with a static property. A static property has no object to listen to, so this object
/// stands in for its type: it reports the changes the type announces, to each listener on the thread the listener subscribed on.
/// </summary>
internal sealed class StaticPropertySource : INotifyPropertyChanged
{
    /// <summary>The source of each type.</summary>
    private static readonly ConcurrentDictionary<Type, StaticPropertySource> Sources = new();

    /// <summary>The type that declares the static properties.</summary>
    private readonly Type _type;

    /// <summary>Guards the listeners.</summary>
    private readonly Lock _gate = new();

    /// <summary>The listeners, in the order they subscribed.</summary>
    private readonly List<Listener> _listeners = [];

    /// <summary>Initializes static members of the <see cref="StaticPropertySource"/> class.</summary>
    static StaticPropertySource() => RPF.RuntimeTypeRegistry.RegisterStaticPropertyChanged(
        typeof(SystemParameters),
        static handler => SystemParameters.StaticPropertyChanged += handler,
        static handler => SystemParameters.StaticPropertyChanged -= handler);

    /// <summary>Initializes a new instance of the <see cref="StaticPropertySource"/> class.</summary>
    /// <param name="type">The type that declares the static properties.</param>
    private StaticPropertySource(Type type) => _type = type;

    /// <summary>Occurs when the type announces a change of its static properties.</summary>
    public event PropertyChangedEventHandler? PropertyChanged
    {
        add
        {
            if (value is null || !RPF.RuntimeTypeRegistry.TryGetStaticPropertyChanged(_type, out var subscribe, out _))
            {
                return;
            }

            var listener = new Listener(this, value, Dispatcher.FromThread(Thread.CurrentThread));
            lock (_gate)
            {
                _listeners.Add(listener);
            }

            subscribe(listener.Relay);
        }

        remove
        {
            Listener listener;
            lock (_gate)
            {
                var index = _listeners.FindLastIndex(candidate => candidate.Handler == value);
                if (index < 0)
                {
                    return;
                }

                listener = _listeners[index];
                _listeners.RemoveAt(index);
            }

            if (!RPF.RuntimeTypeRegistry.TryGetStaticPropertyChanged(_type, out _, out var unsubscribe))
            {
                return;
            }

            unsubscribe(listener.Relay);
        }
    }

    /// <summary>Gets the source that stands in for a type.</summary>
    /// <param name="type">The type that declares the static properties.</param>
    /// <returns>The source.</returns>
    internal static StaticPropertySource For(Type type) => Sources.GetOrAdd(type, static key => new(key));

    /// <summary>A listener and the thread it is called on.</summary>
    private sealed class Listener
    {
        /// <summary>The source the listener subscribed to.</summary>
        private readonly StaticPropertySource _source;

        /// <summary>The dispatcher of the thread the listener subscribed on, or null for a thread without one.</summary>
        private readonly Dispatcher? _dispatcher;

        /// <summary>Initializes a new instance of the <see cref="Listener"/> class.</summary>
        /// <param name="source">The source the listener subscribed to.</param>
        /// <param name="handler">The handler of the listener.</param>
        /// <param name="dispatcher">The dispatcher of the thread the listener subscribed on, or null.</param>
        internal Listener(StaticPropertySource source, PropertyChangedEventHandler handler, Dispatcher? dispatcher)
        {
            _source = source;
            _dispatcher = dispatcher;
            Handler = handler;
            Relay = Notify;
        }

        /// <summary>Gets the handler of the listener.</summary>
        internal PropertyChangedEventHandler Handler { get; }

        /// <summary>Gets the handler that is added to the change notification of the type.</summary>
        internal PropertyChangedEventHandler Relay { get; }

        /// <summary>Calls the listener on its thread; a type may announce a change on any thread.</summary>
        /// <param name="sender">The sender of the announcement.</param>
        /// <param name="e">The change.</param>
        private void Notify(object? sender, PropertyChangedEventArgs e)
        {
            if (_dispatcher?.CheckAccess() != false)
            {
                Handler(_source, e);
                return;
            }

            if (_dispatcher.HasShutdownStarted)
            {
                return;
            }

            _ = _dispatcher.BeginInvoke(() => Handler(_source, e));
        }
    }
}
