// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <content>Checks compound words that are made with <c>COMPOUNDFLAG</c>, <c>COMPOUNDBEGIN</c>, <c>COMPOUNDMIDDLE</c> and <c>COMPOUNDEND</c>.</content>
internal sealed partial class HunspellDictionary
{
    /// <summary>The most splits that are tried for one text; compounding is bounded so that a long unknown word is rejected quickly.</summary>
    private const int CompoundBudget = 20_000;

    /// <summary>The hyphen, which two parts of a compound word may be joined with.</summary>
    private const char Hyphen = '-';

    /// <summary>The number of letters before a boundary that the triple-letter check looks at.</summary>
    private const int TripleLookBehind = 2;

    /// <summary>Checks the text that two parts of a compound word make for the end of a part, or a part that is the same.</summary>
    /// <param name="word">The text.</param>
    /// <param name="at">The position where the second part starts.</param>
    /// <returns>Whether a capital letter is at the boundary and the boundary is no hyphen.</returns>
    private static bool IsCaseBoundary(ReadOnlySpan<char> word, int at) =>
        at > 0 && at < word.Length && (char.IsUpper(word[at - 1]) || char.IsUpper(word[at])) && word[at - 1] != Hyphen && word[at] != Hyphen;

    /// <summary>Checks whether three equal letters meet at a boundary between two parts.</summary>
    /// <param name="word">The text.</param>
    /// <param name="at">The position where the second part starts.</param>
    /// <returns>Whether the letters on both sides of the boundary are equal and a third one is next to them.</returns>
    private static bool IsTripleBoundary(ReadOnlySpan<char> word, int at)
    {
        if (at < 1 || at >= word.Length || word[at - 1] != word[at])
        {
            return false;
        }

        return (at >= TripleLookBehind && word[at - 1] == word[at - TripleLookBehind]) || (at + 1 < word.Length && word[at - 1] == word[at + 1]);
    }

    /// <summary>Checks one <c>CHECKCOMPOUNDPATTERN</c> line against the place where two parts meet.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="word">The text.</param>
    /// <param name="left">The part before.</param>
    /// <param name="right">The part that follows.</param>
    /// <param name="at">The position where the second part starts.</param>
    /// <returns>Whether the texts and flags of the pattern are those of the two parts.</returns>
    private static bool MatchesPattern(HunspellCompoundPattern pattern, ReadOnlySpan<char> word, in AffixMatch left, in AffixMatch right, int at) =>
        word[..at].EndsWith(pattern.EndText, StringComparison.Ordinal)
        && word[at..].StartsWith(pattern.BeginText, StringComparison.Ordinal)
        && (!pattern.OnlyStems || left.Chain.IsEmpty)
        && (pattern.EndFlag == HunspellAffixData.NoFlag || HasFlag(left.Flags, pattern.EndFlag))
        && (pattern.BeginFlag == HunspellAffixData.NoFlag || HasFlag(right.Flags, pattern.BeginFlag));

    /// <summary>Checks a text as a compound word.</summary>
    /// <param name="word">The text.</param>
    /// <param name="keepCaseAllowed">Whether a part that has to keep its capitalisation may match.</param>
    /// <param name="upperAllowed">Whether the input started with a capital letter.</param>
    /// <returns>Whether the text is made of parts that the compound flags allow.</returns>
    private bool IsCompoundWord(string word, bool keepCaseAllowed, bool upperAllowed)
    {
        var search = new CompoundSearch(word, keepCaseAllowed, upperAllowed, CompoundBudget);
        return Extend(ref search, 0, default, default) || IsSimplifiedCompound(word, keepCaseAllowed, upperAllowed);
    }

