// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;

namespace RPF.Presentation.Spelling;

/// <content>Finds the word of the list a text was derived from by removing prefixes and suffixes, up to two levels of one kind and one of the other.</content>
internal sealed partial class HunspellDictionary
{
    /// <summary>The number of characters of the buffer for the stems that stays on the stack.</summary>
    private const int StackChars = 512;

    /// <summary>The most rules that are removed from one text.</summary>
    private const int MaxRemovedRules = 3;

    /// <summary>The number of strip texts that a stem can be longer than the text it came from, at most, in each of the buffers.</summary>
    private const int StripAllowance = 3;

    /// <summary>The number of affix levels of the kind that takes one level.</summary>
    private const int OneLevel = 1;

    /// <summary>The number of affix levels of the kind that takes two levels.</summary>
    private const int TwoLevels = 2;

    /// <summary>Gets the number of prefixes that can be stacked.</summary>
    private int PrefixLevels => _affixes.ComplexPrefixes ? TwoLevels : OneLevel;

    /// <summary>Gets the number of suffixes that can be stacked.</summary>
    private int SuffixLevels => _affixes.ComplexPrefixes ? OneLevel : TwoLevels;

    /// <summary>Checks whether a flag is carried by a word of the list or by a rule that was removed to reach it.</summary>
    /// <param name="match">The word and the rules.</param>
    /// <param name="flag">The flag, or <see cref="HunspellAffixData.NoFlag"/>.</param>
    /// <returns>Whether the flag is carried.</returns>
    private static bool Carries(in AffixMatch match, int flag) => HasFlag(match.Flags, flag) || match.Chain.Any(flag);

    /// <summary>Checks whether a rule may be removed as the second one of its kind: it has to allow the one that was removed first.</summary>
    /// <param name="rule">The rule.</param>
    /// <param name="chain">The rules removed so far.</param>
    /// <returns>Whether the rule can follow.</returns>
    private static bool IsStackable(AffixRule rule, in AffixChain chain)
    {
        var outer = chain.OuterOf(rule.IsPrefix);
        return outer is null || rule.AllowsContinuation(outer.Flag);
    }

    /// <summary>Checks whether a rule applies, because the word of the list has its flag or the rule of the other kind that was removed allows it.</summary>
    /// <param name="flags">The flags of the word of the list.</param>
    /// <param name="rule">The rule.</param>
    /// <param name="partner">The innermost rule of the other kind, or null.</param>
    /// <returns>Whether the rule is licensed.</returns>
    private static bool IsLicensedBy(int[] flags, AffixRule rule, AffixRule? partner) => HasFlag(flags, rule.Flag) || (partner?.AllowsContinuation(rule.Flag) ?? false);

    /// <summary>Counts the rules of a chain that have the flag.</summary>
    /// <param name="chain">The rules.</param>
    /// <param name="flag">The flag.</param>
    /// <returns>The number of rules that have the flag among their continuation flags.</returns>
    private static int CountNeedy(in AffixChain chain, int flag) =>
        (chain.PrefixFirst?.AllowsContinuation(flag) == true ? 1 : 0)
        + (chain.PrefixSecond?.AllowsContinuation(flag) == true ? 1 : 0)
        + (chain.SuffixFirst?.AllowsContinuation(flag) == true ? 1 : 0)
        + (chain.SuffixSecond?.AllowsContinuation(flag) == true ? 1 : 0);

    /// <summary>Checks that the rules that were removed apply to the word of the list and to each other.</summary>
    /// <param name="match">The word and the rules.</param>
    /// <returns>Whether the flags license every rule and the rules may be combined.</returns>
    private static bool IsLicensed(in AffixMatch match)
    {
        var prefix = match.Chain.InnerPrefix;
        var suffix = match.Chain.InnerSuffix;
        if (prefix is null)
        {
            return suffix is null || IsLicensedBy(match.Flags, suffix, null);
        }

        return suffix is null ? IsLicensedBy(match.Flags, prefix, null) : IsPairLicensed(match, prefix, suffix);
    }

