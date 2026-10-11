// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Ribbon.cs.
namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>The contextual tab groups of the ribbon: what a click on the header of a group does.</content>
public partial class Ribbon
{
    /// <summary>Opens the ribbon and selects the first visible tab of a contextual tab group whose header was clicked.</summary>
    /// <param name="tabGroupHeader">The group that was clicked.</param>
    internal void NotifyMouseClickedOnContextualTabGroup(RibbonContextualTabGroup tabGroupHeader)
    {
        if (tabGroupHeader.FirstVisibleTab is not { } firstVisibleTab)
        {
            return;
        }

        // A minimized ribbon is opened first.
        IsMinimized = false;

        // Select the first visible tab of the group.
        firstVisibleTab.IsSelected = true;
    }
}
