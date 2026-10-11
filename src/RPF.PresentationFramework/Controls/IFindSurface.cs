// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace MS.Internal.Documents;

/// <summary>A viewer of a flow document that the find tool bar can search.</summary>
internal interface IFindSurface
{
    /// <summary>Gets the selection over the document that the search starts from and selects the match in, or null when no document is shown.</summary>
    TextSelection? FindSelection { get; }

    /// <summary>Gets whether a position of the document is in view.</summary>
    /// <param name="position">The position.</param>
    /// <returns>True when the position is in view.</returns>
    bool IsInView(TextPointer position);

    /// <summary>Gets the position at the edge of the view where a search starts when the insertion point is out of view.</summary>
    /// <param name="searchUp">Whether the search goes up.</param>
    /// <returns>The position, or null when the view has no known edge.</returns>
    TextPointer? GetViewAnchor(bool searchUp);

    /// <summary>Brings a match into view.</summary>
    /// <param name="result">The range of the match.</param>
    void ShowFindResult(TextRange result);

    /// <summary>Gives the focus to the viewer, so the selection is shown.</summary>
    void FocusForFind();
}
