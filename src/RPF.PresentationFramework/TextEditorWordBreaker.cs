// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/SelectionWordBreaker.cs.
namespace System.Windows.Documents;

/// <summary>Finds word and paragraph boundaries in the text of a text control.</summary>
internal static class TextEditorWordBreaker
{
    /// <summary>Defines the apostrophe that does not break a word.</summary>
    private const char Apostrophe = '\'';

    /// <summary>Defines the right single quotation mark that does not break a word.</summary>
    private const char RightSingleQuotation = '’';

    /// <summary>Defines the soft hyphen that does not break a word.</summary>
    private const char SoftHyphen = '\u00AD';

    /// <summary>Defines the first kana character.</summary>
    private const char KanaStart = '぀';

    /// <summary>Defines the last kana character.</summary>
    private const char KanaEnd = 'ヿ';

    /// <summary>Defines the first character of the CJK extension A block.</summary>
    private const char IdeographStart = '㐀';

    /// <summary>Defines the last character of the CJK unified ideograph block.</summary>
    private const char IdeographEnd = '鿿';

    /// <summary>Defines the first CJK compatibility ideograph.</summary>
    private const char CompatibilityStart = '豈';

    /// <summary>Defines the last CJK compatibility ideograph.</summary>
    private const char CompatibilityEnd = '﫿';

    /// <summary>Defines the number of steps that a word may take to cross before a word movement goes one step.</summary>
    private const int MaxWordSteps = 64;

    /// <summary>Defines the length of a carriage return and line feed pair.</summary>
    private const int CrLfLength = 2;

    /// <summary>Lists the characters that end a paragraph.</summary>
    private static readonly char[] ParagraphBreaks = ['\r', '\n'];

    /// <summary>Classifies the characters that decide where a word ends.</summary>
    private enum CharClass
    {
        /// <summary>A letter, digit or mark.</summary>
        Alphanumeric,

        /// <summary>A punctuation or symbol.</summary>
        Punctuation,

        /// <summary>A space.</summary>
        Blank,

        /// <summary>A tab.</summary>
        Tab,

        /// <summary>A line or paragraph break.</summary>
        Break,
    }

    /// <summary>Finds the next place where a word begins in a direction, or the edge of the text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The start offset.</param>
    /// <param name="forward">Whether to search towards the end of the text.</param>
    /// <returns>The offset of the boundary.</returns>
    internal static int NextBoundary(string text, int position, bool forward)
    {
        var step = forward ? 1 : -1;
        var current = position + step;
        while (current > 0 && current < text.Length)
        {
            if (!IsInsideSurrogatePair(text, current) && IsAtWordBoundary(text, current))
            {
                return current;
            }

            current += step;
        }

        return Math.Clamp(current, 0, text.Length);
    }

    /// <summary>Finds the boundary that a word movement or word deletion goes to: as <see cref="NextBoundary"/>, but a word of more than 64 steps is crossed one step at a time, as in WPF.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The start offset.</param>
    /// <param name="forward">Whether to search towards the end of the text.</param>
    /// <returns>The offset of the boundary.</returns>
    internal static int NextCommandBoundary(string text, int position, bool forward)
    {
        var boundary = NextBoundary(text, position, forward);
        var steps = 0;
        var direction = forward ? 1 : -1;
        for (var index = position; index != boundary; index += direction)
        {
            var edge = forward ? index + 1 : index;
            if (edge >= text.Length || !IsInsideSurrogatePair(text, edge))
            {
                steps++;
            }
        }

        if (steps <= MaxWordSteps)
        {
            return boundary;
        }

        var next = Math.Clamp(position + direction, 0, text.Length);
        return next > 0 && next < text.Length && IsInsideSurrogatePair(text, next) ? next + direction : next;
    }

    /// <summary>Gets the length of the text element at an offset, which an overtyping character replaces, or zero at a line break or the end of the text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The offset.</param>
    /// <returns>The number of UTF-16 units to replace.</returns>
    internal static int OvertypeLength(string text, int position) =>
        position >= text.Length || text[position] is '\r' or '\n' ? 0 : Globalization.StringInfo.GetNextTextElementLength(text.AsSpan(position));

    /// <summary>Checks whether a word starts at an offset.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The offset.</param>
    /// <returns>Whether the offset is a word boundary with the word on its forward side.</returns>
    internal static bool IsAtWordBoundary(string text, int position)
    {
        if (position == 0)
        {
            return true;
        }

        if (position >= text.Length || Classify(text[position]) == CharClass.Blank)
        {
            return false;
        }

        var before = text[position - 1];
        var after = text[position];
        return after == '\r' || (!IsSameClass(before, after) && !IsMidLetter(text, position - 1) && !IsMidLetter(text, position));
    }

    /// <summary>Checks whether a position is at the start of a word or at the end of a word.</summary>
    /// <param name="text">The text, with the characters around the position.</param>
    /// <param name="position">The offset.</param>
    /// <param name="insideWordForward">True to ask for the start of a word, false to ask for the end of a word.</param>
    /// <returns>Whether the offset is a word boundary with the word on the given side.</returns>
    internal static bool IsAtWordBoundary(string text, int position, bool insideWordForward)
    {
        if (insideWordForward)
        {
            return IsAtWordBoundary(text, position);
        }

        if (position >= text.Length)
        {
            return true;
        }

        if (position == 0 || Classify(text[position - 1]) == CharClass.Blank)
        {
            return false;
        }

        var before = text[position - 1];
        var after = text[position];
        return after == '\r' || (!IsSameClass(before, after) && !IsMidLetter(text, position - 1) && !IsMidLetter(text, position));
    }

