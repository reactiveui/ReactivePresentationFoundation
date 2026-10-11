// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/NullTextNavigator.cs.
using System.ComponentModel;

namespace System.Windows.Documents;

/// <summary>The only position of a <see cref="NullTextContainer"/>: all positions of it are equal and have nothing next to them.</summary>
/// <param name="container">The container.</param>
/// <param name="gravity">The direction in which the position clings.</param>
internal sealed class NullTextPointer(NullTextContainer container, LogicalDirection gravity) : ITextPointer
{
    /// <summary>The direction in which the position clings.</summary>
    private LogicalDirection _gravity = gravity;

    /// <summary>Whether the position cannot move.</summary>
    private bool _isFrozen;

    /// <inheritdoc/>
    ITextContainer ITextPointer.TextContainer => container;

    /// <inheritdoc/>
    bool ITextPointer.HasValidLayout => false;

    /// <inheritdoc/>
    bool ITextPointer.IsAtCaretUnitBoundary => false;

    /// <inheritdoc/>
    LogicalDirection ITextPointer.LogicalDirection => _gravity;

    /// <inheritdoc/>
    Type ITextPointer.ParentType => typeof(FixedDocument);

    /// <inheritdoc/>
    bool ITextPointer.IsFrozen => _isFrozen;

    /// <inheritdoc/>
    int ITextPointer.Offset => 0;

    /// <inheritdoc/>
    ITextPointer ITextPointer.CreatePointer() => new NullTextPointer(container, _gravity);

    /// <inheritdoc/>
    ITextPointer ITextPointer.CreatePointer(int offset) => ((ITextPointer)this).CreatePointer(offset, _gravity);

    /// <inheritdoc/>
    ITextPointer ITextPointer.CreatePointer(LogicalDirection gravity) => ((ITextPointer)this).CreatePointer(0, gravity);

    /// <inheritdoc/>
    ITextPointer ITextPointer.CreatePointer(int offset, LogicalDirection gravity)
    {
        ValidateDirection(gravity);
        return offset == 0 ? new NullTextPointer(container, gravity) : throw new ArgumentException("Requested distance is outside the content of the associated document.", nameof(offset));
    }

    /// <inheritdoc/>
    void ITextPointer.SetLogicalDirection(LogicalDirection direction)
    {
        ValidateDirection(direction);
        VerifyMovable();
        _gravity = direction;
    }

    /// <inheritdoc/>
    int ITextPointer.CompareTo(ITextPointer position) => 0;

    /// <inheritdoc/>
    bool ITextPointer.HasEqualScope(ITextPointer position) => true;

    /// <inheritdoc/>
    TextPointerContext ITextPointer.GetPointerContext(LogicalDirection direction) => TextPointerContext.None;

    /// <inheritdoc/>
    int ITextPointer.GetOffsetToPosition(ITextPointer position) => 0;

    /// <inheritdoc/>
    int ITextPointer.GetTextRunLength(LogicalDirection direction) => 0;

    /// <inheritdoc/>
    string ITextPointer.GetTextInRun(LogicalDirection direction) => string.Empty;

    /// <inheritdoc/>
    int ITextPointer.GetTextInRun(LogicalDirection direction, char[] textBuffer, int startIndex, int count) => 0;

    /// <inheritdoc/>
    object? ITextPointer.GetAdjacentElement(LogicalDirection direction) => null;

    /// <inheritdoc/>
    Type? ITextPointer.GetElementType(LogicalDirection direction) => null;

    /// <inheritdoc/>
    object ITextPointer.GetValue(DependencyProperty formattingProperty)
    {
        ArgumentNullException.ThrowIfNull(formattingProperty);
        return formattingProperty.DefaultMetadata.DefaultValue;
    }

    /// <inheritdoc/>
    object ITextPointer.ReadLocalValue(DependencyProperty formattingProperty)
    {
        ArgumentNullException.ThrowIfNull(formattingProperty);
        return DependencyProperty.UnsetValue;
    }

    /// <inheritdoc/>
    void ITextPointer.MoveToPosition(ITextPointer position) => VerifyMovable();

    /// <inheritdoc/>
    int ITextPointer.MoveByOffset(int offset)
    {
        VerifyMovable();
        return 0;
    }

    /// <inheritdoc/>
    bool ITextPointer.MoveToNextContextPosition(LogicalDirection direction)
    {
        ValidateDirection(direction);
        VerifyMovable();
        return false;
    }

    /// <inheritdoc/>
    ITextPointer? ITextPointer.GetNextContextPosition(LogicalDirection direction) => null;

    /// <inheritdoc/>
    void ITextPointer.MoveToElementEdge(ElementEdge edge)
    {
        VerifyMovable();
        throw new InvalidOperationException("No element is adjacent to this TextPointer in the specified direction.");
    }

    /// <inheritdoc/>
    int ITextPointer.MoveToLineBoundary(int count) => 0;

    /// <inheritdoc/>
    Rect ITextPointer.GetCharacterRect(LogicalDirection direction) => default;

    /// <inheritdoc/>
    void ITextPointer.Freeze() => _isFrozen = true;

    /// <inheritdoc/>
    ITextPointer ITextPointer.GetFrozenPointer(LogicalDirection logicalDirection)
    {
        if (_isFrozen && _gravity == logicalDirection)
        {
            return this;
        }

        var frozen = ((ITextPointer)this).CreatePointer(logicalDirection);
        frozen.Freeze();
        return frozen;
    }

    /// <inheritdoc/>
    void ITextPointer.InsertTextInRun(string textData)
    {
        ArgumentNullException.ThrowIfNull(textData);
        throw new InvalidOperationException("The document is read-only.");
    }

    /// <inheritdoc/>
    void ITextPointer.DeleteContentToPosition(ITextPointer limit) => throw new InvalidOperationException("The document is read-only.");

    /// <inheritdoc/>
    bool ITextPointer.ValidateLayout() => false;

    /// <summary>Checks that a direction is a defined value.</summary>
    /// <param name="direction">The direction.</param>
    private static void ValidateDirection(LogicalDirection direction)
    {
        if (direction is not (LogicalDirection.Backward or LogicalDirection.Forward))
        {
            throw new InvalidEnumArgumentException(nameof(direction), (int)direction, typeof(LogicalDirection));
        }
    }

    /// <summary>Checks that the position is not frozen.</summary>
    private void VerifyMovable()
    {
        if (_isFrozen)
        {
            throw new InvalidOperationException("Frozen TextPointer cannot be repositioned.");
        }
    }
}
