// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/ITextContainer.cs.
namespace System.Windows.Documents;

/// <summary>
/// A container of text and its symbols, as <c>ITextContainer</c> of WPF. This is the part of that interface that a read-only fixed text container needs:
/// the members for highlights, the selection, undo, change events and character offsets are not ported.
/// </summary>
internal interface ITextContainer
{
    /// <summary>Gets a value indicating whether the container refuses changes.</summary>
    bool IsReadOnly { get; }

    /// <summary>Gets the position at the start of the container.</summary>
    ITextPointer Start { get; }

    /// <summary>Gets the position at the end of the container.</summary>
    ITextPointer End { get; }

    /// <summary>Gets the object that holds the container.</summary>
    DependencyObject? Parent { get; }

    /// <summary>Gets the number of changes made to the container.</summary>
    uint Generation { get; }

    /// <summary>Gets the number of symbols of the container.</summary>
    int SymbolCount { get; }

    /// <summary>Gets or sets the view of the container.</summary>
    ITextView? TextView { get; set; }

    /// <summary>Begins a change; a read-only container does nothing.</summary>
    void BeginChange();

    /// <summary>Ends a change; a read-only container does nothing.</summary>
    void EndChange();

    /// <summary>Creates a position some symbols from the start of the container.</summary>
    /// <param name="offset">The distance in symbols.</param>
    /// <param name="direction">The direction of the position.</param>
    /// <returns>The position.</returns>
    ITextPointer CreatePointerAtOffset(int offset, LogicalDirection direction);

    /// <summary>Creates a static position some symbols from the start of the container.</summary>
    /// <param name="offset">The distance in symbols.</param>
    /// <returns>The static position.</returns>
    StaticTextPointer CreateStaticPointerAtOffset(int offset) => CreatePointerAtOffset(offset, LogicalDirection.Forward).CreateStaticPointer();

    /// <summary>Creates a position that can move from a static position.</summary>
    /// <param name="position">The static position.</param>
    /// <param name="direction">The direction in which the new position clings.</param>
    /// <returns>The position.</returns>
    ITextPointer CreateDynamicTextPointer(StaticTextPointer position, LogicalDirection direction) => HandleOf(position).CreatePointer(direction);

    /// <summary>Gets what lies next to a static position.</summary>
    /// <param name="position">The static position.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The kind of symbol.</returns>
    TextPointerContext GetPointerContext(StaticTextPointer position, LogicalDirection direction) => HandleOf(position).GetPointerContext(direction);

    /// <summary>Gets the number of symbols between two static positions.</summary>
    /// <param name="position1">The first position.</param>
    /// <param name="position2">The second position.</param>
    /// <returns>The distance, which is negative when the second position is before the first.</returns>
    int GetOffsetToPosition(StaticTextPointer position1, StaticTextPointer position2) => HandleOf(position1).GetOffsetToPosition(HandleOf(position2));

    /// <summary>Copies the text that lies next to a static position.</summary>
    /// <param name="position">The static position.</param>
    /// <param name="direction">The direction.</param>
    /// <param name="textBuffer">The buffer.</param>
    /// <param name="startIndex">The index in the buffer to start at.</param>
    /// <param name="count">The largest number of characters to copy.</param>
    /// <returns>The number of characters copied.</returns>
    int GetTextInRun(StaticTextPointer position, LogicalDirection direction, char[] textBuffer, int startIndex, int count) =>
        HandleOf(position).GetTextInRun(direction, textBuffer, startIndex, count);

    /// <summary>Gets the element or embedded object that lies next to a static position.</summary>
    /// <param name="position">The static position.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The object.</returns>
    object? GetAdjacentElement(StaticTextPointer position, LogicalDirection direction) => HandleOf(position).GetAdjacentElement(direction);

    /// <summary>Gets the object that holds the container at a static position.</summary>
    /// <param name="position">The static position.</param>
    /// <returns>The object; null, because the containers of fixed documents have no elements that are objects of their own.</returns>
    DependencyObject? GetParent(StaticTextPointer position) => null;

    /// <summary>Creates a static position some symbols from another one.</summary>
    /// <param name="position">The static position.</param>
    /// <param name="offset">The distance in symbols.</param>
    /// <returns>The static position at the distance.</returns>
    StaticTextPointer CreatePointer(StaticTextPointer position, int offset) => HandleOf(position).CreatePointer(offset).CreateStaticPointer();

    /// <summary>Creates the static position at the next symbol.</summary>
    /// <param name="position">The static position.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The static position; the same place when nothing follows.</returns>
    StaticTextPointer GetNextContextPosition(StaticTextPointer position, LogicalDirection direction)
    {
        var pointer = HandleOf(position).CreatePointer();
        _ = pointer.MoveToNextContextPosition(direction);
        return pointer.CreateStaticPointer();
    }

    /// <summary>Compares two static positions.</summary>
    /// <param name="position1">The first position.</param>
    /// <param name="position2">The second position.</param>
    /// <returns>A negative number, zero or a positive number as the first position is before, at or after the second.</returns>
    int CompareTo(StaticTextPointer position1, StaticTextPointer position2) => HandleOf(position1).CompareTo(HandleOf(position2));

    /// <summary>Compares a static position with a position.</summary>
    /// <param name="position1">The static position.</param>
    /// <param name="position2">The position.</param>
    /// <returns>A negative number, zero or a positive number as the static position is before, at or after the position.</returns>
    int CompareTo(StaticTextPointer position1, ITextPointer position2) => HandleOf(position1).CompareTo(position2);

    /// <summary>Reads the value of a formatting property at a static position.</summary>
    /// <param name="position">The static position.</param>
    /// <param name="formattingProperty">The property.</param>
    /// <returns>The value.</returns>
    object GetValue(StaticTextPointer position, DependencyProperty formattingProperty) => HandleOf(position).GetValue(formattingProperty);

    /// <summary>Gets the position that a static position of a fixed container holds.</summary>
    /// <param name="position">The static position.</param>
    /// <returns>The frozen position.</returns>
    private static ITextPointer HandleOf(StaticTextPointer position) => (ITextPointer)position.Handle0!;
}
