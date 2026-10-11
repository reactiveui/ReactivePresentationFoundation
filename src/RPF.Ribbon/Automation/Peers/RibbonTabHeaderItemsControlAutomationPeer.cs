// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonTabHeaderItemsControlAutomationPeer.cs.
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Exposes a <see cref="RibbonTabHeaderItemsControl"/> to UI Automation.</summary>
public class RibbonTabHeaderItemsControlAutomationPeer : ItemsControlAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="RibbonTabHeaderItemsControlAutomationPeer"/> class.</summary>
    /// <param name="owner">The tab header items control.</param>
    public RibbonTabHeaderItemsControlAutomationPeer(RibbonTabHeaderItemsControl owner)
        : base(owner)
    {
    }

    /// <summary>Creates the peer of the item of a tab header.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The peer.</returns>
    protected override ItemAutomationPeer CreateItemAutomationPeer(object item) => new RibbonTabHeaderDataAutomationPeer(item, this);
}
