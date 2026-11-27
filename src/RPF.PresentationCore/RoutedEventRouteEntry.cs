// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Retains a route target and its complete pre-dispatch handler snapshots.</summary>
internal readonly record struct RoutedEventRouteEntry
{
    /// <summary>The cleared route list of the previous dispatch on this thread, reused to avoid one list allocation per raised event.</summary>
    [ThreadStatic]
    private static List<RoutedEventRouteEntry>? _pooledRoute;

    /// <summary>The target reported as the handler sender.</summary>
    private readonly DependencyObject _element;

    /// <summary>The class registrations captured for this target's hierarchy.</summary>
    private readonly EventManager.ClassHandlerRegistration[] _classHandlers;

    /// <summary>The instance registrations captured for this target.</summary>
    private readonly RoutedEventHandlerRegistration[] _handlers;

    /// <summary>The synchronized input handlers of this target, or null when the input manager is not in synchronized input mode.</summary>
    private readonly MS.Internal.SynchronizedInputRoute? _synchronizedInput;

    /// <summary>Initializes a new instance of the <see cref="RoutedEventRouteEntry"/> struct.</summary>
    /// <param name="element">The route target.</param>
    /// <param name="classHandlers">The class-handler snapshot.</param>
    /// <param name="handlers">The instance-handler snapshot.</param>
    internal RoutedEventRouteEntry(DependencyObject element, EventManager.ClassHandlerRegistration[] classHandlers, RoutedEventHandlerRegistration[] handlers)
        : this(element, classHandlers, handlers, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RoutedEventRouteEntry"/> struct with synchronized input handlers.</summary>
    /// <param name="element">The route target.</param>
    /// <param name="classHandlers">The class-handler snapshot.</param>
    /// <param name="handlers">The instance-handler snapshot.</param>
    /// <param name="synchronizedInput">The synchronized input handlers of the target, or null.</param>
    private RoutedEventRouteEntry(
        DependencyObject element,
        EventManager.ClassHandlerRegistration[] classHandlers,
        RoutedEventHandlerRegistration[] handlers,
        MS.Internal.SynchronizedInputRoute? synchronizedInput)
    {
        _element = element;
        _classHandlers = classHandlers;
        _handlers = handlers;
        _synchronizedInput = synchronizedInput;
    }

    /// <summary>Captures a content-parent chain followed by contiguous visual UIElement parents.</summary>
    /// <param name="source">The element raising the event.</param>
    /// <param name="routedEvent">The routed event identifier.</param>
    /// <returns>The complete route in dispatch order.</returns>
    internal static List<RoutedEventRouteEntry> CaptureRoute(DependencyObject source, RoutedEvent? routedEvent)
    {
        var route = _pooledRoute ?? [];
        _pooledRoute = null;
        var cycle = new CycleDetector(source);
        for (DependencyObject? current = source; current is ContentElement or UIElement or UIElement3D;)
        {
            current.VerifyAccess();
            route.Add(CaptureEntry(current, routedEvent));
            if (routedEvent?.RoutingStrategy == RoutingStrategy.Direct)
            {
                break;
            }

            current = GetNextRouteElement(current, routedEvent);
            cycle.Advance(current);
        }

        if (routedEvent?.RoutingStrategy == RoutingStrategy.Tunnel)
        {
            route.Reverse();
        }

        return route;
    }

    /// <summary>Returns a route list that has been dispatched so the next dispatch on this thread can reuse it.</summary>
    /// <param name="route">The list returned by <see cref="CaptureRoute"/>.</param>
    internal static void ReleaseRoute(List<RoutedEventRouteEntry> route)
    {
        route.Clear();
        _pooledRoute = route;
    }

    /// <summary>Gets the drag route parent for non-input feedback cleanup.</summary>
    /// <param name="current">The current feedback element.</param>
    /// <returns>The next drag route element, or null.</returns>
    internal static DependencyObject? GetDragFeedbackParent(DependencyObject current) => GetNextRouteElement(current, DragDrop.DragLeaveEvent);

    /// <summary>Gets a copy of this entry that also runs synchronized input handlers.</summary>
    /// <param name="route">The synchronized input handlers of the target, or null.</param>
    /// <returns>The entry with the handlers.</returns>
    internal RoutedEventRouteEntry WithSynchronizedInput(MS.Internal.SynchronizedInputRoute? route) => new(_element, _classHandlers, _handlers, route);

    /// <summary>Invokes the input hook, class handlers and instance handlers for this target.</summary>
    /// <param name="e">The routed event data.</param>
    internal void InvokeHandlers(RoutedEventArgs e)
    {
        _synchronizedInput?.InvokeBefore(e);
        InvokeRegistered(e);
        _synchronizedInput?.InvokeAfter(e);
    }

    /// <summary>Captures the handlers of one target, with the synchronized input handlers while the input manager is in that mode.</summary>
    /// <param name="current">The route target.</param>
    /// <param name="routedEvent">The routed event identifier.</param>
    /// <returns>The entry of the target.</returns>
    private static RoutedEventRouteEntry CaptureEntry(DependencyObject current, RoutedEvent? routedEvent)
    {
        var captured = current switch
        {
            UIElement visual => visual.CaptureRouteEntry(routedEvent),
            UIElement3D visual3D => visual3D.CaptureRouteEntry(routedEvent),
            _ => ((ContentElement)current).CaptureRouteEntry(routedEvent),
        };
        return Input.InputManager.IsSynchronizedInput ? captured.WithSynchronizedInput(MS.Internal.SynchronizedInputHelper.Collect(current, routedEvent)) : captured;
    }

    /// <summary>Gets the next route target using the event's required ancestry contract.</summary>
    /// <param name="current">The current route target.</param>
    /// <param name="routedEvent">The routed event identity.</param>
    /// <returns>The next input element, or null.</returns>
    private static DependencyObject? GetNextRouteElement(DependencyObject current, RoutedEvent? routedEvent)
    {
        return IsLogicalFocusEvent(routedEvent)
            ? GetLogicalFocusParent(current)
            : current switch
            {
                ContentElement content => ContentOperations.GetParent(content) ?? content.GetRoutedEventParent(),
                UIElement3D visual3D => visual3D.GetUIParentCore(),
                _ => GetVisualOrLogicalParent((UIElement)current),
            };
    }

    /// <summary>
    /// Gets the element a route continues with above an element: its visual parent, and where the visual tree ends, the parent the
    /// element reports itself, which for a framework element is its logical parent. That is how an event raised inside a popup
    /// reaches the popup and the elements above it, as in WPF.
    /// </summary>
    /// <param name="element">The current route target.</param>
    /// <returns>The next route target, or null.</returns>
    private static DependencyObject? GetVisualOrLogicalParent(UIElement element)
    {
        if (element.ParentVisual is null)
        {
            return element.GetUIParentCore() ?? GetHostingElement(element);
        }

        // As WPF does, a visual that is no element, such as the container of a document page, is passed over.
        for (var parent = element.ParentVisual; parent is not null; parent = parent.ParentVisual)
        {
            if (parent is UIElement ancestor)
            {
                return ancestor;
            }
        }

        return null;
    }

    /// <summary>Finds the element that shows the surface hosting the root visual of a route, so that events raised on a hosted element reach the viewport and its ancestors.</summary>
    /// <param name="element">The root of a hosted visual, or any element without a visual parent.</param>
    /// <returns>The nearest element above the viewport that shows the surface, or null when the element is not hosted.</returns>
    private static UIElement? GetHostingElement(UIElement element)
    {
        for (var parent = element.InputParentVisual; parent is not null; parent = parent.InputParentVisual)
        {
            if (parent is UIElement ancestor)
            {
                return ancestor;
            }
        }

        return null;
    }

    /// <summary>Checks whether an event follows logical-first focus ancestry.</summary>
    /// <param name="routedEvent">The event to classify.</param>
    /// <returns>Whether logical-first ancestry is required.</returns>
    private static bool IsLogicalFocusEvent(RoutedEvent? routedEvent) =>
        ReferenceEquals(routedEvent, Input.FocusManager.GotFocusEvent) || ReferenceEquals(routedEvent, Input.FocusManager.LostFocusEvent);

    /// <summary>Finds the next input element through content, logical and transparent visual ancestry.</summary>
    /// <param name="current">The current route target.</param>
    /// <returns>The next supported route target, or null.</returns>
    private static DependencyObject? GetLogicalFocusParent(DependencyObject current)
    {
        DependencyObject? parent = current switch
        {
            ContentElement content => ContentOperations.GetParent(content) ?? Media.Visual.GetParentContext(current) ?? content.GetRoutedEventParent(),
            UIElement3D visual3D => visual3D.GetUIParentCore(),
            _ => Media.Visual.GetParentContext(current),
        };
        var visited = new HashSet<DependencyObject>(ReferenceEqualityComparer.Instance);
        while (parent is not null && parent is not ContentElement and not UIElement and not UIElement3D)
        {
            if (!visited.Add(parent))
            {
                throw new InvalidOperationException("The routed event parent chain contains a cycle.");
            }

            parent = Media.Visual.GetParentContext(parent);
        }

        return parent;
    }

    /// <summary>Invokes the input hook and the registered class and instance handlers of this target.</summary>
    /// <param name="e">The routed event data.</param>
    private void InvokeRegistered(RoutedEventArgs e)
    {
        if (_element is UIElement visual && !e.Handled)
        {
            visual.InvokeRoutedInputHook(e);
        }

        foreach (var registration in _classHandlers)
        {
            if (!e.Handled || registration.HandledEventsToo)
            {
                e.InvokeHandler(registration.Handler, _element, registration.Adapter);
            }
        }

        foreach (var registration in _handlers)
        {
            if (!e.Handled || registration.HandledEventsToo)
            {
                e.InvokeHandler(registration.OriginalHandler, _element, registration.Handler);
            }
        }
    }

    /// <summary>Detects a repeated element of the route chain in constant space by remembering one earlier element and moving it at doubling intervals.</summary>
    private struct CycleDetector
    {
        /// <summary>The earlier element the following elements are compared with.</summary>
        private DependencyObject? _marker;

        /// <summary>The number of elements passed since the marker moved.</summary>
        private int _steps;

        /// <summary>The number of elements to pass before the marker moves again.</summary>
        private int _span;

        /// <summary>Initializes a new instance of the <see cref="CycleDetector"/> struct.</summary>
        /// <param name="start">The first element of the chain.</param>
        internal CycleDetector(DependencyObject start)
        {
            _marker = start;
            _steps = 0;
            _span = 1;
        }

        /// <summary>Records the next element of the chain.</summary>
        /// <param name="next">The element the chain continues with, or null at its end.</param>
        internal void Advance(DependencyObject? next)
        {
            if (next is not null && ReferenceEquals(next, _marker))
            {
                throw new InvalidOperationException("The routed event parent chain contains a cycle.");
            }

            _steps++;
            if (_steps < _span)
            {
                return;
            }

            _marker = next;
            _steps = 0;
            _span <<= 1;
        }
    }
}
