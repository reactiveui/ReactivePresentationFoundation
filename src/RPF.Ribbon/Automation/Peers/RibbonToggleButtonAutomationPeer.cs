// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Represents the ribbon toggle button automation peer.</summary>
public class RibbonToggleButtonAutomationPeer : ToggleButtonAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="RibbonToggleButtonAutomationPeer"/> class.</summary>
    /// <param name="owner">The owner.</param>
    public RibbonToggleButtonAutomationPeer(RibbonToggleButton owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override string GetAccessKeyCore()
    {
        var accessKey = ((RibbonToggleButton)Owner).KeyTip;
        return string.IsNullOrEmpty(accessKey) ? base.GetAccessKeyCore() : accessKey;
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => "RibbonToggleButton";

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        return string.IsNullOrEmpty(name) ? ((RibbonToggleButton)Owner).Label : name;
    }

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        var helpText = base.GetHelpTextCore();
        return string.IsNullOrEmpty(helpText) && ((RibbonToggleButton)Owner).ToolTip is RibbonToolTip toolTip ? toolTip.Description : helpText;
    }
}
