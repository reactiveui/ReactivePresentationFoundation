// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Identifies an automation property.</summary>
public class AutomationProperty : AutomationIdentifier
{
    /// <summary>Stores the registered properties by numeric identifier.</summary>
    private static readonly Dictionary<int, AutomationProperty> Registry = [];

    /// <summary>Initializes a new instance of the <see cref="AutomationProperty"/> class and registers it.</summary>
    /// <param name="id">The numeric identifier.</param>
    /// <param name="programmaticName">The programmatic name.</param>
    internal AutomationProperty(int id, string programmaticName)
        : base(id, programmaticName)
    {
        lock (Registry)
        {
            Registry[id] = this;
        }
    }

    /// <summary>Finds a registered automation property by its numeric identifier.</summary>
    /// <param name="id">The numeric identifier.</param>
    /// <returns>The property, or null when no property has the identifier.</returns>
    public static AutomationProperty LookupById(int id)
    {
        var found = Find(id);
        return found is null && AutomationIdentifierInitializer.EnsureInitialized() ? Find(id)! : found!;
    }

    /// <summary>Finds a registered identifier without triggering registration.</summary>
    /// <param name="id">The numeric identifier.</param>
    /// <returns>The identifier, or null when none is registered.</returns>
    private static AutomationProperty? Find(int id)
    {
        lock (Registry)
        {
            return Registry.TryGetValue(id, out var automationProperty) ? automationProperty : null;
        }
    }
}
