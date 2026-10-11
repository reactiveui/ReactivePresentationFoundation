// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Provides layout-dependent document positions.</summary>
public partial class TextPointer
{
    /// <summary>Gets whether the position has current arranged document geometry.</summary>
    public bool HasValidLayout => Container.TextBlock is { } block ? block.HasPointerLayout : Document.FormattingOwner is RichTextBox owner && owner.HasPointerLayout(Document);

    /// <summary>Gets whether the position is at the beginning of its visual line.</summary>
    public bool IsAtLineStartPosition => Container.TextBlock is { } block
        ? block.TryGetPointerLineStart(this, 0, out var lineStart, out _) && lineStart.SymbolOffset == SymbolOffset
        : Document.FormattingOwner is RichTextBox owner && owner.TryGetPointerLineStart(Document, Utf16Offset, LogicalDirection, 0, out var start, out _) && start == Utf16Offset;

    /// <summary>Gets the caret edge of the adjacent content.</summary>
    /// <param name="direction">The direction of adjacent content.</param>
    /// <returns>The control-relative caret rectangle, or an empty rectangle without layout.</returns>
    public Rect GetCharacterRect(LogicalDirection direction)
    {
        ValidateDirection(direction);
        if (Container.TextBlock is { } block)
        {
            return block.GetPointerCharacterRect(this, direction);
        }

        return Document.FormattingOwner is RichTextBox owner ? owner.GetPointerCharacterRect(Document, Utf16Offset, direction) : Rect.Empty;
    }

    /// <summary>Gets the start of a visual line at a relative line offset.</summary>
    /// <param name="count">The signed number of visual lines to move.</param>
    /// <returns>The line start, or null if the requested line cannot be reached.</returns>
    public TextPointer? GetLineStartPosition(int count)
    {
        var position = GetLineStartPosition(count, out var actualCount);
        return actualCount == count ? position : null;
    }

    /// <summary>Gets the farthest reachable line start at a relative line offset.</summary>
    /// <param name="count">The signed number of visual lines to move.</param>
    /// <param name="actualCount">The signed number of visual lines actually moved.</param>
    /// <returns>A position with forward logical direction.</returns>
    public TextPointer GetLineStartPosition(int count, out int actualCount)
    {
        actualCount = 0;
        if (Container.TextBlock is { } block)
        {
            return block.TryGetPointerLineStart(this, count, out var lineStart, out actualCount) ? lineStart : CreateSymbol(Container, SymbolOffset);
        }

        return Document.FormattingOwner is RichTextBox owner
            && owner.TryGetPointerLineStart(Document, Utf16Offset, LogicalDirection, count, out var offset, out actualCount)
            ? FromTextOffset(Document, offset)
            : CreateSymbol(Document, SymbolOffset);
    }
}
