// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditorTyping.cs.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Handles Delete and Backspace where they would cross the boundary of a table.</summary>
public partial class RichTextBox
{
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
