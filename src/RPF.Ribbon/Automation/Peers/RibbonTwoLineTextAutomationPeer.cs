// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonTwoLineTextAutomationPeer.cs.
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Exposes a <see cref="RibbonTwoLineText"/> to automation clients as text.</summary>
public class RibbonTwoLineTextAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="RibbonTwoLineTextAutomationPeer"/> class.</summary>
    /// <param name="owner">The label.</param>
    public RibbonTwoLineTextAutomationPeer(RibbonTwoLineText owner)
        : base(owner)
    {
    }

    /// <summary>Gets the name of the class of the label.</summary>
    /// <returns>The name of the type of the label.</returns>
    protected override string GetClassNameCore() => Owner.GetType().Name;

    /// <summary>Gets the control type of the label.</summary>
    /// <returns>The text control type.</returns>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;

    /// <summary>Determines whether the label is a control of its own: a label inside the template of another control is part of that control.</summary>
    /// <returns>Whether the label is a control element.</returns>
    protected override bool IsControlElementCore() =>
        ((RibbonTwoLineText)Owner).TemplatedParent is null or ContentPresenter && base.IsControlElementCore();

    /// <summary>Gets the name of the label: its automation name, else its text.</summary>
    /// <returns>The name.</returns>
    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        return string.IsNullOrEmpty(name) ? ((RibbonTwoLineText)Owner).Text : name;
    }
}
