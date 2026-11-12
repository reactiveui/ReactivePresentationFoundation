// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Represents the ribbon tab header items control automation peer.</summary>
public class RibbonTabHeaderItemsControlAutomationPeer : ItemsControlAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="RibbonTabHeaderItemsControlAutomationPeer"/> class.</summary>
    /// <param name="owner">The owner.</param>
    public RibbonTabHeaderItemsControlAutomationPeer(RibbonTabHeaderItemsControl owner)
        : base(owner)
    {
    }

    /// <summary>Performs the create item automation peer operation.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The item automation peer.</returns>
    protected override ItemAutomationPeer CreateItemAutomationPeer(object item) =>
        throw new NotSupportedException("RibbonTabHeaderItemsControlAutomationPeer.CreateItemAutomationPeer is not implemented by RPF yet.");
}
