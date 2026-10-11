// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.IO;
using System.Text;

namespace Microsoft.Win32;

/// <summary>Formats and parses the folder dialog's multiple-selection name syntax.</summary>
internal static class FolderDialogNameSyntax
{
    /// <summary>Identifies tested colon custom-place spellings rejected by the Windows Shell.</summary>
    /// <param name="path">The native-visible custom-place path.</param>
    /// <param name="deferredComponentStart">The later invalid component, or -1 when none needs parent checks.</param>
    /// <returns>Whether the spelling has a rejected empty, invalid or drive-relative prefix.</returns>
    internal static bool IsRejectedShellColonPlace(string path, out int deferredComponentStart)
    {
        deferredComponentStart = -1;
        if (path.Length == 0)
        {
            return false;
        }

        if (path[0] == ':')
        {
            return IsInvalidEmptyPrefix(path);
        }

        if (path.Length < 2 || path[0] is '/' or '\\')
        {
            return false;
        }

        return path[1] != ':'
            ? IsInvalidLongColonPrefix(path)
            : (uint)((path[0] | 0x20) - 'a') > 'z' - 'a'
                || IsInvalidDrivePath(path, out deferredComponentStart);
    }

    /// <summary>Checks the observed Shell prefix grammar and forward-slash boundary.</summary>
    /// <param name="path">The nonempty path to inspect.</param>
    /// <returns>Whether the Shell rejects the tested colon spelling.</returns>
    internal static bool IsInvalidLongColonPrefix(string path)
    {
        var delimiter = path.AsSpan().IndexOfAny(':', '/', '\\');
        if (delimiter > 0 && path[delimiter] == '/')
        {
            return path.AsSpan(delimiter + 1).Contains(':');
        }

        if (delimiter <= 1 || path[delimiter] != ':')
        {
            return false;
        }

        for (var index = 0; index < delimiter; index++)
        {
            var character = path[index];
            if (!IsShellPrefixCharacter(character))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Expands percent-delimited environment variables in one entered name.</summary>
    /// <param name="name">The parsed user-entered folder name.</param>
    /// <returns>The expanded name, preserving unknown variables.</returns>
    internal static string ExpandEnvironmentVariables(string name)
        => ExpandEnvironmentVariablesCancellable(name, static () => false);

    /// <summary>Expands environment variables while observing cancellation.</summary>
    /// <param name="name">The parsed folder name.</param>
    /// <param name="isCancelled">Whether the owning operation has ended.</param>
    /// <returns>The expanded name.</returns>
    internal static string ExpandEnvironmentVariablesCancellable(string name, Func<bool> isCancelled)
    {
        ThrowIfCancelled(isCancelled);
        UnixFileSystemPath.Validate(name);
        if (name.Contains('\0'))
        {
            return name;
        }

        var expanded = OperatingSystem.IsWindows() ? Environment.ExpandEnvironmentVariables(name) : ExpandUnixEnvironmentVariables(name, isCancelled);
        ThrowIfCancelled(isCancelled);
        UnixFileSystemPath.Validate(expanded);
        return expanded;
    }

    /// <summary>Gets the initial name visible through the Shell's NUL-terminated string.</summary>
    /// <param name="name">The managed initial name.</param>
    /// <returns>The prefix presented by the native chooser.</returns>
    internal static string InitialName(string name)
    {
        var terminator = name.IndexOf('\0');
        return terminator < 0 ? name : name[..terminator];
    }

    /// <summary>Formats selected paths as names for the folder-name entry.</summary>
    /// <param name="paths">The selected folder paths.</param>
    /// <returns>The displayed names.</returns>
    internal static string Format(IReadOnlyList<string> paths)
    {
        var result = new StringBuilder();
        for (var index = 0; index < paths.Count; index++)
        {
            if (index > 0)
            {
                _ = result.Append(' ');
            }

            var path = paths[index];
            var name = Path.GetFileName(TrimTrailingSeparators(path));
            if (name.Length == 0)
            {
                name = path;
            }

            if (paths.Count > 1 || name.Contains('"'))
            {
                AppendQuoted(result, name);
            }
            else
            {
                _ = result.Append(name);
            }
        }

        return result.ToString();
    }

    /// <summary>Removes repeated trailing separators without changing a filesystem root.</summary>
    /// <param name="path">The path to inspect.</param>
    /// <returns>The path without redundant trailing separators.</returns>
    internal static string TrimTrailingSeparators(string path)
    {
        var remaining = path.AsSpan();
        while (Path.EndsInDirectorySeparator(remaining))
        {
            var trimmed = Path.TrimEndingDirectorySeparator(remaining);
            if (trimmed.Length == remaining.Length)
            {
                break;
            }

            remaining = trimmed;
        }

        return remaining.Length == path.Length ? path : path[..remaining.Length];
    }

    /// <summary>Compares Unix folder spellings without changing case or resolving links.</summary>
    /// <param name="first">The first folder, if known.</param>
    /// <param name="second">The second folder, if known.</param>
    /// <returns>Whether the folder spellings differ only by trailing separators.</returns>
    internal static bool SameUnixFolder(string? first, string? second) => string.Equals(
        first is null ? null : TrimTrailingSeparators(first),
        second is null ? null : TrimTrailingSeparators(second),
        StringComparison.Ordinal);

    /// <summary>Parses fully quoted names separated by whitespace.</summary>
    /// <param name="text">The entry text.</param>
    /// <param name="names">The parsed names, or an empty array when parsing fails.</param>
    /// <returns>Whether the text is a quoted-name expression.</returns>
    internal static bool TryParseQuotedNames(string text, out string[] names)
    {
        names = [];
        var parsed = new List<string>();
        var index = SkipWhiteSpace(text, 0);
        while (index < text.Length)
        {
            if (!TryReadName(text, ref index, out var name))
            {
                return false;
            }

            parsed.Add(name);
            if (index < text.Length && !char.IsWhiteSpace(text[index]))
            {
                return false;
            }

            index = SkipWhiteSpace(text, index);
        }

        if (parsed.Count == 0)
        {
            return false;
        }

        names = [.. parsed];
        return true;
    }

    /// <summary>Uses Windows-style token matching against the managed Unix environment.</summary>
    /// <param name="name">The entered name.</param>
    /// <param name="isCancelled">Whether the owning operation has ended.</param>
    /// <returns>The name with known percent-delimited variables expanded once.</returns>
    private static string ExpandUnixEnvironmentVariables(string name, Func<bool> isCancelled)
    {
        if (!name.Contains('%'))
        {
            if (name.Length != 0)
            {
                ThrowIfCancelled(isCancelled);
            }

            return name;
        }

        return ExpandUnixTokens(name, isCancelled);
    }

    /// <summary>Expands a Unix name containing at least one percent character.</summary>
    /// <param name="name">The entered name.</param>
    /// <param name="isCancelled">Whether the owning operation has ended.</param>
    /// <returns>The name with known percent-delimited variables expanded once.</returns>
    private static string ExpandUnixTokens(string name, Func<bool> isCancelled)
    {
        var result = new StringBuilder();
        var position = 0;
        (Dictionary<string, string> Exact, Dictionary<string, KeyValuePair<string, string>> Folded)? variables = null;
        while (position < name.Length)
        {
            ThrowIfCancelled(isCancelled);
            var start = name.IndexOf('%', position);
            var end = start < 0 ? -1 : name.IndexOf('%', start + 1);
            if (end < 0)
            {
                _ = result.Append(name, position, name.Length - position);
                break;
            }

            _ = result.Append(name, position, start - position);
            var variable = name[(start + 1)..end];
            string? value = null;
            if (variable.Length > 0 && !variable.Contains('='))
            {
                variables ??= SnapshotUnixEnvironment(isCancelled);
                if (!variables.Value.Exact.TryGetValue(variable, out value) && variables.Value.Folded.TryGetValue(variable, out var match))
                {
                    value = match.Value;
                }
            }

            if (value is null)
            {
                _ = result.Append('%');
                position = start + 1;
            }
            else
            {
                _ = result.Append(value);
                position = end + 1;
            }
        }

        return result.ToString();
    }

    /// <summary>Snapshots exact and deterministic case-insensitive Unix environment matches.</summary>
    /// <param name="isCancelled">Whether the owning operation has ended.</param>
    /// <returns>Values keyed with and without regard to case.</returns>
    private static (Dictionary<string, string> Exact, Dictionary<string, KeyValuePair<string, string>> Folded) SnapshotUnixEnvironment(Func<bool> isCancelled)
    {
        var exact = new Dictionary<string, string>(StringComparer.Ordinal);
        var folded = new Dictionary<string, KeyValuePair<string, string>>(StringComparer.OrdinalIgnoreCase);
        foreach (DictionaryEntry entry in Environment.GetEnvironmentVariables())
        {
            ThrowIfCancelled(isCancelled);
            if (entry.Key is not string key || entry.Value is not string value)
            {
                continue;
            }

            exact[key] = value;
            if (!folded.TryGetValue(key, out var current) || string.CompareOrdinal(key, current.Key) < 0)
            {
                folded[key] = new(key, value);
            }
        }

        return (exact, folded);
    }

    /// <summary>Stops expansion after its owning operation has ended.</summary>
    /// <param name="isCancelled">The cancellation check.</param>
    private static void ThrowIfCancelled(Func<bool> isCancelled)
    {
        if (!isCancelled())
        {
            return;
        }

        throw new OperationCanceledException();
    }

    /// <summary>Appends one quoted name, escaping Unix quotation marks and backslashes.</summary>
    /// <param name="builder">The destination.</param>
    /// <param name="name">The filesystem name.</param>
    private static void AppendQuoted(StringBuilder builder, string name)
    {
        _ = builder.Append('"');
        foreach (var character in name)
        {
            if (character is '"' or '\\')
            {
                _ = builder.Append('\\');
            }

            _ = builder.Append(character);
        }

        _ = builder.Append('"');
    }

    /// <summary>Reads a single nonempty quoted name.</summary>
    /// <param name="text">The entry text.</param>
    /// <param name="index">The current position, updated on success.</param>
    /// <param name="name">The name read.</param>
    /// <returns>Whether a quoted name was read.</returns>
    private static bool TryReadName(string text, ref int index, out string name)
    {
        name = string.Empty;
        if (text[index] != '"')
        {
            return false;
        }

        index++;
        var builder = new StringBuilder();
        while (index < text.Length)
        {
            var character = text[index];
            index++;
            if (character == '"')
            {
                name = builder.ToString();
                return name.Length != 0;
            }

            if (character == '\\' && index < text.Length && text[index] is '"' or '\\')
            {
                character = text[index];
                index++;
            }

            _ = builder.Append(character);
        }

        return false;
    }

    /// <summary>Distinguishes an empty prefix from a Shell namespace spelling.</summary>
    /// <param name="path">The nonempty place beginning with a colon.</param>
    /// <returns>Whether the place has an invalid empty prefix.</returns>
    private static bool IsInvalidEmptyPrefix(string path) => path.Length == 1 || path[1] != ':';

    /// <summary>Checks the tested rooted and drive-relative Shell spellings.</summary>
    /// <param name="path">A place beginning with an ASCII drive letter and colon.</param>
    /// <param name="deferredComponentStart">The later invalid component, or -1.</param>
    /// <returns>Whether the spelling is rejected by the Shell.</returns>
    private static bool IsInvalidDrivePath(string path, out int deferredComponentStart)
    {
        deferredComponentStart = -1;
        const int driveRootLength = 3;
        const int maxFirstComponentLength = 255;
        if (path.Length < driveRootLength)
        {
            return false;
        }

        if (path[2] != '\\')
        {
            return true;
        }

        var remainder = path.AsSpan(driveRootLength);
        if (remainder.Length > maxFirstComponentLength)
        {
            var firstSeparator = remainder.IndexOf('\\');
            if (firstSeparator is < 0 or > maxFirstComponentLength)
            {
                return true;
            }

            if (remainder.Length - firstSeparator - 1 > maxFirstComponentLength)
            {
                return IsInvalidLongDriveRemainder(remainder, out deferredComponentStart);
            }
        }

        var invalid = remainder.IndexOfAny('/', ':');
        if (invalid < 0)
        {
            return false;
        }

        var previousSeparator = remainder[..invalid].LastIndexOf('\\');
        if (previousSeparator < 0)
        {
            return true;
        }

        deferredComponentStart = driveRootLength + previousSeparator + 1;
        return false;
    }

    /// <summary>Finds the first invalid component in a long rooted-drive spelling.</summary>
    /// <param name="remainder">The path following the drive root.</param>
    /// <param name="deferredComponentStart">The later invalid component, or -1.</param>
    /// <returns>Whether the first component is invalid.</returns>
    private static bool IsInvalidLongDriveRemainder(ReadOnlySpan<char> remainder, out int deferredComponentStart)
    {
        const int driveRootLength = 3;
        const int maxComponentLength = 255;
        var componentStart = driveRootLength;
        deferredComponentStart = -1;
        while (!remainder.IsEmpty)
        {
            var delimiter = remainder.IndexOfAny('\\', '/', ':');
            var length = delimiter < 0 ? remainder.Length : delimiter;
            if (length > maxComponentLength || (delimiter >= 0 && remainder[delimiter] != '\\'))
            {
                if (componentStart == driveRootLength)
                {
                    return true;
                }

                deferredComponentStart = componentStart;
                return false;
            }

            if (delimiter < 0)
            {
                return false;
            }

            componentStart += delimiter + 1;
            remainder = remainder[(delimiter + 1)..];
        }

        return false;
    }

    /// <summary>Checks a character in the observed Shell prefix grammar.</summary>
    /// <param name="character">The character to inspect.</param>
    /// <returns>Whether the prefix character is accepted.</returns>
    private static bool IsShellPrefixCharacter(char character) =>
        (uint)((character | 0x20) - 'a') <= 'z' - 'a'
        || (uint)(character - '0') <= '9' - '0'
        || character is '+' or '-' or '.';

    /// <summary>Advances past whitespace.</summary>
    /// <param name="text">The entry text.</param>
    /// <param name="index">The starting position.</param>
    /// <returns>The next non-whitespace position.</returns>
    private static int SkipWhiteSpace(string text, int index)
    {
        while (index < text.Length && char.IsWhiteSpace(text[index]))
        {
            index++;
        }

        return index;
    }
}
