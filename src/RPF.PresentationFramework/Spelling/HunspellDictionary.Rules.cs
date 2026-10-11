// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;

namespace RPF.Presentation.Spelling;

/// <content>Looks words up that are broken at the <c>BREAK</c> patterns of the affix file, or are compound words by the <c>COMPOUNDRULE</c> patterns.</content>
internal sealed partial class HunspellDictionary
{
    /// <summary>The number of break points in a word at which Hunspell gives up looking for a way to break it.</summary>
    private const int MaxBreakPoints = 10;

    /// <summary>The character that marks a break pattern that only applies at the start of a word.</summary>
    private const char StartMarker = '^';

    /// <summary>The character that marks a break pattern that only applies at the end of a word.</summary>
    private const char EndMarker = '$';

    /// <summary>Counts the places where a break pattern occurs in a word.</summary>
    /// <param name="word">The word.</param>
    /// <param name="patterns">The break patterns.</param>
    /// <returns>The number of positions at which some pattern starts.</returns>
    private static int CountBreakPoints(string word, string[] patterns)
    {
        var count = 0;
        for (var position = 0; position < word.Length; position++)
        {
            for (var index = 0; index < patterns.Length; index++)
            {
                if (word.AsSpan(position).StartsWith(patterns[index].AsSpan(), StringComparison.Ordinal))
                {
                    count++;
                    break;
                }
            }
        }

        return count;
    }

