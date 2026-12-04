// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>
/// The pair rules LB4 to LB31 of Unicode Standard Annex 14 (the rules of Unicode 15.1, with LB15a, LB15b, LB19, LB19a and the four forms of LB28a),
/// applied to two clusters whose state is in <see cref="BreakInfo"/>. Dictionary breaking of the complex context scripts is not a pair rule:
/// a cluster that a dictionary allows a break before is marked in <see cref="BreakInfo.DictionaryBreak"/> and breaks between letters (LB1).
/// </summary>
internal static class LineBreakRules
{
    /// <summary>The set that holds every class.</summary>
    private const ulong Any = ulong.MaxValue;

    /// <summary>The classes after which a no-break character may still be preceded by a break (LB12a).</summary>
    private static readonly ulong SpaceLike = Mask(LineBreakClass.Space, LineBreakClass.BreakAfter, LineBreakClass.Hyphen);

    /// <summary>The letters: alphabetic and Hebrew (AL and HL).</summary>
    private static readonly ulong Letters = Mask(LineBreakClass.Other, LineBreakClass.HebrewLetter);

    /// <summary>The letters and the decimal digits.</summary>
    private static readonly ulong LettersAndDigits = Mask(LineBreakClass.Other, LineBreakClass.HebrewLetter, LineBreakClass.Digit);

    /// <summary>The ideographs and emoji that take the ideographic rules (ID, EB and EM).</summary>
    private static readonly ulong Ideographs = Mask(LineBreakClass.Ideograph, LineBreakClass.EmojiBase, LineBreakClass.EmojiModifier);

    /// <summary>The Hangul classes (JL, JV, JT, H2 and H3).</summary>
    private static readonly ulong Hangul = Mask(LineBreakClass.JamoLeading, LineBreakClass.JamoVowel, LineBreakClass.JamoTrailing, LineBreakClass.HangulLv, LineBreakClass.HangulLvt);

    /// <summary>The prefix and postfix classes (PR and PO).</summary>
    private static readonly ulong Affixes = Mask(LineBreakClass.Prefix, LineBreakClass.Postfix);

    /// <summary>The classes that allow no break before them (CL, CP, EX, IS and SY).</summary>
    private static readonly ulong NoBreakBefore = Mask(LineBreakClass.Closing, LineBreakClass.CloseParenthesis, LineBreakClass.Exclamation, LineBreakClass.InfixSeparator, LineBreakClass.SymbolBreak);

    /// <summary>The classes that start no line and take no break before them (LB6 and LB7).</summary>
    private static readonly ulong Boundaries = Mask(LineBreakClass.Newline, LineBreakClass.Space, LineBreakClass.ZeroWidthSpace);

    /// <summary>The classes that allow no break before them even after spaces (LB11 and LB13).</summary>
    private static readonly ulong NoBreakAfterSpaces = NoBreakBefore | Mask(LineBreakClass.WordJoiner);

    /// <summary>The hyphen and break-after classes that can follow a Hebrew letter without a break (LB21a).</summary>
    private static readonly ulong HebrewHyphens = Mask(LineBreakClass.Hyphen, LineBreakClass.BreakAfter);

    /// <summary>The aksara classes a virama may follow (AK and AS).</summary>
    private static readonly ulong Aksaras = Mask(LineBreakClass.Aksara, LineBreakClass.AksaraStart);

    /// <summary>The classes after which an initial quotation mark keeps the text after it together with it, at the start of the text or after one of them (LB15a).</summary>
    private static readonly ulong BeforeOpeningQuote =
        Mask(LineBreakClass.Newline, LineBreakClass.Opening, LineBreakClass.Quotation, LineBreakClass.Glue, LineBreakClass.Space, LineBreakClass.ZeroWidthSpace);

    /// <summary>The classes and the end of the text after which a final quotation mark allows no break before it (LB15b).</summary>
    private static readonly ulong AfterClosingQuote =
        NoBreakAfterSpaces | Mask(LineBreakClass.Space, LineBreakClass.Glue, LineBreakClass.Quotation, LineBreakClass.Newline, LineBreakClass.ZeroWidthSpace);

