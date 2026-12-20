// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditorMouse.cs and TextEditorCopyPaste.cs.
using System.Windows.Input;

namespace System.Windows.Documents;

/// <content>
/// The selection by the mouse, as <c>TextEditorMouse</c> of WPF makes it for a read-only document: a click puts the anchor and the caret, Shift+click extends
/// the selection from the anchor, a double click selects the word and a triple click the paragraph, and a drag extends by the unit of the click. The positions
/// come from the text views of the pages under the mouse. Copy puts the selected text on the clipboard, as <c>TextEditorCopyPaste</c> does.
/// </content>
internal sealed partial class FixedTextEditor
{
    /// <summary>The number of clicks in a row that select a word.</summary>
    private const int WordClickCount = 2;

    /// <summary>The number of clicks in a row that select a paragraph.</summary>
    private const int ParagraphClickCount = 3;

    /// <summary>The position where the selection by the mouse started, or null while the mouse is not selecting.</summary>
    private ITextPointer? _mouseAnchor;

    /// <summary>What a drag extends the selection by.</summary>
    private SelectionUnit _selectionUnit;

    /// <summary>The word or paragraph that a double or triple click selected, or null after a single click.</summary>
    private FixedTextRange? _selectionOrigin;

    /// <summary>What a drag of the mouse selects by.</summary>
    private enum SelectionUnit
    {
        /// <summary>The selection grows by characters.</summary>
        Character,

        /// <summary>The selection grows by words.</summary>
        Word,

        /// <summary>The selection grows by paragraphs.</summary>
        Paragraph,
    }

    /// <summary>Gets a value indicating whether the mouse is selecting.</summary>
    internal bool IsMouseSelecting => _mouseAnchor is not null;

    /// <summary>Starts a selection by the mouse when the mouse is over text: a click puts the anchor, a double click selects a word and a triple click a paragraph.</summary>
    /// <param name="point">The point in the coordinates of the viewer.</param>
    /// <param name="clickCount">The number of clicks in a row.</param>
    internal void OnMouseDown(Point point, int clickCount)
    {
        if (viewer.FixedText is not { } container)
        {
            return;
        }

        ClearSuggestedX();
        _selectionUnit = SelectionUnit.Character;
        _mouseAnchor = null;
        if (viewer.GetFixedTextPosition(point, false) is not { } position)
        {
            container.Select(null);
            return;
        }

        var selection = container.TextSelection;
        var shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
        if (shift && selection.AnchorPosition is { } existing)
        {
            _mouseAnchor = existing;
            selection.ExtendToPosition(position, false);
            return;
        }

        // A double click selects the word and a triple click the paragraph, as TextEditorMouse of WPF asks the selection; where there is none, the caret goes to
        // the position.
        _selectionUnit = shift ? SelectionUnit.Character : GetUnit(clickCount);
        _selectionOrigin = _selectionUnit switch
        {
            SelectionUnit.Word => selection.SelectWord(position),
            SelectionUnit.Paragraph => selection.SelectParagraph(position),
            _ => null,
        };
        if (_selectionOrigin is { } origin)
        {
            _mouseAnchor = origin.Start;
            return;
        }

        _mouseAnchor = position;
        if (_selectionUnit == SelectionUnit.Character)
        {
            selection.SetCaretToPosition(position);
        }
    }

    /// <summary>Extends the selection by the mouse to a point.</summary>
    /// <param name="point">The point in the coordinates of the viewer.</param>
    internal void OnMouseMove(Point point)
    {
        if (_mouseAnchor is not { } anchor || viewer.FixedText is not { } container || viewer.GetFixedTextPosition(point, true) is not { } position)
        {
            return;
        }

        if (_selectionUnit == SelectionUnit.Character || _selectionOrigin is not { } origin || GetUnitRange(position) is not { } unit)
        {
            container.Select(anchor, position);
            return;
        }

        if (position.CompareTo(origin.Start) < 0)
        {
            container.Select(origin.End, unit.Start);
        }
        else
        {
            container.Select(origin.Start, unit.End);
        }
    }

    /// <summary>Ends the selection by the mouse.</summary>
    internal void OnMouseUp() => _mouseAnchor = null;

    /// <summary>Selects all text of the document, to the end of its flow.</summary>
    internal void SelectAll()
    {
        ClearSuggestedX();
        if (viewer.FixedText is { } container)
        {
            container.Select(container.GetAllRange() is { } all ? all with { IncludesFlowEnd = true } : null);
        }
    }

    /// <summary>Clears the selection.</summary>
    internal void ClearSelection()
    {
        ClearSuggestedX();
        viewer.FixedText?.Select(null);
    }

    /// <summary>Copies the selected text and its rich formats to the clipboard.</summary>
    internal void Copy()
    {
        if (viewer.FixedText is not { Selection: { } selection } container)
        {
            return;
        }

        Clipboard.SetDataObject(FixedRichCopy.Create(container, selection), true);
    }

    /// <summary>Gets what a number of clicks in a row selects.</summary>
    /// <param name="clickCount">The number of clicks in a row.</param>
    /// <returns>A word for two clicks, a paragraph for three, else characters.</returns>
    private static SelectionUnit GetUnit(int clickCount) => clickCount switch
    {
        WordClickCount => SelectionUnit.Word,
        ParagraphClickCount => SelectionUnit.Paragraph,
        _ => SelectionUnit.Character,
    };

    /// <summary>Gets the word or the paragraph around a position, as far as a click or a drag selects by it.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The range, or null when the selection is by characters.</returns>
    private FixedTextRange? GetUnitRange(ITextPointer position) => _selectionUnit switch
    {
        SelectionUnit.Word => FixedTextContainer.GetWordRange(position),
        SelectionUnit.Paragraph => FixedTextContainer.GetParagraphRange(position),
        _ => null,
    };
}
