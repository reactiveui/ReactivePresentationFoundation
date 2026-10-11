// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides dependency properties for nonvisual content.</summary>
public partial class ContentElement
{
    /// <summary>Stores flattened instance registrations in registration order.</summary>
    private readonly Dictionary<RoutedEvent, List<RoutedEventHandlerRegistration>> _handlers = [];

    /// <summary>Adds a handler for a specified routed event to this element.</summary>
    /// <param name="routedEvent">The routed event to handle.</param>
    /// <param name="handler">The handler implementation.</param>
#nullable disable annotations
    public void AddHandler(RoutedEvent routedEvent, Delegate handler)
#nullable restore annotations
        => AddHandler(routedEvent, handler, false);

    /// <summary>Adds a handler, optionally including events already marked handled.</summary>
    /// <param name="routedEvent">The routed event to handle.</param>
    /// <param name="handler">The handler implementation.</param>
    /// <param name="handledEventsToo">Whether handled events invoke this handler.</param>
#nullable disable annotations
    public void AddHandler(RoutedEvent routedEvent, Delegate handler, bool handledEventsToo)
#nullable restore annotations
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(routedEvent);
        ArgumentNullException.ThrowIfNull(handler);
        if (routedEvent.HandlerType is not null && handler.GetType() != routedEvent.HandlerType && handler is not RoutedEventHandler)
        {
            throw new ArgumentException("The handler must match the event's handler type or be a RoutedEventHandler.", nameof(handler));
        }

        var invoke = UIElement.GetRoutedHandlerInvoker(handler.GetType());
        _eventHandlersStoreExists = true;
        ref var registrations = ref Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(_handlers, routedEvent, out _);
        registrations ??= [];
        foreach (var entry in handler.GetInvocationList())
        {
            EventHandler<RoutedEventArgs> adapter = (sender, e) => invoke(entry, sender!, e);
            registrations.Add(new(adapter, handledEventsToo, entry));
        }
    }

    /// <summary>Removes the last matching routed-event handler sequence from this element.</summary>
    /// <param name="routedEvent">The routed event whose handler is removed.</param>
    /// <param name="handler">The handler implementation to remove.</param>
#nullable disable annotations
    public void RemoveHandler(RoutedEvent routedEvent, Delegate handler)
#nullable restore annotations
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(routedEvent);
        ArgumentNullException.ThrowIfNull(handler);
        if (!_handlers.TryGetValue(routedEvent, out var registrations))
        {
            ReclaimEventHandlersStore();
            return;
        }

        var entries = handler.GetInvocationList();
        for (var start = registrations.Count - entries.Length; start >= 0; start--)
        {
            var match = true;
            for (var offset = 0; offset < entries.Length; offset++)
            {
                if (registrations[start + offset].OriginalHandler != entries[offset])
                {
                    match = false;
                    break;
                }
            }

            if (!match)
            {
                continue;
            }

            registrations.RemoveRange(start, entries.Length);
            if (registrations.Count == 0)
            {
                _ = _handlers.Remove(routedEvent);
            }

            ReclaimEventHandlersStore();
            return;
        }
    }

    /// <summary>Raises the routed event identified by the supplied event data.</summary>
    /// <param name="e">The event data and routed event identifier.</param>
#nullable disable annotations
    public void RaiseEvent(RoutedEventArgs e)
#nullable restore annotations
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(e);
        e.BeginRoute();
        List<RoutedEventRouteEntry>? route = null;
        try
        {
            UIElement.PrepareRoutedInput(e);
            e.Source ??= this;
            route = RoutedEventRouteEntry.CaptureRoute(this, e.RoutedEvent);
            foreach (var entry in route)
            {
                entry.InvokeHandlers(e);
            }
        }
        finally
        {
            e.EndRoute();
            if (route is not null)
            {
                RoutedEventRouteEntry.ReleaseRoute(route);
            }
        }
    }

    /// <summary>Copies this element's instance registrations for an event to another element.</summary>
    /// <param name="routedEvent">The routed event whose registrations are copied.</param>
    /// <param name="target">The element receiving the registrations.</param>
    internal void CopyInstanceHandlersTo(RoutedEvent routedEvent, ContentElement target)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(routedEvent);
        ArgumentNullException.ThrowIfNull(target);
        target.VerifyAccess();
        if (!_handlers.TryGetValue(routedEvent, out var registrations))
        {
            return;
        }

        var snapshot = registrations.ToArray();
        target._eventHandlersStoreExists = true;
        ref var targetRegistrations = ref Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(target._handlers, routedEvent, out _);
        targetRegistrations ??= [];
        targetRegistrations.AddRange(snapshot);
    }

    /// <summary>Captures this element's instance and class registrations before dispatch.</summary>
    /// <param name="routedEvent">The routed event identifier.</param>
    /// <returns>The immutable route entry.</returns>
    internal RoutedEventRouteEntry CaptureRouteEntry(RoutedEvent? routedEvent)
    {
        var handlers = routedEvent is not null && _handlers.TryGetValue(routedEvent, out var registrations) ? registrations.ToArray() : [];
        var classHandlers = routedEvent is null ? [] : EventManager.GetClassHandlers(GetType(), routedEvent);
        return new(this, classHandlers, handlers);
    }

    /// <summary>Gets the containing route target when no explicit content parent exists.</summary>
    /// <returns>The containing route target, or null when this element has no route parent.</returns>
    internal virtual DependencyObject? GetRoutedEventParent() =>
        this is Media.IParentContext { LogicalParentContext: not null } ? GetUIParentCore() : null;
}
