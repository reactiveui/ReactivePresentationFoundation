// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Stores the visual lines of one explicit paragraph, relative to its start, and the width of its widest line.</summary>
internal sealed class TextBoxParagraph
{
    /// <summary>Stores the width of the widest line, or NaN until it is measured.</summary>
    private double _width = double.NaN;

    /// <summary>Stores the width of each line, NaN where it is not measured yet, or null before the first measurement.</summary>
    private double[]? _lineWidths;

    /// <summary>Initializes a new instance of the <see cref="TextBoxParagraph"/> class.</summary>
    /// <param name="text">The text of the paragraph.</param>
    /// <param name="lines">The lines of the paragraph, relative to its start.</param>
    private TextBoxParagraph(string text, TextBoxVisualLine[] lines)
    {
        Text = text;
        Lines = lines;
    }

    /// <summary>Gets the text of the paragraph.</summary>
    internal string Text { get; }

    /// <summary>Gets the lines of the paragraph, relative to its start.</summary>
    internal TextBoxVisualLine[] Lines { get; }

    /// <summary>Lays out a paragraph.</summary>
    /// <param name="text">The text of the paragraph.</param>
    /// <param name="wrapping">The selected wrapping policy.</param>
    /// <param name="width">The available content width.</param>
    /// <param name="style">The text style used for measurement.</param>
    /// <returns>The paragraph.</returns>
    internal static TextBoxParagraph Create(string text, TextWrapping wrapping, double width, TextBoxTextStyle style)
    {
        List<TextBoxVisualLine> lines = [];
        if (wrapping == TextWrapping.NoWrap || !double.IsFinite(width) || text.Length == 0)
        {
            lines.Add(new(0, text.Length, true));
        }
        else
        {
            LayoutWrapped(lines, text, wrapping, width, style);
        }

        return new(text, [.. lines]);
    }

    /// <summary>Gets the width of a line of the paragraph, which is measured once.</summary>
    /// <param name="index">The index of the line within the paragraph.</param>
    /// <param name="style">The text style used for measurement.</param>
    /// <returns>The width.</returns>
    internal double GetLineWidth(int index, TextBoxTextStyle style)
    {
        _lineWidths ??= CreateNaNArray(Lines.Length);
        var width = _lineWidths[index];
        if (!double.IsNaN(width))
        {
            return width;
        }

        var line = Lines[index];
        width = style.Measure(Text.AsSpan(line.Start, line.Length));
        _lineWidths[index] = width;
        return width;
    }

    /// <summary>Gets the width of the widest line of the paragraph.</summary>
    /// <param name="style">The text style used for measurement.</param>
    /// <returns>The width.</returns>
    internal double GetWidth(TextBoxTextStyle style)
    {
        if (!double.IsNaN(_width))
        {
            return _width;
        }

        var width = 0.0;
        for (var index = 0; index < Lines.Length; index++)
        {
            width = Math.Max(width, GetLineWidth(index, style));
        }

        _width = width;
        return width;
    }

    /// <summary>Creates an array of widths that are not measured yet.</summary>
    /// <param name="length">The number of lines.</param>
    /// <returns>The array.</returns>
    private static double[] CreateNaNArray(int length)
    {
        var widths = new double[length];
        Array.Fill(widths, double.NaN);
        return widths;
    }

    /// <summary>Determines whether a text slice exceeds the available width.</summary>
    /// <param name="text">The candidate text.</param>
    /// <param name="width">The available width.</param>
    /// <param name="style">The text style used for measurement.</param>
    /// <returns>True when the measured text exceeds the available width.</returns>
    private static bool IsOverflowing(ReadOnlySpan<char> text, double width, TextBoxTextStyle style) => style.Measure(text) > width;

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

    /// <summary>Builds wrapped lines for a non-empty finite-width paragraph.</summary>
    /// <param name="lines">Receives the lines.</param>
    /// <param name="text">The text of the paragraph.</param>
    /// <param name="wrapping">The selected wrapping policy.</param>
    /// <param name="width">The available content width.</param>
    /// <param name="style">The text style used for measurement.</param>
    private static void LayoutWrapped(List<TextBoxVisualLine> lines, string text, TextWrapping wrapping, double width, TextBoxTextStyle style)
    {
        var start = 0;
        var end = 0;
        var lastBreak = 0;
        var elements = Globalization.StringInfo.GetTextElementEnumerator(text);
        while (elements.MoveNext())
        {
            var next = elements.ElementIndex + elements.GetTextElement().Length;
            var whitespace = char.IsWhiteSpace(text[next - 1]);
            if (!whitespace)
            {
                var split = GetSplit(wrapping, start, end, lastBreak);
                if (WrapBeforeElement(lines, text, width, style, (end, next, split), ref start))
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
            WrapOverflowWhitespace(lines, text, wrapping, width, style, next, ref start);
        }

        CompleteParagraph(lines, text.Length, start);
    }

    /// <summary>Wraps before an overflowing non-whitespace text element.</summary>
    /// <param name="lines">Receives the lines.</param>
    /// <param name="text">The text of the paragraph.</param>
    /// <param name="width">The available content width.</param>
    /// <param name="style">The text style used for measurement.</param>
    /// <param name="candidate">The preceding text-element end, the candidate text-element end and the selected wrap boundary.</param>
    /// <param name="start">The current visual-line start.</param>
    /// <returns>True when a visual line was added.</returns>
    private static bool WrapBeforeElement(
        List<TextBoxVisualLine> lines,
        string text,
        double width,
        TextBoxTextStyle style,
        (int End, int Next, int Split) candidate,
        ref int start)
    {
        if (candidate.End <= start || !IsOverflowing(text.AsSpan(start, candidate.Next - start), width, style))
        {
            return false;
        }

        if (candidate.Split <= start)
        {
            return false;
        }

        lines.Add(new(start, candidate.Split - start, false));
        start = candidate.Split;
        return true;
    }

    /// <summary>Wraps an overflowing whitespace boundary under the overflow policy.</summary>
    /// <param name="lines">Receives the lines.</param>
    /// <param name="text">The text of the paragraph.</param>
    /// <param name="wrapping">The selected wrapping policy.</param>
    /// <param name="width">The available content width.</param>
    /// <param name="style">The text style used for measurement.</param>
    /// <param name="next">The whitespace text-element end.</param>
    /// <param name="start">The current visual-line start.</param>
    private static void WrapOverflowWhitespace(
        List<TextBoxVisualLine> lines,
        string text,
        TextWrapping wrapping,
        double width,
        TextBoxTextStyle style,
        int next,
        ref int start)
    {
        if (wrapping != TextWrapping.WrapWithOverflow || !IsOverflowing(text.AsSpan(start, next - start), width, style))
        {
            return;
        }

        lines.Add(new(start, next - start, false));
        start = next;
    }

    /// <summary>Adds the remaining paragraph content and marks its final visual line.</summary>
    /// <param name="lines">Receives the lines.</param>
    /// <param name="length">The length of the paragraph.</param>
    /// <param name="start">The remaining content start.</param>
    private static void CompleteParagraph(List<TextBoxVisualLine> lines, int length, int start)
    {
        if (start < length)
        {
            lines.Add(new(start, length - start, true));
            return;
        }

        if (lines.Count == 0)
        {
            lines.Add(new(0, 0, true));
            return;
        }

        lines[^1] = lines[^1] with { EndsParagraph = true };
    }
}