    /// <summary>Checks a prefix and a suffix that were removed together: the classes combine and each rule is licensed by the word or by the other rule.</summary>
    /// <param name="match">The word and the rules.</param>
    /// <param name="prefix">The prefix next to the stem.</param>
    /// <param name="suffix">The suffix next to the stem.</param>
    /// <returns>Whether the two rules may be used together on the word.</returns>
    private static bool IsPairLicensed(in AffixMatch match, AffixRule prefix, AffixRule suffix) =>
        match.Chain.AllCrossProduct
        && (HasFlag(match.Flags, prefix.Flag) || HasFlag(match.Flags, suffix.Flag))
        && IsLicensedBy(match.Flags, prefix, suffix)
        && IsLicensedBy(match.Flags, suffix, prefix);

    /// <summary>Finds the word of the list that a text was derived from.</summary>
    /// <param name="word">The text.</param>
    /// <param name="context">What the lookup asks for.</param>
    /// <param name="match">The word of the list and the rules removed from the text.</param>
    /// <returns>Whether the text is a word of the list, or derived from one by rules that suit the context.</returns>
    private bool TryMatch(ReadOnlySpan<char> word, in LookupContext context, out AffixMatch match)
    {
        if (_affixes.MaxPrefixLength == 0 && _affixes.MaxSuffixLength == 0)
        {
            return TryRoot(word, default, context, out match);
        }

        var capacity = MaxRemovedRules * (word.Length + (_affixes.MaxStripLength * StripAllowance));
        char[]? rented = null;
        Span<char> scratch = capacity <= StackChars ? stackalloc char[StackChars] : (rented = ArrayPool<char>.Shared.Rent(capacity));
        try
        {
            return MatchPrefixes(word, default, context, scratch, out match);
        }
        finally
        {
            if (rented is not null)
            {
                ArrayPool<char>.Shared.Return(rented);
            }
        }
    }

