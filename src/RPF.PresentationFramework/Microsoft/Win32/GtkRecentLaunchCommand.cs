// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;

namespace Microsoft.Win32;

/// <summary>Builds a GTK bookmark command for subsequent GIO desktop Exec parsing.</summary>
internal static class GtkRecentLaunchCommand
{
    /// <summary>The shell argument marking the end of the generated script chunks.</summary>
    private const string CommandMarker = "rpf-recent";

    /// <summary>Builds the GTK command, falling back when identity cannot be represented safely.</summary>
    /// <param name="fallbackProgram">GTK's application program name.</param>
    /// <param name="prefix">A prepared launch prefix, if available.</param>
    /// <returns>The command to register with GTK.</returns>
    internal static string ForBookmark(string fallbackProgram, string[]? prefix) =>
        Create(IsSafePrefix(prefix) ? prefix! : [fallbackProgram], "%u", GtkRecentLaunchSuffixMode.BookmarkPlaceholder);

    /// <summary>Builds a per-item launch command for GTK bookmarks and GIO.</summary>
    /// <param name="fallbackProgram">GTK's application program name.</param>
    /// <param name="prefix">A prepared launch prefix, if available.</param>
    /// <param name="uri">The item URI.</param>
    /// <returns>The command for this item.</returns>
    /// <remarks>
    /// Escaped URIs and percent-containing launch arguments use a fixed shell script with safe literal and
    /// octal-encoded bytes, avoiding both stages' percent expansion. A supplied file takes precedence. Large scripts
    /// are reassembled from bounded arguments. The operating system still limits the total launch arguments.
    /// </remarks>
    internal static string ForBookmarkItem(string fallbackProgram, string[]? prefix, string uri)
    {
        const int maximumScriptLength = 65_536;
        ArgumentNullException.ThrowIfNull(uri);
        var arguments = IsSafePrefix(prefix) ? prefix! : [fallbackProgram];
        if (!RequiresEncodedCommand(uri, arguments))
        {
            return ForBookmark(fallbackProgram, prefix);
        }

        if (arguments.Length == 0 || string.IsNullOrEmpty(arguments[0]) || !IsSafePrefix(arguments) || !IsBookmarkSafe(uri))
        {
            throw new ArgumentException("The launch identity or URI cannot be represented safely.");
        }

        var script = new StringBuilder("if [ \"$#\" -gt 0 ]; then item=$1; else item=");
        AppendDecoded(script, uri);
        _ = script.Append("; fi; exec");
        foreach (var argument in arguments)
        {
            _ = script.Append(" \"");
            AppendDecoded(script, argument);
            _ = script.Append('"');
        }

        _ = script.Append(" \"$item\"");
        var command = script.ToString();
        int byteCount = Encoding.UTF8.GetByteCount(command);
        return byteCount > maximumScriptLength
            ? CreateChunked(command)
            : Create(["/bin/sh", "-c", command], CommandMarker, GtkRecentLaunchSuffixMode.Literal);
    }

    /// <summary>Selects an application name that GTK can preserve in the bookmark.</summary>
    /// <param name="application">The optional GTK application name.</param>
    /// <param name="program">The fallback program name.</param>
    /// <returns>A usable name, or null if neither can be preserved.</returns>
    internal static string? SelectApplicationName(string? application, string program)
    {
        if (!string.IsNullOrEmpty(application) && IsBookmarkSafe(application))
        {
            return application;
        }

        return !string.IsNullOrEmpty(program) && IsBookmarkSafe(program) ? program : null;
    }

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

    /// <summary>Rejects XML-invalid or attribute-normalized characters and malformed UTF-16.</summary>
    /// <param name="value">The argument to inspect.</param>
    /// <returns>Whether GTK can preserve the literal argument.</returns>
    internal static bool IsBookmarkSafe(string value) => IsBookmarkSafe(value.AsSpan());

    /// <summary>Checks a character span for GTK bookmark compatibility.</summary>
    /// <param name="value">The argument to inspect.</param>
    /// <returns>Whether GTK can preserve the literal argument.</returns>
    private static bool IsBookmarkSafe(ReadOnlySpan<char> value)
    {
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (character < ' ' || character is '\ufffe' or '\uffff')
            {
                return false;
            }

            if (!char.IsSurrogate(character))
            {
                continue;
            }

            if (!char.IsHighSurrogate(character) || index + 1 >= value.Length || !char.IsLowSurrogate(value[index + 1]))
            {
                return false;
            }

            index++;
        }

