// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/MS/Internal/Automation/ClientEventManager.cs.
using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace MS.Internal.Automation;

/// <summary>Holds the handlers a client registered; the providers of this process deliver their events to them.</summary>
internal static class ClientEventManager
{
    /// <summary>Serializes changes of the registrations.</summary>
    private static readonly Lock Gate = new();

    /// <summary>The bridge that receives what providers raise.</summary>
    private static readonly EventSink Bridge = new();

    /// <summary>The registrations, replaced whole on every change so that delivery reads them without locking.</summary>
    private static EventRegistration[] _registrations = [];

    /// <summary>Gets the registrations at this moment.</summary>
    /// <returns>A snapshot that later changes do not affect.</returns>
    internal static EventRegistration[] Snapshot() => Volatile.Read(ref _registrations);

    /// <summary>Registers a handler and starts listening to the providers.</summary>
    /// <param name="registration">The registration.</param>
    internal static void Add(EventRegistration registration)
    {
        lock (Gate)
        {
            var current = _registrations;
            var next = new EventRegistration[current.Length + 1];
            current.CopyTo(next, 0);
            next[current.Length] = registration;
            Volatile.Write(ref _registrations, next);
            AutomationInteropProvider.SetSink(Bridge);
        }
    }

    /// <summary>Removes the registrations that match.</summary>
    /// <param name="kind">The kind of handler.</param>
    /// <param name="eventId">The event, or null to match any.</param>
    /// <param name="element">The element, or null to match any.</param>
    /// <param name="handler">The handler.</param>
    internal static void Remove(EventKind kind, AutomationEvent? eventId, AutomationElement? element, Delegate handler)
    {
        lock (Gate)
        {
            List<EventRegistration> kept = [];
            foreach (var registration in _registrations)
            {
                if (!Matches(registration, kind, eventId, element, handler))
                {
                    kept.Add(registration);
                }
            }

            Publish(kept);
        }
    }

    /// <summary>Removes every registration.</summary>
    internal static void Clear()
    {
        lock (Gate)
        {
            Publish([]);
        }
    }

    /// <summary>Determines whether a registration is the one a client asks to remove.</summary>
    /// <param name="registration">The registration.</param>
    /// <param name="kind">The kind of handler.</param>
    /// <param name="eventId">The event, or null to match any.</param>
    /// <param name="element">The element, or null to match any.</param>
    /// <param name="handler">The handler.</param>
    /// <returns>True when the registration matches.</returns>
    private static bool Matches(EventRegistration registration, EventKind kind, AutomationEvent? eventId, AutomationElement? element, Delegate handler) =>
        registration.Kind == kind
        && registration.Handler.Equals(handler)
        && (eventId is null || registration.EventId?.Id == eventId.Id)
        && (element is null || registration.Element?.Equals(element) == true);

    /// <summary>Publishes the registrations that remain and stops listening when none does.</summary>
    /// <param name="registrations">The registrations.</param>
    private static void Publish(List<EventRegistration> registrations)
    {
        Volatile.Write(ref _registrations, [.. registrations]);
        if (registrations.Count != 0)
        {
            return;
        }

        AutomationInteropProvider.SetSink(null);
    }
}
