// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MigrationSampleCapture;

/// <summary>Matches window titles using PowerShell-style wildcard patterns.</summary>
internal static class WindowTitlePattern
{
    /// <summary>Determines whether a title matches a validated wildcard pattern.</summary>
    /// <param name="pattern">The wildcard pattern.</param>
    /// <param name="title">The title to match.</param>
    /// <returns>Whether the title matches.</returns>
    internal static bool IsMatch(string pattern, string title) => MatchWildcard(pattern, title, 0, 0);

    /// <summary>Rejects malformed character classes before searching for windows.</summary>
    /// <param name="pattern">The wildcard pattern to validate.</param>
    internal static void Validate(string pattern)
    {
        var index = 0;
        while (index < pattern.Length)
        {
            if (pattern[index] == '[')
            {
                index++;
                _ = MatchClass(pattern, ref index, default);
            }
            else
            {
                _ = ReadCharacter(pattern, ref index);
            }
        }
    }

    /// <summary>Reads an optionally escaped character, ignoring case.</summary>
    /// <param name="pattern">The wildcard pattern.</param>
    /// <param name="index">The current index, advanced past the character.</param>
    /// <returns>The normalized character.</returns>
    private static char ReadCharacter(string pattern, ref int index)
    {
        var character = pattern[index];
        index++;
        if (character == '`' && index < pattern.Length)
        {
            character = pattern[index];
            index++;
        }

        return char.ToUpperInvariant(character);
    }

    /// <summary>Checks a character against a bracketed set or range.</summary>
    /// <param name="pattern">The wildcard pattern.</param>
    /// <param name="index">The current index, advanced past the class.</param>
    /// <param name="value">The character to check.</param>
    /// <returns>Whether the class matches the character.</returns>
    private static bool MatchClass(string pattern, ref int index, char value)
    {
        var matched = false;
        var first = true;
        var target = char.ToUpperInvariant(value);
        while (index < pattern.Length)
        {
            if (pattern[index] == ']' && !first)
            {
                index++;
                return matched;
            }

            first = false;
            var start = ReadCharacter(pattern, ref index);
            if (index + 1 < pattern.Length && pattern[index] == '-' && pattern[index + 1] != ']')
            {
                index++;
                var end = ReadCharacter(pattern, ref index);
                if (start > end)
                {
                    throw new ArgumentException($"Invalid wildcard pattern '{pattern}'.");
                }

                matched |= target >= start && target <= end;
            }
            else
            {
                matched |= target == start;
            }
        }

        throw new ArgumentException($"Invalid wildcard pattern '{pattern}'.");
    }

    /// <summary>Tries each possible length matched by an asterisk.</summary>
    /// <param name="pattern">The wildcard pattern.</param>
    /// <param name="title">The title to match.</param>
    /// <param name="patternIndex">The next pattern index.</param>
    /// <param name="titleIndex">The next title index.</param>
    /// <returns>Whether a match was found.</returns>
    private static bool MatchStar(string pattern, string title, int patternIndex, int titleIndex)
    {
        for (var next = titleIndex; next <= title.Length; next++)
        {
            if (MatchWildcard(pattern, title, patternIndex, next))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Matches the remaining pattern against the remaining title.</summary>
    /// <param name="pattern">The wildcard pattern.</param>
    /// <param name="title">The title to match.</param>
    /// <param name="patternIndex">The next pattern index.</param>
    /// <param name="titleIndex">The next title index.</param>
    /// <returns>Whether the remainder matches.</returns>
    private static bool MatchWildcard(string pattern, string title, int patternIndex, int titleIndex)
    {
        while (patternIndex < pattern.Length)
        {
            var character = pattern[patternIndex];
            if (character == '*')
            {
                return MatchStar(pattern, title, patternIndex + 1, titleIndex);
            }

            if (titleIndex >= title.Length)
            {
                return false;
            }

            if (character == '[')
            {
                patternIndex++;
                if (!MatchClass(pattern, ref patternIndex, title[titleIndex]))
                {
                    return false;
                }
            }
            else if (character == '?')
            {
                patternIndex++;
            }
            else if (ReadCharacter(pattern, ref patternIndex) != char.ToUpperInvariant(title[titleIndex]))
            {
                return false;
            }

            titleIndex++;
        }

        return titleIndex == title.Length;
    }
}
