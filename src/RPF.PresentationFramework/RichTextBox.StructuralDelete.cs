// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditorTyping.cs.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Handles Delete and Backspace where they would cross the boundary of a table.</summary>
public partial class RichTextBox
{
    /// <summary>Finds the empty paragraph or the empty container that the caret leaves.</summary>
    /// <param name="position">The caret.</param>
    /// <param name="backwards">Whether the caret moves backwards.</param>
    /// <returns>The block to remove, or null.</returns>
    private static Block? FindEmptyBlock(TextPointer position, bool backwards)
    {
        if (position.Paragraph is { } paragraph && TextEditorLists.HasNoTextContent(paragraph) && (backwards ? paragraph.PreviousBlock : paragraph.NextBlock) is not null)
        {
            return paragraph;
        }

        return position.Parent is BlockUIContainer { Child: null } container ? container : null;
    }

    /// <summary>Moves the caret instead of deleting when the next insertion position lies in or next to a block container (HandleDeleteWhenStructuralBoundaryIsCrossed).</summary>
    /// <remarks>An empty paragraph or container that the caret leaves goes away. The object of a container is deleted only by a key press that starts inside the container.</remarks>
    /// <param name="backwards">Whether Backspace asks for the deletion.</param>
    /// <returns>Whether the caret was moved and nothing is to be deleted.</returns>
    private bool TryCrossBlockContainer(bool backwards)
    {
        var direction = backwards ? LogicalDirection.Backward : LogicalDirection.Forward;
        if (FindContainerCrossing(direction) is not { } deletePosition)
        {
            return false;
        }

        var target = deletePosition.Utf16Offset;
        if (FindEmptyBlock(Selection.Start, backwards) is { } removed)
        {
            _previous = Capture();
            _ = removed.SiblingBlocks.Remove(removed);
            if (!backwards && removed is Paragraph)
            {
                target -= ParagraphBreakLength;
            }

            _previous = Capture();
        }

        if (deletePosition.Utf16Offset == target)
        {
            CaretPosition = deletePosition.GetPositionAtOffset(0, direction)!;
        }
        else
        {
            MoveCaret(target, false, direction);
        }

        return true;
    }

    /// <summary>Finds the next insertion position when the caret and that position are separated by the boundary of a block container.</summary>
    /// <param name="direction">The direction of the key.</param>
    /// <returns>The position that the caret moves to, or null when the key deletes.</returns>
    private TextPointer? FindContainerCrossing(LogicalDirection direction)
    {
        var position = Selection.Start;
        var inContainer = position.Parent is BlockUIContainer;

        // The common deletion of text inside a run never touches a structure, so it skips the search for the next position.
        if (!inContainer && position.GetPointerContext(direction) == TextPointerContext.Text)
        {
            return null;
        }

        var next = position.GetNextInsertionPosition(direction);
        if (next is null || !(inContainer || next.Parent is BlockUIContainer))
        {
            return null;
        }

        return ReferenceEquals(position.Parent, next.Parent) ? null : next;
    }

    /// <summary>Moves the caret instead of deleting when the character to delete lies across a table boundary, as HandleDeleteWhenStructuralBoundaryIsCrossed does.</summary>
    /// <param name="caret">The caret offset.</param>
    /// <param name="other">The offset on the other side of the character to delete.</param>
    /// <param name="backwards">Whether Backspace asks for the deletion.</param>
    /// <returns>Whether the caret was moved and nothing is to be deleted.</returns>
    private bool TryCrossTableStructure(int caret, int other, bool backwards)
    {
        var position = Pointer(caret);
        if (!TextRangeEditTables.IsTableStructureCrossed(position, Pointer(other)))
        {
            return false;
        }

        // An empty paragraph that the caret leaves in front of or behind a table goes away, and the offsets after it move up.
        if (position.Paragraph is { } paragraph && TextEditorLists.HasNoTextContent(paragraph) && (backwards ? paragraph.PreviousBlock : paragraph.NextBlock) is not null)
        {
            _previous = Capture();
            _ = paragraph.SiblingBlocks.Remove(paragraph);
            if (!backwards)
            {
                other -= ParagraphBreakLength;
            }

            _previous = Capture();
        }

        MoveCaret(other, false);
        return true;
    }
}
