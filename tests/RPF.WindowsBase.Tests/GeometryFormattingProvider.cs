// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.WindowsBase.Tests;

/// <summary>Records custom formatting callbacks and uses a decimal-comma separator culture.</summary>
internal sealed class GeometryFormattingProvider : IFormatProvider, ICustomFormatter
{
    /// <summary>Gets the ordered formatter argument types and numeric formats.</summary>
    internal List<string> Calls { get; } = [];

    /// <inheritdoc/>
    public object? GetFormat(Type? formatType)
    {
        if (formatType == typeof(NumberFormatInfo))
        {
            return CultureInfo.GetCultureInfo("fr-FR").NumberFormat;
        }

        return formatType == typeof(ICustomFormatter) ? this : null;
    }

    /// <inheritdoc/>
    public string Format(string? format, object? arg, IFormatProvider? formatProvider)
    {
        Calls.Add($"{arg?.GetType().Name}:{format ?? "(null)"}");
        var text = arg is IFormattable formattable ? formattable.ToString(format, CultureInfo.InvariantCulture) : arg?.ToString();
        return $"<{text}>";
    }
}
