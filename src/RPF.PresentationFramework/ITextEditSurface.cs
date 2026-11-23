// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Exposes the caret, selection and editing operations of a text control to the shared editing command handlers.</summary>
internal interface ITextEditSurface
{
    /// <summary>Gets whether the control is enabled.</summary>
    bool IsEnabled { get; }

    /// <summary>Gets whether the user cannot change the text.</summary>
    bool IsReadOnly { get; }

    /// <summary>Gets whether the caret is shown, and so moves, in a read-only control.</summary>
    bool IsReadOnlyCaretVisible { get; }

    /// <summary>Gets whether the return key enters a line break.</summary>
    bool AcceptsReturn { get; }

    /// <summary>Gets whether the tab key enters a tab character.</summary>
    bool AcceptsTab { get; }

    /// <summary>Gets whether text runs from right to left.</summary>
    bool IsRightToLeft { get; }

    /// <summary>Gets the text that word and paragraph boundaries are found in.</summary>
    string Text { get; }

    /// <summary>Gets the offset of the fixed end of the selection.</summary>
    int Anchor { get; }

    /// <summary>Gets the offset of the moving end of the selection, which is the caret.</summary>
    int Caret { get; }

    /// <summary>Gets the number of lines that fit the viewport, at least one.</summary>
    int PageLineCount { get; }

    /// <summary>Places the caret, and either keeps the anchor or moves it along.</summary>
    /// <param name="position">The offset of the caret.</param>
    /// <param name="extend">Whether the anchor stays, which extends the selection.</param>
    void MoveCaret(int position, bool extend);

    /// <summary>Moves by one text element, or to the edge of the selection when it is collapsed by the move.</summary>
    /// <param name="forward">Whether the move goes to the end of the text.</param>
    /// <param name="extend">Whether the selection is extended.</param>
    void MoveByCharacter(bool forward, bool extend);

    /// <summary>Moves to the start or the end of the line of the caret.</summary>
    /// <param name="end">Whether to move to the end of the line.</param>
    /// <param name="extend">Whether the selection is extended.</param>
    void MoveToLineEdge(bool end, bool extend);

    /// <summary>Moves the caret by lines, keeping the column.</summary>
    /// <param name="lines">The number of lines, negative upwards.</param>
    /// <param name="extend">Whether the selection is extended.</param>
    void MoveByLines(int lines, bool extend);

    /// <summary>Deletes the selection, or the text element next to the caret when nothing is selected.</summary>
    /// <param name="backwards">Whether to delete the element before the caret.</param>
    void DeleteCharacter(bool backwards);

    /// <summary>Deletes a range as an edit of the user.</summary>
    /// <param name="start">The first offset.</param>
    /// <param name="length">The length.</param>
    void DeleteRange(int start, int length);

    /// <summary>Replaces the selection with text as an edit of the user.</summary>
    /// <param name="text">The text.</param>
    void InsertText(string text);

    /// <summary>Selects all the text.</summary>
    void SelectAll();

    /// <summary>Ends the current undo unit so that the next typing starts a new one.</summary>
    void BreakUndoUnit();
}
