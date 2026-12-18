// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;

namespace System.Windows.Controls;

/// <content>Selection of fixed text by the keyboard, and by double and triple clicks.</content>
public partial class DocumentViewer
{
    /// <summary>The number of clicks in a row that select a word.</summary>
    private const int WordClickCount = 2;

    /// <summary>The number of clicks in a row that select a paragraph.</summary>
    private const int ParagraphClickCount = 3;

    /// <summary>What a drag of the mouse selects by.</summary>
    private enum FixedSelectionUnit
    {
        /// <summary>The selection grows by characters.</summary>
        Character,

        /// <summary>The selection grows by words.</summary>
        Word,

        /// <summary>The selection grows by paragraphs.</summary>
        Paragraph,
    }

    /// <summary>Gets what a number of clicks in a row selects.</summary>
    /// <param name="clickCount">The number of clicks in a row.</param>
    /// <returns>A word for two clicks, a paragraph for three, else characters.</returns>
    private static FixedSelectionUnit GetUnit(int clickCount) => clickCount switch
    {
        WordClickCount => FixedSelectionUnit.Word,
        ParagraphClickCount => FixedSelectionUnit.Paragraph,
        _ => FixedSelectionUnit.Character,
    };

    /// <summary>Registers the class command bindings that select text with the keyboard.</summary>
    private static void RegisterSelectionCommands()
    {
        BindSelection(EditingCommands.SelectRightByCharacter, FixedTextMovement.NextCharacter);
        BindSelection(EditingCommands.SelectLeftByCharacter, FixedTextMovement.PreviousCharacter);
        BindSelection(EditingCommands.SelectRightByWord, FixedTextMovement.NextWord);
        BindSelection(EditingCommands.SelectLeftByWord, FixedTextMovement.PreviousWord);
        BindSelection(EditingCommands.SelectToLineStart, FixedTextMovement.LineStart);
        BindSelection(EditingCommands.SelectToLineEnd, FixedTextMovement.LineEnd);
        BindSelection(EditingCommands.SelectDownByLine, FixedTextMovement.NextLine);
        BindSelection(EditingCommands.SelectUpByLine, FixedTextMovement.PreviousLine);
        BindSelection(EditingCommands.SelectDownByParagraph, FixedTextMovement.NextParagraph);
        BindSelection(EditingCommands.SelectUpByParagraph, FixedTextMovement.PreviousParagraph);
        BindSelection(EditingCommands.SelectToDocumentStart, FixedTextMovement.DocumentStart);
        BindSelection(EditingCommands.SelectToDocumentEnd, FixedTextMovement.DocumentEnd);
    }

    /// <summary>Registers a class command binding that extends the selection by a move.</summary>
    /// <param name="command">The command.</param>
    /// <param name="movement">The move.</param>
    private static void BindSelection(RoutedCommand command, FixedTextMovement movement) =>
        Bind(command, v => v.ExtendSelection(movement), static v => !v._documentScrollInfo.IsRubberbandMode && v.FixedText?.HasText() == true);

    /// <summary>Gets the word or the paragraph around a position, as far as a click or a drag selects by it.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The range, or null when the selection is by characters.</returns>
    private FixedTextRange? GetUnitRange(ITextPointer position) => _selectionUnit switch
    {
        FixedSelectionUnit.Word => FixedTextContainer.GetWordRange(position),
        FixedSelectionUnit.Paragraph => FixedTextContainer.GetParagraphRange(position),
        _ => null,
    };

    /// <summary>Moves the end of the selection that is not the anchor, and keeps the anchor.</summary>
    /// <param name="movement">The move.</param>
    private void ExtendSelection(FixedTextMovement movement)
    {
        if (FixedText is not { } container || (container.SelectionAnchor ?? container.GetStart()) is not { } anchor)
        {
            return;
        }

        var active = container.SelectionActive ?? anchor;
        if (container.Move(active, movement) is not { } next)
        {
            return;
        }

        container.Select(anchor, next, movement == FixedTextMovement.DocumentEnd);

        // As WPF's text editor does, the caret of a position on a page in view is scrolled into view as little as possible, and the viewer goes to the page of
        // any other position.
        if (_documentScrollInfo.BringCaretIntoView(next))
        {
            return;
        }

        var page = container.GetPageOf(next, false);
        if (GetVisiblePages().Contains(page))
        {
            return;
        }

        GoToPage(page + 1);
    }
}