    /// <summary>
    /// Checks a word that is not in the list as a whole: it is correct when it can be broken at a break pattern into parts that are correct.
    /// A pattern <c>^x</c> cuts <c>x</c> from the start, <c>x$</c> cuts it from the end, and any other pattern splits the word at its first occurrence.
    /// </summary>
    /// <param name="word">The word, in the form that was looked up.</param>
    /// <returns>Whether the word can be broken into correct parts.</returns>
    private bool IsBrokenCorrect(string word)
    {
        var patterns = _affixes.BreakPatterns;
        if (patterns.Length == 0 || CountBreakPoints(word, patterns) >= MaxBreakPoints)
        {
            return false;
        }

        for (var index = 0; index < patterns.Length; index++)
        {
            if (IsCorrectAfterEdgeBreak(word, patterns[index]))
            {
                return true;
            }
        }

        for (var index = 0; index < patterns.Length; index++)
        {
            if (IsCorrectAfterInnerBreak(word, patterns[index]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks the rest of a word after a pattern cut something from its start or its end.</summary>
    /// <param name="word">The word.</param>
    /// <param name="pattern">The break pattern.</param>
    /// <returns>Whether the pattern is anchored, matches, and leaves a correct rest.</returns>
    private bool IsCorrectAfterEdgeBreak(string word, string pattern)
    {
        var length = pattern.Length;
        if (length == 1 || length > word.Length)
        {
            return false;
        }

        if (pattern[0] == StartMarker && word.AsSpan().StartsWith(pattern.AsSpan(1), StringComparison.Ordinal) && IsCorrectPart(word[(length - 1)..]))
        {
            return true;
        }

        return pattern[^1] == EndMarker && word.AsSpan().EndsWith(pattern.AsSpan(0, length - 1), StringComparison.Ordinal) && IsCorrectPart(word[..(word.Length - length + 1)]);
    }

    /// <summary>Checks the two sides of the first place where a pattern occurs inside a word.</summary>
    /// <param name="word">The word.</param>
    /// <param name="pattern">The break pattern.</param>
    /// <returns>Whether the pattern occurs inside the word and both sides are correct.</returns>
    private bool IsCorrectAfterInnerBreak(string word, string pattern)
    {
        var found = word.IndexOf(pattern, StringComparison.Ordinal);
        return found > 0 && found < word.Length - pattern.Length && IsCorrectPart(word[..found]) && IsCorrectPart(word[(found + pattern.Length)..]);
    }

    /// <summary>Checks one part of a broken word as a word of its own.</summary>
    /// <param name="part">The part.</param>
    /// <returns>Whether the part is correct; the empty part is not.</returns>
    private bool IsCorrectPart(string part) => part.Length > 0 && IsCorrectConverted(part);

    /// <summary>Checks whether a word is made of parts that follow a <c>COMPOUNDRULE</c>.</summary>
    /// <param name="word">The word.</param>
    /// <param name="keepCaseAllowed">Whether a part that has to keep its capitalisation may match.</param>
    /// <returns>Whether some rule accepts the word.</returns>
    private bool IsCompoundByRule(string word, bool keepCaseAllowed)
    {
        var minimum = _affixes.CompoundMin;
        if (word.Length < minimum + minimum)
        {
            return false;
        }

        var rules = _affixes.CompoundRules;
        for (var index = 0; index < rules.Count; index++)
        {
            var rule = rules[index];
            var size = (word.Length + 1) * (rule.Length + 1);
            var failed = ArrayPool<bool>.Shared.Rent(size);
            try
            {
                Array.Clear(failed, 0, size);
                if (MatchesRule(word, rule, 0, 0, keepCaseAllowed, failed))
                {
                    return true;
                }
            }
            finally
            {
                ArrayPool<bool>.Shared.Return(failed);
            }
        }

        return false;
    }

    /// <summary>Matches the rest of a word with the rest of a compound rule.</summary>
    /// <param name="word">The word.</param>
    /// <param name="rule">The rule.</param>
    /// <param name="position">The start of the rest of the word.</param>
    /// <param name="item">The index of the flag of the rule that has to match next.</param>
    /// <param name="keepCaseAllowed">Whether a part that has to keep its capitalisation may match.</param>
    /// <param name="failed">The states that were tried and failed, by position and flag.</param>
    /// <returns>Whether the rest of the word matches.</returns>
    private bool MatchesRule(string word, HunspellCompoundRule rule, int position, int item, bool keepCaseAllowed, bool[] failed)
    {
        if (position == word.Length)
        {
            return rule.CanEndAt(item);
        }

        if (item == rule.Length)
        {
            return false;
        }

        var state = (position * (rule.Length + 1)) + item;
        if (failed[state])
        {
            return false;
        }

        if (rule.IsOptional(item) && MatchesRule(word, rule, position, item + 1, keepCaseAllowed, failed))
        {
            return true;
        }

        if (MatchesParts(word, rule, position, item, keepCaseAllowed, failed))
        {
            return true;
        }

        failed[state] = true;
        return false;
    }

    /// <summary>Tries every part that can start at a position and has the flag of a rule item.</summary>
    /// <param name="word">The word.</param>
    /// <param name="rule">The rule.</param>
    /// <param name="position">The start of the part.</param>
    /// <param name="item">The index of the flag of the rule that the part needs.</param>
    /// <param name="keepCaseAllowed">Whether a part that has to keep its capitalisation may match.</param>
    /// <param name="failed">The states that were tried and failed.</param>
    /// <returns>Whether a part is followed by a match of the rest.</returns>
    private bool MatchesParts(string word, HunspellCompoundRule rule, int position, int item, bool keepCaseAllowed, bool[] failed)
    {
        for (var end = position + _affixes.CompoundMin; end <= word.Length; end++)
        {
            // A single part that is the whole word is no compound word.
            if ((position == 0 && end == word.Length) || !IsRulePart(word.AsSpan(position, end - position), rule.FlagAt(item), keepCaseAllowed, end == word.Length))
            {
                continue;
            }

            if ((rule.Repeats(item) && MatchesRule(word, rule, end, item, keepCaseAllowed, failed)) || MatchesRule(word, rule, end, item + 1, keepCaseAllowed, failed))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether a text is a word of the list that has a flag and may be a part of a compound word; the last part may also be a word with suffixes.</summary>
    /// <param name="part">The text.</param>
    /// <param name="flag">The flag.</param>
    /// <param name="keepCaseAllowed">Whether a part that has to keep its capitalisation may match.</param>
    /// <param name="last">Whether the part ends the word, which may have suffixes.</param>
    /// <returns>Whether the text is such a part.</returns>
    private bool IsRulePart(ReadOnlySpan<char> part, int flag, bool keepCaseAllowed, bool last) =>
        last
            ? TryMatch(part, new(LookupRole.RuleLast, keepCaseAllowed, flag), out _)
            : _stemLookup.TryGetValue(part, out var flags) && HasFlag(flags, flag) && IsUsable(flags, false, keepCaseAllowed);
}
