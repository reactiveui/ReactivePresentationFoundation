// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/StaticTextPointer.cs.
namespace System.Windows.Documents;

/// <summary>
/// A position of a text container that stays valid while the container does not change: the container, its generation when the position was made, and two
/// handles that only the container reads. The containers of fixed documents keep a frozen position in the first handle. A static position is a value;
/// it does not move.
/// </summary>
internal readonly struct StaticTextPointer : IEquatable<StaticTextPointer>
{
    /// <summary>The generation of the container when the position was made.</summary>
    private readonly uint _generation;

    /// <summary>Initializes a new instance of the <see cref="StaticTextPointer"/> struct.</summary>
    /// <param name="textContainer">The container; null for the null position.</param>
    /// <param name="handle0">The first handle.</param>
    internal StaticTextPointer(ITextContainer? textContainer, object? handle0)
        : this(textContainer, handle0, 0)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="StaticTextPointer"/> struct.</summary>
    /// <param name="textContainer">The container; null for the null position.</param>
    /// <param name="handle0">The first handle.</param>
    /// <param name="handle1">The second handle.</param>
    internal StaticTextPointer(ITextContainer? textContainer, object? handle0, int handle1)
    {
        TextContainer = textContainer;
        _generation = textContainer?.Generation ?? 0;
        Handle0 = handle0;
        Handle1 = handle1;
    }

    /// <summary>Gets the null position, which belongs to no container.</summary>
    internal static StaticTextPointer Null => default;

    /// <summary>Gets the container of the position; null for the null position.</summary>
    internal ITextContainer? TextContainer { get; }

    /// <summary>Gets the object that holds the container at the position.</summary>
    internal DependencyObject? Parent => Checked.GetParent(this);

    /// <summary>Gets a value indicating whether this is the null position.</summary>
    internal bool IsNull => TextContainer is null;

    /// <summary>Gets the first handle, which the container made.</summary>
    internal object? Handle0 { get; }

    /// <summary>Gets the second handle, which the container made.</summary>
    internal int Handle1 { get; }

    /// <summary>Gets the container after it is checked that it has not changed since the position was made.</summary>
    private ITextContainer Checked
    {
        get
        {
            var container = TextContainer ?? throw new InvalidOperationException("The null StaticTextPointer belongs to no text container.");
            AssertGeneration();
            return container;
        }
    }

    /// <summary>Tells whether two static positions are the same: they hold the same handles of the same container and generation.</summary>
    /// <param name="left">The first position.</param>
    /// <param name="right">The second position.</param>
    /// <returns>True when they are.</returns>
    public static bool operator ==(in StaticTextPointer left, in StaticTextPointer right) => left.Equals(right);

    /// <summary>Tells whether two static positions differ.</summary>
    /// <param name="left">The first position.</param>
    /// <param name="right">The second position.</param>
    /// <returns>True when they do.</returns>
    public static bool operator !=(in StaticTextPointer left, in StaticTextPointer right) => !left.Equals(right);

    /// <inheritdoc/>
    public bool Equals(StaticTextPointer other) =>
        ReferenceEquals(TextContainer, other.TextContainer) && _generation == other._generation && ReferenceEquals(Handle0, other.Handle0) && Handle1 == other.Handle1;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is StaticTextPointer other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(TextContainer, _generation, Handle0, Handle1);

    /// <summary>Gets the earlier of two positions.</summary>
    /// <param name="position1">The first position.</param>
    /// <param name="position2">The second position.</param>
    /// <returns>The first position when the positions are equal.</returns>
    internal static StaticTextPointer Min(in StaticTextPointer position1, in StaticTextPointer position2)
    {
        position2.AssertGeneration();
        return position1.CompareTo(position2) <= 0 ? position1 : position2;
    }

    /// <summary>Gets the later of two positions.</summary>
    /// <param name="position1">The first position.</param>
    /// <param name="position2">The second position.</param>
    /// <returns>The first position when the positions are equal.</returns>
    internal static StaticTextPointer Max(in StaticTextPointer position1, in StaticTextPointer position2)
    {
        position2.AssertGeneration();
        return position1.CompareTo(position2) >= 0 ? position1 : position2;
    }

    /// <summary>Makes a position that can move from this one.</summary>
    /// <param name="direction">The direction in which the new position clings.</param>
    /// <returns>The position.</returns>
    internal ITextPointer CreateDynamicTextPointer(LogicalDirection direction) => Checked.CreateDynamicTextPointer(this, direction);

    /// <summary>Gets what lies next to the position.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>The kind of symbol.</returns>
    internal TextPointerContext GetPointerContext(LogicalDirection direction) => Checked.GetPointerContext(this, direction);

    /// <summary>Gets the number of symbols to another position.</summary>
    /// <param name="position">The other position.</param>
    /// <returns>The distance, which is negative when the other position is before this one.</returns>
    internal int GetOffsetToPosition(in StaticTextPointer position) => Checked.GetOffsetToPosition(this, position);

    /// <summary>Copies the text that lies next to the position.</summary>
    /// <param name="direction">The direction.</param>
    /// <param name="textBuffer">The buffer.</param>
    /// <param name="startIndex">The index in the buffer to start at.</param>
    /// <param name="count">The largest number of characters to copy.</param>
    /// <returns>The number of characters copied.</returns>
    internal int GetTextInRun(LogicalDirection direction, char[] textBuffer, int startIndex, int count) => Checked.GetTextInRun(this, direction, textBuffer, startIndex, count);

    /// <summary>Gets the element or embedded object that lies next to the position.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>The object.</returns>
    internal object? GetAdjacentElement(LogicalDirection direction) => Checked.GetAdjacentElement(this, direction);

    /// <summary>Makes a position some symbols from this one.</summary>
    /// <param name="offset">The distance in symbols.</param>
    /// <returns>The position.</returns>
    internal StaticTextPointer CreatePointer(int offset) => Checked.CreatePointer(this, offset);

    /// <summary>Makes the position at the next symbol.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>The position; the same place when nothing follows.</returns>
    internal StaticTextPointer GetNextContextPosition(LogicalDirection direction) => Checked.GetNextContextPosition(this, direction);

    /// <summary>Compares the position with another static position.</summary>
    /// <param name="position">The other position.</param>
    /// <returns>A negative number, zero or a positive number as this position is before, at or after the other.</returns>
    internal int CompareTo(in StaticTextPointer position) => Checked.CompareTo(this, position);

    /// <summary>Compares the position with a text pointer.</summary>
    /// <param name="position">The text pointer.</param>
    /// <returns>A negative number, zero or a positive number as this position is before, at or after the pointer.</returns>
    internal int CompareTo(ITextPointer position) => Checked.CompareTo(this, position);

    /// <summary>Reads the value of a formatting property at the position.</summary>
    /// <param name="formattingProperty">The property.</param>
    /// <returns>The value.</returns>
    internal object GetValue(DependencyProperty formattingProperty) => Checked.GetValue(this, formattingProperty);

    /// <summary>Checks that the container has not changed since the position was made.</summary>
    internal void AssertGeneration()
    {
        if (TextContainer is { } container && _generation != container.Generation)
        {
            throw new InvalidOperationException("StaticTextPointer not synchronized to tree generation!");
        }
    }
}
