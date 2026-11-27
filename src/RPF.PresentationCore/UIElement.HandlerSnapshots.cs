// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <content>Captures the instance and class handlers a routed event visits, reusing the snapshots until a registration changes.</content>
public partial class UIElement
{
    /// <summary>Caches the immutable instance-handler snapshot of each event until its registrations change.</summary>
    private Dictionary<RoutedEvent, RoutedEventHandlerRegistration[]>? _handlerSnapshots;

    /// <summary>Performs the raise event operation.</summary>
    /// <param name = "e">The e value.</param>
    public void RaiseEvent(RoutedEventArgs e)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(e);
        e.BeginRoute();
        List<RoutedEventRouteEntry>? route = null;
        try
        {
            UpdateInputModifiers(e);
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

    /// <summary>Captures this element's instance and class registrations before dispatch.</summary>
    /// <param name="routedEvent">The routed event identifier.</param>
    /// <returns>The immutable route entry.</returns>
    internal RoutedEventRouteEntry CaptureRouteEntry(RoutedEvent? routedEvent)
    {
        var handlers = routedEvent is null ? [] : GetHandlerSnapshot(routedEvent);
        var classHandlers = routedEvent is null ? [] : EventManager.GetClassHandlers(GetType(), routedEvent);
        return new(this, classHandlers, handlers);
    }

    /// <summary>Gets the immutable snapshot of the instance handlers of an event, reused until a registration changes.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <returns>The registrations in dispatch order.</returns>
    private RoutedEventHandlerRegistration[] GetHandlerSnapshot(RoutedEvent routedEvent)
    {
        if (_handlers is null || !_handlers.TryGetValue(routedEvent, out var registrations))
        {
            return [];
        }

        _handlerSnapshots ??= [];
        ref var snapshot = ref Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(_handlerSnapshots, routedEvent, out _);
        return snapshot ??= registrations.ToArray();
    }
}
