// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Documents;

/// <summary>Identifies a live position between document symbols.</summary>
public partial class TextPointer : ContentPosition
{
    /// <summary>The last resolved topology.</summary>
    private TextSymbolSnapshot _snapshot;

    /// <summary>The position in the retained topology.</summary>
    private int _symbolOffset;

    /// <summary>Initializes a new instance of the <see cref="TextPointer"/> class from an editor UTF-16 offset.</summary>
    /// <param name="document">The document.</param>
    /// <param name="offset">The editor offset.</param>
    /// <param name="direction">The gravity.</param>
    internal TextPointer(FlowDocument document, int offset, LogicalDirection direction = LogicalDirection.Forward)
    {
        ValidateDirection(direction);
        Container = document.TextContainer;
        LogicalDirection = direction;
        _snapshot = document.GetSymbolSnapshot();
        _symbolOffset = _snapshot.FromUtf16Offset(Math.Clamp(offset, 0, _snapshot.Utf16Length), direction);
    }

    /// <summary>Initializes a new instance of the <see cref="TextPointer"/> class from a symbol offset.</summary>
    /// <param name="container">The text container.</param>
    /// <param name="snapshot">The captured topology.</param>
    /// <param name="offset">The symbol offset.</param>
    /// <param name="direction">The gravity.</param>
    private TextPointer(TextContainer container, TextSymbolSnapshot snapshot, int offset, LogicalDirection direction)
    {
        Container = container;
        _snapshot = snapshot;
        _symbolOffset = offset;
        LogicalDirection = direction;
    }

    /// <summary>Gets the first position in the document.</summary>
    public TextPointer DocumentStart => CreateSymbol(Container, 0, LogicalDirection.Backward);

    /// <summary>Gets the last position in the document.</summary>
    public TextPointer DocumentEnd => CreateSymbol(Container, Container.GetSnapshot().SymbolCount);

    /// <summary>Gets whether this position is a caret boundary.</summary>
    public bool IsAtInsertionPosition => CurrentSnapshot.IsInsertionPosition(SymbolOffset);

    /// <summary>Gets the insertion gravity.</summary>
    public LogicalDirection LogicalDirection { get; }

    /// <summary>Gets the containing paragraph.</summary>
    public Paragraph? Paragraph
    {
        get
        {
            for (var parent = Parent; parent is TextElement element; parent = element.Parent)
            {
                if (element is Paragraph paragraph)
                {
                    return paragraph;
                }
            }

            return null;
        }
    }

    /// <summary>Gets the immediate containing element.</summary>
    public DependencyObject Parent => CurrentSnapshot.GetParent(SymbolOffset)!;

    /// <summary>Gets the text container retaining this position.</summary>
    internal TextContainer Container { get; }

    /// <summary>Gets the owning document.</summary>
    internal FlowDocument Document => Container.Document ?? throw new InvalidOperationException("The position has no FlowDocument host.");

    /// <summary>Gets the current symbol offset.</summary>
    internal int SymbolOffset
    {
        get
        {
            Synchronize();
            return _symbolOffset;
        }
    }

    /// <summary>Gets the explicit UTF-16 editor projection.</summary>
    internal int Utf16Offset => CurrentSnapshot.ToUtf16Offset(SymbolOffset);

    /// <summary>Gets the current immutable topology.</summary>
    private TextSymbolSnapshot CurrentSnapshot
    {
        get
        {
            Synchronize();
            return _snapshot;
        }
    }

    /// <summary>Compares symbol positions.</summary>
    /// <param name="position">The other position.</param>
    /// <returns>The ordering.</returns>
    public int CompareTo(TextPointer position)
    {
        ArgumentNullException.ThrowIfNull(position);
        EnsureSameDocument(position);
        return SymbolOffset.CompareTo(position.SymbolOffset);
    }

    /// <summary>Gets an adjacent element or embedded object.</summary>
    /// <param name="direction">The side.</param>
    /// <returns>The adjacent element, or null.</returns>
    public DependencyObject? GetAdjacentElement(LogicalDirection direction)
    {
        ValidateDirection(direction);
        return CurrentSnapshot.GetAdjacentElement(SymbolOffset, direction);
    }

    /// <summary>Normalizes to an insertion position.</summary>
    /// <param name="direction">The search direction.</param>
    /// <returns>The insertion position with original gravity.</returns>
    public TextPointer GetInsertionPosition(LogicalDirection direction)
    {
        ValidateDirection(direction);
        return CreateSymbol(Container, CurrentSnapshot.GetInsertionOffset(SymbolOffset, direction), LogicalDirection);
    }

