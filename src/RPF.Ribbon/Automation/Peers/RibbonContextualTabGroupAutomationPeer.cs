// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonContextualTabGroupAutomationPeer.cs.
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Exposes a <see cref="RibbonContextualTabGroup"/> to UI Automation.</summary>
public class RibbonContextualTabGroupAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="RibbonContextualTabGroupAutomationPeer"/> class.</summary>
    /// <param name="owner">The contextual tab group.</param>
    public RibbonContextualTabGroupAutomationPeer(RibbonContextualTabGroup owner)
        : base(owner)
    {
    }

    /// <summary>Gets the name of the group: its automation name, else the name of its header, else its header as text.</summary>
    /// <returns>The name.</returns>
    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        if (!string.IsNullOrEmpty(name) || Owner is not RibbonContextualTabGroup { Header: { } header })
        {
            return name;
        }

        if (header is UIElement headerElement)
        {
            name = CreatePeerForElement(headerElement)?.GetName();
        }

        return string.IsNullOrEmpty(name) ? header.ToString() : name;
    }

    /// <summary>Gets the class name of the group.</summary>
    /// <returns>The name of the type of the group.</returns>
    protected override string GetClassNameCore() => Owner.GetType().Name;
}