    /// <summary>The pairs that allow no break after spaces: the class before the spaces and the class after them (LB14 to LB17).</summary>
    private static readonly PairRule[] ThroughSpaces =
    [
        new(Mask(LineBreakClass.Opening), Any),
        new(Mask(LineBreakClass.Closing, LineBreakClass.CloseParenthesis), Mask(LineBreakClass.Nonstarter)),
        new(Mask(LineBreakClass.BreakBoth), Mask(LineBreakClass.BreakBoth)),
    ];

    /// <summary>The pairs that allow no break and come before the contingent break rule (LB11 to LB13).</summary>
    private static readonly PairRule[] FirstPairs =
    [
        new(Mask(LineBreakClass.WordJoiner, LineBreakClass.Glue), Any),
        new(Any, Mask(LineBreakClass.WordJoiner)),
        new(~SpaceLike, Mask(LineBreakClass.Glue)),
        new(Any, NoBreakBefore),
    ];

    /// <summary>The pairs that allow no break after the contingent break rule (LB21 to LB30b), as far as they need only the two classes.</summary>
    private static readonly PairRule[] LaterPairs =
    [
        new(Any, Mask(LineBreakClass.BreakAfter, LineBreakClass.Hyphen, LineBreakClass.Nonstarter, LineBreakClass.Inseparable)),
        new(Mask(LineBreakClass.BreakBefore), Any),
        new(Mask(LineBreakClass.SymbolBreak), Mask(LineBreakClass.HebrewLetter)),
        new(Letters, Mask(LineBreakClass.Digit)),
        new(Mask(LineBreakClass.Digit), Letters),
        new(Mask(LineBreakClass.Prefix), Ideographs),
        new(Ideographs, Mask(LineBreakClass.Postfix)),
        new(Affixes, Letters),
        new(Letters, Affixes),
        new(Mask(LineBreakClass.Closing, LineBreakClass.CloseParenthesis, LineBreakClass.Digit), Affixes),
        new(Affixes, Mask(LineBreakClass.Opening, LineBreakClass.Digit)),
        new(Mask(LineBreakClass.Hyphen, LineBreakClass.InfixSeparator, LineBreakClass.SymbolBreak, LineBreakClass.Digit), Mask(LineBreakClass.Digit)),
        new(Mask(LineBreakClass.JamoLeading), Mask(LineBreakClass.JamoLeading, LineBreakClass.JamoVowel, LineBreakClass.HangulLv, LineBreakClass.HangulLvt)),
        new(Mask(LineBreakClass.JamoVowel, LineBreakClass.HangulLv), Mask(LineBreakClass.JamoVowel, LineBreakClass.JamoTrailing)),
        new(Mask(LineBreakClass.JamoTrailing, LineBreakClass.HangulLvt), Mask(LineBreakClass.JamoTrailing)),
        new(Hangul, Mask(LineBreakClass.Postfix)),
        new(Mask(LineBreakClass.Prefix), Hangul),
        new(Letters, Letters),
        new(Mask(LineBreakClass.AksaraPrebase), Aksaras),
        new(Aksaras, Mask(LineBreakClass.ViramaFinal, LineBreakClass.Virama)),
        new(Mask(LineBreakClass.InfixSeparator), Letters),
        new(Mask(LineBreakClass.EmojiBase), Mask(LineBreakClass.EmojiModifier)),
    ];

    /// <summary>Gets whether a combining mark or joiner attaches to a cluster of this class (LB9); after the others it is a letter (LB10).</summary>
    /// <param name="value">The class of the cluster before the mark.</param>
    /// <returns>True when the mark attaches.</returns>
    internal static bool IsAttachable(LineBreakClass value) => value is not (LineBreakClass.Newline or LineBreakClass.Space or LineBreakClass.ZeroWidthSpace);

    /// <summary>Gets whether an initial quotation mark that follows a cluster of this class keeps the text after it together with it (LB15a).</summary>
    /// <param name="value">The class of the cluster before the quotation mark.</param>
    /// <returns>True for the classes LB15a names.</returns>
    internal static bool PrecedesOpeningQuote(LineBreakClass value) => Contains(BeforeOpeningQuote, value);

