// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>
/// Builds editable visual lines while retaining their original UTF-16 offsets. The lines of an explicit paragraph are kept while its text, the wrapping,
/// the width and the text style are unchanged, so an edit lays out and measures only the paragraph it touches.
/// </summary>
internal sealed class TextBoxLineLayout
{
    /// <summary>Stores the current visual lines.</summary>
    private readonly List<TextBoxVisualLine> _lines = [];

    /// <summary>Stores the paragraphs of the current text, in order.</summary>
    private readonly List<TextBoxParagraph> _paragraphs = [];

    /// <summary>Stores the paragraph of each visual line and the index of the line within it.</summary>
    private readonly List<(TextBoxParagraph Paragraph, int Index)> _owners = [];

    /// <summary>Stores the paragraphs of the previous update by their text.</summary>
    private Dictionary<string, TextBoxParagraph> _known = [with(StringComparer.Ordinal)];

    /// <summary>Collects the paragraphs of the current update by their text.</summary>
    private Dictionary<string, TextBoxParagraph> _used = [with(StringComparer.Ordinal)];

    /// <summary>Stores the text the lines were built for.</summary>
    private string? _text;

    /// <summary>Stores the wrapping the lines were built for.</summary>
    private TextWrapping _wrapping;

    /// <summary>Stores the width the lines were built for.</summary>
    private double _width;

    /// <summary>Stores the bits of the width the lines were built for, which tell an unchanged width from a changed one without a tolerance.</summary>
    private long _widthBits;

    /// <summary>Stores the text style the lines were built for.</summary>
    private TextBoxTextStyle? _style;

    /// <summary>Stores the measurer the lines were built with.</summary>
    private ITextMeasurer? _measurer;

    /// <summary>Gets the current visual lines.</summary>
    internal IReadOnlyList<TextBoxVisualLine> Lines => _lines;

    /// <summary>Gets the width of a visual line of the last update, which is measured once while the line is unchanged.</summary>
    /// <param name="lineIndex">The index of the visual line.</param>
    /// <returns>The width.</returns>
    internal double GetLineWidth(int lineIndex)
    {
        var (paragraph, index) = _owners[lineIndex];
        return paragraph.GetLineWidth(index, _style!);
    }

    /// <summary>Gets the width of the widest visual line of the last update.</summary>
    /// <returns>The width.</returns>
    internal double GetMaxWidth()
    {
        var width = 0.0;
        for (var index = 0; index < _paragraphs.Count; index++)
        {
            width = Math.Max(width, _paragraphs[index].GetWidth(_style!));
        }

        return width;
    }

    /// <summary>Rebuilds the visual lines for the supplied viewport.</summary>
    /// <param name="text">The editable text.</param>
    /// <param name="wrapping">The selected wrapping policy.</param>
    /// <param name="width">The available content width.</param>
    /// <param name="style">The text style used for measurement.</param>
    internal void Update(string text, TextWrapping wrapping, double width, TextBoxTextStyle style)
    {
        // Without wrapping the lines do not depend on the width, so a different width must not drop the cached paragraphs.
        var effectiveWidth = wrapping == TextWrapping.NoWrap ? double.PositiveInfinity : width;
        var widthBits = BitConverter.DoubleToInt64Bits(effectiveWidth);
        var sameShape = wrapping == _wrapping && widthBits == _widthBits && ReferenceEquals(style, _style) && ReferenceEquals(TextServices.Measurer, _measurer);
        if (sameShape && ReferenceEquals(text, _text))
        {
            return;
        }

        if (!sameShape)
        {
            _known.Clear();
        }

        (_text, _wrapping, _width, _widthBits, _style, _measurer) = (text, wrapping, effectiveWidth, widthBits, style, TextServices.Measurer);
        _lines.Clear();
        _paragraphs.Clear();
        _owners.Clear();
        _used.Clear();
        var paragraphStart = 0;
        while (paragraphStart >= 0 && paragraphStart <= text.Length)
        {
            paragraphStart = AddParagraph(text, paragraphStart);
        }

        (_known, _used) = (_used, _known);
    }

    /// <summary>Adds the paragraph that starts at an offset and its visual lines.</summary>
    /// <param name="text">The editable text.</param>
    /// <param name="paragraphStart">The offset of the first character of the paragraph.</param>
    /// <returns>The offset after the line feed that ends the paragraph, or -1 for the last paragraph.</returns>
    private int AddParagraph(string text, int paragraphStart)
    {
        var newline = text.IndexOf('\n', paragraphStart);
        var paragraphEnd = newline < 0 ? text.Length : newline;
        if (paragraphEnd > paragraphStart && text[paragraphEnd - 1] == '\r')
        {
            paragraphEnd--;
        }

        var paragraph = GetParagraph(text.AsSpan(paragraphStart, paragraphEnd - paragraphStart));
        _paragraphs.Add(paragraph);
        for (var index = 0; index < paragraph.Lines.Length; index++)
        {
            _lines.Add(paragraph.Lines[index] with { Start = paragraph.Lines[index].Start + paragraphStart });
            _owners.Add((paragraph, index));
        }

        return newline < 0 ? -1 : newline + 1;
    }

    /// <summary>Gets the paragraph of a text from this update, the previous update or a new layout.</summary>
    /// <param name="text">The text of the paragraph.</param>
    /// <returns>The paragraph.</returns>
    private TextBoxParagraph GetParagraph(ReadOnlySpan<char> text)
    {
        var used = _used.GetAlternateLookup<ReadOnlySpan<char>>();
        if (used.TryGetValue(text, out var paragraph))
        {
            return paragraph;
        }

        var known = _known.GetAlternateLookup<ReadOnlySpan<char>>();
        paragraph = known.TryGetValue(text, out var kept) ? kept : TextBoxParagraph.Create(text.ToString(), _wrapping, _width, _style!);
        _used[paragraph.Text] = paragraph;
        return paragraph;
    }
}
