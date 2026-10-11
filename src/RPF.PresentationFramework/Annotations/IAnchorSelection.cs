// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Annotations;

/// <summary>The selection of a viewer, as the annotation commands and the sticky notes see it.</summary>
internal interface IAnchorSelection
{
    /// <summary>Occurs after the selection changed.</summary>
    event EventHandler? Changed;

    /// <summary>Gets a value indicating whether nothing is selected.</summary>
    bool IsEmpty { get; }

    /// <summary>Gets what the locator manager describes: the selected range.</summary>
    object Anchor { get; }

    /// <summary>Determines whether the selection shares text with an anchor.</summary>
    /// <param name="anchor">The anchor.</param>
    /// <returns>True when they overlap.</returns>
    bool IsOverlapping(IAnchorRange anchor);

    /// <summary>Determines whether the selection covers, cuts or touches an anchor, so that a command for the selection applies to it.</summary>
    /// <param name="anchor">The anchor.</param>
    /// <returns>True when the anchor is selected.</returns>
    bool IsSelected(IAnchorRange anchor);

    /// <summary>Gets the text of an anchor that the selection does not cover.</summary>
    /// <param name="anchor">The anchor, which is not changed.</param>
    /// <returns>A new anchor, or null when nothing is left.</returns>
    IAnchorRange? Subtract(IAnchorRange anchor);

    /// <summary>Collapses the selection to its end.</summary>
    void Collapse();
}
