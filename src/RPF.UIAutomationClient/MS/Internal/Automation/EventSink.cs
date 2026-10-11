// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/MS/Internal/Automation/EventListener.cs.
using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace MS.Internal.Automation;

/// <summary>Receives what the providers of this process raise and calls the handlers whose element and scope contain the source.</summary>
internal sealed class EventSink : IAutomationInteropSink
{
    /// <summary>The object identifier of the client area, which focus events report.</summary>
    private const int ObjectIdClient = -4;

    /// <summary>The child identifier of the object itself.</summary>
    private const int ChildIdSelf = 0;

    /// <inheritdoc/>
    public bool ClientsAreListening => ClientEventManager.Snapshot().Length != 0;

    /// <inheritdoc/>
    public void Raise(IRawElementProviderSimple provider, AutomationEventArgs e)
    {
        AutomationElement? source = null;
        foreach (var registration in ClientEventManager.Snapshot())
        {
            if (!Wants(registration, provider, e))
            {
                continue;
            }

            source ??= AutomationElement.FromProvider(provider);
            Deliver(registration, source!, e);
        }
    }

    /// <summary>Determines whether a registration wants an event.</summary>
    /// <param name="registration">The registration.</param>
    /// <param name="provider">The provider that raised the event.</param>
    /// <param name="e">The event data.</param>
    /// <returns>True when the registration wants it.</returns>
    private static bool Wants(EventRegistration registration, IRawElementProviderSimple provider, AutomationEventArgs e) => registration.Kind switch
    {
        EventKind.Focus => e.EventId.Id == AutomationElementIdentifiers.AutomationFocusChangedEvent.Id,
        EventKind.Property => e is AutomationPropertyChangedEventArgs changed && registration.ListensTo(changed.Property) && InScope(registration, provider),
        EventKind.Structure => e is StructureChangedEventArgs && InScope(registration, provider),
        _ => e is not (AutomationPropertyChangedEventArgs or StructureChangedEventArgs) && e.EventId.Id == registration.EventId!.Id && InScope(registration, provider),
    };

    /// <summary>Calls the handler of a registration.</summary>
    /// <param name="registration">The registration.</param>
    /// <param name="source">The element that raised the event.</param>
    /// <param name="e">The event data.</param>
    private static void Deliver(EventRegistration registration, AutomationElement source, AutomationEventArgs e)
    {
        if (registration.Handler is AutomationFocusChangedEventHandler focus)
        {
            focus(source, new(ObjectIdClient, ChildIdSelf));
        }
        else if (registration.Handler is AutomationPropertyChangedEventHandler property)
        {
            property(source, (AutomationPropertyChangedEventArgs)e);
        }
        else if (registration.Handler is StructureChangedEventHandler structure)
        {
            structure(source, (StructureChangedEventArgs)e);
        }
        else if (registration.Handler is AutomationEventHandler automation)
        {
            automation(source, e);
        }
    }

    /// <summary>Determines whether a source is in the part of the tree a registration listens to.</summary>
    /// <param name="registration">The registration.</param>
    /// <param name="source">The provider that raised the event.</param>
    /// <returns>True when the registration listens to the source.</returns>
    private static bool InScope(EventRegistration registration, IRawElementProviderSimple source)
    {
        var scope = registration.Scope;
        var anchor = registration.Element!.Provider;
        if ((scope & TreeScope.Element) != 0 && IsSame(source, anchor))
        {
            return true;
        }

        if ((scope & (TreeScope.Children | TreeScope.Descendants)) != 0 && IsBelow(source, anchor, (scope & TreeScope.Descendants) != 0))
        {
            return true;
        }

        return (scope & (TreeScope.Parent | TreeScope.Ancestors)) != 0 && IsBelow(anchor, source, (scope & TreeScope.Ancestors) != 0);
    }

    /// <summary>Determines whether a provider is a child, or any descendant, of another.</summary>
    /// <param name="candidate">The provider that may be below.</param>
    /// <param name="ancestor">The provider that may be above.</param>
    /// <param name="anyDepth">Whether any descendant counts, not only a child.</param>
    /// <returns>True when the candidate is below the ancestor.</returns>
    private static bool IsBelow(IRawElementProviderSimple candidate, IRawElementProviderSimple ancestor, bool anyDepth)
    {
        for (var parent = ElementTree.Navigate(candidate, NavigateDirection.Parent); parent is not null; parent = ElementTree.Navigate(parent, NavigateDirection.Parent))
        {
            if (IsSame(parent, ancestor))
            {
                return true;
            }

            if (!anyDepth)
            {
                return false;
            }
        }

        return false;
    }

    /// <summary>Determines whether two providers represent the same element.</summary>
    /// <param name="first">The first provider.</param>
    /// <param name="second">The second provider.</param>
    /// <returns>True when they are the same element.</returns>
    private static bool IsSame(IRawElementProviderSimple first, IRawElementProviderSimple second) =>
        ReferenceEquals(first, second)
        || (first is IRawElementProviderFragment a && second is IRawElementProviderFragment b && a.GetRuntimeId().AsSpan().SequenceEqual(b.GetRuntimeId()));
}
