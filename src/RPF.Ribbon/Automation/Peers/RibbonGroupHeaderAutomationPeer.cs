// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonGroupHeaderAutomationPeer.cs.
namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Exposes the header of a ribbon group to UI Automation.</summary>
public class RibbonGroupHeaderAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="RibbonGroupHeaderAutomationPeer"/> class.</summary>
    /// <param name="owner">The element that presents the header.</param>
    public RibbonGroupHeaderAutomationPeer(FrameworkElement owner)
        : base(owner)
    {
    }

    /// <summary>Gets the control type of the header.</summary>
    /// <returns>The header control type.</returns>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Header;

    /// <summary>Tells that the header is not a content element, which a header control type requires.</summary>
    /// <returns>Always false.</returns>
    protected override bool IsContentElementCore() => false;

    /// <summary>Gets the class name of the element that presents the header.</summary>
    /// <returns>The name of its type.</returns>
    protected override string GetClassNameCore() => Owner.GetType().Name;

    /// <summary>Gets the name of the header: the name of the group.</summary>
    /// <returns>The name of the parent peer; an empty string without one.</returns>
    protected override string GetNameCore() => GetParent()?.GetName() ?? string.Empty;
}
