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

    /// <summary>The selector of a rectangle of a page while the rubber band selection mode is on, else null.</summary>
    private RubberbandSelector? _rubberband;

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

    /// <summary>Gets the fixed page that lies at a point of the viewer.</summary>
    /// <param name="point">The point in the coordinates of the viewer.</param>
    /// <returns>The index and the element of the page, or null when the point is not over a fixed page.</returns>
    internal (int Index, FixedPage Page)? GetFixedPageAt(Point point)
    {
        foreach (var view in PageViews)
        {
            if (view.PageNumber < 0 || FindFixedPage(view.DocumentPage.Visual) is not { } page || TransformToDescendant(page) is not { } transform)
            {
                continue;
            }

            if (new Rect(page.RenderSize).Contains(transform.Transform(point)))
            {
                return (view.PageNumber, page);
            }
        }

        return null;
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
        Bind(command, v => v.ExtendSelection(movement), static v => v._rubberband is null && v.FixedText?.GetAllRange() is not null);

    /// <summary>Turns the rubber band selection mode on or off: it is on from a click with Alt until a click without Alt.</summary>
    /// <param name="altKeyDown">Whether Alt is held.</param>
    private void UpdateRubberbandMode(bool altKeyDown)
    {
        if (altKeyDown && _rubberband is null)
        {
            if ((Document as IServiceProvider)?.GetService(typeof(RubberbandSelector)) is not RubberbandSelector selector)
            {
                return;
            }

            _ = Focus();
            FixedText?.Select(null);
            _rubberband = selector;
            selector.AttachRubberbandSelector(this);
        }
        else if (!altKeyDown && _rubberband is not null)
        {
            EndRubberbandMode();
        }
    }

    /// <summary>Leaves the rubber band selection mode and removes the rectangle.</summary>
    private void EndRubberbandMode()
    {
        _rubberband?.DetachRubberbandSelector();
        _rubberband = null;
    }

    /// <summary>Gets the word or the paragraph around a position, as far as a click or a drag selects by it.</summary>
    /// <param name="container">The text of the document.</param>
    /// <param name="position">The position.</param>
    /// <returns>The range, or null when the selection is by characters.</returns>
    private FixedTextRange? GetUnitRange(FixedTextContainer container, ITextPointer position) => _selectionUnit switch
    {
        FixedSelectionUnit.Word => container.GetWordRange(position),
        FixedSelectionUnit.Paragraph => container.GetParagraphRange(position),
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
        var page = container.GetPageOf(next, false);
        if (GetVisiblePages().Contains(page))
        {
            return;
        }

        GoToPage(page + 1);
    }
}