        return true;
    }

    /// <summary>Checks whether either expansion stage can alter the URI or launch arguments.</summary>
    /// <param name="uri">The recent item URI.</param>
    /// <param name="arguments">The effective executable and fixed arguments.</param>
    /// <returns>Whether the encoded launcher is needed.</returns>
    private static bool RequiresEncodedCommand(string uri, string[] arguments)
    {
        if (uri.Contains('%'))
        {
            return true;
        }

        if (string.IsNullOrEmpty(arguments[0]))
        {
            return false;
        }

        foreach (var argument in arguments)
        {
            if (argument.Contains('%'))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Reassembles a generated script from arguments small enough for a Linux exec.</summary>
    /// <remarks>The loader evaluates only the script generated above, whose input is escaped by <see cref="AppendDecoded"/>.</remarks>
    /// <param name="script">The generated, escaped shell script.</param>
    /// <returns>The command for GTK and GIO.</returns>
    private static string CreateChunked(string script)
    {
        const int ChunkCharacters = 8192;
        const string Loader = "n=$1; shift; script=; while [ \"$n\" -gt 0 ]; do script=$script$1; shift; n=$((n - 1)); done; shift; eval \"$script\"";
        var count = 0;
        for (var offset = 0; offset < script.Length;)
        {
            var length = Math.Min(ChunkCharacters, script.Length - offset);
            if (offset + length < script.Length && char.IsHighSurrogate(script[offset + length - 1]))
            {
                length--;
            }

            count++;
            offset += length;
        }

        var result = new StringBuilder();
        AppendLiteral(result, "/bin/sh");
        _ = result.Append(' ');
        AppendLiteral(result, "-c");
        _ = result.Append(' ');
        AppendLiteral(result, Loader);
        _ = result.Append(' ');
        AppendLiteral(result, CommandMarker);
        _ = result.Append(' ');
        AppendLiteral(result, count.ToString(CultureInfo.InvariantCulture));
        for (var offset = 0; offset < script.Length;)
        {
            var length = Math.Min(ChunkCharacters, script.Length - offset);
            if (offset + length < script.Length && char.IsHighSurrogate(script[offset + length - 1]))
            {
                length--;
            }

            _ = result.Append(' ');
            AppendLiteral(result, script.AsSpan(offset, length));
            offset += length;
        }

        _ = result.Append(' ');
        AppendLiteral(result, CommandMarker);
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
    private static void AppendLiteral(StringBuilder result, ReadOnlySpan<char> value)
    {
        if (!IsBookmarkSafe(value))
        {
            throw new ArgumentException("The argument cannot be preserved in GTK bookmark metadata.", nameof(value));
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

    /// <summary>Encodes UTF-8 for a literal printf format in the fixed shell script.</summary>
    /// <param name="script">The script being constructed.</param>
    /// <param name="value">The value to encode.</param>
    private static void AppendDecoded(StringBuilder script, string value)
    {
        const int octalMask = 7;
        const char FirstNonAscii = '\u0080';
        _ = script.Append("$(printf '");
        foreach (var character in value)
        {
            if (character >= FirstNonAscii)
            {
                _ = script.Append(character);
                continue;
            }

            var item = (byte)character;
            if (IsSafeFormatByte(item))
            {
                _ = script.Append((char)item);
                continue;
            }

            _ = script.Append('\\');
            _ = script.Append((char)('0' + ((item >> 6) & octalMask)));
            _ = script.Append((char)('0' + ((item >> 3) & octalMask)));
            _ = script.Append((char)('0' + (item & octalMask)));
        }

        _ = script.Append("')");
    }

    /// <summary>Checks bytes that are literal in both a shell single-quoted string and a printf format.</summary>
    /// <remarks>A leading hyphen is excluded because some shell printf implementations parse it as an option.</remarks>
    /// <param name="value">The UTF-8 byte.</param>
    /// <returns>Whether the byte is safe without octal encoding.</returns>
    private static bool IsSafeFormatByte(byte value) =>
        value is >= (byte)'a' and <= (byte)'z' or >= (byte)'A' and <= (byte)'Z' or >= (byte)'0' and <= (byte)'9' or (byte)'/' or (byte)'.' or (byte)'_';

    /// <summary>Checks a complete prefix before deciding whether to use its fallback.</summary>
    /// <param name="prefix">The prepared launch prefix.</param>
    /// <returns>Whether every argument can be preserved.</returns>
    private static bool IsSafePrefix(string[]? prefix)
    {
        if (prefix is null || prefix.Length == 0 || string.IsNullOrEmpty(prefix[0]))
        {
            return false;
        }

        foreach (var argument in prefix)
        {
            if (argument is null || !IsBookmarkSafe(argument))
            {
                return false;
            }
        }

        return true;
    }
}
