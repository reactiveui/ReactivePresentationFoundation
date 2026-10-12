// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Identifies a document position using UTF-16 text offsets.</summary>
public sealed class TextPointer
{
    /// <summary>Initializes a new instance of the <see cref = "TextPointer"/> class.</summary>
    /// <param name = "document">The document value.</param>
    /// <param name = "offset">The offset value.</param>
    /// <param name = "direction">The direction value.</param>
    internal TextPointer(FlowDocument document, int offset, LogicalDirection direction = LogicalDirection.Forward)
    {
        Document = document;
        Offset = offset;
        LogicalDirection = direction;
    }

    /// <summary>Gets the position's insertion side.</summary>
    public LogicalDirection LogicalDirection { get; }

    /// <summary>Gets whether the position lies at an insertion boundary.</summary>
    public bool IsAtInsertionPosition => true;

    /// <summary>Gets the containing paragraph.</summary>
    public Paragraph? Paragraph => FlowDocument.FindCaretSegment(Document.GetSegments(), CurrentOffset)?.Paragraph;

    /// <summary>Gets Document.</summary>
    internal FlowDocument Document { get; }

    /// <summary>Gets Offset.</summary>
    internal int Offset { get; }

    /// <summary>Gets CurrentOffset.</summary>
    internal int CurrentOffset => Math.Min(Offset, Document.PlainText.Length);

    /// <summary>Compares two positions in the same document.</summary>
    /// <param name = "other">The other position.</param>
    /// <returns>The ordering.</returns>
    public int CompareTo(TextPointer other)
    {
        ArgumentNullException.ThrowIfNull(other);
        EnsureSameDocument(other);
        return CurrentOffset.CompareTo(other.CurrentOffset);
    }

    /// <summary>Measures the UTF-16 distance to another position.</summary>
    /// <param name = "position">The other position.</param>
    /// <returns>The signed text offset.</returns>
    public int GetOffsetToPosition(TextPointer position)
    {
        ArgumentNullException.ThrowIfNull(position);
        EnsureSameDocument(position);
        return position.CurrentOffset - CurrentOffset;
    }

    /// <summary>Gets a position at a relative text offset.</summary>
    /// <param name = "offset">The relative UTF-16 offset.</param>
    /// <returns>The position, or null outside the document.</returns>
    public TextPointer? GetPositionAtOffset(int offset) => GetPositionAtOffset(offset, LogicalDirection);

    /// <summary>Gets a position at a relative text offset.</summary>
    /// <param name = "offset">The relative UTF-16 offset.</param>
    /// <param name = "direction">The insertion side.</param>
    /// <returns>The position, or null outside the document.</returns>
    public TextPointer? GetPositionAtOffset(int offset, LogicalDirection direction)
    {
        var target = (long)CurrentOffset + offset;
        return target < 0 || target > Document.PlainText.Length ? null : new(Document, (int)target, direction);
    }

    /// <summary>Gets this position with an insertion direction.</summary>
    /// <param name = "direction">The insertion side.</param>
    /// <returns>The insertion position.</returns>
    public TextPointer GetInsertionPosition(LogicalDirection direction) => new(Document, CurrentOffset, direction);

    /// <summary>Reads adjacent text.</summary>
    /// <param name = "direction">The reading direction.</param>
    /// <returns>The adjacent text.</returns>
    public string GetTextInRun(LogicalDirection direction)
    {
        var segment = FlowDocument.FindCaretSegment(Document.GetSegments(), CurrentOffset);
        if (segment is null || segment.Element is not Run || CurrentOffset < segment.Start || CurrentOffset > segment.Start + segment.Text.Length)
        {
            return string.Empty;
        }

        return direction == LogicalDirection.Forward ? segment.Text[(CurrentOffset - segment.Start)..] : segment.Text[..(CurrentOffset - segment.Start)];
    }

    /// <summary>Provides EnsureSameDocument.</summary>
    /// <param name = "other">The other value.</param>
    internal void EnsureSameDocument(TextPointer other)
    {
        if (ReferenceEquals(Document, other.Document))
        {
            return;
        }

        throw new ArgumentException("Text positions belong to different documents.", nameof(other));
    }
}
