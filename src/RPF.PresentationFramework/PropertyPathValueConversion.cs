// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;

namespace System.Windows;

/// <summary>Converts property-path indexer values through the current registered type converter.</summary>
internal static class PropertyPathValueConversion
{
    /// <summary>Converts a grouping indexer argument using invariant culture.</summary>
    /// <param name="type">The index parameter type.</param>
    /// <param name="text">The index text.</param>
    /// <returns>The converted index value.</returns>
    internal static object? ConvertGroupIndex(Type type, string text) =>
        RPF.RuntimeTypeRegistry.GetConverter(type).ConvertFromInvariantString(text);

    /// <summary>Formats a parameter using the current culture.</summary>
    /// <param name="value">The parameter value.</param>
    /// <param name="type">The value type.</param>
    /// <returns>The text, or null when the converter does not support round trips.</returns>
    internal static string? ConvertToString(object value, Type type)
    {
        var converter = RPF.RuntimeTypeRegistry.GetConverter(type);
        if (!converter.CanConvertTo(typeof(string)) || !converter.CanConvertFrom(typeof(string)))
        {
            return null;
        }

        try
        {
            return converter.ConvertToString(value);
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>Parses an indexer argument using invariant culture.</summary>
    /// <param name="type">The resolved value type.</param>
    /// <param name="text">The trimmed argument text.</param>
    /// <param name="context">The optional resolution context.</param>
    /// <returns>The value, or null for an allowed unresolved value.</returns>
    internal static object? ConvertFromString(Type type, string text, ITypeDescriptorContext? context)
    {
        var converter = RPF.RuntimeTypeRegistry.GetConverter(type);
        if (!converter.CanConvertFrom(typeof(string)))
        {
            return null;
        }

        try
        {
            return converter.ConvertFromString(null, CultureInfo.InvariantCulture, text);
        }
        catch (Exception error) when (context is null && IsNonCritical(error))
        {
            return null;
        }
    }

    /// <summary>Identifies conversion failures that context-free early binding may leave unresolved.</summary>
    /// <param name="error">The conversion error.</param>
    /// <returns>Whether the error is not application-critical.</returns>
    private static bool IsNonCritical(Exception error) =>
        error is not (OutOfMemoryException or StackOverflowException or System.Threading.ThreadAbortException or System.Security.SecurityException);
}
