// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Identifies an automation event.</summary>
public class AutomationEvent : AutomationIdentifier
{
    /// <summary>Stores the registered events by numeric identifier.</summary>
    private static readonly Dictionary<int, AutomationEvent> Registry = [];

    /// <summary>Initializes a new instance of the <see cref="AutomationEvent"/> class and registers it.</summary>
    /// <param name="id">The numeric identifier.</param>
    /// <param name="programmaticName">The programmatic name.</param>
    internal AutomationEvent(int id, string programmaticName)
        : base(id, programmaticName)
    {
        lock (Registry)
        {
            Registry[id] = this;
        }
    }

    /// <summary>Finds a registered automation event by its numeric identifier.</summary>
    /// <param name="id">The numeric identifier.</param>
    /// <returns>The event, or null when no event has the identifier.</returns>
    public static AutomationEvent LookupById(int id)
    {
        var found = Find(id);
        return found is null && AutomationIdentifierInitializer.EnsureInitialized() ? Find(id)! : found!;
    }

    /// <summary>Finds a registered identifier without triggering registration.</summary>
    /// <param name="id">The numeric identifier.</param>
    /// <returns>The identifier, or null when none is registered.</returns>
    private static AutomationEvent? Find(int id)
    {
        lock (Registry)
        {
            return Registry.TryGetValue(id, out var automationEvent) ? automationEvent : null;
        }
    }
}