    /// <summary>Looks for the word of the list in a text after zero or more prefixes were removed.</summary>
    /// <param name="word">The text.</param>
    /// <param name="chain">The rules removed so far.</param>
    /// <param name="context">What the lookup asks for.</param>
    /// <param name="scratch">The buffer for the stems.</param>
    /// <param name="match">The word of the list and the rules removed.</param>
    /// <returns>Whether a word of the list was found.</returns>
    private bool MatchPrefixes(ReadOnlySpan<char> word, in AffixChain chain, in LookupContext context, Span<char> scratch, out AffixMatch match)
    {
        if (MatchSuffixes(word, chain, context, scratch, out match))
        {
            return true;
        }

        if (chain.PrefixCount >= PrefixLevels)
        {
            return false;
        }

        var longest = Math.Min(_affixes.MaxPrefixLength, word.Length - (_affixes.FullStrip ? 0 : 1));
        for (var length = 0; length <= longest; length++)
        {
            var rules = _affixes.PrefixesAdding(word[..length]);
            for (var index = 0; index < rules.Count; index++)
            {
                if (TryStrip(rules[index], word, chain, context, scratch, out match))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Looks for the word of the list in a text after zero or more suffixes were removed.</summary>
    /// <param name="word">The text.</param>
    /// <param name="chain">The rules removed so far.</param>
    /// <param name="context">What the lookup asks for.</param>
    /// <param name="scratch">The buffer for the stems.</param>
    /// <param name="match">The word of the list and the rules removed.</param>
    /// <returns>Whether a word of the list was found.</returns>
    private bool MatchSuffixes(ReadOnlySpan<char> word, in AffixChain chain, in LookupContext context, Span<char> scratch, out AffixMatch match)
    {
        if (TryRoot(word, chain, context, out match))
        {
            return true;
        }

        if (chain.SuffixCount >= SuffixLevels)
        {
            return false;
        }

        var longest = Math.Min(_affixes.MaxSuffixLength, word.Length - (_affixes.FullStrip ? 0 : 1));
        for (var length = 0; length <= longest; length++)
        {
            var rules = _affixes.SuffixesAdding(word[^length..]);
            for (var index = 0; index < rules.Count; index++)
            {
                if (TryStrip(rules[index], word, chain, context, scratch, out match))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Removes one rule from a text and looks on for the word of the list.</summary>
    /// <param name="rule">The rule.</param>
    /// <param name="word">The text.</param>
    /// <param name="chain">The rules removed so far.</param>
    /// <param name="context">What the lookup asks for.</param>
    /// <param name="scratch">The buffer for the stems; the stem is written to its start.</param>
    /// <param name="match">The word of the list and the rules removed.</param>
    /// <returns>Whether a word of the list was found.</returns>
    private bool TryStrip(AffixRule rule, ReadOnlySpan<char> word, in AffixChain chain, in LookupContext context, Span<char> scratch, out AffixMatch match)
    {
        match = default;
        if (!IsStackable(rule, chain) || !rule.TryRemove(word, scratch, out var length, _affixes.FullStrip))
        {
            return false;
        }

        var stem = scratch[..length];
        var rest = scratch[length..];
        return rule.IsPrefix
            ? MatchPrefixes(stem, chain.WithPrefix(rule), context, rest, out match)
            : MatchSuffixes(stem, chain.WithSuffix(rule), context, rest, out match);
    }

    /// <summary>Looks a text up as a word of the list and checks the rules that were removed from it.</summary>
    /// <param name="word">The text without the removed rules.</param>
    /// <param name="chain">The rules that were removed.</param>
    /// <param name="context">What the lookup asks for.</param>
    /// <param name="match">The word of the list and the rules.</param>
    /// <returns>Whether the text is a word of the list that suits the rules and the context.</returns>
    private bool TryRoot(ReadOnlySpan<char> word, in AffixChain chain, in LookupContext context, out AffixMatch match)
    {
        if (!_stemLookup.TryGetValue(word, out var stem, out var flags))
        {
            match = default;
            return false;
        }

        match = new(stem, flags, chain);
        return IsAcceptable(match, context);
    }

    /// <summary>Checks a word of the list with the rules removed from a text against what the lookup asks for.</summary>
    /// <param name="match">The word and the rules.</param>
    /// <param name="context">What the lookup asks for.</param>
    /// <returns>Whether the match is a correct reading of the text.</returns>
    private bool IsAcceptable(in AffixMatch match, in LookupContext context) =>
        IsUsableStem(match, context) && IsLicensed(match) && HasValidCircumfix(match.Chain) && HasEnoughAffixes(match) && IsAllowedAs(match, context);

    /// <summary>Checks the flags of the word of the list that rule out its use.</summary>
    /// <param name="match">The word and the rules.</param>
    /// <param name="context">What the lookup asks for.</param>
    /// <returns>Whether the word of the list is not forbidden, may keep its case here and may stand alone when it has no affix.</returns>
    private bool IsUsableStem(in AffixMatch match, in LookupContext context)
    {
        var flags = match.Flags;
        if (HasFlag(flags, _affixes.ForbiddenFlag) || (!context.KeepCaseAllowed && HasFlag(flags, _affixes.KeepCaseFlag)))
        {
            return false;
        }

        return context.Role != LookupRole.Word || !match.Chain.IsEmpty || !HasFlag(flags, _affixes.OnlyInCompoundFlag);
    }

    /// <summary>Checks that the affixes of a circumfix come in pairs: a prefix and a suffix that have the flag, or neither.</summary>
    /// <param name="chain">The rules that were removed.</param>
    /// <returns>Whether the prefix and the suffix agree.</returns>
    private bool HasValidCircumfix(in AffixChain chain)
    {
        var flag = _affixes.CircumfixFlag;
        return flag == HunspellAffixData.NoFlag || chain.AnyPrefixHas(flag) == chain.AnySuffixHas(flag);
    }

    /// <summary>Checks the <c>NEEDAFFIX</c> rules: a word with the flag needs an affix that has none, and an affix with the flag needs another affix.</summary>
    /// <param name="match">The word and the rules.</param>
    /// <returns>Whether enough affixes were removed.</returns>
    private bool HasEnoughAffixes(in AffixMatch match)
    {
        var flag = _affixes.NeedAffixFlag;
        if (flag == HunspellAffixData.NoFlag)
        {
            return true;
        }

        var chain = match.Chain;
        var needy = CountNeedy(chain, flag);
        if (needy > 0 && chain.Count <= OneLevel)
        {
            return false;
        }

        return !HasFlag(match.Flags, flag) || chain.Count > needy;
    }

    /// <summary>Checks that the match suits the part it plays in the text that is checked.</summary>
    /// <param name="match">The word and the rules.</param>
    /// <param name="context">What the lookup asks for.</param>
    /// <returns>Whether the match is allowed in the role.</returns>
    private bool IsAllowedAs(in AffixMatch match, in LookupContext context)
    {
        var chain = match.Chain;
        return context.Role switch
        {
            LookupRole.Word => !chain.Any(_affixes.OnlyInCompoundFlag),
            LookupRole.RuleLast => HasFlag(match.Flags, context.RequiredFlag) && chain.PrefixCount == 0 && !chain.Any(_affixes.CompoundForbidFlag),
            _ => IsAllowedInCompound(match, context.Role),
        };
    }

    /// <summary>Checks that a match may be a part of a compound word that is made with the compound flags.</summary>
    /// <param name="match">The word and the rules.</param>
    /// <param name="role">The part: first, middle or last.</param>
    /// <returns>Whether the flags and the affixes allow the match in the part.</returns>
    private bool IsAllowedInCompound(in AffixMatch match, LookupRole role)
    {
        var chain = match.Chain;
        if (HasTooManyAffixesForCompound(chain))
        {
            return false;
        }

        if (chain.Any(_affixes.CompoundForbidFlag) || (role != LookupRole.Last && HasFlag(match.Flags, _affixes.CompoundForbidFlag)))
        {
            return false;
        }

        if (!IsPermitted(chain.PrefixFirst, role) || !IsPermitted(chain.PrefixSecond, role) || !IsPermitted(chain.SuffixFirst, role) || !IsPermitted(chain.SuffixSecond, role))
        {
            return false;
        }

        return Carries(match, _affixes.CompoundFlag) || Carries(match, PositionFlag(role));
    }

    /// <summary>Checks whether a part of a compound word has more suffixes than <c>COMPOUNDMORESUFFIXES</c> allows: one, or one prefix with <c>COMPLEXPREFIXES</c>.</summary>
    /// <param name="chain">The rules that were removed from the part.</param>
    /// <returns>Whether the part has two of the kind and the file does not allow it.</returns>
    private bool HasTooManyAffixesForCompound(in AffixChain chain) =>
        !_affixes.CompoundMoreSuffixes && (_affixes.ComplexPrefixes ? chain.PrefixCount : chain.SuffixCount) > OneLevel;

    /// <summary>Gets the flag that lets a word stand in one part of a compound word.</summary>
    /// <param name="role">The part.</param>
    /// <returns>The flag of the option for the first, middle or last part.</returns>
    private int PositionFlag(LookupRole role) => role switch
    {
        LookupRole.First => _affixes.CompoundBeginFlag,
        LookupRole.Middle => _affixes.CompoundMiddleFlag,
        _ => _affixes.CompoundEndFlag,
    };

    /// <summary>Checks whether an affix may be used on a part of a compound word: a prefix on the first part, a suffix on the last one, or an affix that has the permit flag.</summary>
    /// <param name="rule">The rule, or null.</param>
    /// <param name="role">The part.</param>
    /// <returns>Whether the rule is allowed.</returns>
    private bool IsPermitted(AffixRule? rule, LookupRole role) =>
        rule is null || rule.AllowsContinuation(_affixes.CompoundPermitFlag) || (rule.IsPrefix ? role == LookupRole.First : role == LookupRole.Last);
}
