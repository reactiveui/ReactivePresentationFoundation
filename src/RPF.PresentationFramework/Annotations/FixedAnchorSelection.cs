// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace MS.Internal.Annotations;

/// <summary>The selection of a fixed document viewer, as the annotation commands see it.</summary>
/// <param name="container">The text container of the fixed document.</param>
internal sealed class FixedAnchorSelection(FixedTextContainer container) : IAnchorSelection
{
    /// <inheritdoc/>
    public event EventHandler? Changed
    {
        add => container.SelectionChanged += value;
        remove => container.SelectionChanged -= value;
    }

    /// <inheritdoc/>
    public bool IsEmpty => container.Selection is null;

    /// <inheritdoc/>
    public object Anchor => container.Selection is { } range ? new FixedTextAnchor(container, range) : new FixedTextAnchor(container);

    /// <inheritdoc/>
    public bool IsOverlapping(IAnchorRange anchor) =>
        container.Selection is { } range && anchor is FixedTextAnchor fixedAnchor && ReferenceEquals(fixedAnchor.Container, container) && fixedAnchor.IsOverlapping([range]);

    /// <inheritdoc/>
    public bool IsSelected(IAnchorRange anchor) => IsOverlapping(anchor);

    /// <inheritdoc/>
    public IAnchorRange? Subtract(IAnchorRange anchor)
    {
        FixedTextAnchor copy = new((FixedTextAnchor)anchor);
        return container.Selection is { } range ? FixedTextAnchor.TrimToRelativeComplement(copy, [range]) : copy;
    }

    /// <inheritdoc/>
    public void Collapse()
    {
        if (container.Selection is not { } range)
        {
            return;
        }

        container.Select(range.End, range.End);
    }
}
