// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Input/KeyboardNavigation.cs.
using System.Windows.Interop;

namespace System.Windows.Input;

/// <summary>Hands focus over to the keyboard input sinks that host other input, and to the host around a presentation source.</summary>
public sealed partial class KeyboardNavigation
{
    /// <summary>Tells whether a request that left a presentation source may be handed to the host around it.</summary>
    /// <param name="currentElement">The element focus moves from.</param>
    /// <param name="request">The request.</param>
    /// <returns>False for a directional request from inside a container that contains or cycles the focus, true otherwise.</returns>
    private static bool ShouldNavigateOutsidePresentationSource(DependencyObject currentElement, TraversalRequest request)
    {
        if (request.FocusNavigationDirection is not (FocusNavigationDirection.Left or FocusNavigationDirection.Right or FocusNavigationDirection.Up or FocusNavigationDirection.Down))
        {
            return true;
        }

        var property = DirectionalNavigationProperty;
        DependencyObject parent;
        while (!ReferenceEquals(parent = GetGroupParent(currentElement, property), currentElement))
        {
            if (GetMode(parent, property) is KeyboardNavigationMode.Contained or KeyboardNavigationMode.Cycle)
            {
                return false;
            }

            currentElement = parent;
        }

        return true;
    }

    /// <summary>Offers a request to the host around the presentation source of an element, when the source is a keyboard input sink with a site.</summary>
    /// <param name="currentElement">The element focus moves from.</param>
    /// <param name="request">The request.</param>
    /// <param name="fromProcessInput">Whether the request comes straight from a Tab key that the input manager processed.</param>
    /// <param name="shouldCycle">Receives whether focus should wrap around when the host takes none, which an <see cref="IAvalonAdapter"/> site decides for Tab.</param>
    /// <returns>Whether the host took focus.</returns>
    private static bool NavigateOutsidePresentationSource(DependencyObject currentElement, TraversalRequest request, bool fromProcessInput, ref bool shouldCycle)
    {
        if (ContainingVisual(currentElement) is not { } visual ||
            PresentationSource.FromVisual(visual) is not IKeyboardInputSink { KeyboardInputSite: { } site } ||
            !ShouldNavigateOutsidePresentationSource(currentElement, request))
        {
            return false;
        }

        return fromProcessInput && site is IAvalonAdapter adapter ? adapter.OnNoMoreTabStops(request, ref shouldCycle) : site.OnNoMoreTabStops(request);
    }

    /// <summary>Offers a request to the host around the presentation source when the end of the tab order was passed, and tells whether the request ends there.</summary>
    /// <param name="currentElement">The element focus moves from.</param>
    /// <param name="request">The request.</param>
    /// <param name="fromProcessInputTabKey">Whether the request comes straight from a Tab key that the input manager processed.</param>
    /// <param name="navigated">Receives whether the host took focus, which is the result of the request when it ends.</param>
    /// <returns>Whether the request ends: the host took focus, or its site said that focus must not wrap around.</returns>
    private static bool TryLeavePresentationSource(DependencyObject currentElement, TraversalRequest request, bool fromProcessInputTabKey, out bool navigated)
    {
        var shouldCycle = true;
        navigated = NavigateOutsidePresentationSource(currentElement, request, fromProcessInputTabKey, ref shouldCycle);
        return navigated || !shouldCycle;
    }

    /// <summary>Continues a request that found no element: a host around the presentation source may take it, and Tab wraps around to the other end of the tab order.</summary>
    /// <param name="currentElement">The element focus moves from.</param>
    /// <param name="request">The request.</param>
    /// <param name="fromProcessInputTabKey">Whether the request comes straight from a Tab key that the input manager processed.</param>
    /// <returns>Whether focus moved.</returns>
    private bool NavigateWithoutTarget(DependencyObject currentElement, TraversalRequest request, bool fromProcessInputTabKey)
    {
        var direction = request.FocusNavigationDirection;
        if (request.Wrapped || direction is FocusNavigationDirection.First or FocusNavigationDirection.Last)
        {
            return false;
        }

        if (TryLeavePresentationSource(currentElement, request, fromProcessInputTabKey, out var navigated))
        {
            return navigated;
        }

        if (direction is not (FocusNavigationDirection.Next or FocusNavigationDirection.Previous) || ContainingVisual(currentElement) is not { } visual)
        {
            return false;
        }

        var edge = direction == FocusNavigationDirection.Next ? FocusNavigationDirection.First : FocusNavigationDirection.Last;
        return Navigate(Root(visual), new(edge), Keyboard.Modifiers, firstElement: null);
    }

    /// <summary>Hands focus to a sink that is the next stop, and tries the stop behind it when the sink takes none.</summary>
    /// <param name="nextTab">The element that is the sink.</param>
    /// <param name="sink">The sink.</param>
    /// <param name="request">The request.</param>
    /// <param name="modifiers">The modifier keys that are down.</param>
    /// <param name="firstElement">The first sink that was tried by the request, or null.</param>
    /// <returns>Whether a sink or a later stop took focus.</returns>
    private bool NavigateIntoSink(DependencyObject nextTab, IKeyboardInputSink sink, TraversalRequest request, ModifierKeys modifiers, DependencyObject? firstElement)
    {
        var direction = request.FocusNavigationDirection;
        var inner = direction switch
        {
            FocusNavigationDirection.First or FocusNavigationDirection.Next => new TraversalRequest(FocusNavigationDirection.First),
            FocusNavigationDirection.Last or FocusNavigationDirection.Previous => new TraversalRequest(FocusNavigationDirection.Last),
            _ => new TraversalRequest(direction) { Wrapped = true },
        };
        var traversed = sink.TabInto(inner);
        return traversed || (!ReferenceEquals(firstElement, nextTab) && Navigate(nextTab, request, modifiers, firstElement ?? nextTab));
    }
}