    /// <summary>Decides whether a line may end between two clusters.</summary>
    /// <param name="previous">The cluster before the position.</param>
    /// <param name="current">The cluster after the position.</param>
    /// <returns>The decision.</returns>
    internal static BreakDecision Decide(in BreakInfo previous, in BreakInfo current)
    {
        var first = RuleClass(previous.Class);
        var second = RuleClass(current.Class);
        if (first == LineBreakClass.Newline)
        {
            return BreakDecision.Forced;
        }

        if (Contains(Boundaries, second))
        {
            return BreakDecision.No;
        }

        if (previous.Anchor == LineBreakClass.ZeroWidthSpace)
        {
            return BreakDecision.Yes;
        }

        if (previous.AfterJoiner || previous.QuoteAnchor || Contains(NoBreakAfterSpaces, second) || Blocks(ThroughSpaces, previous.Anchor, second) || BlocksFinalQuote(current, second))
        {
            return BreakDecision.No;
        }

        return first == LineBreakClass.Space ? BreakDecision.Yes : DecideWords(previous, current, first, second);
    }

    /// <summary>Builds the set of the given classes.</summary>
    /// <param name="classes">The classes.</param>
    /// <returns>The set as a bit mask.</returns>
    private static ulong Mask(params LineBreakClass[] classes)
    {
        var mask = 0UL;
        foreach (var value in classes)
        {
            mask |= 1UL << (int)value;
        }

        return mask;
    }

    /// <summary>Gets whether a set holds a class.</summary>
    /// <param name="mask">The set.</param>
    /// <param name="value">The class.</param>
    /// <returns>True when the class is in the set.</returns>
    private static bool Contains(ulong mask, LineBreakClass value) => (mask & (1UL << (int)value)) != 0;

    /// <summary>Gets the class a rule sees: a tab breaks like a break-after character.</summary>
    /// <param name="value">The class.</param>
    /// <returns>The class for the rules.</returns>
    private static LineBreakClass RuleClass(LineBreakClass value) => value == LineBreakClass.Tab ? LineBreakClass.BreakAfter : value;

