// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Builds editable visual lines while retaining their original UTF-16 offsets.</summary>
internal sealed class TextBoxLineLayout
{
    /// <summary>Stores the current visual lines.</summary>
    private readonly List<TextBoxVisualLine> _lines = [];

    /// <summary>Gets the current visual lines.</summary>
    internal IReadOnlyList<TextBoxVisualLine> Lines => _lines;

    /// <summary>Rebuilds the visual lines for the supplied viewport.</summary>
    /// <param name="text">The editable text.</param>
    /// <param name="wrapping">The selected wrapping policy.</param>
    /// <param name="width">The available content width.</param>
    /// <param name="fontSize">The font size used for measurement.</param>
    internal void Update(string text, TextWrapping wrapping, double width, double fontSize)
    {
        _lines.Clear();
        var paragraphStart = 0;
        while (paragraphStart <= text.Length)
        {
            var newline = text.IndexOf('\n', paragraphStart);
            var paragraphEnd = newline < 0 ? text.Length : newline;
            if (paragraphEnd > paragraphStart && text[paragraphEnd - 1] == '\r')
            {
                paragraphEnd--;
            }

            LayoutParagraph(text, paragraphStart, paragraphEnd, wrapping, width, fontSize);
            if (newline < 0)
            {
                break;
            }

            paragraphStart = newline + 1;
        }
    }

    /// <summary>Determines whether a text slice exceeds the available width.</summary>
    /// <param name="text">The candidate text.</param>
    /// <param name="width">The available width.</param>
    /// <param name="fontSize">The font size used for measurement.</param>
    /// <returns>True when the measured text exceeds the available width.</returns>
    private static bool IsOverflowing(ReadOnlySpan<char> text, double width, double fontSize) =>
        TextServices.Measure(text.ToString(), fontSize).Width > width;

    /// <summary>Chooses the next permitted wrap boundary.</summary>
    /// <param name="wrapping">The selected wrapping policy.</param>
    /// <param name="start">The current visual-line start.</param>
    /// <param name="end">The preceding text-element end.</param>
    /// <param name="lastBreak">The last whitespace boundary.</param>
    /// <returns>The selected wrap boundary, or zero when overflow is permitted.</returns>
    private static int GetSplit(TextWrapping wrapping, int start, int end, int lastBreak)
    {
        if (lastBreak > start)
        {
            return lastBreak;
        }

        return wrapping == TextWrapping.Wrap ? end : 0;
    }

    /// <summary>Builds the visual lines for one explicit paragraph.</summary>
    /// <param name="text">The complete editable text.</param>
    /// <param name="paragraphStart">The inclusive paragraph start.</param>
    /// <param name="paragraphEnd">The exclusive paragraph end.</param>
    /// <param name="wrapping">The selected wrapping policy.</param>
    /// <param name="width">The available content width.</param>
    /// <param name="fontSize">The font size used for measurement.</param>
    private void LayoutParagraph(string text, int paragraphStart, int paragraphEnd, TextWrapping wrapping, double width, double fontSize)
    {
        if (wrapping == TextWrapping.NoWrap || !double.IsFinite(width) || paragraphStart == paragraphEnd)
        {
            _lines.Add(new(paragraphStart, paragraphEnd - paragraphStart, true));
            return;
        }

        LayoutWrappedParagraph(text, paragraphStart, paragraphEnd, wrapping, width, fontSize);
    }

    /// <summary>Builds wrapped lines for a non-empty finite-width paragraph.</summary>
    /// <param name="text">The complete editable text.</param>
    /// <param name="paragraphStart">The inclusive paragraph start.</param>
    /// <param name="paragraphEnd">The exclusive paragraph end.</param>
    /// <param name="wrapping">The selected wrapping policy.</param>
    /// <param name="width">The available content width.</param>
    /// <param name="fontSize">The font size used for measurement.</param>
    private void LayoutWrappedParagraph(string text, int paragraphStart, int paragraphEnd, TextWrapping wrapping, double width, double fontSize)
    {
        var initialCount = _lines.Count;
        var start = paragraphStart;
        var end = paragraphStart;
        var lastBreak = paragraphStart;
        var paragraph = text[paragraphStart..paragraphEnd];
        var elements = Globalization.StringInfo.GetTextElementEnumerator(paragraph);
        while (elements.MoveNext())
        {
            var next = paragraphStart + elements.ElementIndex + elements.GetTextElement().Length;
            var whitespace = char.IsWhiteSpace(text[next - 1]);
            if (!whitespace)
            {
                var split = GetSplit(wrapping, start, end, lastBreak);
                if (WrapBeforeElement(text, width, fontSize, end, next, split, ref start))
                {
                    lastBreak = 0;
                }
            }

            end = next;
            if (!whitespace)
            {
                continue;
            }

            lastBreak = next;
            WrapOverflowWhitespace(text, wrapping, width, fontSize, next, ref start);
        }

        CompleteParagraph(paragraphStart, paragraphEnd, initialCount, start);
    }

    /// <summary>Wraps before an overflowing non-whitespace text element.</summary>
    /// <param name="text">The complete editable text.</param>
    /// <param name="width">The available content width.</param>
    /// <param name="fontSize">The font size used for measurement.</param>
    /// <param name="end">The preceding text-element end.</param>
    /// <param name="next">The candidate text-element end.</param>
    /// <param name="split">The selected wrap boundary.</param>
    /// <param name="start">The current visual-line start.</param>
    /// <returns>True when a visual line was added.</returns>
    private bool WrapBeforeElement(
        string text,
        double width,
        double fontSize,
        int end,
        int next,
        int split,
        ref int start)
    {
        if (end <= start || !IsOverflowing(text.AsSpan(start, next - start), width, fontSize))
        {
            return false;
        }

        if (split <= start)
        {
            return false;
        }

        _lines.Add(new(start, split - start, false));
        start = split;
        return true;
    }

    /// <summary>Wraps an overflowing whitespace boundary under the overflow policy.</summary>
    /// <param name="text">The complete editable text.</param>
    /// <param name="wrapping">The selected wrapping policy.</param>
    /// <param name="width">The available content width.</param>
    /// <param name="fontSize">The font size used for measurement.</param>
    /// <param name="next">The whitespace text-element end.</param>
    /// <param name="start">The current visual-line start.</param>
    private void WrapOverflowWhitespace(string text, TextWrapping wrapping, double width, double fontSize, int next, ref int start)
    {
        if (wrapping != TextWrapping.WrapWithOverflow || !IsOverflowing(text.AsSpan(start, next - start), width, fontSize))
        {
            return;
        }

        _lines.Add(new(start, next - start, false));
        start = next;
    }

    /// <summary>Adds the remaining paragraph content and marks its final visual line.</summary>
    /// <param name="paragraphStart">The inclusive paragraph start.</param>
    /// <param name="paragraphEnd">The exclusive paragraph end.</param>
    /// <param name="initialCount">The line count before this paragraph.</param>
    /// <param name="start">The remaining content start.</param>
    private void CompleteParagraph(int paragraphStart, int paragraphEnd, int initialCount, int start)
    {
        if (start < paragraphEnd)
        {
            _lines.Add(new(start, paragraphEnd - start, true));
            return;
        }

        if (_lines.Count == initialCount)
        {
            _lines.Add(new(paragraphStart, 0, true));
            return;
        }

        var last = _lines[^1];
        _lines[^1] = last with { EndsParagraph = true };
    }
}
