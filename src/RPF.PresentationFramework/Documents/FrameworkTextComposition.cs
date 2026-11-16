// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows.Documents;

/// <summary>Describes text composition positions in a framework text editor.</summary>
public class FrameworkTextComposition : TextComposition
{
    /// <summary>The captured document offset.</summary>
    private int _offset;

    /// <summary>The captured symbol length.</summary>
    private int _length;

    /// <summary>Tracks whether the captured range is the range of the composing text.</summary>
    private bool _hasCompositionRange;

    /// <summary>Tracks whether the captured range is the range of the committed text.</summary>
    private bool _hasResultRange;

    /// <summary>Initializes a new instance of the <see cref="FrameworkTextComposition"/> class.</summary>
    /// <param name="inputManager">The input manager.</param>
    /// <param name="source">The receiving input element.</param>
    /// <param name="owner">The composition provider.</param>
    internal FrameworkTextComposition(InputManager inputManager, IInputElement source, object owner)
        : base(inputManager, source, string.Empty, TextCompositionAutoComplete.Off) => Owner = owner;

    /// <summary>Gets the document offset of the committed text, or -1 during composition.</summary>
    public int ResultOffset => _hasResultRange ? _offset : -1;

    /// <summary>Gets the committed text length, or -1 during composition.</summary>
    public int ResultLength => _hasResultRange ? _length : -1;

    /// <summary>Gets the document offset of the composing text, or -1 after commitment.</summary>
    public int CompositionOffset => _hasCompositionRange ? _offset : -1;

    /// <summary>Gets the composing text length, or -1 after commitment.</summary>
    public int CompositionLength => _hasCompositionRange ? _length : -1;

    /// <summary>Gets the start of committed text.</summary>
    internal TextPointer? ResultStartPosition { get; private set; }

    /// <summary>Gets the end of committed text.</summary>
    internal TextPointer? ResultEndPosition { get; private set; }

    /// <summary>Gets the start of composing text.</summary>
    internal TextPointer? CompositionStartPosition { get; private set; }

    /// <summary>Gets the end of composing text.</summary>
    internal TextPointer? CompositionEndPosition { get; private set; }

    /// <summary>Gets or sets the caret index in the composition text that the input method reports, or -1 when the caret goes to the end.</summary>
    internal int PreeditCaret { get; set; } = -1;

    /// <summary>Gets or sets the clause styles that the input method reports for the composition text.</summary>
    internal IReadOnlyList<RPF.Presentation.ImePreeditRun>? PreeditRuns { get; set; }

    /// <summary>Gets whether completion was requested.</summary>
    internal bool PendingComplete { get; private set; }

    /// <summary>Gets the composition provider.</summary>
    internal object Owner { get; }

    /// <summary>Requests that the composition provider finalize this composition.</summary>
    public override void Complete() => PendingComplete = true;

    /// <summary>Captures the provider text and document positions.</summary>
    /// <param name="start">The start position.</param>
    /// <param name="end">The end position.</param>
    /// <param name="text">The provider text.</param>
    internal void SetResultPositions(TextPointer start, TextPointer end, string text)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(end);
        ArgumentNullException.ThrowIfNull(text);
        var length = start.GetOffsetToPosition(end);
        ResultStartPosition = GetPositionWithDirection(start, LogicalDirection.Backward);
        ResultEndPosition = GetPositionWithDirection(end, LogicalDirection.Forward);
        CompositionStartPosition = null;
        CompositionEndPosition = null;
        Text = text;
        CompositionText = string.Empty;
        _hasResultRange = true;
        _hasCompositionRange = false;
        _offset = start.SymbolOffset;
        _length = length;
    }

    /// <summary>Captures the provider text and document positions.</summary>
    /// <param name="start">The start position.</param>
    /// <param name="end">The end position.</param>
    /// <param name="text">The provider text.</param>
    internal void SetCompositionPositions(TextPointer start, TextPointer end, string text)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(end);
        ArgumentNullException.ThrowIfNull(text);
        var length = start.GetOffsetToPosition(end);
        CompositionStartPosition = GetPositionWithDirection(start, LogicalDirection.Backward);
        CompositionEndPosition = GetPositionWithDirection(end, LogicalDirection.Forward);
        ResultStartPosition = null;
        ResultEndPosition = null;
        Text = string.Empty;
        CompositionText = text;
        _hasCompositionRange = true;
        _hasResultRange = false;
        _offset = start.SymbolOffset;
        _length = length;
    }

    /// <summary>Captures the offsets of the composing text for an editor that has no text pointers.</summary>
    /// <param name="offset">The offset of the start of the composing text.</param>
    /// <param name="length">The length of the composing text.</param>
    /// <param name="text">The composing text.</param>
    internal void SetCompositionOffsets(int offset, int length, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        ResultStartPosition = null;
        ResultEndPosition = null;
        Text = string.Empty;
        CompositionText = text;
        _hasCompositionRange = true;
        _hasResultRange = false;
        _offset = offset;
        _length = length;
    }

    /// <summary>Captures the offsets of the committed text for an editor that has no text pointers.</summary>
    /// <param name="offset">The offset of the start of the range that the committed text replaces.</param>
    /// <param name="length">The length of the range that the committed text replaces.</param>
    /// <param name="text">The committed text.</param>
    internal void SetResultOffsets(int offset, int length, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        CompositionStartPosition = null;
        CompositionEndPosition = null;
        Text = text;
        CompositionText = string.Empty;
        _hasResultRange = true;
        _hasCompositionRange = false;
        _offset = offset;
        _length = length;
    }

    /// <summary>Preserves an immutable position when its gravity already matches.</summary>
    /// <param name="position">The position to capture.</param>
    /// <param name="direction">The required gravity.</param>
    /// <returns>The original position or a position with the requested gravity.</returns>
    private static TextPointer? GetPositionWithDirection(TextPointer position, LogicalDirection direction) =>
        position.LogicalDirection == direction ? position : position.GetPositionAtOffset(0, direction);
}
