// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Represents the ribbon group data automation peer.</summary>
public class RibbonGroupDataAutomationPeer : ItemAutomationPeer, IExpandCollapseProvider, IScrollItemProvider
{
    /// <summary>Initializes a new instance of the <see cref="RibbonGroupDataAutomationPeer"/> class.</summary>
    /// <param name="item">The item.</param>
    /// <param name="itemsControlPeer">The items control peer.</param>
    public RibbonGroupDataAutomationPeer(object item, RibbonTabAutomationPeer itemsControlPeer)
        : base(item, itemsControlPeer)
    {
    }

    /// <summary>Gets the automation control type core.</summary>
    /// <returns>The automation control type.</returns>
    protected override AutomationControlType GetAutomationControlTypeCore() =>
        throw new NotSupportedException("RibbonGroupDataAutomationPeer.GetAutomationControlTypeCore is not implemented by RPF yet.");

    /// <summary>Gets the class name core.</summary>
    /// <returns>The string.</returns>
    protected override string GetClassNameCore() => "RibbonGroup";

    /// <inheritdoc/>
    ExpandCollapseState IExpandCollapseProvider.ExpandCollapseState
    {
        get => throw new NotSupportedException("RibbonGroupDataAutomationPeer.ExpandCollapseState is not implemented by RPF yet.");
    }

    /// <inheritdoc/>
    void IExpandCollapseProvider.Collapse() => throw new NotSupportedException("RibbonGroupDataAutomationPeer.Collapse is not implemented by RPF yet.");

    /// <inheritdoc/>
    void IExpandCollapseProvider.Expand() => throw new NotSupportedException("RibbonGroupDataAutomationPeer.Expand is not implemented by RPF yet.");

    /// <inheritdoc/>
    void IScrollItemProvider.ScrollIntoView() => throw new NotSupportedException("RibbonGroupDataAutomationPeer.ScrollIntoView is not implemented by RPF yet.");
}
