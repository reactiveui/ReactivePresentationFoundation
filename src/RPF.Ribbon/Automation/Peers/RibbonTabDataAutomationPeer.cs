// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonTabDataAutomationPeer.cs.
using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Exposes the item of a <see cref="RibbonTab"/> to UI Automation. It supports the selection item, expand collapse and scroll item patterns.</summary>
public class RibbonTabDataAutomationPeer : SelectorItemAutomationPeer, ISelectionItemProvider, IExpandCollapseProvider, IScrollItemProvider
{
    /// <summary>Initializes a new instance of the <see cref="RibbonTabDataAutomationPeer"/> class.</summary>
    /// <param name="item">The item.</param>
    /// <param name="itemsControlPeer">The peer of the ribbon.</param>
    public RibbonTabDataAutomationPeer(object item, RibbonAutomationPeer itemsControlPeer)
        : base(item, itemsControlPeer)
    {
    }

    /// <summary>Gets whether the drop down of the ribbon is open: always for a ribbon that is not minimized.</summary>
    ExpandCollapseState IExpandCollapseProvider.ExpandCollapseState
    {
        get
        {
            if (GetWrapper() is not RibbonTab { Ribbon.IsMinimized: true } wrapperTab)
            {
                return ExpandCollapseState.Expanded;
            }

            return wrapperTab.IsSelected && wrapperTab.Ribbon.IsDropDownOpen ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;
        }
    }

    /// <summary>Gets the pattern: expanding and collapsing only for a minimized ribbon, scrolling into view always; others come from the peer of the tab.</summary>
    /// <param name="patternInterface">The pattern.</param>
    /// <returns>The object that implements the pattern, or null.</returns>
    public override object GetPattern(PatternInterface patternInterface)
    {
        var isExpandable = patternInterface == PatternInterface.ExpandCollapse && GetWrapper() is RibbonTab { Ribbon.IsMinimized: true };
        var peer = patternInterface == PatternInterface.ScrollItem || isExpandable ? this : base.GetPattern(patternInterface);
        return peer ?? GetWrapperPeer()?.GetPattern(patternInterface);
    }

    /// <summary>Closes the drop down of a minimized ribbon.</summary>
    void IExpandCollapseProvider.Collapse()
    {
        if (GetWrapper() is not RibbonTab { Ribbon.IsMinimized: true } wrapperTab)
        {
            return;
        }

        wrapperTab.Ribbon.IsDropDownOpen = false;
    }

    /// <summary>Selects the tab and opens the drop down of a minimized ribbon.</summary>
    void IExpandCollapseProvider.Expand()
    {
        if (GetWrapper() is not RibbonTab { Ribbon.IsMinimized: true } wrapperTab)
        {
            return;
        }

        wrapperTab.IsSelected = true;
        wrapperTab.Ribbon.IsDropDownOpen = true;
    }

    /// <summary>Does not remove the selected tab from the selection: a ribbon always has a selected tab.</summary>
    /// <exception cref="InvalidOperationException">The tab is selected.</exception>
    void ISelectionItemProvider.RemoveFromSelection()
    {
        if (GetWrapper() is not RibbonTab { IsSelected: true })
        {
            return;
        }

        throw new InvalidOperationException(RibbonStrings.UiaOperationCannotBePerformed);
    }

    /// <summary>Does not add to the selection: only one tab is selected, and it is a no-op for a tab that is selected already.</summary>
    /// <exception cref="ElementNotEnabledException">The tab is not enabled.</exception>
    /// <exception cref="InvalidOperationException">Another tab is selected.</exception>
    void ISelectionItemProvider.AddToSelection()
    {
        if (!IsEnabled())
        {
            throw new ElementNotEnabledException();
        }

        var parentSelector = ItemsControlAutomationPeer.Owner as Selector;
        if (parentSelector is not null && (parentSelector.SelectedItem is null || ReferenceEquals(parentSelector.SelectedItem, Item)))
        {
            return;
        }

        throw new InvalidOperationException(RibbonStrings.UiaOperationCannotBePerformed);
    }

    /// <summary>Scrolls the header of the tab into view.</summary>
    void IScrollItemProvider.ScrollIntoView() => (GetWrapper() as RibbonTab)?.RibbonTabHeader?.BringIntoView();

    /// <summary>Gets the control type of the item: a tab item.</summary>
    /// <returns>The tab item control type.</returns>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.TabItem;

    /// <summary>Gets the class name of the tab.</summary>
    /// <returns>The class name of the peer of the tab; an empty string while there is none.</returns>
    protected override string GetClassNameCore() => (GetWrapperPeer() as RibbonTabAutomationPeer)?.GetClassName() ?? string.Empty;
}
