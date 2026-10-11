// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/ITextPointer.cs.
namespace System.Windows.Documents;

/// <summary>
/// A position in a text container, as <c>ITextPointer</c> of WPF. This is the part of that interface that a read-only fixed text container
/// needs: the members for local value enumeration and for character offsets are not ported.
/// </summary>
internal interface ITextPointer
{
    /// <summary>Gets the container of the position.</summary>
    ITextContainer TextContainer { get; }

    /// <summary>Gets a value indicating whether the layout of the position is valid, so that the text view of the container contains it.</summary>
    bool HasValidLayout { get; }

    /// <summary>Gets a value indicating whether the position is at the edge of a caret unit.</summary>
    bool IsAtCaretUnitBoundary { get; }

    /// <summary>Gets the direction in which the position clings to the symbol next to it.</summary>
    LogicalDirection LogicalDirection { get; }

    /// <summary>Gets the type of the element that holds the position.</summary>
    Type ParentType { get; }

    /// <summary>Gets a value indicating whether the position cannot be moved.</summary>
    bool IsFrozen { get; }

    /// <summary>Gets the offset in symbols from the start of the container.</summary>
    int Offset { get; }

    /// <summary>Gets a value indicating whether the position is an insertion position, where a caret may stop.</summary>
    bool IsAtInsertionPosition => TextPointerBase.IsAtInsertionPosition(this);

    /// <summary>Creates a movable position at the same place.</summary>
    /// <returns>The position.</returns>
    ITextPointer CreatePointer();

    /// <summary>Creates a movable position some symbols away.</summary>
    /// <param name="offset">The distance in symbols.</param>
    /// <returns>The position.</returns>
    ITextPointer CreatePointer(int offset);

    /// <summary>Creates a movable position at the same place with another direction.</summary>
    /// <param name="gravity">The direction.</param>
    /// <returns>The position.</returns>
    ITextPointer CreatePointer(LogicalDirection gravity);

    /// <summary>Creates a movable position some symbols away with another direction.</summary>
    /// <param name="offset">The distance in symbols.</param>
    /// <param name="gravity">The direction.</param>
    /// <returns>The position.</returns>
    ITextPointer CreatePointer(int offset, LogicalDirection gravity);

    /// <summary>Sets the direction in which the position clings to the symbol next to it.</summary>
    /// <param name="direction">The direction.</param>
    void SetLogicalDirection(LogicalDirection direction);

    /// <summary>Compares the position with another one of the same container.</summary>
    /// <param name="position">The other position.</param>
    /// <returns>A negative number, zero or a positive number as this position is before, at or after the other.</returns>
    int CompareTo(ITextPointer position);

    /// <summary>Compares the position with a static position of the same container.</summary>
    /// <param name="position">The static position.</param>
    /// <returns>A negative number, zero or a positive number as this position is before, at or after the static position.</returns>
    int CompareTo(StaticTextPointer position)
    {
        position.AssertGeneration();
        return CompareTo((ITextPointer)position.Handle0!);
    }

    /// <summary>Creates a static position at the same place; it holds a frozen copy of this position.</summary>
    /// <returns>The static position.</returns>
    StaticTextPointer CreateStaticPointer() => new(TextContainer, GetFrozenPointer(LogicalDirection));

    /// <summary>Tells whether two positions are in the same element.</summary>
    /// <param name="position">The other position.</param>
    /// <returns>True when the elements are the same.</returns>
    bool HasEqualScope(ITextPointer position);

    /// <summary>Gets what lies next to the position.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>The kind of symbol.</returns>
    TextPointerContext GetPointerContext(LogicalDirection direction);

    /// <summary>Gets the distance in symbols to another position.</summary>
    /// <param name="position">The other position.</param>
    /// <returns>The distance, which is negative when the other position is before this one.</returns>
    int GetOffsetToPosition(ITextPointer position);

    /// <summary>Gets the number of characters of the text run next to the position.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>The length, or zero when no text is next to the position.</returns>
    int GetTextRunLength(LogicalDirection direction);

    /// <summary>Gets the text run next to the position.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>The text, or an empty string when no text is next to the position.</returns>
    string GetTextInRun(LogicalDirection direction);

    /// <summary>Copies the text run next to the position.</summary>
    /// <param name="direction">The direction.</param>
    /// <param name="textBuffer">The buffer.</param>
    /// <param name="startIndex">The index in the buffer to start at.</param>
    /// <param name="count">The largest number of characters to copy.</param>
    /// <returns>The number of characters copied.</returns>
    int GetTextInRun(LogicalDirection direction, char[] textBuffer, int startIndex, int count);

    /// <summary>Gets the object of the element or embedded object next to the position.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>The object; null when the symbol next to the position has none.</returns>
    object? GetAdjacentElement(LogicalDirection direction);

