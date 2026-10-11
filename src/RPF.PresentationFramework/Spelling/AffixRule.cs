// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <summary>One prefix or suffix rule of an affix file: the text it strips from a stem, the text it adds, and when it applies.</summary>
internal sealed class AffixRule
{
    /// <summary>Initializes a new instance of the <see cref="AffixRule"/> class.</summary>
    /// <param name="flag">The flag that selects the rule in the word list.</param>
    /// <param name="isPrefix">Whether the rule adds to the start of the stem.</param>
    /// <param name="crossProduct">Whether the rule combines with rules of the other kind.</param>
    /// <param name="strip">The text removed from the stem first.</param>
    /// <param name="add">The text added to the stem.</param>
    /// <param name="condition">The condition the stem has to meet.</param>
    /// <param name="continuation">The flags of further rules that may follow this one.</param>
    internal AffixRule(int flag, bool isPrefix, bool crossProduct, string strip, string add, AffixCondition condition, int[] continuation)
    {
        Flag = flag;
        IsPrefix = isPrefix;
        CrossProduct = crossProduct;
        Strip = strip;
        Add = add;
        Condition = condition;
        Continuation = continuation;
    }

    /// <summary>Gets the flag that selects the rule in the word list.</summary>
    internal int Flag { get; }

    /// <summary>Gets a value indicating whether the rule adds to the start of the stem.</summary>
    internal bool IsPrefix { get; }

    /// <summary>Gets a value indicating whether the rule combines with rules of the other kind.</summary>
    internal bool CrossProduct { get; }

    /// <summary>Gets the text removed from the stem first.</summary>
    internal string Strip { get; }

    /// <summary>Gets the text added to the stem.</summary>
    internal string Add { get; }

    /// <summary>Gets the condition the stem has to meet.</summary>
    internal AffixCondition Condition { get; }

    /// <summary>Gets the flags of further rules that may follow this one.</summary>
    internal int[] Continuation { get; }

    /// <summary>Tries to undo the rule on a word, writing the stem into a buffer.</summary>
    /// <param name="word">The word with the affix.</param>
    /// <param name="destination">The buffer for the stem, at least as long as the word plus the longest strip text.</param>
    /// <param name="length">The length of the stem in the buffer.</param>
    /// <param name="fullStrip">Whether the affix may be the whole word, which <c>FULLSTRIP</c> allows.</param>
    /// <returns>Whether the word has the affix of the rule and the stem meets its condition.</returns>
    internal bool TryRemove(ReadOnlySpan<char> word, Span<char> destination, out int length, bool fullStrip)
    {
        length = 0;
        if (word.Length < Add.Length || (word.Length == Add.Length && !fullStrip))
        {
            return false;
        }

        if (IsPrefix)
        {
            if (!word.StartsWith(Add, StringComparison.Ordinal))
            {
                return false;
            }

            length = Strip.Length + word.Length - Add.Length;
            Strip.CopyTo(destination);
            word[Add.Length..].CopyTo(destination[Strip.Length..]);
            return Condition.MatchesStart(destination[..length]);
        }

        if (!word.EndsWith(Add, StringComparison.Ordinal))
        {
            return false;
        }

        var kept = word.Length - Add.Length;
        length = kept + Strip.Length;
        word[..kept].CopyTo(destination);
        Strip.CopyTo(destination[kept..]);
        return Condition.MatchesEnd(destination[..length]);
    }

    /// <summary>Checks whether a further rule may follow this one.</summary>
    /// <param name="flag">The flag of the further rule.</param>
    /// <returns>Whether the flag is a continuation of this rule.</returns>
    internal bool AllowsContinuation(int flag) => Array.IndexOf(Continuation, flag) >= 0;
}
