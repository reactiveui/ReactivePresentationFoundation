// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Holds process-wide compatibility preferences that select base-framework behavior.</summary>
public static partial class BaseCompatibilityPreferences
{
    /// <summary>Serializes changes to the sealable preferences.</summary>
    private static readonly object _lockObject = new();

    /// <summary>Records that the framework has read a sealable preference.</summary>
    private static bool _isSealed;

    /// <summary>Seals the preferences that are read by the framework, so later changes are rejected.</summary>
    private static void Seal()
    {
        if (_isSealed)
        {
            return;
        }

        lock (_lockObject)
        {
            _isSealed = true;
        }
    }

    /// <summary>Rejects a change to a preference after the preferences have been sealed.</summary>
    /// <param name="propertyName">The name of the preference being changed.</param>
    private static void ThrowIfSealed(string propertyName)
    {
        if (!_isSealed)
        {
            return;
        }

        throw new InvalidOperationException($"The property '{propertyName}' cannot be changed. The 'BaseCompatibilityPreferences' class has been sealed.");
    }
}
