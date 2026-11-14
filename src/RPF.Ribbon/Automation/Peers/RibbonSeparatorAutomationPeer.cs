// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonSeparatorAutomationPeer.cs.
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Exposes a <see cref="RibbonSeparator"/> to automation clients.</summary>
public class RibbonSeparatorAutomationPeer : SeparatorAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="RibbonSeparatorAutomationPeer"/> class.</summary>
    /// <param name="owner">The separator.</param>
    public RibbonSeparatorAutomationPeer(RibbonSeparator owner)
        : base(owner)
    {
    }

    /// <summary>Gets the name of the class of the separator.</summary>
    /// <returns>The name of the type of the separator.</returns>
    protected override string GetClassNameCore() => Owner.GetType().Name;

    /// <summary>Gets the name of the separator: its automation name, else its label.</summary>
    /// <returns>The name.</returns>
    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        return string.IsNullOrEmpty(name) ? ((RibbonSeparator)Owner).Label : name;
    }
}