    /// <summary>Crosses an adjoining element, object or text run.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>The next context boundary, or null.</returns>
    public TextPointer? GetNextContextPosition(LogicalDirection direction)
    {
        ValidateDirection(direction);
        var offset = CurrentSnapshot.GetNextContextOffset(SymbolOffset, direction);
        return offset is { } value ? CreateSymbol(Container, value, LogicalDirection) : null;
    }

    /// <summary>Gets the next insertion position.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>The next insertion position, or null.</returns>
    public TextPointer? GetNextInsertionPosition(LogicalDirection direction)
    {
        ValidateDirection(direction);
        var offset = CurrentSnapshot.GetNextInsertionOffset(SymbolOffset, direction);
        return offset is { } value ? CreateSymbol(Container, value, LogicalDirection) : null;
    }

    /// <summary>Measures the signed symbol distance.</summary>
    /// <param name="position">The target.</param>
    /// <returns>The signed symbol count.</returns>
    public int GetOffsetToPosition(TextPointer position)
    {
        ArgumentNullException.ThrowIfNull(position);
        EnsureSameDocument(position);
        return position.SymbolOffset - SymbolOffset;
    }

    /// <summary>Gets the immediate symbol category.</summary>
    /// <param name="direction">The side.</param>
    /// <returns>The context.</returns>
    public TextPointerContext GetPointerContext(LogicalDirection direction)
    {
        ValidateDirection(direction);
        return CurrentSnapshot.GetPointerContext(SymbolOffset, direction);
    }

    /// <summary>Gets a position at a signed symbol distance.</summary>
    /// <param name="offset">The distance.</param>
    /// <returns>The position, or null.</returns>
    public TextPointer? GetPositionAtOffset(int offset) => GetPositionAtOffset(offset, LogicalDirection);

    /// <summary>Gets a position at a signed symbol distance with specified gravity.</summary>
    /// <param name="offset">The distance.</param>
    /// <param name="direction">The gravity.</param>
    /// <returns>The position, or null.</returns>
    public TextPointer? GetPositionAtOffset(int offset, LogicalDirection direction)
    {
        ValidateDirection(direction);
        var target = (long)SymbolOffset + offset;
        return target < 0 || target > CurrentSnapshot.SymbolCount ? null : CreateSymbol(Container, (int)target, direction);
    }

    /// <summary>Reads adjacent text in natural order.</summary>
    /// <param name="direction">The side.</param>
    /// <returns>The text, excluding structural symbols.</returns>
    public string GetTextInRun(LogicalDirection direction)
    {
        ValidateDirection(direction);
        return CurrentSnapshot.GetTextInRun(SymbolOffset, direction);
    }

    /// <summary>Copies adjacent text into a buffer.</summary>
    /// <param name="direction">The side.</param>
    /// <param name="textBuffer">The buffer.</param>
    /// <param name="startIndex">The destination offset.</param>
    /// <param name="count">The maximum count.</param>
    /// <returns>The number copied.</returns>
    public int GetTextInRun(LogicalDirection direction, char[] textBuffer, int startIndex, int count)
    {
        var text = GetTextInRun(direction);
        if (text.Length == 0)
        {
            return 0;
        }

        ValidateTextBuffer(textBuffer, startIndex, count);
        var copied = Math.Min(count, text.Length);
        text.CopyTo(direction == LogicalDirection.Forward ? 0 : text.Length - copied, textBuffer, startIndex, copied);
        return copied;
    }

    /// <summary>Gets the adjacent text length.</summary>
    /// <param name="direction">The side.</param>
    /// <returns>The character count.</returns>
    public int GetTextRunLength(LogicalDirection direction)
    {
        ValidateDirection(direction);
        return CurrentSnapshot.GetTextRunLength(SymbolOffset, direction);
    }

    /// <summary>Checks container identity.</summary>
    /// <param name="textPosition">The other position.</param>
    /// <returns>Whether the containers match.</returns>
    public bool IsInSameDocument(TextPointer textPosition)
    {
        ArgumentNullException.ThrowIfNull(textPosition);
        return ReferenceEquals(Container, textPosition.Container);
    }

    /// <inheritdoc/>
    public override string ToString() => base.ToString()!;

