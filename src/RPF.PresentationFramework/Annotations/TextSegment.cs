// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextSegment.cs.
using System.Windows.Documents;

namespace MS.Internal.Annotations;

/// <summary>A range of text between two positions of one container, whose positions are not tied to the owner of the range.</summary>
internal readonly struct TextSegment : IEquatable<TextSegment>
{
    /// <summary>Initializes a new instance of the <see cref="TextSegment"/> struct.</summary>
    /// <param name="startPosition">The start of the segment.</param>
    /// <param name="endPosition">The end of the segment.</param>
    internal TextSegment(TextPointer startPosition, TextPointer endPosition)
    {
        ArgumentNullException.ThrowIfNull(startPosition);
        ArgumentNullException.ThrowIfNull(endPosition);
        if (startPosition.CompareTo(endPosition) == 0)
        {
            Start = Freeze(startPosition, startPosition.LogicalDirection);
            End = Start;
            return;
        }

        if (startPosition.CompareTo(endPosition) > 0)
        {
            throw new ArgumentException("The start of a segment must not follow its end.", nameof(startPosition));
        }

        Start = Freeze(startPosition, LogicalDirection.Backward);
        End = Freeze(endPosition, LogicalDirection.Forward);
    }

    /// <summary>Gets the start of the segment.</summary>
    internal TextPointer Start { get; }

    /// <summary>Gets the end of the segment.</summary>
    internal TextPointer End { get; }

    /// <summary>Gets a value indicating whether the segment has no positions.</summary>
    internal bool IsNull => Start is null || End is null;

    /// <summary>Determines whether another segment has the same positions.</summary>
    /// <param name="other">The other segment.</param>
    /// <returns>True when both ends are the same positions.</returns>
    public bool Equals(TextSegment other) => ReferenceEquals(Start, other.Start) && ReferenceEquals(End, other.End);

    /// <summary>Determines whether an object is a segment with the same positions.</summary>
    /// <param name="obj">The object.</param>
    /// <returns>True when it is the same segment.</returns>
    public override bool Equals(object? obj) => obj is TextSegment other && Equals(other);

    /// <summary>Gets a hash code of the positions.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode() => HashCode.Combine(Start, End);

    /// <summary>Creates a position at the place of another with a gravity, which does not follow the other one.</summary>
    /// <param name="position">The position to copy.</param>
    /// <param name="direction">The gravity of the copy.</param>
    /// <returns>The new position.</returns>
    internal static TextPointer Freeze(TextPointer position, LogicalDirection direction) =>
        TextPointer.CreateSymbol(position.Container, position.SymbolOffset, direction);

    /// <summary>Determines whether a position lies in the segment, ends included.</summary>
    /// <param name="position">The position.</param>
    /// <returns>True when the position is in the segment.</returns>
    internal bool Contains(TextPointer position) => !IsNull && Start.CompareTo(position) <= 0 && position.CompareTo(End) <= 0;
}
