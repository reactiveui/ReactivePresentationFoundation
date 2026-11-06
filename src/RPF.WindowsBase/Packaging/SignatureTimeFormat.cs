// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;

namespace System.IO.Packaging;

/// <summary>Formats and parses the OPC signature time formats used by WPF.</summary>
internal static class SignatureTimeFormat
{
    /// <summary>The default format used for new signatures.</summary>
    internal const string Default = "YYYY-MM-DDThh:mm:ss.sTZD";

    /// <summary>Patterns for dates with tenths of seconds and an offset.</summary>
    private static readonly string[] FractionalPatterns = ["yyyy-MM-ddTHH:mm:ss.fzzz", "yyyy-MM-ddTHH:mm:ss.fZ"];

    /// <summary>Patterns for dates with seconds and an offset.</summary>
    private static readonly string[] SecondPatterns = ["yyyy-MM-ddTHH:mm:sszzz", "yyyy-MM-ddTHH:mm:ssZ"];

    /// <summary>Patterns for dates with minutes and an offset.</summary>
    private static readonly string[] MinutePatterns = ["yyyy-MM-ddTHH:mmzzz", "yyyy-MM-ddTHH:mmZ"];

    /// <summary>Patterns for complete dates.</summary>
    private static readonly string[] DayPatterns = ["yyyy-MM-dd"];

    /// <summary>Patterns for years and months.</summary>
    private static readonly string[] MonthPatterns = ["yyyy-MM"];

    /// <summary>Patterns for years.</summary>
    private static readonly string[] YearPatterns = ["yyyy"];

    /// <summary>Determines whether a format name is supported.</summary>
    /// <param name="format">The OPC format name.</param>
    /// <returns>Whether the format name is supported.</returns>
    internal static bool IsValid(string format)
    {
        ArgumentNullException.ThrowIfNull(format);
        return FindPatterns(format) is not null;
    }

    /// <summary>Formats a date using the first WPF pattern for the specified OPC format.</summary>
    /// <param name="dateTime">The date and time to format.</param>
    /// <param name="format">The OPC format name.</param>
    /// <returns>The formatted time.</returns>
    internal static string Format(DateTime dateTime, string format) =>
        dateTime.ToString(GetPatterns(format)[0], CultureInfo.InvariantCulture);

    /// <summary>Parses a signature time with WPF's exact patterns and whitespace rules.</summary>
    /// <param name="value">The signature time value.</param>
    /// <param name="format">The OPC format name.</param>
    /// <returns>The parsed date and time.</returns>
    internal static DateTime Parse(string value, string format) =>
        DateTime.ParseExact(
            value,
            GetPatterns(format),
            CultureInfo.InvariantCulture,
            DateTimeStyles.NoCurrentDateDefault | DateTimeStyles.AllowLeadingWhite | DateTimeStyles.AllowTrailingWhite);

    /// <summary>Gets the patterns for a valid format name.</summary>
    /// <param name="format">The OPC format name.</param>
    /// <returns>The matching patterns.</returns>
    private static string[] GetPatterns(string format)
    {
        ArgumentNullException.ThrowIfNull(format);
        return FindPatterns(format) ?? throw new FormatException("Time format string is not valid.");
    }

    /// <summary>Finds the patterns for a format name.</summary>
    /// <param name="format">The OPC format name.</param>
    /// <returns>The matching patterns, or null if the name is invalid.</returns>
    private static string[]? FindPatterns(string format) => format switch
    {
        Default => FractionalPatterns,
        "YYYY-MM-DDThh:mm:ssTZD" => SecondPatterns,
        "YYYY-MM-DDThh:mmTZD" => MinutePatterns,
        "YYYY-MM-DD" => DayPatterns,
        "YYYY-MM" => MonthPatterns,
        "YYYY" => YearPatterns,
        _ => null,
    };
}
