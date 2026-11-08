// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Threading;

namespace System.Windows;

/// <summary>Holds process-wide compatibility preferences that select core presentation behavior.</summary>
/// <remarks>Values are not read from application configuration files; RPF has no ConfigurationManager dependency.</remarks>
public static class CoreCompatibilityPreferences
{
    /// <summary>Serializes changes to the preferences.</summary>
    private static readonly Lock _lockObject = new();

    /// <summary>Records that the framework has read a preference, so later changes are rejected.</summary>
    private static bool _isSealed;

    /// <summary>Backing field for <see cref="IsAltKeyRequiredInAccessKeyDefaultScope"/>. The default is <see langword="false"/>.</summary>
    private static bool _isAltKeyRequiredInAccessKeyDefaultScope;

    /// <summary>Backing field for <see cref="EnableMultiMonitorDisplayClipping"/>. The default is <see langword="null"/>.</summary>
    private static bool? _enableMultiMonitorDisplayClipping;

    /// <summary>Gets or sets whether access keys require the Alt key in the default scope.</summary>
    /// <exception cref="InvalidOperationException">The preferences have been sealed.</exception>
    public static bool IsAltKeyRequiredInAccessKeyDefaultScope
    {
        get => _isAltKeyRequiredInAccessKeyDefaultScope;
        set
        {
            lock (_lockObject)
            {
                ThrowIfSealed(nameof(IsAltKeyRequiredInAccessKeyDefaultScope));
                _isAltKeyRequiredInAccessKeyDefaultScope = value;
            }
        }
    }

    /// <summary>Gets or sets whether multi-monitor display clipping is enabled.</summary>
    /// <exception cref="InvalidOperationException">The preferences have been sealed.</exception>
    public static bool? EnableMultiMonitorDisplayClipping
    {
        get => _enableMultiMonitorDisplayClipping;
        set
        {
            lock (_lockObject)
            {
                // WPF names this property "DisableMultimonDisplayClipping" in its sealed-state message; the text is kept for parity.
                ThrowIfSealed("DisableMultimonDisplayClipping");
                _enableMultiMonitorDisplayClipping = value;
            }
        }
    }

    /// <summary>Reads <see cref="IsAltKeyRequiredInAccessKeyDefaultScope"/> and seals the preferences.</summary>
    /// <returns>The current value.</returns>
    internal static bool GetIsAltKeyRequiredInAccessKeyDefaultScope()
    {
        Seal();
        return IsAltKeyRequiredInAccessKeyDefaultScope;
    }

    /// <summary>Reads <see cref="EnableMultiMonitorDisplayClipping"/> and seals the preferences.</summary>
    /// <returns>The current value.</returns>
    internal static bool? GetEnableMultiMonitorDisplayClipping()
    {
        Seal();
        return EnableMultiMonitorDisplayClipping;
    }

    /// <summary>Reads the default ink-bounds preference and seals the preferences.</summary>
    /// <returns>Whether glyph ink bounds include the compatibility inflation.</returns>
    internal static bool GetIncludeAllInkInBoundingBox()
    {
        Seal();
        return true;
    }

    /// <summary>Seals the preferences so later changes are rejected.</summary>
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

        throw new InvalidOperationException($"The property '{propertyName}' cannot be changed. The 'CoreCompatibilityPreferences' class has been sealed.");
    }
}
