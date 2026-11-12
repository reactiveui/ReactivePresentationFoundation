// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Represents the ribbon contextual tab group automation peer.</summary>
public class RibbonContextualTabGroupAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="RibbonContextualTabGroupAutomationPeer"/> class.</summary>
    /// <param name="owner">The owner.</param>
    public RibbonContextualTabGroupAutomationPeer(RibbonContextualTabGroup owner)
        : base(owner)
    {
    }

    /// <summary>Gets the class name core.</summary>
    /// <returns>The string.</returns>
    protected override string GetClassNameCore() => "RibbonContextualTabGroup";
}
