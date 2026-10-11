// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace System.Windows;

/// <summary>Registers routed event identifiers and their owner types.</summary>
public static partial class EventManager
{
    /// <summary>Serializes registry publication and snapshot queries.</summary>
    private static readonly MediaFrameLock RegistryLock = new();

    /// <summary>Stores registered identifiers in publication order.</summary>
    private static readonly List<RoutedEvent> RegisteredEvents = [];

    /// <summary>Indexes event names by their explicitly registered owner types.</summary>
    private static readonly Dictionary<Type, Dictionary<string, RoutedEvent>> EventsByOwner = [];

    /// <summary>Registers a named, typed routed event for an owner class.</summary>
    /// <param name="name">The nonempty event name, unique within the owner type.</param>
    /// <param name="routingStrategy">The routing strategy.</param>
    /// <param name="handlerType">The event's delegate type.</param>
    /// <param name="ownerType">The owner class type.</param>
    /// <returns>The registered event identifier.</returns>
#nullable disable annotations
    public static RoutedEvent RegisterRoutedEvent(string name, RoutingStrategy routingStrategy, Type handlerType, Type ownerType)
#nullable restore annotations
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        if (routingStrategy is not (RoutingStrategy.Tunnel or RoutingStrategy.Bubble or RoutingStrategy.Direct))
        {
            throw new ArgumentException("The routing strategy must be a defined value.", nameof(routingStrategy));
        }

        ArgumentNullException.ThrowIfNull(handlerType);
        if (!typeof(Delegate).IsAssignableFrom(handlerType))
        {
            throw new ArgumentException("The handler type must be a delegate type.", nameof(handlerType));
        }

        ArgumentNullException.ThrowIfNull(ownerType);
        lock (RegistryLock)
        {
            var owners = GetOwnerEvents(ownerType);
            if (owners.ContainsKey(name))
            {
                throw new ArgumentException("An event with this name is already registered for this owner.", nameof(name));
            }

            var routedEvent = new RoutedEvent(name, routingStrategy, handlerType, ownerType);
            owners.Add(name, routedEvent);
            RegisteredEvents.Add(routedEvent);
            return routedEvent;
        }
    }

    /// <summary>Returns a snapshot of all registered routed event identifiers.</summary>
    /// <returns>The registered identifiers in registration order.</returns>
#nullable disable annotations
    public static RoutedEvent[] GetRoutedEvents()
#nullable restore annotations
    {
        lock (RegistryLock)
        {
            return RegisteredEvents.ToArray();
        }
    }

    /// <summary>Returns events owned by the specified type or its base classes.</summary>
    /// <param name="ownerType">The type where the search starts.</param>
    /// <returns>Matching identifiers in registration order, or null when no events match.</returns>
#nullable disable annotations
    [SuppressMessage("Style", "SST2306", Justification = "Canonical public XML specifies null when no owner events match.")]
    public static RoutedEvent[] GetRoutedEventsForOwner(Type ownerType)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(ownerType);
        lock (RegistryLock)
        {
            var matches = new HashSet<RoutedEvent>();
            for (var current = ownerType; current is not null; current = current.BaseType)
            {
                if (EventsByOwner.TryGetValue(current, out var owners))
                {
                    matches.UnionWith(owners.Values);
                }
            }

            if (matches.Count == 0)
            {
                return null;
            }

            var result = new List<RoutedEvent>(matches.Count);
            foreach (var routedEvent in RegisteredEvents)
            {
                if (matches.Contains(routedEvent))
                {
                    result.Add(routedEvent);
                }
            }

            return result.ToArray();
        }
    }

    /// <summary>Finds an event by name, preferring the nearest explicitly registered owner.</summary>
    /// <param name="name">The case-sensitive event name.</param>
    /// <param name="ownerType">The first owner type to search.</param>
    /// <returns>The nearest matching event, or null if no owner declares it.</returns>
    internal static RoutedEvent? GetRoutedEventFromName(string name, Type ownerType)
    {
        var dependencyObjectOwner = typeof(DependencyObject).IsAssignableFrom(ownerType);
        lock (RegistryLock)
        {
            for (var current = ownerType; current is not null; current = current.BaseType)
            {
                if (EventsByOwner.TryGetValue(current, out var owners) && owners.TryGetValue(name, out var routedEvent))
                {
                    return routedEvent;
                }

                // DependencyObjectType's hierarchy ends at DependencyObject.
                if (dependencyObjectOwner && current == typeof(DependencyObject))
                {
                    break;
                }
            }

            return null;
        }
    }

    /// <summary>Publishes an additional owner without replacing the original event identity.</summary>
    /// <param name="routedEvent">The registered event identifier.</param>
    /// <param name="ownerType">The additional owner type.</param>
    internal static void AddOwner(RoutedEvent routedEvent, Type ownerType)
    {
        ArgumentNullException.ThrowIfNull(ownerType);
        if (routedEvent.OwnerType is null)
        {
            throw new InvalidOperationException("A synthetic event must be registered before it can have additional owners.");
        }

        lock (RegistryLock)
        {
            var owners = GetOwnerEvents(ownerType);
            if (owners.TryGetValue(routedEvent.Name, out var existing))
            {
                if (!ReferenceEquals(existing, routedEvent))
                {
                    throw new ArgumentException("An event with this name is already registered for this owner.", nameof(ownerType));
                }

                return;
            }

            owners.Add(routedEvent.Name, routedEvent);
        }
    }

    /// <summary>Gets or creates an exact-owner name index while holding the registry lock.</summary>
    /// <param name="ownerType">The exact owner type.</param>
    /// <returns>The owner's name index.</returns>
    private static Dictionary<string, RoutedEvent> GetOwnerEvents(Type ownerType)
    {
        ref var owners = ref CollectionsMarshal.GetValueRefOrAddDefault(EventsByOwner, ownerType, out _);
        return owners ??= [with(comparer: StringComparer.Ordinal)];
    }
}
