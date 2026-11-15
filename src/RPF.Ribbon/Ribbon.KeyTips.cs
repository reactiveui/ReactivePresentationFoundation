// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Ribbon.cs.
namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>The key tips of the ribbon: key tip mode gives the focus to the header of the selected tab and takes it back.</content>
public partial class Ribbon
{
    /// <summary>Gives the focus to the header of the selected tab when key tip mode was entered in the presentation source of the ribbon.</summary>
    /// <param name="sender">The presentation source key tip mode belongs to.</param>
    /// <param name="e">The event data.</param>
    /// <returns>Whether the ribbon took care of the focus.</returns>
    private bool OnKeyTipEnterFocus(object sender, EventArgs e) =>
        // Focus the selected tab header if the ribbon belongs to the concerned presentation source.
        IsInPresentationSource(sender) && FocusSelectedTabHeader();

    /// <summary>Gives the focus and the capture back when key tip mode is left in the presentation source of the ribbon.</summary>
    /// <param name="sender">The presentation source key tip mode belongs to.</param>
    /// <param name="e">The event data.</param>
    /// <returns>False: other listeners restore their focus as well.</returns>
    private bool OnKeyTipExitRestoreFocus(object sender, EventArgs e)
    {
        // Restore the focus if the ribbon belongs to the concerned presentation source.
        if (!IsInPresentationSource(sender))
        {
            return false;
        }

        RestoreFocusAndCapture(true);
        return false;
    }

    /// <summary>Determines whether the ribbon is shown in a presentation source.</summary>
    /// <param name="sender">The presentation source.</param>
    /// <returns>Whether the ribbon is shown in it.</returns>
    private bool IsInPresentationSource(object sender) => sender is PresentationSource targetSource && targetSource == RibbonHelper.GetPresentationSourceFromVisual(this);
}
