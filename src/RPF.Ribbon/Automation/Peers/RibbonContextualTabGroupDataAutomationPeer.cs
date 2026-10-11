// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonContextualTabGroupDataAutomationPeer.cs.
using System.Windows.Automation.Provider;
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Exposes the item of a <see cref="RibbonContextualTabGroup"/> to UI Automation, as something that can be invoked to select the first tab of the group.</summary>
public class RibbonContextualTabGroupDataAutomationPeer : ItemAutomationPeer, IInvokeProvider
{
    /// <summary>Initializes a new instance of the <see cref="RibbonContextualTabGroupDataAutomationPeer"/> class.</summary>
    /// <param name="item">The item.</param>
    /// <param name="owner">The peer of the contextual tab group items control.</param>
    public RibbonContextualTabGroupDataAutomationPeer(object item, RibbonContextualTabGroupItemsControlAutomationPeer owner)
        : base(item, owner)
    {
    }

    /// <summary>Gets the pattern of the item: the item can be invoked.</summary>
    /// <param name="patternInterface">The pattern.</param>
    /// <returns>This peer for the invoke pattern; else null.</returns>
    public override object GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.Invoke ? this : null;

    /// <summary>Selects the first tab of the group.</summary>
    void IInvokeProvider.Invoke()
    {
        if (GetWrapper() is not RibbonContextualTabGroup { Ribbon: { } ribbon } group)
        {
            return;
        }

        ribbon.NotifyMouseClickedOnContextualTabGroup(group);
    }

    /// <summary>Gets the control type of the item: a header.</summary>
    /// <returns>The header control type.</returns>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Header;

    /// <summary>Says the item is no content element: a header is not.</summary>
    /// <returns>False.</returns>
    protected override bool IsContentElementCore() => false;

    /// <summary>Gets the class name of the group.</summary>
    /// <returns>The class name of the peer of the group; an empty string while there is none.</returns>
    protected override string GetClassNameCore() => GetWrapperPeer()?.GetClassName() ?? string.Empty;
}