    /// <summary>Finds the start of the paragraph around an offset.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The offset.</param>
    /// <returns>The start offset of the paragraph.</returns>
    internal static int ParagraphStart(string text, int position) => position == 0 ? 0 : text.AsSpan(0, position).LastIndexOfAny(ParagraphBreaks) + 1;

    /// <summary>Finds the end of the paragraph around an offset, before its break.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The offset.</param>
    /// <returns>The end offset of the paragraph.</returns>
    internal static int ParagraphEnd(string text, int position)
    {
        var found = text.AsSpan(position).IndexOfAny(ParagraphBreaks);
        return found < 0 ? text.Length : position + found;
    }

    /// <summary>Finds the start of the paragraph after the one around an offset.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The offset.</param>
    /// <returns>The start offset of the next paragraph, or -1 in the last paragraph.</returns>
    internal static int NextParagraphStart(string text, int position)
    {
        var end = ParagraphEnd(text, position);
        if (end >= text.Length)
        {
            return -1;
        }

        return text[end] == '\r' && end + 1 < text.Length && text[end + 1] == '\n' ? end + CrLfLength : end + 1;
    }

    /// <summary>Finds the start of the paragraph before the one that starts at an offset.</summary>
    /// <param name="text">The text.</param>
    /// <param name="paragraphStart">The start offset of a paragraph that is not the first.</param>
    /// <returns>The start offset of the preceding paragraph.</returns>
    internal static int PreviousParagraphStart(string text, int paragraphStart)
    {
        var breakLength = paragraphStart >= CrLfLength && text[paragraphStart - 1] == '\n' && text[paragraphStart - CrLfLength] == '\r' ? CrLfLength : 1;
        return ParagraphStart(text, paragraphStart - breakLength);
    }

    /// <summary>Widens a selection that a pointer drags to whole words, unless the pointer stays in the word where the drag started.</summary>
    /// <param name="text">The text.</param>
    /// <param name="anchor">The offset where the drag started.</param>
    /// <param name="caret">The offset of the pointer.</param>
    /// <returns>The offsets of the anchor and of the caret of the selection.</returns>
    internal static (int Anchor, int Caret) ExpandToWords(string text, int anchor, int caret)
    {
        var anchorWord = WordRange(text, anchor);
        if (caret >= anchorWord.Start && caret <= anchorWord.End)
        {
            return (anchor, caret);
        }

        var caretWord = WordRange(text, caret);
        var anchorAtBoundary = IsAtWordBoundary(text, anchor);
        var caretAtBoundary = IsAtWordBoundary(text, caret);
        return caret > anchor
            ? (anchorAtBoundary ? anchor : anchorWord.Start, caretAtBoundary ? caret : caretWord.End)
            : (anchorAtBoundary ? anchor : anchorWord.End, caretAtBoundary ? caret : caretWord.Start);
    }

    /// <summary>Finds the word around an offset, with the white space that follows it.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The offset.</param>
    /// <returns>The offsets of the start and of the end of the word.</returns>
    internal static (int Start, int End) WordRange(string text, int position)
    {
        var start = IsAtWordBoundary(text, position) ? position : NextBoundary(text, position, false);
        return (start, NextBoundary(text, start, true));
    }

    /// <summary>Checks whether an offset lies between the halves of a surrogate pair.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The offset.</param>
    /// <returns>Whether the offset is inside a pair.</returns>
    private static bool IsInsideSurrogatePair(string text, int position) => char.IsLowSurrogate(text[position]) && char.IsHighSurrogate(text[position - 1]);

    /// <summary>Classifies a character.</summary>
    /// <param name="value">The character.</param>
    /// <returns>The class.</returns>
    private static CharClass Classify(char value)
    {
        if (value is '\r' or '\n' or '\v' or '\f')
        {
            return CharClass.Break;
        }

        if (value == '\t')
        {
            return CharClass.Tab;
        }

        if (char.IsWhiteSpace(value))
        {
            return CharClass.Blank;
        }

        return char.IsPunctuation(value) || char.IsSymbol(value) ? CharClass.Punctuation : CharClass.Alphanumeric;
    }

    /// <summary>Checks whether a character is a kana or an ideograph, which each form a word of their own.</summary>
    /// <param name="value">The character.</param>
    /// <returns>Whether the character is ideographic.</returns>
    private static bool IsIdeographic(char value) =>
        value is (>= KanaStart and <= KanaEnd) or (>= IdeographStart and <= IdeographEnd) or (>= CompatibilityStart and <= CompatibilityEnd);

    /// <summary>Checks whether two neighbours belong to one word.</summary>
    /// <param name="before">The first character.</param>
    /// <param name="after">The second character.</param>
    /// <returns>Whether they are of the same class.</returns>
    private static bool IsSameClass(char before, char after) => !IsIdeographic(before) && !IsIdeographic(after) && Classify(before) == Classify(after);

    /// <summary>Checks whether a character is an apostrophe inside a word.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index of the character.</param>
    /// <returns>Whether the character joins the letters around it.</returns>
    private static bool IsMidLetter(string text, int index) =>
        text[index] is Apostrophe or RightSingleQuotation or SoftHyphen && index > 0 && index + 1 < text.Length
            && Classify(text[index - 1]) == CharClass.Alphanumeric && Classify(text[index + 1]) == CharClass.Alphanumeric;
}
