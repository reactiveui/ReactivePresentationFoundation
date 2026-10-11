// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/UIElement.cs.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Windows.Automation;
using System.Windows.Input;
using MS.Internal;

namespace System.Windows;

/// <summary>Takes part in the synchronized input of automation clients.</summary>
public partial class UIElement
{
    /// <summary>Adds a handler that notes the opportunity to handle input, when this element listens to synchronized input.</summary>
    /// <param name="route">The route that collects the handlers of this element.</param>
    /// <param name="routedEvent">The routed event.</param>
    internal void AddSynchronizedInputPreOpportunityHandler(SynchronizedInputRoute route, RoutedEvent? routedEvent)
    {
        if (!InputManager.IsSynchronizedInput)
        {
            return;
        }

        if (SynchronizedInputHelper.IsListening(this, routedEvent))
        {
            route.Add(this, SynchronizedInputPreOpportunityHandler, false);
            return;
        }

        AddSynchronizedInputPreOpportunityHandlerCore(route, routedEvent);
    }

    /// <summary>Adds a handler that notes that this element handled the input, or else the handler of the parent that listens, when this element listens to synchronized input.</summary>
    /// <param name="route">The route that collects the handlers of this element.</param>
    /// <param name="routedEvent">The routed event.</param>
    internal void AddSynchronizedInputPostOpportunityHandler(SynchronizedInputRoute route, RoutedEvent? routedEvent)
    {
        if (!InputManager.IsSynchronizedInput)
        {
            return;
        }

        if (SynchronizedInputHelper.IsListening(this, routedEvent))
        {
            route.Add(this, SynchronizedInputPostOpportunityHandler, true);
            return;
        }

        SynchronizedInputHelper.AddParentPreOpportunityHandler(this, route, routedEvent);
    }

    /// <summary>Called by an automation peer: makes this element the one that listens for synchronized input.</summary>
    /// <param name="inputType">The input type to wait for.</param>
    /// <returns>Whether listening started, which it does not when the input manager is in synchronized input mode already.</returns>
    internal bool StartListeningSynchronizedInput(SynchronizedInputType inputType)
    {
        if (InputManager.IsSynchronizedInput)
        {
            return false;
        }

        _ = InputManager.StartListeningSynchronizedInput(this, inputType);
        return true;
    }

    /// <summary>Adds the pre-opportunity handler of a parent that acts for this element, such as the templated parent of a framework element.</summary>
    /// <param name="route">The route that collects the handlers of this element.</param>
    /// <param name="routedEvent">The routed event.</param>
    internal virtual void AddSynchronizedInputPreOpportunityHandlerCore(SynchronizedInputRoute route, RoutedEvent? routedEvent)
    {
    }

    /// <summary>Notes that this element had the opportunity to handle the input, before its class and instance handlers run.</summary>
    /// <param name="sender">The element.</param>
    /// <param name="args">The event data.</param>
    private static void SynchronizedInputPreOpportunityHandler(object sender, RoutedEventArgs args) => SynchronizedInputHelper.PreOpportunityHandler(sender, args);

    /// <summary>Notes that this element handled the input, after its class and instance handlers ran.</summary>
    /// <param name="sender">The element.</param>
    /// <param name="args">The event data.</param>
    private static void SynchronizedInputPostOpportunityHandler(object sender, RoutedEventArgs args)
    {
        if (!args.Handled || InputManager.SynchronizedInputState != SynchronizedInputStates.HadOpportunity)
        {
            return;
        }

        SynchronizedInputHelper.PostOpportunityHandler(sender, args);
    }
}
