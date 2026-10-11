// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/SynchronizedInputHelper.cs.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;

namespace MS.Internal;

/// <summary>Maps the synchronized input of an automation client to routed events and reports how the input was handled.</summary>
internal static class SynchronizedInputHelper
{
    /// <summary>Gets the parent of an element that is used to traverse the UI element tree.</summary>
    /// <param name="o">The element.</param>
    /// <returns>The parent, or null.</returns>
    internal static DependencyObject? GetUIParentCore(DependencyObject o) => o switch
    {
        UIElement element => element.GetUIParentCore(),
        ContentElement content => content.GetUIParentCore(),
        UIElement3D element3D => element3D.GetUIParentCore(),
        _ => null,
    };

    /// <summary>Tells whether an event is one of the input events that synchronized input maps.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <returns>Whether the event is a key, text or mouse button event of the bubbling kind.</returns>
    internal static bool IsMappedEvent(RoutedEvent? routedEvent) =>
        ReferenceEquals(routedEvent, Keyboard.KeyUpEvent) ||
        ReferenceEquals(routedEvent, Keyboard.KeyDownEvent) ||
        ReferenceEquals(routedEvent, TextCompositionManager.TextInputEvent) ||
        ReferenceEquals(routedEvent, Mouse.MouseDownEvent) ||
        ReferenceEquals(routedEvent, Mouse.MouseUpEvent);

    /// <summary>Gets the input type that completes an input type, such as the key up of a key down.</summary>
    /// <param name="inputType">The input type.</param>
    /// <returns>The paired input type, or key down when the type has none.</returns>
    internal static SynchronizedInputType GetPairedInputType(SynchronizedInputType inputType) => inputType switch
    {
        SynchronizedInputType.KeyDown => SynchronizedInputType.KeyUp,
        SynchronizedInputType.MouseLeftButtonDown => SynchronizedInputType.MouseLeftButtonUp,
        SynchronizedInputType.MouseLeftButtonUp => SynchronizedInputType.MouseLeftButtonDown,
        SynchronizedInputType.MouseRightButtonDown => SynchronizedInputType.MouseRightButtonUp,
        SynchronizedInputType.MouseRightButtonUp => SynchronizedInputType.MouseRightButtonDown,
        _ => SynchronizedInputType.KeyDown,
    };

    /// <summary>Tells whether the input manager listens for an event.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <returns>Whether the event is one the listening element waits for.</returns>
    internal static bool IsListening(RoutedEvent? routedEvent) => Contains(InputManager.SynchronizedInputEvents, routedEvent);

    /// <summary>Tells whether an element is the one that listens for an event.</summary>
    /// <param name="o">The element.</param>
    /// <param name="routedEvent">The routed event.</param>
    /// <returns>Whether the element is the listening element and waits for the event.</returns>
    internal static bool IsListening(DependencyObject? o, RoutedEvent? routedEvent) =>
        ReferenceEquals(InputManager.ListeningElement, o) && Contains(InputManager.SynchronizedInputEvents, routedEvent);

    /// <summary>Tells whether an array of routed events holds an event.</summary>
    /// <param name="events">The events, or null.</param>
    /// <param name="routedEvent">The event to look for.</param>
    /// <returns>Whether the event is in the array.</returns>
    internal static bool Contains(RoutedEvent[]? events, RoutedEvent? routedEvent) => events is not null && Array.IndexOf(events, routedEvent) >= 0;

    /// <summary>Tells whether listening continues after the event, which it does for a key down because a text input follows it.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <returns>Whether listening continues.</returns>
    internal static bool ShouldContinueListening(RoutedEvent? routedEvent) => ReferenceEquals(routedEvent, Keyboard.KeyDownEvent);

    /// <summary>Collects the synchronized input handlers that belong to one element of an event route.</summary>
    /// <param name="element">The element.</param>
    /// <param name="routedEvent">The routed event.</param>
    /// <returns>The handlers, or null when the element needs none.</returns>
    internal static SynchronizedInputRoute? Collect(DependencyObject element, RoutedEvent? routedEvent)
    {
        SynchronizedInputRoute route = new();
        AddPreOpportunityHandler(element, route, routedEvent);
        route.BeginAfterPhase();
        AddPostOpportunityHandler(element, route, routedEvent);
        return route.IsEmpty ? null : route;
    }

