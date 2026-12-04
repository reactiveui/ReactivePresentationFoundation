// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <content>Looks words up with the capitalisation rules, the affix rules and the compound rules of Hunspell.</content>
internal sealed partial class HunspellDictionary
{
    /// <summary>The apostrophe of typewriters, which the word lists use.</summary>
    private const char Apostrophe = '\'';

    /// <summary>The apostrophe of typesetting, which text editors insert.</summary>
    private const char TypographicApostrophe = '’';

    /// <summary>The most parts a compound word may have.</summary>
    private const int MaxCompoundParts = 4;

    /// <summary>Checks whether a word is spelled correctly.</summary>
    /// <param name="word">The word, without surrounding punctuation.</param>
    /// <returns>True when the word, in its capitalisation, is in the list or derived from a word of it.</returns>
    internal bool IsCorrect(string word) => IsCorrectConverted(_affixes.ConvertInput(word));

    /// <summary>Checks a word already converted from input.</summary>
    /// <param name="word">The converted word.</param>
    /// <returns>Whether the word is correct.</returns>
    internal bool IsCorrectConverted(string word)
    {
        if (word.Length == 0)
        {
            return true;
        }

        var form = word.Replace(TypographicApostrophe, Apostrophe);
        var culture = _affixes.Culture;
        var lower = SpellingCasing.ToLower(form, culture);
        var title = SpellingCasing.ToTitle(form, culture);
        if (IsForbidden(form) || IsForbidden(lower) || IsForbidden(title))
        {
            return false;
        }

        var found = SpellingCasing.Classify(form) switch
        {
            CapitalizationKind.NoCaps => Find(form, true),
            CapitalizationKind.InitialCap => Find(form, true) || Find(lower, false),
            CapitalizationKind.AllCaps => Find(form, true) || Find(title, false) || Find(lower, false),
            _ => Find(form, true),
        };
        return found || IsBrokenCorrect(form);
    }

    /// <summary>Checks whether a flag is among flags.</summary>
    /// <param name="flags">The flags.</param>
    /// <param name="flag">The flag, or <see cref="HunspellAffixData.NoFlag"/>.</param>
    /// <returns>Whether the flag is set.</returns>
    private static bool HasFlag(int[] flags, int flag) => flag != HunspellAffixData.NoFlag && Array.IndexOf(flags, flag) >= 0;

    /// <summary>Checks the flags of a word of the list for a use as a whole word.</summary>
    /// <param name="flags">The flags of the word.</param>
    /// <param name="standalone">Whether the word is used without an affix and outside a compound word.</param>
    /// <param name="keepCaseAllowed">Whether a word that has to keep its capitalisation may be used.</param>
    /// <returns>Whether the word is acceptable.</returns>
    private bool IsUsable(int[] flags, bool standalone, bool keepCaseAllowed)
    {
        if (HasFlag(flags, _affixes.ForbiddenFlag))
        {
            return false;
        }

        if (!keepCaseAllowed && HasFlag(flags, _affixes.KeepCaseFlag))
        {
            return false;
        }

        return !standalone || (!HasFlag(flags, _affixes.NeedAffixFlag) && !HasFlag(flags, _affixes.OnlyInCompoundFlag));
    }

    /// <summary>Checks whether a word of the list is marked as wrong.</summary>
    /// <param name="word">The word.</param>
    /// <returns>Whether the word is in the list with the forbidden flag.</returns>
    private bool IsForbidden(string word) => _stems.TryGetValue(word, out var flags) && HasFlag(flags, _affixes.ForbiddenFlag);

    /// <summary>Looks a word up in exactly its capitalisation.</summary>
    /// <param name="word">The word.</param>
    /// <param name="keepCaseAllowed">Whether a word that has to keep its capitalisation may match.</param>
    /// <returns>Whether the word is in the list, or derived from one of it, or a compound word.</returns>
    private bool Find(string word, bool keepCaseAllowed)
    {
        if (_stems.TryGetValue(word, out var flags) && IsUsable(flags, true, keepCaseAllowed))
        {
            return true;
        }

        if (FindWithAffixes(word, keepCaseAllowed))
        {
            return true;
        }

        if (_affixes.CompoundFlag != HunspellAffixData.NoFlag && IsCompound(word, keepCaseAllowed, MaxCompoundParts))
        {
            return true;
        }

        return _affixes.CompoundRules.Count > 0 && IsCompoundByRule(word, keepCaseAllowed);
    }