    /// <summary>Gets whether one of the pair rules forbids a break between two classes.</summary>
    /// <param name="rules">The rules.</param>
    /// <param name="first">The class before the position.</param>
    /// <param name="second">The class after the position.</param>
    /// <returns>True when no break is allowed.</returns>
    private static bool Blocks(PairRule[] rules, LineBreakClass first, LineBreakClass second)
    {
        foreach (var rule in rules)
        {
            if (Contains(rule.First, first) && Contains(rule.Second, second))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Decides a position between two clusters that are neither spaces nor boundaries.</summary>
    /// <param name="previous">The cluster before the position.</param>
    /// <param name="current">The cluster after the position.</param>
    /// <param name="first">The class of the cluster before the position, for the rules.</param>
    /// <param name="second">The class of the cluster after the position, for the rules.</param>
    /// <returns>The decision.</returns>
    private static BreakDecision DecideWords(in BreakInfo previous, in BreakInfo current, LineBreakClass first, LineBreakClass second)
    {
        if (Blocks(FirstPairs, first, second) || BlocksQuotation(previous, current, first, second))
        {
            return BreakDecision.No;
        }

        if (current.DictionaryBreak && first == LineBreakClass.Other && second == LineBreakClass.Other)
        {
            return BreakDecision.Yes;
        }

        if (first == LineBreakClass.ContingentBreak || second == LineBreakClass.ContingentBreak)
        {
            return BreakDecision.Yes;
        }

        return Blocks(LaterPairs, first, second) || BlocksInContext(previous, current, first, second) ? BreakDecision.No : BreakDecision.Yes;
    }

    /// <summary>Applies LB15b: a final quotation mark that is followed by a closing class, a space, glue or the end of the text takes no break before it.</summary>
    /// <param name="current">The cluster after the position.</param>
    /// <param name="second">The class of the cluster after the position, for the rules.</param>
    /// <returns>True when no break is allowed.</returns>
    private static bool BlocksFinalQuote(in BreakInfo current, LineBreakClass second) =>
        second == LineBreakClass.Quotation && current.Final && (!current.Next.Present || Contains(AfterClosingQuote, current.Next.Class));

    /// <summary>Applies LB19 and LB19a: quotation marks take no break on either side, except that an initial quotation mark may follow and a final one may precede East Asian text.</summary>
    /// <param name="previous">The cluster before the position.</param>
    /// <param name="current">The cluster after the position.</param>
    /// <param name="first">The class of the cluster before the position, for the rules.</param>
    /// <param name="second">The class of the cluster after the position, for the rules.</param>
    /// <returns>True when no break is allowed.</returns>
    private static bool BlocksQuotation(in BreakInfo previous, in BreakInfo current, LineBreakClass first, LineBreakClass second)
    {
        var before = second == LineBreakClass.Quotation && (!current.Initial || !previous.Wide || !current.Next.Wide);
        var after = first == LineBreakClass.Quotation && (!previous.Final || !current.Wide || !previous.PriorWide);
        return before || after;
    }

    /// <summary>Applies the rules that need more than the two classes: LB21a, the last two forms of LB28a, LB30 and LB30a.</summary>
    /// <param name="previous">The cluster before the position.</param>
    /// <param name="current">The cluster after the position.</param>
    /// <param name="first">The class of the cluster before the position, for the rules.</param>
    /// <param name="second">The class of the cluster after the position, for the rules.</param>
    /// <returns>True when no break is allowed.</returns>
    private static bool BlocksInContext(in BreakInfo previous, in BreakInfo current, LineBreakClass first, LineBreakClass second)
    {
        var hebrewHyphen = previous.Prior == LineBreakClass.HebrewLetter && Contains(HebrewHyphens, first);
        var regionalPair = first == LineBreakClass.RegionalIndicator && second == LineBreakClass.RegionalIndicator && (previous.RegionalCount & 1) == 1;
        return hebrewHyphen || regionalPair || BlocksAksara(previous, current, first, second) || BlocksNarrowBrackets(previous, current, first, second);
    }

    /// <summary>Applies the last two forms of LB28a: an aksara and a virama stay with the aksara that follows, and an aksara stays with an aksara that ends in a final virama.</summary>
    /// <param name="previous">The cluster before the position.</param>
    /// <param name="current">The cluster after the position.</param>
    /// <param name="first">The class of the cluster before the position, for the rules.</param>
    /// <param name="second">The class of the cluster after the position, for the rules.</param>
    /// <returns>True when no break is allowed.</returns>
    private static bool BlocksAksara(in BreakInfo previous, in BreakInfo current, LineBreakClass first, LineBreakClass second)
    {
        if (second != LineBreakClass.Aksara)
        {
            return false;
        }

        var viramaPair = (first == LineBreakClass.Virama && Contains(Aksaras, previous.Prior)) || (previous.Tail == LineBreakClass.Virama && Contains(Aksaras, first));
        var finalVirama = Contains(Aksaras, first) && (current.Tail == LineBreakClass.ViramaFinal || current.Next is { Present: true, Class: LineBreakClass.ViramaFinal });
        return viramaPair || finalVirama;
    }

    /// <summary>Applies LB30: letters and digits stay with a narrow opening bracket after them and a narrow closing parenthesis before them.</summary>
    /// <param name="previous">The cluster before the position.</param>
    /// <param name="current">The cluster after the position.</param>
    /// <param name="first">The class of the cluster before the position, for the rules.</param>
    /// <param name="second">The class of the cluster after the position, for the rules.</param>
    /// <returns>True when no break is allowed.</returns>
    private static bool BlocksNarrowBrackets(in BreakInfo previous, in BreakInfo current, LineBreakClass first, LineBreakClass second)
    {
        var before = Contains(LettersAndDigits, first) && second == LineBreakClass.Opening && !current.Wide;
        var after = first == LineBreakClass.CloseParenthesis && !previous.Wide && Contains(LettersAndDigits, second);
        return before || after;
    }

    /// <summary>A pair of sets of classes: a break between a class of the first and a class of the second is not allowed.</summary>
    /// <param name="First">The classes before the position.</param>
    /// <param name="Second">The classes after the position.</param>
    private readonly record struct PairRule(ulong First, ulong Second);
}
