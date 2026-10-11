// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/Bidi.cs.
namespace RPF.Media;

/// <summary>Resolves embedding levels and visual order with the Unicode Bidirectional Algorithm at the level WPF implements it.</summary>
/// <remarks>
/// Like WPF's <c>Bidi.Analyze</c>, the algorithm handles the embedding and override controls (with a maximum depth of 61), the weak, neutral and
/// implicit rules and the line rules, but not the isolates and bracket pairs added to the algorithm after WPF's implementation.
/// </remarks>
internal static class Bidi
{
    /// <summary>The level of a left-to-right paragraph.</summary>
    internal const byte LeftToRightLevel = 0;

    /// <summary>The level of a right-to-left paragraph.</summary>
    internal const byte RightToLeftLevel = 1;

    /// <summary>Gets whether a level runs from right to left.</summary>
    /// <param name="level">The embedding level.</param>
    /// <returns>Whether the level is odd.</returns>
    internal static bool IsRightToLeft(byte level) => (level & 1) != 0;

    /// <summary>Gets the bidirectional class of the character at an index, giving the trailing half of a surrogate pair the class of a boundary neutral.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The UTF-16 index.</param>
    /// <returns>The class.</returns>
    internal static DirectionClass GetClass(ReadOnlySpan<char> text, int index)
    {
        var value = text[index];
        if (char.IsLowSurrogate(value) && index > 0 && char.IsHighSurrogate(text[index - 1]))
        {
            return DirectionClass.BoundaryNeutral;
        }

        return BidiClassTable.Get(char.IsHighSurrogate(value) && index + 1 < text.Length && char.IsLowSurrogate(text[index + 1])
            ? char.ConvertToUtf32(value, text[index + 1])
            : value);
    }

    /// <summary>Determines whether a paragraph needs the algorithm, which is the case for a right-to-left paragraph or text with right-to-left characters or controls.</summary>
    /// <param name="text">The paragraph text.</param>
    /// <param name="rightToLeft">Whether the paragraph runs from right to left.</param>
    /// <returns>False when every level is zero.</returns>
    internal static bool RequiresAnalysis(ReadOnlySpan<char> text, bool rightToLeft)
    {
        if (rightToLeft)
        {
            return true;
        }

        for (var index = 0; index < text.Length; index++)
        {
            if (text[index] >= '֐' && IsDirectional(GetClass(text, index)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Resolves the embedding level of every UTF-16 code unit of a paragraph.</summary>
    /// <param name="text">The paragraph text, without its paragraph separator.</param>
    /// <param name="rightToLeft">Whether the paragraph runs from right to left.</param>
    /// <returns>The levels, one per code unit.</returns>
    internal static byte[] GetLevels(ReadOnlySpan<char> text, bool rightToLeft)
    {
        if (!RequiresAnalysis(text, rightToLeft))
        {
            return new byte[text.Length];
        }

        return new BidiParagraph(text, rightToLeft ? RightToLeftLevel : LeftToRightLevel).Resolve();
    }

    /// <summary>Applies rule L1 to one line: separators and trailing white space take the paragraph level.</summary>
    /// <param name="line">The text of the line.</param>
    /// <param name="levels">The levels of the line, changed in place.</param>
    /// <param name="paragraphLevel">The paragraph level.</param>
    internal static void ResetWhitespaceLevels(ReadOnlySpan<char> line, Span<byte> levels, byte paragraphLevel)
    {
        var trailing = true;
        for (var index = line.Length - 1; index >= 0; index--)
        {
            var type = GetLineClass(line, index);
            if (type is DirectionClass.SegmentSeparator or DirectionClass.ParagraphSeparator)
            {
                levels[index] = paragraphLevel;
                trailing = true;
                continue;
            }

            trailing = trailing && IsWhitespaceLike(type);
            if (trailing)
            {
                levels[index] = paragraphLevel;
            }
        }
    }

    /// <summary>Applies rule L2: computes the left-to-right visual order of items that have embedding levels.</summary>
    /// <param name="levels">The level of each item in logical order.</param>
    /// <returns>The logical indexes of the items, from left to right.</returns>
    internal static int[] GetVisualOrder(ReadOnlySpan<byte> levels)
    {
        var order = new int[levels.Length];
        byte highest = 0;
        var lowestOdd = byte.MaxValue;
        for (var index = 0; index < order.Length; index++)
        {
            order[index] = index;
            highest = Math.Max(highest, levels[index]);
            lowestOdd = IsRightToLeft(levels[index]) ? Math.Min(lowestOdd, levels[index]) : lowestOdd;
        }

        for (var level = highest; level >= lowestOdd && level != 0; level--)
        {
            ReverseAtOrAbove(levels, order, level);
        }

        return order;
    }

    /// <summary>Splits levels into maximal runs of equal level.</summary>
    /// <param name="levels">The levels in logical order.</param>
    /// <returns>The runs in logical order.</returns>
    internal static List<BidiRun> GetRuns(ReadOnlySpan<byte> levels)
    {
        List<BidiRun> runs = [];
        var start = 0;
        for (var index = 1; index <= levels.Length; index++)
        {
            if (index < levels.Length && levels[index] == levels[start])
            {
                continue;
            }

            runs.Add(new(start, index - start, levels[start]));
            start = index;
        }

        return runs;
    }

    /// <summary>Gets whether a class makes the algorithm necessary in a left-to-right paragraph.</summary>
    /// <param name="type">The class.</param>
    /// <returns>Whether the class is right-to-left, an Arabic number or an explicit control.</returns>
    private static bool IsDirectional(DirectionClass type) => type is DirectionClass.Right or DirectionClass.ArabicLetter or DirectionClass.ArabicNumber
        or DirectionClass.RightToLeftEmbedding or DirectionClass.RightToLeftOverride or DirectionClass.LeftToRightEmbedding or DirectionClass.LeftToRightOverride;

    /// <summary>Gets whether a class belongs to the white space that rule L1 resets.</summary>
    /// <param name="type">The original class.</param>
    /// <returns>Whether the class is white space, a boundary neutral or an explicit control.</returns>
    private static bool IsWhitespaceLike(DirectionClass type) => type is DirectionClass.WhiteSpace or DirectionClass.BoundaryNeutral
        or DirectionClass.LeftToRightEmbedding or DirectionClass.LeftToRightOverride or DirectionClass.RightToLeftEmbedding
        or DirectionClass.RightToLeftOverride or DirectionClass.PopDirectionalFormat;

    /// <summary>Gets the original class for rule L1, where the trailing half of a surrogate pair takes the class of its leading half.</summary>
    /// <param name="line">The line text.</param>
    /// <param name="index">The UTF-16 index.</param>
    /// <returns>The class.</returns>
    private static DirectionClass GetLineClass(ReadOnlySpan<char> line, int index) =>
        char.IsLowSurrogate(line[index]) && index > 0 && char.IsHighSurrogate(line[index - 1]) ? GetClass(line, index - 1) : GetClass(line, index);

    /// <summary>Reverses every maximal sequence of items at or above a level.</summary>
    /// <param name="levels">The item levels in logical order.</param>
    /// <param name="order">The current visual order, changed in place.</param>
    /// <param name="level">The level.</param>
    private static void ReverseAtOrAbove(ReadOnlySpan<byte> levels, int[] order, byte level)
    {
        var index = 0;
        while (index < order.Length)
        {
            if (levels[order[index]] < level)
            {
                index++;
                continue;
            }

            var end = index;
            while (end < order.Length && levels[order[end]] >= level)
            {
                end++;
            }

            Array.Reverse(order, index, end - index);
            index = end;
        }
    }
}
