// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <summary>The affix rules that were removed from a word to reach its stem, in the order in which they were removed: the outermost first.</summary>
/// <param name="PrefixFirst">The prefix that was removed first, which is the outer one.</param>
/// <param name="PrefixSecond">The prefix that was removed second, which is the inner one.</param>
/// <param name="SuffixFirst">The suffix that was removed first, which is the outer one.</param>
/// <param name="SuffixSecond">The suffix that was removed second, which is the inner one.</param>
internal readonly record struct AffixChain(AffixRule? PrefixFirst, AffixRule? PrefixSecond, AffixRule? SuffixFirst, AffixRule? SuffixSecond)
{
    /// <summary>Gets the number of prefixes that were removed.</summary>
    internal int PrefixCount => (PrefixFirst is null ? 0 : 1) + (PrefixSecond is null ? 0 : 1);

    /// <summary>Gets the number of suffixes that were removed.</summary>
    internal int SuffixCount => (SuffixFirst is null ? 0 : 1) + (SuffixSecond is null ? 0 : 1);

    /// <summary>Gets the number of rules that were removed.</summary>
    internal int Count => PrefixCount + SuffixCount;

    /// <summary>Gets a value indicating whether no rule was removed.</summary>
    internal bool IsEmpty => PrefixFirst is null && SuffixFirst is null;

    /// <summary>Gets the prefix next to the stem.</summary>
    internal AffixRule? InnerPrefix => PrefixSecond ?? PrefixFirst;

    /// <summary>Gets the suffix next to the stem.</summary>
    internal AffixRule? InnerSuffix => SuffixSecond ?? SuffixFirst;

    /// <summary>Gets a value indicating whether every rule that was removed combines with rules of the other kind.</summary>
    internal bool AllCrossProduct =>
        IsCross(PrefixFirst) && IsCross(PrefixSecond) && IsCross(SuffixFirst) && IsCross(SuffixSecond);

    /// <summary>Adds a prefix that was removed.</summary>
    /// <param name="rule">The rule.</param>
    /// <returns>The chain with the rule.</returns>
    internal AffixChain WithPrefix(AffixRule rule) => PrefixFirst is null ? new(rule, null, SuffixFirst, SuffixSecond) : new(PrefixFirst, rule, SuffixFirst, SuffixSecond);

    /// <summary>Adds a suffix that was removed.</summary>
    /// <param name="rule">The rule.</param>
    /// <returns>The chain with the rule.</returns>
    internal AffixChain WithSuffix(AffixRule rule) => SuffixFirst is null ? new(PrefixFirst, PrefixSecond, rule, null) : new(PrefixFirst, PrefixSecond, SuffixFirst, rule);

    /// <summary>Gets the rule that was removed first from one end.</summary>
    /// <param name="prefix">Whether to look at the prefixes.</param>
    /// <returns>The outer rule of the kind, or null.</returns>
    internal AffixRule? OuterOf(bool prefix) => prefix ? PrefixFirst : SuffixFirst;

    /// <summary>Checks whether a prefix of the chain carries a flag among its continuation flags.</summary>
    /// <param name="flag">The flag.</param>
    /// <returns>Whether some prefix has the flag.</returns>
    internal bool AnyPrefixHas(int flag) => (PrefixFirst?.AllowsContinuation(flag) ?? false) || (PrefixSecond?.AllowsContinuation(flag) ?? false);

    /// <summary>Checks whether a suffix of the chain carries a flag among its continuation flags.</summary>
    /// <param name="flag">The flag.</param>
    /// <returns>Whether some suffix has the flag.</returns>
    internal bool AnySuffixHas(int flag) => (SuffixFirst?.AllowsContinuation(flag) ?? false) || (SuffixSecond?.AllowsContinuation(flag) ?? false);

    /// <summary>Checks whether a rule of the chain carries a flag among its continuation flags.</summary>
    /// <param name="flag">The flag.</param>
    /// <returns>Whether some rule has the flag.</returns>
    internal bool Any(int flag) => AnyPrefixHas(flag) || AnySuffixHas(flag);

    /// <summary>Checks whether a rule is missing or combines with rules of the other kind.</summary>
    /// <param name="rule">The rule, or null.</param>
    /// <returns>Whether the rule does not forbid the combination.</returns>
    private static bool IsCross(AffixRule? rule) => rule is null || rule.CrossProduct;
}
