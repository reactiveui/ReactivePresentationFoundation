// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Annotations;
using System.Windows.Documents;

namespace MS.Internal.Annotations;

/// <summary>The selection of a flow document viewer, as the annotation commands see it.</summary>
/// <param name="selection">The text selection of the viewer.</param>
internal sealed class FlowAnchorSelection(TextSelection selection) : IAnchorSelection
{
    /// <inheritdoc/>
    public event EventHandler? Changed
    {
        add => selection.Changed += value;
        remove => selection.Changed -= value;
    }

    /// <inheritdoc/>
    public bool IsEmpty => selection.IsEmpty;

    /// <inheritdoc/>
    public object Anchor => new TextRange(selection.Start, selection.End);

    /// <summary>Gets the text selection of the viewer.</summary>
    internal TextSelection Selection => selection;

    /// <inheritdoc/>
    public bool IsOverlapping(IAnchorRange anchor) => anchor is TextAnchor textAnchor && textAnchor.IsOverlapping(GetSegments());

    /// <inheritdoc/>
    public bool IsSelected(IAnchorRange anchor) =>
        anchor is TextAnchor { Start: { } start, End: { } end } &&
        ((selection.Start.CompareTo(start) > 0 && selection.Start.CompareTo(end) < 0) ||
         (selection.End.CompareTo(start) > 0 && selection.End.CompareTo(end) < 0) ||
         (selection.Start.CompareTo(start) <= 0 && selection.End.CompareTo(end) >= 0) ||
         IsCaretAtEdge(start, end));

    /// <inheritdoc/>
    public IAnchorRange? Subtract(IAnchorRange anchor)
    {
        TextAnchor copy = new((TextAnchor)anchor);
        return TextAnchor.TrimToRelativeComplement(copy, GetSegments());
    }

    /// <inheritdoc/>
    public void Collapse() => selection.Select(selection.End, selection.End);

    /// <summary>Gets the selection as a list of segments.</summary>
    /// <returns>A list with one segment.</returns>
    private TextSegment[] GetSegments() => [new(selection.Start, selection.End)];

    /// <summary>Determines whether the caret is at an edge of an anchor and points into it.</summary>
    /// <param name="start">The start of the anchor.</param>
    /// <param name="end">The end of the anchor.</param>
    /// <returns>True when the selection is empty and the caret touches the anchor.</returns>
    private bool IsCaretAtEdge(TextPointer start, TextPointer end) =>
        selection.IsEmpty &&
        ((start.CompareTo(selection.Start) == 0 && selection.Start.LogicalDirection == LogicalDirection.Forward) ||
         (end.CompareTo(selection.End) == 0 && selection.End.LogicalDirection == LogicalDirection.Backward));
}
