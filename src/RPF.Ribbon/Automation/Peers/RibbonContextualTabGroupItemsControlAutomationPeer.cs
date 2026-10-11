// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonContextualTabGroupItemsControlAutomationPeer.cs.
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Exposes a <see cref="RibbonContextualTabGroupItemsControl"/> to UI Automation.</summary>
public class RibbonContextualTabGroupItemsControlAutomationPeer : ItemsControlAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="RibbonContextualTabGroupItemsControlAutomationPeer"/> class.</summary>
    /// <param name="owner">The contextual tab group items control.</param>
    public RibbonContextualTabGroupItemsControlAutomationPeer(RibbonContextualTabGroupItemsControl owner)
        : base(owner)
    {
    }

    /// <summary>Gets the pattern of the control: it does not scroll.</summary>
    /// <param name="patternInterface">The pattern.</param>
    /// <returns>Null for the scroll pattern; else what the base class gives.</returns>
    public override object GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.Scroll ? null : base.GetPattern(patternInterface);

    /// <summary>Creates the peer of the item of a group.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The peer.</returns>
    protected override ItemAutomationPeer CreateItemAutomationPeer(object item) => new RibbonContextualTabGroupDataAutomationPeer(item, this);
}