    /// <summary>Creates a symbol-backed pointer.</summary>
    /// <param name="document">The document.</param>
    /// <param name="offset">The symbol offset.</param>
    /// <param name="direction">The gravity.</param>
    /// <returns>The pointer.</returns>
    internal static TextPointer CreateSymbol(FlowDocument document, int offset, LogicalDirection direction = LogicalDirection.Forward)
    {
        ValidateDirection(direction);
        return CreateSymbol(document.TextContainer, offset, direction);
    }

    /// <summary>Creates a position in an attached or detached container.</summary>
    /// <param name="container">The text container.</param>
    /// <param name="offset">The symbol offset.</param>
    /// <param name="direction">The gravity.</param>
    /// <returns>The position.</returns>
    internal static TextPointer CreateSymbol(TextContainer container, int offset, LogicalDirection direction = LogicalDirection.Forward)
    {
        ValidateDirection(direction);
        var snapshot = container.GetSnapshot();
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(offset, snapshot.SymbolCount);
        TextPointer pointer = new(container, snapshot, offset, direction);
        container.RegisterPointer(pointer);
        return pointer;
    }

    /// <summary>Converts an editor UTF-16 offset explicitly.</summary>
    /// <param name="document">The document.</param>
    /// <param name="offset">The editor offset.</param>
    /// <param name="direction">The gravity.</param>
    /// <returns>The pointer.</returns>
    internal static TextPointer FromTextOffset(FlowDocument document, int offset, LogicalDirection direction = LogicalDirection.Forward)
    {
        TextPointer pointer = new(document, offset, direction);
        document.RegisterPointer(pointer);
        return pointer;
    }

    /// <summary>Creates the insertion position that an editor offset stands for, keeping the caret at the end of a paragraph or line instead of moving it into the content that follows.</summary>
    /// <param name="document">The document.</param>
    /// <param name="offset">The editor offset.</param>
    /// <param name="direction">The gravity of the position, which picks the run that takes text typed at the position when several runs meet at the offset.</param>
    /// <returns>The insertion position, with the gravity.</returns>
    internal static TextPointer FromCaretOffset(FlowDocument document, int offset, LogicalDirection direction = LogicalDirection.Forward)
    {
        var pointer = FromTextOffset(document, offset, direction);
        var snapshot = pointer.CurrentSnapshot;
        var raw = pointer._symbolOffset;
        var projected = snapshot.ToUtf16Offset(raw);
        var opposite = direction == LogicalDirection.Forward ? LogicalDirection.Backward : LogicalDirection.Forward;
        var target = snapshot.GetInsertionOffset(raw, direction);

        // The paragraph break and the line break take two characters of the editor text, so a search in one direction
        // from the end of a paragraph or in front of a line break crosses into the next one. The caret stays where the offset is.
        if (snapshot.ToUtf16Offset(target) != projected)
        {
            var other = snapshot.GetInsertionOffset(raw, opposite);
            if (snapshot.ToUtf16Offset(other) == projected)
            {
                target = other;
            }
        }

        return target == raw ? pointer : CreateSymbol(pointer.Container, target, direction);
    }

    /// <summary>Validates a direction.</summary>
    /// <param name="direction">The value.</param>
    internal static void ValidateDirection(LogicalDirection direction)
    {
        if (direction is LogicalDirection.Forward or LogicalDirection.Backward)
        {
            return;
        }

        throw new InvalidEnumArgumentException(nameof(direction), (int)direction, typeof(LogicalDirection));
    }

    /// <summary>Checks that two positions share their container.</summary>
    /// <param name="other">The other position.</param>
    internal void EnsureSameDocument(TextPointer other)
    {
        if (ReferenceEquals(Container, other.Container))
        {
            return;
        }

        throw new ArgumentException("Text positions belong to different documents.");
    }

    /// <summary>Validates a buffer when text is available.</summary>
    /// <param name="textBuffer">The buffer.</param>
    /// <param name="startIndex">The offset.</param>
    /// <param name="count">The count.</param>
    private static void ValidateTextBuffer(char[] textBuffer, int startIndex, int count)
    {
        ArgumentNullException.ThrowIfNull(textBuffer);
        if (startIndex >= 0 && startIndex <= textBuffer.Length && count >= 0 && count <= textBuffer.Length - startIndex)
        {
            return;
        }

        throw new ArgumentException("The buffer range is invalid.");
    }
}
