// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonTabHeaderAutomationPeer.cs.
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Exposes a <see cref="RibbonTabHeader"/> to UI Automation.</summary>
public class RibbonTabHeaderAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="RibbonTabHeaderAutomationPeer"/> class.</summary>
    /// <param name="owner">The tab header.</param>
    public RibbonTabHeaderAutomationPeer(RibbonTabHeader owner)
        : base(owner)
    {
    }

    /// <summary>Gets the class name of the tab header.</summary>
    /// <returns>The name of the type of the tab header.</returns>
    protected override string GetClassNameCore() => Owner.GetType().Name;
}
