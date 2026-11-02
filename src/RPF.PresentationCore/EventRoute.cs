// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;

namespace System.Windows;

#nullable disable annotations

/// <summary>Collects the handlers that a routed event visits, along with the branch nodes the route passes through.</summary>
public sealed class EventRoute
{
    /// <summary>Stores the handlers the route visits, in the order they were added.</summary>
    private readonly List<RouteItem> _items = [];

    /// <summary>Stores the branch nodes the route is passing through, the most recent on top.</summary>
    private readonly Stack<BranchNode> _branches = new();

    /// <summary>Stores the routed event the route belongs to.</summary>
    private readonly RoutedEvent _routedEvent;

    /// <summary>Initializes a new instance of the <see cref="EventRoute"/> class for a routed event.</summary>
    /// <param name="routedEvent">The routed event the route belongs to.</param>
    public EventRoute(RoutedEvent routedEvent)
    {
        ArgumentNullException.ThrowIfNull(routedEvent);
        _routedEvent = routedEvent;
    }

    /// <summary>Gets the routed event the route belongs to.</summary>
    internal RoutedEvent RoutedEvent => _routedEvent;

    /// <summary>Adds a handler to the route.</summary>
    /// <param name="target">The object the handler belongs to, which must not be null.</param>
    /// <param name="handler">The handler to add, which must not be null.</param>
    /// <param name="handledEventsToo">Whether the handler also receives events that are already handled.</param>
    public void Add(object target, Delegate handler, bool handledEventsToo)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(handler);
        _items.Add(new(target, handler, handledEventsToo));
    }

    /// <summary>Gets the branch node that the route is currently passing through, without removing it.</summary>
    /// <returns>The branch node, or null when the route is not passing through one.</returns>
    public object PeekBranchNode() => _branches.Count == 0 ? null : _branches.Peek().Node;

    /// <summary>Gets the source of the branch node that the route is currently passing through, without removing it.</summary>
    /// <returns>The source, or null when the route is not passing through a branch.</returns>
    public object PeekBranchSource() => _branches.Count == 0 ? null : _branches.Peek().Source;

    /// <summary>Removes and returns the branch node that the route is currently passing through.</summary>
    /// <returns>The branch node, or null when the route is not passing through one.</returns>
    public object PopBranchNode() => _branches.Count == 0 ? null : _branches.Pop().Node;

    /// <summary>Records that the route is passing through a branch node.</summary>
    /// <param name="node">The branch node.</param>
    /// <param name="source">The source of the branch node.</param>
    public void PushBranchNode(object node, object source) => _branches.Push(new(node, source));

    /// <summary>Stores a handler of the route with its target and the events it accepts.</summary>
    /// <param name="Target">The object the handler belongs to.</param>
    /// <param name="Handler">The handler.</param>
    /// <param name="HandledEventsToo">Whether the handler also receives events that are already handled.</param>
    private readonly record struct RouteItem(object Target, Delegate Handler, bool HandledEventsToo);

    /// <summary>Stores a branch node and its source.</summary>
    /// <param name="Node">The branch node.</param>
    /// <param name="Source">The source of the branch node.</param>
    private readonly record struct BranchNode(object Node, object Source);
}

#nullable restore annotations
