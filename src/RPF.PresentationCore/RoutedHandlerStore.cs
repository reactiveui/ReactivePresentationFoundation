// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Stores the instance routed-event registrations of an element and snapshots them for dispatch.</summary>
internal sealed class RoutedHandlerStore
{
    /// <summary>Stores flattened instance registrations in registration order.</summary>
    private readonly Dictionary<RoutedEvent, List<RoutedEventHandlerRegistration>> _handlers = [];

    /// <summary>Gets a value indicating whether no registration remains.</summary>
    internal bool IsEmpty => _handlers.Count == 0;

    /// <summary>Adds each entry of a handler's invocation list.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The handler to add.</param>
    /// <param name="handledEventsToo">Whether handled events invoke the handler.</param>
    internal void Add(RoutedEvent routedEvent, Delegate handler, bool handledEventsToo)
    {
        ArgumentNullException.ThrowIfNull(routedEvent);
        ArgumentNullException.ThrowIfNull(handler);
        if (routedEvent.HandlerType is not null && handler.GetType() != routedEvent.HandlerType && handler is not RoutedEventHandler)
        {
            throw new ArgumentException("The handler must match the event's handler type or be a RoutedEventHandler.", nameof(handler));
        }

        var invoke = UIElement.GetRoutedHandlerInvoker(handler.GetType());
        ref var registrations = ref Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(_handlers, routedEvent, out _);
        registrations ??= [];
        foreach (var entry in handler.GetInvocationList())
        {
            EventHandler<RoutedEventArgs> adapter = (sender, e) => invoke(entry, sender!, e);
            registrations.Add(new(adapter, handledEventsToo, entry));
        }
    }

    /// <summary>Removes the last matching invocation sequence.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The handler to remove.</param>
    internal void Remove(RoutedEvent routedEvent, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(routedEvent);
        ArgumentNullException.ThrowIfNull(handler);
        if (!_handlers.TryGetValue(routedEvent, out var registrations))
        {
            return;
        }

        var entries = handler.GetInvocationList();
        for (var start = registrations.Count - entries.Length; start >= 0; start--)
        {
            if (!Matches(registrations, start, entries))
            {
                continue;
            }

            registrations.RemoveRange(start, entries.Length);
            if (registrations.Count == 0)
            {
                _ = _handlers.Remove(routedEvent);
            }

            return;
        }
    }

    /// <summary>Copies the registrations of an event before dispatch.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <returns>The registration snapshot.</returns>
    internal RoutedEventHandlerRegistration[] Capture(RoutedEvent? routedEvent) =>
        routedEvent is not null && _handlers.TryGetValue(routedEvent, out var registrations) ? registrations.ToArray() : [];

    /// <summary>Appends the registrations of an event to an event route.</summary>
    /// <param name="route">The route that receives the registrations.</param>
    /// <param name="target">The element that owns the registrations.</param>
    /// <param name="routedEvent">The routed event.</param>
    internal void AddToRoute(EventRoute route, object target, RoutedEvent routedEvent)
    {
        if (!_handlers.TryGetValue(routedEvent, out var registrations))
        {
            return;
        }

        foreach (var registration in registrations)
        {
            route.Add(target, registration.OriginalHandler, registration.HandledEventsToo);
        }
    }

    /// <summary>Checks whether a registration run equals an invocation sequence.</summary>
    /// <param name="registrations">The registrations.</param>
    /// <param name="start">The first index to compare.</param>
    /// <param name="entries">The invocation sequence.</param>
    /// <returns>Whether every entry matches.</returns>
    private static bool Matches(List<RoutedEventHandlerRegistration> registrations, int start, Delegate[] entries)
    {
        for (var offset = 0; offset < entries.Length; offset++)
        {
            if (registrations[start + offset].OriginalHandler != entries[offset])
            {
                return false;
            }
        }

        return true;
    }
}
