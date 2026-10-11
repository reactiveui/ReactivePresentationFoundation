// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Registers routed event identifiers, owners and class handlers.</summary>
public static partial class EventManager
{
    /// <summary>Indexes class registrations by exact type and event identity.</summary>
    private static readonly Dictionary<Type, Dictionary<RoutedEvent, List<ClassHandlerRegistration>>> ClassHandlers = [];

    /// <summary>Holds the flattened snapshot of each concrete type and event until the next class registration replaces it.</summary>
    private static System.Collections.Concurrent.ConcurrentDictionary<(Type ClassType, RoutedEvent Event), ClassHandlerRegistration[]> _snapshotCache = new();

    /// <summary>Registers a class handler for a routed event.</summary>
    /// <param name="classType">The class declaring class handling.</param>
    /// <param name="routedEvent">The routed event identifier.</param>
    /// <param name="handler">The class handler delegate.</param>
#nullable disable annotations
    public static void RegisterClassHandler(Type classType, RoutedEvent routedEvent, Delegate handler)
#nullable restore annotations
        => RegisterClassHandler(classType, routedEvent, handler, false);

    /// <summary>Registers a class handler, optionally including handled events.</summary>
    /// <param name="classType">The class declaring class handling.</param>
    /// <param name="routedEvent">The routed event identifier.</param>
    /// <param name="handler">The class handler delegate.</param>
    /// <param name="handledEventsToo">Whether already handled events invoke this handler.</param>
#nullable disable annotations
    public static void RegisterClassHandler(Type classType, RoutedEvent routedEvent, Delegate handler, bool handledEventsToo)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(classType);
        ArgumentNullException.ThrowIfNull(routedEvent);
        ArgumentNullException.ThrowIfNull(handler);
        if (!typeof(UIElement).IsAssignableFrom(classType) && !typeof(ContentElement).IsAssignableFrom(classType) && !typeof(UIElement3D).IsAssignableFrom(classType))
        {
            throw new ArgumentException("The class must derive from UIElement or ContentElement.", nameof(classType));
        }

        if (routedEvent.HandlerType is not null && handler.GetType() != routedEvent.HandlerType && handler is not RoutedEventHandler)
        {
            throw new ArgumentException("The handler must match the event's handler type or be a RoutedEventHandler.", nameof(handler));
        }

        var invoke = UIElement.CreateClassHandlerInvoker(handler.GetType());
        lock (RegistryLock)
        {
            ref var events = ref Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(ClassHandlers, classType, out _);
            events ??= [];
            ref var registrations = ref Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(events, routedEvent, out _);
            registrations ??= [];
            foreach (var entry in handler.GetInvocationList())
            {
                EventHandler<RoutedEventArgs> adapter = (sender, e) => invoke(entry, sender!, e);
                registrations.Add(new(entry, adapter, handledEventsToo));
            }

            Volatile.Write(ref _snapshotCache, new());
        }
    }

    /// <summary>Snapshots class handlers from the concrete type through its base classes.</summary>
    /// <param name="classType">The route element's concrete type.</param>
    /// <param name="routedEvent">The routed event identifier.</param>
    /// <returns>Registrations in derived-before-base and registration order.</returns>
    internal static ClassHandlerRegistration[] GetClassHandlers(Type classType, RoutedEvent routedEvent)
    {
        var cache = Volatile.Read(ref _snapshotCache);
        if (cache.TryGetValue((classType, routedEvent), out var cached))
        {
            return cached;
        }

        var snapshot = BuildClassHandlers(classType, routedEvent);
        cache[(classType, routedEvent)] = snapshot;
        return snapshot;
    }

    /// <summary>Flattens the registrations of the concrete type and its base classes.</summary>
    /// <param name="classType">The route element's concrete type.</param>
    /// <param name="routedEvent">The routed event identifier.</param>
    /// <returns>Registrations in derived-before-base and registration order.</returns>
    private static ClassHandlerRegistration[] BuildClassHandlers(Type classType, RoutedEvent routedEvent)
    {
        lock (RegistryLock)
        {
            var result = new List<ClassHandlerRegistration>();
            for (var current = classType; current is not null; current = current.BaseType)
            {
                if (ClassHandlers.TryGetValue(current, out var events) && events.TryGetValue(routedEvent, out var registrations))
                {
                    result.AddRange(registrations);
                }
            }

            return result.ToArray();
        }
    }

    /// <summary>Retains each original delegate, its invocation adapter and handled-event eligibility.</summary>
    /// <param name="Handler">The original invocation-list entry.</param>
    /// <param name="Adapter">The typed invocation adapter.</param>
    /// <param name="HandledEventsToo">Whether handled events invoke this entry.</param>
    internal readonly record struct ClassHandlerRegistration(Delegate Handler, EventHandler<RoutedEventArgs> Adapter, bool HandledEventsToo);
}
