// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Preserves symbol identity around embedded block objects.</summary>
public partial class RichTextBox
{
    /// <summary>Gets the moving endpoint, using gravity only when both symbols project to the same offset.</summary>
    private TextPointer ActiveSelectionEndpoint
    {
        get
        {
            var atStart = SelectedLength == 0 ? _caretDirection == LogicalDirection.Forward : _caret == SelectedStart;
            return atStart ? Selection.Start : Selection.End;
        }
    }

    /// <summary>Moves through block object caret stops without projecting their symbol identity away.</summary>
    /// <param name="forward">Whether movement is forward.</param>
    /// <param name="extend">Whether to retain the anchor.</param>
    /// <param name="direction">The gravity of the moving endpoint.</param>
    /// <returns>Whether this movement crosses a block object boundary.</returns>
    private bool TryMoveContainerCaret(bool forward, bool extend, LogicalDirection direction)
    {
        if (!extend && SelectedLength > 0)
        {
            return false;
        }

        var next = FindContainerCaretTarget(forward);
        if (next is null)
        {
            return false;
        }

        var target = next.GetPositionAtOffset(0, direction)!;
        var anchor = _anchor == Selection.End.Utf16Offset ? Selection.End : Selection.Start;
        Selection.TypingFormatting.Clear();
        _caret = target.Utf16Offset;
        _caretDirection = direction;
        _movingSelection = true;
        try
        {
            Selection.Select(extend ? anchor : target, target);
            if (!extend)
            {
                _anchor = _caret;
            }
        }
        finally
        {
            _movingSelection = false;
        }

        InvalidateContent();
        return true;
    }

    /// <summary>Finds a neighboring insertion point when either endpoint is inside a block container.</summary>
    /// <param name="forward">Whether movement is forward.</param>
    /// <returns>The neighboring position, or null for ordinary text movement.</returns>
    private TextPointer? FindContainerCaretTarget(bool forward)
    {
        var current = Selection.IsEmpty ? Selection.Start : ActiveSelectionEndpoint;

        var movement = forward ? LogicalDirection.Forward : LogicalDirection.Backward;
        if (current.GetPointerContext(movement) == TextPointerContext.Text)
        {
            return null;
        }

        var next = current.GetNextInsertionPosition(movement);
        return next is not null && (current.Parent is BlockUIContainer || next.Parent is BlockUIContainer) ? next : null;
    }
}