    /// <summary>Tells whether the end of the awaited input is reported after the input that follows, as for a key down and for a mouse button.</summary>
    /// <param name="routedEvent">The routed event the listening element waited for.</param>
    /// <returns>Whether the report is queued rather than made at once.</returns>
    internal static bool ShouldContinueAfterAwaited(RoutedEvent? routedEvent) =>
        ShouldContinueListening(routedEvent) || ReferenceEquals(routedEvent, Mouse.MouseDownEvent) || ReferenceEquals(routedEvent, Mouse.MouseUpEvent) ||
        ReferenceEquals(routedEvent, UIElement.MouseLeftButtonDownEvent) || ReferenceEquals(routedEvent, UIElement.MouseLeftButtonUpEvent) ||
        ReferenceEquals(routedEvent, UIElement.MouseRightButtonDownEvent) || ReferenceEquals(routedEvent, UIElement.MouseRightButtonUpEvent);

    /// <summary>Adds a pre-opportunity handler for the logical parent of an element when it differs from the visual parent, which covers templated elements.</summary>
    /// <param name="o">The element.</param>
    /// <param name="route">The route that collects the handler.</param>
    /// <param name="routedEvent">The routed event.</param>
    internal static void AddParentPreOpportunityHandler(DependencyObject o, SynchronizedInputRoute route, RoutedEvent? routedEvent)
    {
        // If the logical parent is different from the visual parent the handler is added on behalf of the parent. Then an event that
        // one of the visual children of a template handles counts as handled by the templated parent.
        var visualParent = GetVisualUIParent(o);
        var logicalParent = GetUIParentCore(o);
        if (logicalParent is null || ReferenceEquals(logicalParent, visualParent))
        {
            return;
        }

        AddPreOpportunityHandler(logicalParent, route, routedEvent);
    }

    /// <summary>Notes that the element had the opportunity to handle the input.</summary>
    /// <param name="sender">The element.</param>
    /// <param name="args">The event data.</param>
    internal static void PreOpportunityHandler(object sender, RoutedEventArgs args)
    {
        if (!IsAwaitedInput(args))
        {
            return;
        }

        InputManager.SynchronizedInputState = SynchronizedInputStates.HadOpportunity;
    }

    /// <summary>Notes that the element handled the input, after all class and instance handlers ran.</summary>
    /// <param name="sender">The element.</param>
    /// <param name="args">The event data.</param>
    internal static void PostOpportunityHandler(object sender, RoutedEventArgs args)
    {
        if (!IsAwaitedInput(args))
        {
            return;
        }

        InputManager.SynchronizedInputState = SynchronizedInputStates.Handled;
    }

    /// <summary>Gets the routed events that an input type of an automation client stands for.</summary>
    /// <param name="inputType">The input type.</param>
    /// <returns>The routed events, or null for an input type that is not valid.</returns>
    internal static RoutedEvent[]? MapInputTypeToRoutedEvents(SynchronizedInputType inputType) => inputType switch
    {
        SynchronizedInputType.KeyUp => [Keyboard.KeyUpEvent],
        SynchronizedInputType.KeyDown => [Keyboard.KeyDownEvent, TextCompositionManager.TextInputEvent],
        SynchronizedInputType.MouseLeftButtonDown => [Mouse.MouseDownEvent, UIElement.MouseLeftButtonDownEvent],
        SynchronizedInputType.MouseRightButtonDown => [Mouse.MouseDownEvent, UIElement.MouseRightButtonDownEvent],
        SynchronizedInputType.MouseLeftButtonUp => [Mouse.MouseUpEvent, UIElement.MouseLeftButtonUpEvent],
        SynchronizedInputType.MouseRightButtonUp => [Mouse.MouseUpEvent, UIElement.MouseRightButtonUpEvent],
        _ => null,
    };