    /// <summary>Gets the type of the element whose start or end is next to the position.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>The type; null when no element edge is next to the position.</returns>
    Type? GetElementType(LogicalDirection direction);

    /// <summary>Gets the value of a property of the element that holds the position.</summary>
    /// <param name="formattingProperty">The property.</param>
    /// <returns>The value.</returns>
    object GetValue(DependencyProperty formattingProperty);

    /// <summary>Gets the local value of a property of the element that holds the position.</summary>
    /// <param name="formattingProperty">The property.</param>
    /// <returns>The value.</returns>
    object ReadLocalValue(DependencyProperty formattingProperty);

    /// <summary>Moves the position to another position.</summary>
    /// <param name="position">The other position.</param>
    void MoveToPosition(ITextPointer position);

    /// <summary>Moves the position by symbols.</summary>
    /// <param name="offset">The distance in symbols.</param>
    /// <returns>The distance that the position moved.</returns>
    int MoveByOffset(int offset);

    /// <summary>Moves the position over the next symbol or text run.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>True when the position moved.</returns>
    bool MoveToNextContextPosition(LogicalDirection direction);

    /// <summary>Gets the position behind the next symbol or text run.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>A frozen position; null when there is none.</returns>
    ITextPointer? GetNextContextPosition(LogicalDirection direction);

    /// <summary>
    /// Moves the position to the closest insertion position. The direction decides where two insertion positions are separated by formatting tags only
    /// and where the position is between the end of a block and the start of the next one.
    /// </summary>
    /// <param name="direction">The direction that is preferred.</param>
    /// <returns>True when the position moved.</returns>
    bool MoveToInsertionPosition(LogicalDirection direction) => TextPointerBase.MoveToInsertionPosition(this, direction);

    /// <summary>Gets the closest insertion position, as <see cref="MoveToInsertionPosition"/> finds it.</summary>
    /// <param name="direction">The direction that is preferred.</param>
    /// <returns>A frozen position.</returns>
    ITextPointer GetInsertionPosition(LogicalDirection direction)
    {
        var pointer = CreatePointer();
        _ = pointer.MoveToInsertionPosition(direction);
        pointer.Freeze();
        return pointer;
    }

    /// <summary>Gets the closest position that is next to any code point, which is cheaper than <see cref="GetInsertionPosition"/> when only formatting scopes matter.</summary>
    /// <param name="direction">The direction that is preferred.</param>
    /// <returns>A frozen position.</returns>
    ITextPointer GetFormatNormalizedPosition(LogicalDirection direction)
    {
        var pointer = CreatePointer();
        _ = TextPointerBase.MoveToFormatNormalizedPosition(pointer, direction);
        pointer.Freeze();
        return pointer;
    }

    /// <summary>Moves the position over the next caret unit: one or more code points, an embedded object, or the tags between two blocks.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>True when the position moved; false when the content has no insertion position in the direction, in which case the position is unchanged.</returns>
    bool MoveToNextInsertionPosition(LogicalDirection direction) => TextPointerBase.MoveToNextInsertionPosition(this, direction);

    /// <summary>Gets the position behind the next caret unit, as <see cref="MoveToNextInsertionPosition"/> finds it.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>A frozen position; null when the content has no insertion position in the direction.</returns>
    ITextPointer? GetNextInsertionPosition(LogicalDirection direction)
    {
        var pointer = CreatePointer();
        if (!pointer.MoveToNextInsertionPosition(direction))
        {
            return null;
        }

        pointer.Freeze();
        return pointer;
    }

    /// <summary>Moves the position to an edge of the element that holds it.</summary>
    /// <param name="edge">The edge.</param>
    void MoveToElementEdge(ElementEdge edge);

    /// <summary>Moves the position to the start or end of its line.</summary>
    /// <param name="count">The number of lines to move; zero for the edge of the line of the position.</param>
    /// <returns>The number of lines that the position moved.</returns>
    int MoveToLineBoundary(int count);

    /// <summary>Gets the rectangle of the character next to the position.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>The rectangle.</returns>
    Rect GetCharacterRect(LogicalDirection direction);

    /// <summary>Makes the position immutable.</summary>
    void Freeze();

    /// <summary>Gets a frozen position at the same place.</summary>
    /// <param name="logicalDirection">The direction of the frozen position.</param>
    /// <returns>The frozen position.</returns>
    ITextPointer GetFrozenPointer(LogicalDirection logicalDirection);

    /// <summary>Inserts text; always refused by a read-only container.</summary>
    /// <param name="textData">The text.</param>
    void InsertTextInRun(string textData);

    /// <summary>Deletes content; always refused by a read-only container.</summary>
    /// <param name="limit">The end of the content.</param>
    void DeleteContentToPosition(ITextPointer limit);

    /// <summary>Makes the layout of the position valid.</summary>
    /// <returns>True when the layout is valid afterwards.</returns>
    bool ValidateLayout();
}
