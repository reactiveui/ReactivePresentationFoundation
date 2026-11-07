// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Text;

namespace Microsoft.Win32;

/// <summary>Formats and parses the folder dialog's multiple-selection name syntax.</summary>
internal static class FolderDialogNameSyntax
{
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
