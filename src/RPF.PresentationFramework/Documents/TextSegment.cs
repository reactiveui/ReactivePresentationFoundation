// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextSegment.cs.
namespace System.Windows.Documents;

/// <summary>A range of a text container between two frozen positions.</summary>
internal readonly struct TextSegment : IEquatable<TextSegment>
{
    /// <summary>Initializes a new instance of the <see cref="TextSegment"/> struct whose ends cling outward.</summary>
    /// <param name="startPosition">The start.</param>
    /// <param name="endPosition">The end.</param>
    internal TextSegment(ITextPointer startPosition, ITextPointer endPosition)
        : this(startPosition, endPosition, false)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TextSegment"/> struct.</summary>
    /// <param name="startPosition">The start.</param>
    /// <param name="endPosition">The end.</param>
    /// <param name="preserveLogicalDirection">Whether the ends keep the direction of the given positions; otherwise the start clings backward and the end forward.</param>
    internal TextSegment(ITextPointer startPosition, ITextPointer endPosition, bool preserveLogicalDirection)
    {
        ArgumentNullException.ThrowIfNull(startPosition);
        ArgumentNullException.ThrowIfNull(endPosition);
        if (startPosition.TextContainer != endPosition.TextContainer)
        {
            throw new ArgumentException("The positions are not in the same text container.", nameof(endPosition));
        }

        var comparison = startPosition.CompareTo(endPosition);
        if (comparison > 0)
        {
            throw new ArgumentException("The start position is after the end position.", nameof(startPosition));
        }

        if (comparison == 0)
        {
            Start = startPosition.GetFrozenPointer(startPosition.LogicalDirection);
            End = Start;
            return;
        }

        Start = startPosition.GetFrozenPointer(preserveLogicalDirection ? startPosition.LogicalDirection : LogicalDirection.Backward);
        End = endPosition.GetFrozenPointer(preserveLogicalDirection ? endPosition.LogicalDirection : LogicalDirection.Forward);
    }

    /// <summary>Gets the segment that has no positions.</summary>
    internal static TextSegment Null => default;

    /// <summary>Gets the start of the segment.</summary>
    internal ITextPointer? Start { get; }

    /// <summary>Gets the end of the segment.</summary>
    internal ITextPointer? End { get; }

    /// <summary>Gets a value indicating whether the segment has no positions.</summary>
    internal bool IsNull => Start is null || End is null;

    /// <summary>Tells whether two segments are the same: they have the same start and end positions.</summary>
    /// <param name="left">The first segment.</param>
    /// <param name="right">The second segment.</param>
    /// <returns>True when they are.</returns>
    public static bool operator ==(TextSegment left, TextSegment right) => left.Equals(right);

    /// <summary>Tells whether two segments differ.</summary>
    /// <param name="left">The first segment.</param>
    /// <param name="right">The second segment.</param>
    /// <returns>True when they do.</returns>
    public static bool operator !=(TextSegment left, TextSegment right) => !left.Equals(right);

    /// <inheritdoc/>
    public bool Equals(TextSegment other) => ReferenceEquals(Start, other.Start) && ReferenceEquals(End, other.End);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is TextSegment other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Start, End);

    /// <summary>Tells whether a position lies in the segment.</summary>
    /// <param name="position">The position.</param>
    /// <returns>True when it does.</returns>
    internal bool Contains(ITextPointer position) => !IsNull && Start!.CompareTo(position) <= 0 && position.CompareTo(End!) <= 0;
}