    /// <summary>Raises the automation event that tells how the input that the listening element waited for ended.</summary>
    internal static void RaiseAutomationEvents()
    {
        var peer = InputManager.ListeningElement switch
        {
            UIElement element => element.GetAutomationPeer(),
            ContentElement content => content.GetAutomationPeer(),
            UIElement3D element3D => element3D.GetAutomationPeer(),
            _ => null,
        };
        RaiseAutomationEvent(peer);
    }

    /// <summary>Raises the automation event for the state of the synchronized input.</summary>
    /// <param name="peer">The peer of the listening element, or null.</param>
    internal static void RaiseAutomationEvent(AutomationPeer? peer)
    {
        if (peer is null)
        {
            return;
        }

        var automationEvent = InputManager.SynchronizedInputState switch
        {
            SynchronizedInputStates.Handled => AutomationEvents.InputReachedTarget,
            SynchronizedInputStates.Discarded => AutomationEvents.InputDiscarded,
            _ => AutomationEvents.InputReachedOtherElement,
        };
        peer.RaiseAutomationEvent(automationEvent);
    }

    /// <summary>Tells whether the listened input type is a button event of a mouse button.</summary>
    /// <param name="button">The button that changed.</param>
    /// <returns>Whether the input type is a down or up event of the button.</returns>
    private static bool IsListeningForButton(MouseButton button) => button switch
    {
        MouseButton.Left => InputManager.SynchronizeInputType is SynchronizedInputType.MouseLeftButtonDown or SynchronizedInputType.MouseLeftButtonUp,
        MouseButton.Right => InputManager.SynchronizeInputType is SynchronizedInputType.MouseRightButtonDown or SynchronizedInputType.MouseRightButtonUp,
        _ => false,
    };

    /// <summary>Tells whether an event is the input that the listening element waits for, which for a mouse button is a button of the awaited side.</summary>
    /// <param name="args">The event data.</param>
    /// <returns>Whether the event is a key or text input, or a mouse button event of the awaited side.</returns>
    private static bool IsAwaitedInput(RoutedEventArgs args) =>
        args is KeyboardEventArgs or TextCompositionEventArgs || (args is MouseButtonEventArgs mouseArgs && IsListeningForButton(mouseArgs.ChangedButton));

    /// <summary>Adds the handler that runs before the handlers of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="route">The route that collects the handler.</param>
    /// <param name="routedEvent">The routed event.</param>
    private static void AddPreOpportunityHandler(DependencyObject element, SynchronizedInputRoute route, RoutedEvent? routedEvent)
    {
        if (element is UIElement uiElement)
        {
            uiElement.AddSynchronizedInputPreOpportunityHandler(route, routedEvent);
            return;
        }

        if (element is ContentElement contentElement)
        {
            contentElement.AddSynchronizedInputPreOpportunityHandler(route, routedEvent);
            return;
        }

        (element as UIElement3D)?.AddSynchronizedInputPreOpportunityHandler(route, routedEvent);
    }

    /// <summary>Adds the handler that runs after the handlers of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="route">The route that collects the handler.</param>
    /// <param name="routedEvent">The routed event.</param>
    private static void AddPostOpportunityHandler(DependencyObject element, SynchronizedInputRoute route, RoutedEvent? routedEvent)
    {
        if (element is UIElement uiElement)
        {
            uiElement.AddSynchronizedInputPostOpportunityHandler(route, routedEvent);
            return;
        }

        if (element is ContentElement contentElement)
        {
            contentElement.AddSynchronizedInputPostOpportunityHandler(route, routedEvent);
            return;
        }

        (element as UIElement3D)?.AddSynchronizedInputPostOpportunityHandler(route, routedEvent);
    }

    /// <summary>Gets the nearest element above an element in the visual tree.</summary>
    /// <param name="o">The element.</param>
    /// <returns>The element, or null when the element is not a visual or has no element above it.</returns>
    private static DependencyObject? GetVisualUIParent(DependencyObject o)
    {
        if (o is UIElement element)
        {
            for (var parent = element.ParentVisual; parent is not null; parent = parent.ParentVisual)
            {
                if (parent is UIElement ancestor)
                {
                    return ancestor;
                }
            }

            return null;
        }

        return o is UIElement3D element3D ? element3D.GetUIParentCore() : null;
    }
}
