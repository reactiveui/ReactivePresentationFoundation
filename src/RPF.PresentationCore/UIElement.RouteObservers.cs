// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;

namespace System.Windows;

#nullable disable annotations

/// <summary>Lets framework features observe routed events that reach an element.</summary>
public partial class UIElement
{
    /// <summary>Stores the observers in registration order, or null when none are registered.</summary>
    private List<RouteObserver> _routeObservers;

    /// <summary>Registers an observer that runs whenever the routed event reaches this element.</summary>
    /// <param name="routedEvent">The routed event to observe.</param>
    /// <param name="observer">The observer.</param>
    internal void AddRouteObserver(RoutedEvent routedEvent, Action<RoutedEventArgs> observer)
    {
        ArgumentNullException.ThrowIfNull(routedEvent);
        ArgumentNullException.ThrowIfNull(observer);
        _routeObservers ??= [];
        _routeObservers.Add(new(routedEvent, observer));
    }

    /// <summary>Removes one registration of an observer that <see cref="AddRouteObserver"/> added.</summary>
    /// <param name="routedEvent">The routed event that was observed.</param>
    /// <param name="observer">The observer that was registered.</param>
    internal void RemoveRouteObserver(RoutedEvent routedEvent, Action<RoutedEventArgs> observer)
    {
        if (_routeObservers is null)
        {
            return;
        }

        for (var index = _routeObservers.Count - 1; index >= 0; index--)
        {
            var registration = _routeObservers[index];
            if (ReferenceEquals(registration.Event, routedEvent) && ReferenceEquals(registration.Observer, observer))
            {
                _routeObservers.RemoveAt(index);
                return;
            }
        }
    }

    /// <summary>Runs the observers of the routed event, using a snapshot so that observers may change the registrations.</summary>
    /// <param name="e">The routed event data.</param>
    internal void InvokeRouteObservers(RoutedEventArgs e)
    {
        if (_routeObservers is null || _routeObservers.Count == 0)
        {
            return;
        }

        var snapshot = _routeObservers.ToArray();
        for (var index = 0; index < snapshot.Length; index++)
        {
            if (ReferenceEquals(snapshot[index].Event, e.RoutedEvent))
            {
                snapshot[index].Observer(e);
            }
        }
    }

    /// <summary>Records one observer registration.</summary>
    /// <param name="Event">The observed routed event.</param>
    /// <param name="Observer">The observer.</param>
    private readonly record struct RouteObserver(RoutedEvent Event, Action<RoutedEventArgs> Observer);
}

#nullable restore annotations
