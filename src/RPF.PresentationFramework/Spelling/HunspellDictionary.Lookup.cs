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

        var upper = char.IsUpper(form[0]);
        var found = SpellingCasing.Classify(form) switch
        {
            CapitalizationKind.NoCaps => Find(form, true, upper),
            CapitalizationKind.InitialCap => Find(form, true, upper) || Find(lower, false, upper),
            CapitalizationKind.AllCaps => Find(form, true, upper) || Find(title, false, upper) || Find(lower, false, upper),
            _ => Find(form, true, upper),
        };
        return found || IsBrokenCorrect(form);
    }

    /// <summary>Checks a word already converted from input, accepting only the forms one pass of the suggestions asks for.</summary>
    /// <param name="word">The converted word.</param>
    /// <param name="use">Whether words of the list, compound words or both are accepted.</param>
    /// <returns>Whether the word is correct in a form the pass accepts.</returns>
    /// <remarks>Any form is checked by <see cref="IsCorrectConverted(string)"/>, so the check of the text boxes keeps its direct path.</remarks>
    internal bool IsCorrectConverted(string word, CompoundUse use)
    {
        if (use == CompoundUse.Any)
        {
            return IsCorrectConverted(word);
        }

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

        return FindCased(form, lower, title, use) || (use != CompoundUse.Only && IsBrokenCorrect(form));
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

    /// <summary>Looks a word up in the capitalisations its own capitalisation allows.</summary>
    /// <param name="form">The word as written.</param>
    /// <param name="lower">The word in lower case.</param>
    /// <param name="title">The word with a capital first letter.</param>
    /// <param name="use">Whether words of the list, compound words or both are accepted.</param>
    /// <returns>Whether one of the forms is found.</returns>
    private bool FindCased(string form, string lower, string title, CompoundUse use)
    {
        var upper = char.IsUpper(form[0]);
        return SpellingCasing.Classify(form) switch
        {
            CapitalizationKind.InitialCap => Find(form, true, upper, use) || Find(lower, false, upper, use),
            CapitalizationKind.AllCaps => Find(form, true, upper, use) || Find(title, false, upper, use) || Find(lower, false, upper, use),
            _ => Find(form, true, upper, use),
        };
    }

    /// <summary>Looks a word up in exactly its capitalisation.</summary>
    /// <param name="word">The word.</param>
    /// <param name="keepCaseAllowed">Whether a word that has to keep its capitalisation may match.</param>
    /// <param name="upperAllowed">Whether the input started with a capital letter, which a compound word that ends with a <c>FORCEUCASE</c> word needs.</param>
    /// <returns>Whether the word is in the list, or derived from one of it, or a compound word.</returns>
    private bool Find(string word, bool keepCaseAllowed, bool upperAllowed)
    {
        if (TryMatch(word, new(LookupRole.Word, keepCaseAllowed, HunspellAffixData.NoFlag), out _))
        {
            return true;
        }

        if (_affixes.HasCompoundFlags && IsCompoundWord(word, keepCaseAllowed, upperAllowed))
        {
            return true;
        }

        return _affixes.CompoundRules.Count > 0 && IsCompoundByRule(word, keepCaseAllowed);
    }

    /// <summary>Looks a word up in exactly its capitalisation, either as a word of the list or its affixed form only, or as a compound word only.</summary>
    /// <param name="word">The word.</param>
    /// <param name="keepCaseAllowed">Whether a word that has to keep its capitalisation may match.</param>
    /// <param name="upperAllowed">Whether the input started with a capital letter, which a compound word that ends with a <c>FORCEUCASE</c> word needs.</param>
    /// <param name="use">Either <see cref="CompoundUse.Never"/> or <see cref="CompoundUse.Only"/>.</param>
    /// <returns>Whether the word is found in the form the use accepts.</returns>
    private bool Find(string word, bool keepCaseAllowed, bool upperAllowed, CompoundUse use)
    {
        if (use == CompoundUse.Never)
        {
            return TryMatch(word, new(LookupRole.Word, keepCaseAllowed, HunspellAffixData.NoFlag), out _);
        }

        if (_affixes.HasCompoundFlags && IsCompoundWord(word, keepCaseAllowed, upperAllowed))
        {
            return true;
        }

        return _affixes.CompoundRules.Count > 0 && IsCompoundByRule(word, keepCaseAllowed);
    }
}
