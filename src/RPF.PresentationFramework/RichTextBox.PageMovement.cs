// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditorSelection.cs.
namespace System.Windows.Controls;

/// <summary>Moves the caret by the height of the viewport, as the page commands do.</summary>
public partial class RichTextBox
{
    /// <summary>Scrolls the viewport by a page and moves the caret to the position one page above or below it, in the same column.</summary>
    /// <param name="forward">Whether to move down, otherwise up.</param>
    /// <param name="extend">Whether the selection is extended.</param>
    private void MoveByPage(bool forward, bool extend)
    {
        var caret = CaretOffset;
        var rectangle = GetCharacterRect(caret);
        var page = ViewportHeight;
        var target = HitTestOffset(new(rectangle.X, forward ? rectangle.Top + page : rectangle.Bottom - page));
        if (forward)
        {
            PageDown();
        }
        else
        {
            PageUp();
        }

        // A page that cannot be crossed ends at the edge of the text.
        if (forward ? target <= caret : target >= caret)
        {
            target = forward ? Text.Length : 0;
        }

        MoveCaret(target, extend);
    }
}
