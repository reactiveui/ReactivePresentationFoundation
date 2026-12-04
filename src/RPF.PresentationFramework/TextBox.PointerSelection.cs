// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextSelection.cs.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Selects text with the pointer, by words when <see cref="Primitives.TextBoxBase.AutoWordSelection"/> is set, and draws selected text with the selection text brush.</summary>
public partial class TextBox
{
    /// <summary>Tracks whether a press started a selection that the pointer extends.</summary>
    private bool _isSelectingWithPointer;

    /// <summary>Stores the offset where the pointer started the selection.</summary>
    private int _pointerAnchor;

    /// <inheritdoc/>
    internal override void InvalidateSelectionAppearance() => InvalidateContent();

    /// <summary>Starts a selection with the pointer at the caret that the press placed.</summary>
    private void BeginPointerSelection()
    {
        _isSelectingWithPointer = true;
        _pointerAnchor = _caret;
    }

    /// <summary>Extends the selection that the pointer started to the position of the pointer.</summary>
    /// <param name="position">The local pointer location.</param>
    private void ExtendPointerSelection(Point position)
    {
        if (!_isSelectingWithPointer)
        {
            return;
        }

        var caret = IndexFromPoint(position, true, out _);
        var anchor = _pointerAnchor;
        if (ExpandsPointerSelectionByWords)
        {
            (anchor, caret) = TextEditorWordBreaker.ExpandToWords(EditingText, anchor, caret);
        }

        _anchor = Boundary(anchor, false);
        MoveCaret(Boundary(caret, false), true);
    }

    /// <summary>Draws the text of a line, with the selected part in the selection text brush.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="line">The text of the line.</param>
    /// <param name="start">The first selected character of the line.</param>
    /// <param name="end">The character after the last selected one.</param>
    /// <param name="x">The left edge of the line.</param>
    /// <param name="y">The top of the line.</param>
    private void DrawLineText(DrawingContext drawingContext, ReadOnlySpan<char> line, int start, int end, double x, double y)
    {
        if (end <= start || SelectionTextBrush is not { } selectionBrush)
        {
            TextStyle.Draw(drawingContext, line.ToString(), Foreground, new(x, y), null, TextDecorations);
            return;
        }

        if (start > 0)
        {
            TextStyle.Draw(drawingContext, line[..start].ToString(), Foreground, new(x, y), null, TextDecorations);
        }

        TextStyle.Draw(drawingContext, line[start..end].ToString(), selectionBrush, new(x + WidthOf(line[..start]), y), null, TextDecorations);
        if (end >= line.Length)
        {
            return;
        }

        TextStyle.Draw(drawingContext, line[end..].ToString(), Foreground, new(x + WidthOf(line[..end]), y), null, TextDecorations);
    }
}