    /// <summary>Looks for a stem that the word was derived from.</summary>
    /// <param name="word">The word.</param>
    /// <param name="keepCaseAllowed">Whether a stem that has to keep its capitalisation may match.</param>
    /// <returns>Whether the word has a prefix, a suffix, or both, of a stem of the list.</returns>
    private bool FindWithAffixes(string word, bool keepCaseAllowed)
    {
        if (FindBySuffix(word, null, keepCaseAllowed))
        {
            return true;
        }

        var longest = Math.Min(_affixes.MaxPrefixLength, word.Length - 1);
        for (var length = 0; length <= longest; length++)
        {
            foreach (var prefix in _affixes.PrefixesAdding(word[..length]))
            {
                if (prefix.TryRemove(word, out var stem) && FindByPrefix(stem, prefix, keepCaseAllowed))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Checks a word whose prefix was removed.</summary>
    /// <param name="stem">The word without the prefix.</param>
    /// <param name="prefix">The prefix rule.</param>
    /// <param name="keepCaseAllowed">Whether a stem that has to keep its capitalisation may match.</param>
    /// <returns>Whether the stem takes the prefix, either as it is or with a suffix.</returns>
    private bool FindByPrefix(string stem, AffixRule prefix, bool keepCaseAllowed) =>
        StemTakes(stem, prefix.Flag, HunspellAffixData.NoFlag, keepCaseAllowed) || (prefix.CrossProduct && FindBySuffix(stem, prefix, keepCaseAllowed));

    /// <summary>Looks for a stem that a word with a suffix, and possibly a prefix, was derived from.</summary>
    /// <param name="word">The word, without the prefix that was removed.</param>
    /// <param name="prefix">The prefix rule that was removed, or null.</param>
    /// <param name="keepCaseAllowed">Whether a stem that has to keep its capitalisation may match.</param>
    /// <returns>Whether the word is derived from a stem with the rules.</returns>
    private bool FindBySuffix(string word, AffixRule? prefix, bool keepCaseAllowed)
    {
        var otherFlag = prefix?.Flag ?? HunspellAffixData.NoFlag;
        var longest = Math.Min(_affixes.MaxSuffixLength, word.Length - 1);
        for (var length = 0; length <= longest; length++)
        {
            foreach (var suffix in _affixes.SuffixesAdding(word[^length..]))
            {
                if ((prefix is null || suffix.CrossProduct) && suffix.TryRemove(word, out var stem) && SuffixedStemTakes(stem, suffix, otherFlag, keepCaseAllowed))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Checks a word whose suffix was removed, including a suffix that follows another one.</summary>
    /// <param name="stem">The word without the suffix.</param>
    /// <param name="suffix">The suffix rule that was removed.</param>
    /// <param name="prefixFlag">The flag of the prefix that was removed, or <see cref="HunspellAffixData.NoFlag"/>.</param>
    /// <param name="keepCaseAllowed">Whether a stem that has to keep its capitalisation may match.</param>
    /// <returns>Whether the stem takes the suffix.</returns>
    private bool SuffixedStemTakes(string stem, AffixRule suffix, int prefixFlag, bool keepCaseAllowed)
    {
        if (StemTakes(stem, suffix.Flag, prefixFlag, keepCaseAllowed))
        {
            return true;
        }

        var longest = Math.Min(_affixes.MaxSuffixLength, stem.Length - 1);
        for (var length = 0; length <= longest; length++)
        {
            foreach (var inner in _affixes.SuffixesAdding(stem[^length..]))
            {
                if (inner.AllowsContinuation(suffix.Flag) && inner.TryRemove(stem, out var root) && StemTakes(root, inner.Flag, prefixFlag, keepCaseAllowed))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Checks whether a stem of the list takes the rules with two flags.</summary>
    /// <param name="stem">The stem.</param>
    /// <param name="flag">The flag of the first rule.</param>
    /// <param name="otherFlag">The flag of the second rule, or <see cref="HunspellAffixData.NoFlag"/>.</param>
    /// <param name="keepCaseAllowed">Whether a stem that has to keep its capitalisation may match.</param>
    /// <returns>Whether the stem is in the list with the flags.</returns>
    private bool StemTakes(string stem, int flag, int otherFlag, bool keepCaseAllowed) =>
        _stems.TryGetValue(stem, out var flags)
        && HasFlag(flags, flag)
        && (otherFlag == HunspellAffixData.NoFlag || HasFlag(flags, otherFlag))
        && IsUsable(flags, false, keepCaseAllowed);

    /// <summary>Checks whether a word is made of parts that may be compounded.</summary>
    /// <param name="word">The word.</param>
    /// <param name="keepCaseAllowed">Whether a part that has to keep its capitalisation may match.</param>
    /// <param name="partsLeft">The number of parts that may still be split off.</param>
    /// <returns>Whether the word is a compound word.</returns>
    private bool IsCompound(string word, bool keepCaseAllowed, int partsLeft)
    {
        var minimum = _affixes.CompoundMin;
        if (partsLeft < 1 || word.Length < minimum + minimum)
        {
            return false;
        }

        for (var split = minimum; split <= word.Length - minimum; split++)
        {
            if (IsCompoundPart(word[..split], keepCaseAllowed)
                && (IsCompoundPart(word[split..], keepCaseAllowed) || IsCompound(word[split..], keepCaseAllowed, partsLeft - 1)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether a text is a word of the list that may be a part of a compound word.</summary>
    /// <param name="part">The text.</param>
    /// <param name="keepCaseAllowed">Whether a part that has to keep its capitalisation may match.</param>
    /// <returns>Whether the text is a compound part.</returns>
    private bool IsCompoundPart(string part, bool keepCaseAllowed) =>
        _stems.TryGetValue(part, out var flags) && HasFlag(flags, _affixes.CompoundFlag) && IsUsable(flags, false, keepCaseAllowed);
}
