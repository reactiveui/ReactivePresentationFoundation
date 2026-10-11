// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonGroupDataAutomationPeer.cs.
using System.Windows.Automation.Provider;
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Exposes the item of a ribbon tab that is a group to UI Automation; a collapsed group supports the expand collapse pattern, which opens its drop down.</summary>
public class RibbonGroupDataAutomationPeer : ItemAutomationPeer, IScrollItemProvider, IExpandCollapseProvider
{
    /// <summary>Initializes a new instance of the <see cref="RibbonGroupDataAutomationPeer"/> class.</summary>
    /// <param name="item">The item.</param>
    /// <param name="itemsControlPeer">The peer of the tab.</param>
    public RibbonGroupDataAutomationPeer(object item, RibbonTabAutomationPeer itemsControlPeer)
        : base(item, itemsControlPeer)
    {
    }

    /// <summary>Gets the state of the drop down of a collapsed group.</summary>
    ExpandCollapseState IExpandCollapseProvider.ExpandCollapseState
    {
        get => GetWrapper() switch
        {
            RibbonGroup { IsCollapsed: true, IsDropDownOpen: true } => ExpandCollapseState.Expanded,
            RibbonGroup { IsCollapsed: true } => ExpandCollapseState.Collapsed,
            _ => ExpandCollapseState.LeafNode,
        };
    }

    /// <summary>Gets the pattern: scrolling into view always, expanding and collapsing only for a collapsed group; others come from the peer of the group.</summary>
    /// <param name="patternInterface">The pattern.</param>
    /// <returns>The object that implements the pattern, or null.</returns>
    public override object GetPattern(PatternInterface patternInterface)
    {
        var isExpandable = patternInterface == PatternInterface.ExpandCollapse && GetWrapper() is RibbonGroup { IsCollapsed: true };
        return patternInterface == PatternInterface.ScrollItem || isExpandable ? this : GetWrapperPeer()?.GetPattern(patternInterface);
    }

    /// <summary>Scrolls the group into view.</summary>
    void IScrollItemProvider.ScrollIntoView() => (GetWrapper() as RibbonGroup)?.BringIntoView();

    /// <summary>Closes the drop down of a collapsed group.</summary>
    void IExpandCollapseProvider.Collapse()
    {
        if (GetWrapper() is not RibbonGroup { IsCollapsed: true } wrapperGroup)
        {
            return;
        }

        wrapperGroup.IsDropDownOpen = false;
    }

    /// <summary>Opens the drop down of a collapsed group.</summary>
    void IExpandCollapseProvider.Expand()
    {
        if (GetWrapper() is not RibbonGroup { IsCollapsed: true } wrapperGroup)
        {
            return;
        }

        wrapperGroup.IsDropDownOpen = true;
    }

    /// <summary>Gets the control type of the item: a group.</summary>
    /// <returns>The group control type.</returns>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

    /// <summary>Gets the class name of the group.</summary>
    /// <returns>The class name of the peer of the group; an empty string while there is none.</returns>
    protected override string GetClassNameCore() => GetWrapperPeer()?.GetClassName() ?? string.Empty;
}