    /// <summary>Checks a text that has the replacement of a <c>CHECKCOMPOUNDPATTERN</c> line where the two texts of the pattern meet.</summary>
    /// <param name="word">The text.</param>
    /// <param name="keepCaseAllowed">Whether a part that has to keep its capitalisation may match.</param>
    /// <param name="upperAllowed">Whether the input started with a capital letter.</param>
    /// <returns>Whether the text is the simplified form of a compound word.</returns>
    private bool IsSimplifiedCompound(string word, bool keepCaseAllowed, bool upperAllowed)
    {
        var patterns = _affixes.CompoundPatterns;
        for (var index = 0; index < patterns.Count; index++)
        {
            var pattern = patterns[index];
            if (pattern.Replacement.Length > 0 && IsSimplifiedBy(word, index, pattern, keepCaseAllowed, upperAllowed))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks the places where the replacement of a pattern stands in a text, as the two texts of the pattern.</summary>
    /// <param name="word">The text.</param>
    /// <param name="index">The index of the pattern.</param>
    /// <param name="pattern">The pattern.</param>
    /// <param name="keepCaseAllowed">Whether a part that has to keep its capitalisation may match.</param>
    /// <param name="upperAllowed">Whether the input started with a capital letter.</param>
    /// <returns>Whether the text with the texts of the pattern in place of the replacement is a compound word.</returns>
    private bool IsSimplifiedBy(string word, int index, HunspellCompoundPattern pattern, bool keepCaseAllowed, bool upperAllowed)
    {
        var offset = 0;
        while (offset < word.Length)
        {
            var found = word.IndexOf(pattern.Replacement, offset, StringComparison.Ordinal);
            if (found < 0)
            {
                return false;
            }

            var expanded = string.Concat(word.AsSpan(0, found), pattern.EndText, pattern.BeginText, word.AsSpan(found + pattern.Replacement.Length));
            var search = new CompoundSearch(expanded, keepCaseAllowed, upperAllowed, CompoundBudget)
            {
                IgnoredPattern = index,
                IgnoredAt = found + pattern.EndText.Length,
            };
            if (Extend(ref search, 0, default, default))
            {
                return true;
            }

            offset = found + 1;
        }

        return false;
    }

    /// <summary>Tries the places where the next part of a compound word may end.</summary>
    /// <param name="search">The state of the search.</param>
    /// <param name="start">The position where the next part starts.</param>
    /// <param name="tally">The words and syllables of the parts before.</param>
    /// <param name="previous">The part before, or a default match for the first part.</param>
    /// <returns>Whether the text from the position on is a series of parts that completes a compound word.</returns>
    private bool Extend(ref CompoundSearch search, int start, CompoundTally tally, in AffixMatch previous)
    {
        var minimum = _affixes.CompoundMin;
        var length = search.Word.Length;
        for (var split = start + minimum; split <= length - minimum; split++)
        {
            if (!search.TryUseSplit())
            {
                return false;
            }

            if (TryPartAt(ref search, start, split, tally, previous))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Tries one part of a compound word that ends at a position, and then the rest.</summary>
    /// <param name="search">The state of the search.</param>
    /// <param name="start">The position where the part starts.</param>
    /// <param name="split">The position where the part ends.</param>
    /// <param name="tally">The words and syllables of the parts before.</param>
    /// <param name="previous">The part before, or a default match for the first part.</param>
    /// <returns>Whether the text completes to a compound word.</returns>
    private bool TryPartAt(ref CompoundSearch search, int start, int split, CompoundTally tally, in AffixMatch previous)
    {
        var role = previous.Stem is null ? LookupRole.First : LookupRole.Middle;
        var context = new LookupContext(role, search.KeepCaseAllowed, HunspellAffixData.NoFlag);
        var part = search.Word[start..split];
        if (!TryMatch(part, context, out var match) || !IsPairAllowed(ref search, previous, match, start, split))
        {
            return false;
        }

        var total = new CompoundTally(tally.Words + WordsOf(match), tally.Syllables + InnerPartSyllables(part, match));

        // Without a syllable limit no last part can bring the words back within COMPOUNDWORDMAX, so the search stops here.
        if (_affixes.CompoundMaxSyllables <= 0 && ExceedsWordLimit(total.Words + 1))
        {
            return false;
        }

        return TryLastPart(ref search, split, total, match) || Extend(ref search, split, total, match) || TryRestoredLetter(ref search, split, total, match);
    }

    /// <summary>Tries the rest of the text as the last part of a compound word.</summary>
    /// <param name="search">The state of the search.</param>
    /// <param name="split">The position where the last part starts.</param>
    /// <param name="tally">The words and syllables of the parts before.</param>
    /// <param name="previous">The part before.</param>
    /// <returns>Whether the rest is a last part that the parts before allow.</returns>
    private bool TryLastPart(ref CompoundSearch search, int split, CompoundTally tally, in AffixMatch previous)
    {
        var context = new LookupContext(LookupRole.Last, search.KeepCaseAllowed, HunspellAffixData.NoFlag);
        var part = search.Word[split..];
        if (!TryMatch(part, context, out var last) || ExceedsMaximum(tally, part, last))
        {
            return false;
        }

        if (HasFlag(last.Flags, _affixes.ForceUpperCaseFlag) && !search.UpperAllowed)
        {
            return false;
        }

        return IsPairAllowed(ref search, previous, last, split, search.Word.Length);
    }

    /// <summary>Tries the form with a letter written once that a compound word has twice, such as <c>Schiffahrt</c> for <c>Schiff</c> and <c>fahrt</c>.</summary>
    /// <param name="search">The state of the search.</param>
    /// <param name="split">The position where the part before ends.</param>
    /// <param name="tally">The words and syllables of the parts up to there.</param>
    /// <param name="previous">The part before.</param>
    /// <returns>Whether the text with the letter written out completes to a compound word.</returns>
    private bool TryRestoredLetter(ref CompoundSearch search, int split, CompoundTally tally, in AffixMatch previous)
    {
        var word = search.Word;
        if (!_affixes.SimplifiedTriple || split < TripleLookBehind || word[split - 1] != word[split - TripleLookBehind])
        {
            return false;
        }

        var restored = string.Concat(word[..split], word.Slice(split - 1, 1), word[split..]);
        var inner = new CompoundSearch(restored, search.KeepCaseAllowed, search.UpperAllowed, search.Budget)
        {
            IgnoredPattern = search.IgnoredPattern,
            IgnoredAt = search.IgnoredAt,
            SimplifiedAt = split,
        };
        var found = TryLastPart(ref inner, split, tally, previous) || Extend(ref inner, split, tally, previous);
        search.Budget = inner.Budget;
        return found;
    }

    /// <summary>Counts the words a part is worth against <c>COMPOUNDWORDMAX</c>.</summary>
    /// <param name="match">The part.</param>
    /// <returns>Two for a stem that has the compound root flag, otherwise one.</returns>
    private int WordsOf(in AffixMatch match) => HasFlag(match.Flags, _affixes.CompoundRootFlag) ? TwoLevels : OneLevel;

    /// <summary>Checks a number of words against <c>COMPOUNDWORDMAX</c>.</summary>
    /// <param name="words">The number of words.</param>
    /// <returns>Whether the file limits the words and the number is above the limit.</returns>
    private bool ExceedsWordLimit(int words) => _affixes.CompoundWordMax > 0 && words > _affixes.CompoundWordMax;

    /// <summary>Checks a compound word that ends with a last part against <c>COMPOUNDWORDMAX</c> and the syllable limit of <c>COMPOUNDSYLLABLE</c>.</summary>
    /// <param name="tally">The words and syllables of the parts before the last part.</param>
    /// <param name="part">The written text of the last part.</param>
    /// <param name="last">The last part.</param>
    /// <returns>Whether the word has more words than the file allows and its syllables do not allow more words.</returns>
    private bool ExceedsMaximum(CompoundTally tally, ReadOnlySpan<char> part, in AffixMatch last) =>
        ExceedsWordLimit(tally.Words + WordsOf(last)) && !_affixes.IsWithinSyllableLimit(tally.Syllables + LastPartSyllables(part, last));

    /// <summary>Checks the rules that depend on two parts that meet: repeated word, capital, triple letter, pattern and replacement.</summary>
    /// <param name="search">The state of the search.</param>
    /// <param name="left">The part before, or a default match when there is none.</param>
    /// <param name="right">The part that follows.</param>
    /// <param name="at">The position where the second part starts.</param>
    /// <param name="end">The position where the second part ends.</param>
    /// <returns>Whether the two parts may meet.</returns>
    private bool IsPairAllowed(ref CompoundSearch search, in AffixMatch left, in AffixMatch right, int at, int end)
    {
        if (left.Stem is null)
        {
            return true;
        }

        return IsBoundaryAllowed(search.Word, search.SimplifiedAt, left, right, at)
            && !MatchesForbiddenPattern(ref search, left, right, at)
            && !(_affixes.CheckCompoundReplacements && IsMadeWordByReplacement(search.Word[..end], search.KeepCaseAllowed));
    }

    /// <summary>Checks the letters and stems where two parts meet: no repeated stem, no capital letter and no triple letter.</summary>
    /// <param name="word">The text.</param>
    /// <param name="simplifiedAt">The position where a letter was restored, or a negative number.</param>
    /// <param name="left">The part before.</param>
    /// <param name="right">The part that follows.</param>
    /// <param name="at">The position where the second part starts.</param>
    /// <returns>Whether the boundary is allowed.</returns>
    private bool IsBoundaryAllowed(ReadOnlySpan<char> word, int simplifiedAt, in AffixMatch left, in AffixMatch right, int at)
    {
        var settings = _affixes;
        if (settings.CheckCompoundDuplicates && string.Equals(left.Stem, right.Stem, StringComparison.Ordinal))
        {
            return false;
        }

        return !(settings.CheckCompoundCase && IsCaseBoundary(word, at)) && !(settings.CheckCompoundTriple && at != simplifiedAt && IsTripleBoundary(word, at));
    }

    /// <summary>Checks the <c>CHECKCOMPOUNDPATTERN</c> lines against the place where two parts meet.</summary>
    /// <param name="search">The state of the search.</param>
    /// <param name="left">The part before.</param>
    /// <param name="right">The part that follows.</param>
    /// <param name="at">The position where the second part starts.</param>
    /// <returns>Whether a pattern forbids the two parts to meet.</returns>
    private bool MatchesForbiddenPattern(ref CompoundSearch search, in AffixMatch left, in AffixMatch right, int at)
    {
        var patterns = _affixes.CompoundPatterns;
        for (var index = 0; index < patterns.Count; index++)
        {
            if (index == search.IgnoredPattern && at == search.IgnoredAt)
            {
                continue;
            }

            if (MatchesPattern(patterns[index], search.Word, left, right, at))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether a text becomes a correct word when one of the replacements of the <c>REP</c> table is applied to it.</summary>
    /// <param name="text">The text.</param>
    /// <param name="keepCaseAllowed">Whether a word that has to keep its capitalisation may match.</param>
    /// <returns>Whether a replacement makes the text a word of the list.</returns>
    private bool IsMadeWordByReplacement(ReadOnlySpan<char> text, bool keepCaseAllowed)
    {
        var context = new LookupContext(LookupRole.Word, keepCaseAllowed, HunspellAffixData.NoFlag);
        var replacements = _affixes.Replacements;
        for (var index = 0; index < replacements.Count; index++)
        {
            var (pattern, replacement) = replacements[index];
            if (pattern.Length > 0 && replacement.Length > 0 && IsWordAfterReplacing(text.ToString(), pattern, replacement, context))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Applies one replacement at each place it matches, and looks the result up.</summary>
    /// <param name="text">The text.</param>
    /// <param name="pattern">The pattern, in which <c>^</c> and <c>$</c> anchor it to the start and the end.</param>
    /// <param name="replacement">The replacement.</param>
    /// <param name="context">What the lookup asks for.</param>
    /// <returns>Whether a result is a word of the list.</returns>
    private bool IsWordAfterReplacing(string text, string pattern, string replacement, in LookupContext context)
    {
        var anchoredStart = pattern[0] == StartMarker;
        var anchoredEnd = pattern[^1] == EndMarker;
        var core = pattern.AsSpan().TrimStart(StartMarker).TrimEnd(EndMarker);
        if (core.IsEmpty)
        {
            return false;
        }

        var found = text.AsSpan().IndexOf(core, StringComparison.Ordinal);
        while (found >= 0)
        {
            if ((!anchoredStart || found == 0) && (!anchoredEnd || found + core.Length == text.Length))
            {
                var replaced = string.Concat(text.AsSpan(0, found), replacement, text.AsSpan(found + core.Length));
                if (TryMatch(replaced, context, out _))
                {
                    return true;
                }
            }

            var next = text.AsSpan(found + 1).IndexOf(core, StringComparison.Ordinal);
            found = next < 0 ? -1 : found + 1 + next;
        }

        return false;
    }
}
