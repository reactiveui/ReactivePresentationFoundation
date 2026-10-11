// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Represents the ribbon tool tip automation peer.</summary>
public class RibbonToolTipAutomationPeer : ToolTipAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="RibbonToolTipAutomationPeer"/> class.</summary>
    /// <param name="owner">The owner.</param>
    public RibbonToolTipAutomationPeer(RibbonToolTip owner)
        : base(owner)
    {
    }

    /// <summary>Gets the class name core.</summary>
    /// <returns>The string.</returns>
    protected override string GetClassNameCore() => "RibbonToolTip";

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        return string.IsNullOrEmpty(name) ? ((RibbonToolTip)Owner).Title : name;
    }
}
