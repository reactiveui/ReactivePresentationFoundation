// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Identifies an automation text attribute.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "WPF declares this identifier type with the Attribute suffix.")]
public class AutomationTextAttribute : AutomationIdentifier
{
    /// <summary>Stores the registered text attributes by numeric identifier.</summary>
    private static readonly Dictionary<int, AutomationTextAttribute> Registry = [];

    /// <summary>Initializes a new instance of the <see cref="AutomationTextAttribute"/> class and registers it.</summary>
    /// <param name="id">The numeric identifier.</param>
    /// <param name="programmaticName">The programmatic name.</param>
    internal AutomationTextAttribute(int id, string programmaticName)
        : base(id, programmaticName)
    {
        lock (Registry)
        {
            Registry[id] = this;
        }
    }

    /// <summary>Finds a registered automation text attribute by its numeric identifier.</summary>
    /// <param name="id">The numeric identifier.</param>
    /// <returns>The text attribute, or null when no text attribute has the identifier.</returns>
    public static AutomationTextAttribute LookupById(int id)
    {
        var found = Find(id);
        return found is null && AutomationIdentifierInitializer.EnsureInitialized() ? Find(id)! : found!;
    }

    /// <summary>Finds a registered identifier without triggering registration.</summary>
    /// <param name="id">The numeric identifier.</param>
    /// <returns>The identifier, or null when none is registered.</returns>
    private static AutomationTextAttribute? Find(int id)
    {
        lock (Registry)
        {
            return Registry.TryGetValue(id, out var attribute) ? attribute : null;
        }
    }
}
