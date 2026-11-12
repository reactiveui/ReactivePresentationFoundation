// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Holds the registered control types, initialized before any control type registers itself.</summary>
internal static class ControlTypeRegistry
{
    /// <summary>Stores the registered control types by numeric identifier.</summary>
    private static readonly Dictionary<int, ControlType> Registry = [];

    /// <summary>Registers a control type under its numeric identifier.</summary>
    /// <param name="controlType">The control type to register.</param>
    internal static void Register(ControlType controlType)
    {
        lock (Registry)
        {
            Registry[controlType.Id] = controlType;
        }
    }

    /// <summary>Finds a registered control type by its numeric identifier.</summary>
    /// <param name="id">The numeric identifier.</param>
    /// <returns>The control type, or null when no control type has the identifier.</returns>
    internal static ControlType? Lookup(int id)
    {
        lock (Registry)
        {
            return Registry.TryGetValue(id, out var controlType) ? controlType : null;
        }
    }
}
