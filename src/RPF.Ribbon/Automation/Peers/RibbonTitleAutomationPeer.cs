// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonTitleAutomationPeer.cs.
using System.Windows.Controls;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Exposes the title of the ribbon to UI Automation as a header, named after the content of the element that presents it.</summary>
public class RibbonTitleAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="RibbonTitleAutomationPeer"/> class.</summary>
    /// <param name="owner">The element that presents the title.</param>
    public RibbonTitleAutomationPeer(FrameworkElement owner)
        : base(owner)
    {
    }

    /// <summary>Gets the control type: a header.</summary>
    /// <returns>The control type.</returns>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Header;

    /// <summary>Tells that the title is no content element, as UI Automation requires of a header.</summary>
    /// <returns>Always false.</returns>
    protected override bool IsContentElementCore() => false;

    /// <summary>Gets the class name of the title.</summary>
    /// <returns>The name of the type of the element that presents it.</returns>
    protected override string GetClassNameCore() => Owner.GetType().Name;

    /// <summary>Gets the name of the title: the content of the presenter, as text.</summary>
    /// <returns>The name.</returns>
    protected override string GetNameCore() => Owner is ContentPresenter { Content: { } content } ? content.ToString() : base.GetNameCore();
}
