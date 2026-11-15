// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/MS/Internal/Automation/EventListener.cs.
using System.Windows.Automation;

namespace MS.Internal.Automation;

/// <summary>One handler a client registered, with the element and the part of the tree it listens to.</summary>
internal sealed class EventRegistration
{
    /// <summary>Initializes a new instance of the <see cref="EventRegistration"/> class.</summary>
    /// <param name="kind">The kind of handler.</param>
    /// <param name="eventId">The event, or null for property, structure and focus handlers.</param>
    /// <param name="element">The element the scope is relative to, or null for focus handlers.</param>
    /// <param name="scope">The part of the tree.</param>
    /// <param name="handler">The handler.</param>
    /// <param name="properties">The properties a property handler listens to.</param>
    internal EventRegistration(EventKind kind, AutomationEvent? eventId, AutomationElement? element, TreeScope scope, Delegate handler, AutomationProperty[]? properties)
    {
        Kind = kind;
        EventId = eventId;
        Element = element;
        Scope = scope;
        Handler = handler;
        Properties = properties;
    }

    /// <summary>Gets the kind of handler.</summary>
    internal EventKind Kind { get; }

    /// <summary>Gets the event.</summary>
    internal AutomationEvent? EventId { get; }

    /// <summary>Gets the element the scope is relative to.</summary>
    internal AutomationElement? Element { get; }

    /// <summary>Gets the part of the tree.</summary>
    internal TreeScope Scope { get; }

    /// <summary>Gets the handler.</summary>
    internal Delegate Handler { get; }

    /// <summary>Gets the properties a property handler listens to.</summary>
    internal AutomationProperty[]? Properties { get; }

    /// <summary>Determines whether a property handler listens to a property.</summary>
    /// <param name="property">The property.</param>
    /// <returns>True when it does.</returns>
    internal bool ListensTo(AutomationProperty property)
    {
        if (Properties is null)
        {
            return false;
        }

        for (var index = 0; index < Properties.Length; index++)
        {
            if (Properties[index].Id == property.Id)
            {
                return true;
            }
        }

        return false;
    }
}
