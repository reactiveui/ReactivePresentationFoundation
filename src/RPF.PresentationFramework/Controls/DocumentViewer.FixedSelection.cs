// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;

namespace System.Windows.Controls;

/// <content>
/// Selection of fixed text by the keyboard and the mouse. The commands and the mouse are handled by the editor of the viewer (<see cref="FixedTextEditor"/>),
/// which ports the parts of WPF's text editor that a read-only document uses; the viewer brings the moving position into view.
/// </content>
public partial class DocumentViewer
{
    /// <summary>Gets the editor that selects and copies the fixed text of the document.</summary>
    internal FixedTextEditor FixedTextEditor => field ??= new(this);

    /// <summary>
    /// Brings a position into view after a selection command: as WPF's text editor does, the caret of a position on a page in view is scrolled into view as
    /// little as possible, and the viewer goes to the page of any other position.
    /// </summary>
    /// <param name="container">The text of the document.</param>
    /// <param name="position">The position.</param>
    internal void BringFixedPositionIntoView(FixedTextContainer container, ITextPointer position)
    {
        if (_documentScrollInfo.BringCaretIntoView(position))
        {
            return;
        }

        var page = container.GetPageNumber(position);
        if (page == int.MaxValue || GetVisiblePages().Contains(page))
        {
            return;
        }

        GoToPage(page + 1);
    }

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
        Bind(command, v => v.FixedTextEditor.ExtendSelection(movement), static v => !v._documentScrollInfo.IsRubberbandMode && v.FixedText?.HasText() == true);
}
