// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Ribbon.cs.
namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>
/// The members of the ribbon that the contextual tab groups and the title panel call. The ribbon is not ported yet, so these are the smallest faithful
/// versions of the members of WPF; the parts of the ribbon that WPF creates in its template are set from the outside here.
/// </content>
public partial class Ribbon
{
    /// <summary>Gets or sets the element that hosts the quick access toolbar above the ribbon. WPF finds it in the template of the ribbon, which is not ported yet.</summary>
    internal UIElement QatTopHost { get; set; }

    /// <summary>Gets or sets the element that hosts the title. WPF finds it in the template of the ribbon, which is not ported yet.</summary>
    internal UIElement TitleHost { get; set; }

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
        firstVisibleTab.IsSelected = true;
    }
}
