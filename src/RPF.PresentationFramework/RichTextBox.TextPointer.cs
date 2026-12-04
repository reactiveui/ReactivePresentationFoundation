// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Adapts arranged rich text geometry for document pointers.</summary>
public partial class RichTextBox
{
    /// <summary>Checks whether a document has current arranged geometry.</summary>
    /// <param name="document">The pointer's document.</param>
    /// <returns>Whether the retained geometry is usable.</returns>
    internal bool HasPointerLayout(Documents.FlowDocument document)
    {
        var owner = _layoutSource ?? this;
        var shared = owner._isLayoutSource;
        if (!ReferenceEquals(Document, document) || owner._cachedLayout is null || (!shared && (!IsMeasureValid || !IsArrangeValid)))
        {
            return false;
        }

        RichLayoutKey key = new(
            document.LayoutGeneration,
            shared ? owner._cachedLayoutKey.WidthBits : BitConverter.DoubleToInt64Bits(Math.Max(1, _richViewport.Width)),
            document.FontFamily,
            BitConverter.DoubleToInt64Bits(document.FontSize),
            document.FontWeight,
            document.FontStyle,
            document.FontStretch,
            owner.CaptureTextOptions(document));
        return owner.CanReuseLayout(document, TextServices.Measurer, key);
    }

    /// <summary>Gets a zero-width caret rectangle on a shaped cluster edge.</summary>
    /// <param name="document">The pointer's document.</param>
    /// <param name="offset">The UTF-16 position.</param>
    /// <param name="direction">The adjacent content direction.</param>
    /// <returns>The control-relative caret rectangle, or an empty rectangle.</returns>
    internal Rect GetPointerCharacterRect(Documents.FlowDocument document, int offset, Documents.LogicalDirection direction)
    {
        if (!HasPointerLayout(document) || (_layoutSource ?? this)._cachedLayout is not { } layout)
        {
            return Rect.Empty;
        }

        var glyph = FindPointerGlyph(layout, offset, direction);
        if (glyph is null)
        {
            return FromTextSpace(new(layout.End.X - _horizontalOffset, layout.End.Y - _verticalOffset, 0, layout.EndHeight));
        }

        var trailing = direction == Documents.LogicalDirection.Backward;
        if (offset <= glyph.Start)
        {
            trailing = false;
        }
        else if (offset >= glyph.Start + glyph.Length)
        {
            trailing = true;
        }

        var x = glyph.X + (trailing != glyph.IsRightToLeft && glyph.HasText ? glyph.Width : 0);
        return FromTextSpace(new(x - _horizontalOffset, glyph.Y - _verticalOffset, 0, glyph.Height));
    }

    /// <summary>Moves between visual line starts using the retained shaped geometry.</summary>
    /// <param name="document">The pointer's document.</param>
    /// <param name="offset">The UTF-16 position.</param>
    /// <param name="direction">The position's logical direction.</param>
    /// <param name="count">The requested signed visual line movement.</param>
    /// <param name="start">The destination UTF-16 line start, or the original offset without layout.</param>
    /// <param name="actualCount">The signed movement completed.</param>
    /// <returns>Whether arranged geometry was available.</returns>
    internal bool TryGetPointerLineStart(Documents.FlowDocument document, int offset, Documents.LogicalDirection direction, int count, out int start, out int actualCount)
    {
        start = offset;
        actualCount = 0;
        if (!HasPointerLayout(document) || (_layoutSource ?? this)._cachedLayout is not { } layout)
        {
            return false;
        }

        var glyph = FindPointerGlyph(layout, offset, direction);
        var currentLine = glyph?.LineOrdinal ?? 0;
        var lastLine = layout.Glyphs.Count == 0 ? 0 : layout.Glyphs[^1].LineOrdinal;
        var targetLine = (int)Math.Clamp((long)currentLine + count, 0, lastLine);
        actualCount = targetLine - currentLine;
        start = 0;
        foreach (var candidate in layout.Glyphs)
        {
            if (candidate.LineOrdinal == targetLine)
            {
                start = candidate.Start;
                break;
            }
        }

        return true;
    }

    /// <summary>Finds the shaped cluster bordering a pointer on its selected side.</summary>
    /// <param name="layout">The current geometry.</param>
    /// <param name="offset">The UTF-16 position.</param>
    /// <param name="direction">The adjacent content direction.</param>
    /// <returns>The adjacent cluster, or null for an empty document.</returns>
    private static RichGlyph? FindPointerGlyph(RichLayout layout, int offset, Documents.LogicalDirection direction)
    {
        RichGlyph? previous = null;
        foreach (var glyph in layout.Glyphs)
        {
            if (direction == Documents.LogicalDirection.Forward ? offset < glyph.Start + glyph.Length : offset <= glyph.Start)
            {
                return direction == Documents.LogicalDirection.Backward ? previous ?? glyph : glyph;
            }

            previous = glyph;
        }

        return previous;
    }
}
