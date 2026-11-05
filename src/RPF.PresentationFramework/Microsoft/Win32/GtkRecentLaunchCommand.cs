// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;

namespace Microsoft.Win32;

/// <summary>Builds a GTK bookmark command for subsequent GIO desktop Exec parsing.</summary>
internal static class GtkRecentLaunchCommand
{
    /// <summary>Builds the GTK command, retaining its previous fallback when identity is unavailable.</summary>
    /// <param name="fallbackProgram">GTK's application program name.</param>
    /// <param name="prefix">A prepared launch prefix, if available.</param>
    /// <returns>The command to register with GTK.</returns>
    internal static string ForBookmark(string fallbackProgram, string[]? prefix) =>
        prefix is null ? $"{fallbackProgram} %u" : Create(prefix, "%u", GtkRecentLaunchSuffixMode.BookmarkPlaceholder);

    /// <summary>Creates a command with an executable, its fixed arguments, and one suffix.</summary>
    /// <param name="prefix">The executable followed by its fixed arguments.</param>
    /// <param name="suffix">A literal argument or the <c>%u</c> or <c>%f</c> field code.</param>
    /// <param name="mode">The stage at which the suffix is resolved.</param>
    /// <returns>The command to store in GTK recent-item metadata.</returns>
    /// <remarks>
    /// GTK bookmark expansion and GIO command parsing both interpret percent signs.
    /// A bookmark placeholder may expose URI escapes to GIO's field-code parser;
    /// a deferred placeholder requires the launcher to supply a file. A literal
    /// suffix preserves the known value, but cannot follow a different file passed
    /// to the launcher. The caller must choose the appropriate tradeoff.
    /// </remarks>
    internal static string Create(IReadOnlyList<string> prefix, string suffix, GtkRecentLaunchSuffixMode mode)
    {
        ArgumentNullException.ThrowIfNull(prefix);
        ArgumentNullException.ThrowIfNull(suffix);
        if (prefix.Count == 0 || string.IsNullOrEmpty(prefix[0]))
        {
            throw new ArgumentException("An executable is required.", nameof(prefix));
        }

        var result = new StringBuilder();
        foreach (var argument in prefix)
        {
            ArgumentNullException.ThrowIfNull(argument);
            if (result.Length > 0)
            {
                _ = result.Append(' ');
            }

            AppendLiteral(result, argument);
        }

        _ = result.Append(' ');
        AppendSuffix(result, suffix, mode);
        return result.ToString();
    }

    /// <summary>Appends the suffix at the requested expansion stage.</summary>
    /// <param name="result">The destination command.</param>
    /// <param name="suffix">The literal argument or supported field code.</param>
    /// <param name="mode">The expansion stage.</param>
    private static void AppendSuffix(StringBuilder result, string suffix, GtkRecentLaunchSuffixMode mode)
    {
        if (mode == GtkRecentLaunchSuffixMode.Literal)
        {
            AppendLiteral(result, suffix);
            return;
        }

        if (mode is not (GtkRecentLaunchSuffixMode.BookmarkPlaceholder or GtkRecentLaunchSuffixMode.DeferredPlaceholder))
        {
            throw new ArgumentOutOfRangeException(nameof(mode));
        }

        if (suffix is not ("%u" or "%f"))
        {
            throw new ArgumentException("Expected the %u or %f field code.", nameof(suffix));
        }

        if (mode == GtkRecentLaunchSuffixMode.DeferredPlaceholder)
        {
            _ = result.Append('%');
        }

        _ = result.Append(suffix);
    }

    /// <summary>Quotes one literal for GIO and escapes percents for both processing stages.</summary>
    /// <param name="result">The destination command.</param>
    /// <param name="value">The argument to preserve.</param>
    private static void AppendLiteral(StringBuilder result, string value)
    {
        if (value.Contains('\0'))
        {
            throw new ArgumentException("Arguments cannot contain NUL characters.", nameof(value));
        }

        _ = result.Append('"');
        foreach (var character in value)
        {
            if (character == '%')
            {
                _ = result.Append("%%%%");
            }
            else if (character is '"' or '\\' or '$' or '`')
            {
                _ = result.Append('\\').Append(character);
            }
            else
            {
                _ = result.Append(character);
            }
        }

        _ = result.Append('"');
    }
}
