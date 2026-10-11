// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Documents;

/// <summary>Lets the find tool bar search the flow document of a viewer.</summary>
/// <param name="surface">The viewer that is searched.</param>
internal sealed class FlowFindTarget(IFindSurface surface) : IFindTarget
{
    /// <inheritdoc/>
    public bool CanFind => surface.FindSelection is not null;

    /// <inheritdoc/>
    public void FocusForFind() => surface.FocusForFind();

    /// <inheritdoc/>
    public bool FindAndShow(FindToolBar findToolBar)
    {
        if (DocumentViewerHelper.Find(findToolBar, surface) is not { IsEmpty: false } result)
        {
            return false;
        }

        surface.ShowFindResult(result);
        return true;
    }
}
