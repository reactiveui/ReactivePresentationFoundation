// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Caret movement between the lines of the cells of a table.</summary>
public partial class RichTextBox
{
    /// <summary>Finds the insertion offset one visual line above or below the caret by geometry, which keeps the column of a table.</summary>
    /// <param name="caret">The offset of the caret.</param>
    /// <param name="direction">Minus one for the line above, one for the line below.</param>
    /// <param name="target">Receives the offset of the line above or below at the position of the caret.</param>
    /// <returns>Whether the caret is in a table cell and the geometry found a line to move to.</returns>
    private bool TryGetCellVerticalTarget(int caret, int direction, out int target)
    {
        target = caret;
        if (!TextEditorTables.IsInCell(Document, caret))
        {
            return false;
        }

        var rect = GetCharacterRect(caret);
        var y = direction < 0 ? rect.Y - (rect.Height * HalfLine) : rect.Bottom + (rect.Height * HalfLine);
        target = Boundary(HitTestPosition(new(rect.X, y)), false);
        return target != caret;
    }
}
