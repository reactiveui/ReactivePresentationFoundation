// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <summary>The condition of an affix rule: a sequence of single-character patterns the stem has to start or end with.</summary>
internal sealed class AffixCondition
{
    /// <summary>The character that matches any character.</summary>
    private const char AnyCharacter = '.';

    /// <summary>The character that opens a character class.</summary>
    private const char ClassOpen = '[';

    /// <summary>The character that closes a character class.</summary>
    private const char ClassClose = ']';

    /// <summary>The character that negates a character class.</summary>
    private const char ClassNegation = '^';

    /// <summary>The condition that every stem meets.</summary>
    private static readonly AffixCondition Always = new([]);

    /// <summary>The patterns, one for each character the condition looks at.</summary>
    private readonly ConditionPart[] _parts;

    /// <summary>Initializes a new instance of the <see cref="AffixCondition"/> class.</summary>
    /// <param name="parts">The patterns.</param>
    private AffixCondition(ConditionPart[] parts) => _parts = parts;

    /// <summary>Reads the condition of an affix rule.</summary>
    /// <param name="text">The condition as it is written in the affix file.</param>
    /// <returns>The condition.</returns>
    internal static AffixCondition Parse(string text)
    {
        if (text.Length == 0 || text == ".")
        {
            return Always;
        }

        var parts = new List<ConditionPart>(text.Length);
        var index = 0;
        while (index < text.Length)
        {
            parts.Add(ParsePart(text, ref index));
        }

        return new([.. parts]);
    }

    /// <summary>Checks the start of a stem, as the condition of a prefix does.</summary>
    /// <param name="stem">The stem.</param>
    /// <returns>Whether the start of the stem meets the condition.</returns>
    internal bool MatchesStart(ReadOnlySpan<char> stem)
    {
        if (stem.Length < _parts.Length)
        {
            return false;
        }

        for (var index = 0; index < _parts.Length; index++)
        {
            if (!_parts[index].Matches(stem[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks the end of a stem, as the condition of a suffix does.</summary>
    /// <param name="stem">The stem.</param>
    /// <returns>Whether the end of the stem meets the condition.</returns>
    internal bool MatchesEnd(ReadOnlySpan<char> stem)
    {
        if (stem.Length < _parts.Length)
        {
            return false;
        }

        var offset = stem.Length - _parts.Length;
        for (var index = 0; index < _parts.Length; index++)
        {
            if (!_parts[index].Matches(stem[offset + index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Reads one pattern.</summary>
    /// <param name="text">The condition.</param>
    /// <param name="index">The position of the pattern, which moves behind it.</param>
    /// <returns>The pattern.</returns>
    private static ConditionPart ParsePart(string text, ref int index)
    {
        var current = text[index];
        index++;
        if (current == AnyCharacter)
        {
            return new(true, false, string.Empty);
        }

        if (current != ClassOpen)
        {
            return new(false, false, current.ToString());
        }

        var negated = index < text.Length && text[index] == ClassNegation;
        if (negated)
        {
            index++;
        }

        var end = text.IndexOf(ClassClose, index);
        if (end < 0)
        {
            end = text.Length;
        }

        var members = text[index..end];
        index = Math.Min(end + 1, text.Length);
        return new(false, negated, members);
    }

    /// <summary>One pattern of a condition.</summary>
    /// <param name="IsAny">Whether the pattern matches every character.</param>
    /// <param name="IsNegated">Whether the pattern matches the characters that are not members.</param>
    /// <param name="Members">The characters the pattern is made of.</param>
    private readonly record struct ConditionPart(bool IsAny, bool IsNegated, string Members)
    {
        /// <summary>Checks a character.</summary>
        /// <param name="value">The character.</param>
        /// <returns>Whether the pattern matches it.</returns>
        internal bool Matches(char value) => IsAny || (Members.Contains(value, StringComparison.Ordinal) != IsNegated);
    }
}
