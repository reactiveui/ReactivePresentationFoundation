// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="ToolBar"/> to automation clients.</summary>
public class ToolBarAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="ToolBarAutomationPeer"/> class.</summary>
    /// <param name="owner">The tool bar.</param>
    public ToolBarAutomationPeer(ToolBar owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ToolBar;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(ToolBar);
}
