// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>
/// A range of the text of a fixed document between two <see cref="ITextPointer"/> positions of its text container, with its start before or at its end.
/// The ends are frozen: the start clings backward and the end forward, as the ends of a <see cref="TextRange"/> do. Two ranges are equal when their ends are
/// at the same places (the end of a node and the start of the next are one place) and both do or do not reach the end of the flow.
/// </summary>
internal readonly struct FixedTextRange : IEquatable<FixedTextRange>
{
    /// <summary>Initializes a new instance of the <see cref="FixedTextRange"/> struct; the ends are put in document order.</summary>
    /// <param name="first">One end of the range.</param>
    /// <param name="second">The other end of the range, of the same container.</param>
    internal FixedTextRange(ITextPointer first, ITextPointer second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        var ordered = first.CompareTo(second) <= 0;
        Start = (ordered ? first : second).GetFrozenPointer(LogicalDirection.Backward);
        End = (ordered ? second : first).GetFrozenPointer(LogicalDirection.Forward);
    }

    /// <summary>Gets the start of the range.</summary>
    internal ITextPointer Start { get; }

    /// <summary>Gets the end of the range.</summary>
    internal ITextPointer End { get; }

    /// <summary>
    /// Gets a value indicating whether the range reaches the end of the flow of the document, as WPF's Select All and selection to the end of the document do,
    /// which then holds the leftover hyperlinks that follow the text of each page; a selection that ends at the last character does not.
    /// </summary>
    internal bool IncludesFlowEnd { get; init; }

    /// <summary>Gets a value indicating whether the range holds no characters.</summary>
    internal bool IsEmpty => Start.CompareTo(End) == 0;

    /// <summary>Compares two ranges.</summary>
    /// <param name="left">The first range.</param>
    /// <param name="right">The second range.</param>
    /// <returns>True when the ends are at the same places and the flow end flags are equal.</returns>
    public static bool operator ==(FixedTextRange left, FixedTextRange right) => left.Equals(right);

    /// <summary>Compares two ranges.</summary>
    /// <param name="left">The first range.</param>
    /// <param name="right">The second range.</param>
    /// <returns>True when the ends are not at the same places or the flow end flags differ.</returns>
    public static bool operator !=(FixedTextRange left, FixedTextRange right) => !left.Equals(right);

    /// <inheritdoc/>
    public bool Equals(FixedTextRange other) =>
        IncludesFlowEnd == other.IncludesFlowEnd && Start.CompareTo(other.Start) == 0 && End.CompareTo(other.End) == 0;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is FixedTextRange other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => IncludesFlowEnd.GetHashCode();
}
