// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonContextMenuAutomationPeer.cs.
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Exposes a ribbon context menu to UI Automation as a menu, with a ribbon menu item data peer for each of its items.</summary>
public class RibbonContextMenuAutomationPeer : ItemsControlAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="RibbonContextMenuAutomationPeer"/> class.</summary>
    /// <param name="owner">The context menu.</param>
    public RibbonContextMenuAutomationPeer(RibbonContextMenu owner)
        : base(owner)
    {
    }

    /// <summary>Gets the class name of the context menu.</summary>
    /// <returns>The name of the type of the context menu.</returns>
    protected override string GetClassNameCore() => Owner.GetType().Name;

    /// <summary>Creates the peer of an item.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The peer.</returns>
    protected override ItemAutomationPeer CreateItemAutomationPeer(object item) => new RibbonMenuItemDataAutomationPeer(item, this);

    /// <summary>Gets the control type: a menu.</summary>
    /// <returns>The control type.</returns>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Menu;

    /// <summary>Tells that the menu is no content element, as UI Automation requires of a menu.</summary>
    /// <returns>Always false.</returns>
    protected override bool IsContentElementCore() => false;
}
