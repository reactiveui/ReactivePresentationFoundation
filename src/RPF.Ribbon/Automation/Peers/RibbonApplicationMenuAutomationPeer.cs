// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonApplicationMenuAutomationPeer.cs.
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>An automation peer for <see cref="RibbonApplicationMenu"/>.</summary>
public class RibbonApplicationMenuAutomationPeer : RibbonMenuButtonAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="RibbonApplicationMenuAutomationPeer"/> class.</summary>
    /// <param name="owner">The menu.</param>
    public RibbonApplicationMenuAutomationPeer(RibbonApplicationMenu owner)
        : base(owner)
    {
    }

    /// <summary>Adds the peers of the content of the footer pane and of the auxiliary pane to the children.</summary>
    /// <returns>The children.</returns>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = base.GetChildrenCore();
        var menu = (RibbonApplicationMenu)Owner;
        if (menu.FooterPaneHost is { } footer)
        {
            children ??= [];
            children.Add(RibbonHelper.CreatePeer(footer));
        }

        if (menu.AuxiliaryPaneHost is { } auxiliary)
        {
            children ??= [];
            children.Add(RibbonHelper.CreatePeer(auxiliary));
        }

        return children;
    }
}
