// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace RPF;

/// <content>Tells bindings to static properties how to listen for changes of the properties of a type.</content>
public static partial class RuntimeTypeRegistry
{
    /// <summary>The suffix of the name of a static event that reports a change of one static property.</summary>
    private const string ChangedSuffix = "Changed";

    /// <summary>The name of the static event that reports a change of any static property of its type.</summary>
    private const string StaticPropertyChangedName = "StaticPropertyChanged";

    /// <summary>How to listen for changes of the static properties of each type; null for a type that reports none.</summary>
    private static readonly ConcurrentDictionary<Type, StaticPropertyChangeSource?> StaticPropertyChangeSources = new();

    /// <summary>
    /// Registers how to listen for changes of the static properties of a type, so that a binding to one of them follows its changes
    /// without reflection. The handler is given the name of the changed property, or no name when all of them may have changed.
    /// </summary>
    /// <param name="type">The type that declares the static properties.</param>
    /// <param name="subscribe">Adds a handler to the change notification of the type.</param>
    /// <param name="unsubscribe">Removes a handler from the change notification of the type.</param>
    public static void RegisterStaticPropertyChanged(Type type, Action<PropertyChangedEventHandler> subscribe, Action<PropertyChangedEventHandler> unsubscribe)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(subscribe);
        ArgumentNullException.ThrowIfNull(unsubscribe);
        StaticPropertyChangeSources[type] = new(subscribe, unsubscribe);
    }

    /// <summary>
    /// Gets how to listen for changes of the static properties of a type: what was registered for it, or else, where reflection is
    /// available, the static events of the type that follow the conventions of WPF.
    /// </summary>
    /// <param name="type">The type that declares the static properties.</param>
    /// <param name="subscribe">Adds a handler to the change notification of the type.</param>
    /// <param name="unsubscribe">Removes a handler from the change notification of the type.</param>
    /// <returns>Whether the type reports changes of its static properties.</returns>
    internal static bool TryGetStaticPropertyChanged(
        Type type,
        [NotNullWhen(true)] out Action<PropertyChangedEventHandler>? subscribe,
        [NotNullWhen(true)] out Action<PropertyChangedEventHandler>? unsubscribe)
    {
        if (!StaticPropertyChangeSources.TryGetValue(type, out var source))
        {
            source = StaticPropertyChangeSources.GetOrAdd(type, ReflectionFallbackEnabled ? FindStaticPropertyChangedWithReflection(type) : null);
        }

        subscribe = source?.Subscribe;
        unsubscribe = source?.Unsubscribe;
        return source is not null;
    }

    /// <summary>
    /// Finds the static events of a type that report changes of its static properties: an event named StaticPropertyChanged with
    /// property changed event data, or else an event named after each property with the suffix Changed.
    /// </summary>
    /// <param name="type">The type that declares the static properties.</param>
    /// <returns>How to listen; null for a type without such events.</returns>
    [RequiresUnreferencedCode("Listening for changes of static properties by convention requires the preserved public events and properties of the type.")]
    private static StaticPropertyChangeSource? FindStaticPropertyChangedWithReflection(Type type)
    {
        const BindingFlags Flags = BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy;
        var shared = type.GetEvent(StaticPropertyChangedName, Flags);
        if (shared?.EventHandlerType == typeof(PropertyChangedEventHandler))
        {
            return new(handler => shared.AddEventHandler(null, handler), handler => shared.RemoveEventHandler(null, handler));
        }

        if (shared?.EventHandlerType == typeof(EventHandler<PropertyChangedEventArgs>))
        {
            // Delegates of the same target and method are equal, so the one built for removal removes the one that was added.
            return new(
                handler => shared.AddEventHandler(null, new EventHandler<PropertyChangedEventArgs>(handler.Invoke)),
                handler => shared.RemoveEventHandler(null, new EventHandler<PropertyChangedEventArgs>(handler.Invoke)));
        }

        List<(EventInfo Event, string Property)> named = [];
        foreach (var candidate in type.GetEvents(Flags))
        {
            if (candidate.EventHandlerType == typeof(EventHandler) && candidate.Name.EndsWith(ChangedSuffix, StringComparison.Ordinal) &&
                type.GetProperty(candidate.Name[..^ChangedSuffix.Length], Flags) is { } property)
            {
                named.Add((candidate, property.Name));
            }
        }

        return named.Count == 0 ? null : new NamedStaticEvents(named).ToSource();
    }

    /// <summary>Listens to the static events of a type that each report a change of one static property.</summary>
    /// <param name="events">The events, each with the name of its property.</param>
    private sealed class NamedStaticEvents(List<(EventInfo Event, string Property)> events)
    {
        /// <summary>Guards the handlers.</summary>
        private readonly Lock _gate = new();

        /// <summary>The handlers added to the events for each listening handler, in the order the listeners were added.</summary>
        private readonly List<(PropertyChangedEventHandler Listener, EventHandler[] Handlers)> _subscriptions = [];

        /// <summary>Gets the way to listen through these events.</summary>
        /// <returns>The source.</returns>
        internal StaticPropertyChangeSource ToSource() => new(Subscribe, Unsubscribe);

        /// <summary>Adds a handler to every event, which reports the name of the property of the event that was raised.</summary>
        /// <param name="listener">The listening handler.</param>
        private void Subscribe(PropertyChangedEventHandler listener)
        {
            var handlers = new EventHandler[events.Count];
            for (var index = 0; index < handlers.Length; index++)
            {
                var args = new PropertyChangedEventArgs(events[index].Property);
                handlers[index] = (_, _) => listener(null, args);
                events[index].Event.AddEventHandler(null, handlers[index]);
            }

            lock (_gate)
            {
                _subscriptions.Add((listener, handlers));
            }
        }

        /// <summary>Removes the handlers that were added for a listening handler.</summary>
        /// <param name="listener">The listening handler.</param>
        private void Unsubscribe(PropertyChangedEventHandler listener)
        {
            EventHandler[] handlers;
            lock (_gate)
            {
                var found = _subscriptions.FindLastIndex(subscription => subscription.Listener == listener);
                if (found < 0)
                {
                    return;
                }

                handlers = _subscriptions[found].Handlers;
                _subscriptions.RemoveAt(found);
            }

            for (var index = 0; index < handlers.Length; index++)
            {
                events[index].Event.RemoveEventHandler(null, handlers[index]);
            }
        }
    }

    /// <summary>How to listen for changes of the static properties of a type.</summary>
    /// <param name="Subscribe">Adds a handler to the change notification of the type.</param>
    /// <param name="Unsubscribe">Removes a handler from the change notification of the type.</param>
    private sealed record StaticPropertyChangeSource(Action<PropertyChangedEventHandler> Subscribe, Action<PropertyChangedEventHandler> Unsubscribe);
}
