// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Documents;

/// <summary>A viewer that the find tool bar can search.</summary>
internal interface IFindTarget
{
    /// <summary>Gets a value indicating whether the viewer has a document that can be searched.</summary>
    bool CanFind { get; }

    /// <summary>Gives the focus to the viewer, so the selection is shown.</summary>
    void FocusForFind();

    /// <summary>Searches for the text of the tool bar, selects the match and brings it into view.</summary>
    /// <param name="findToolBar">The find tool bar.</param>
    /// <returns>True when a match was found.</returns>
    bool FindAndShow(FindToolBar findToolBar);
}
