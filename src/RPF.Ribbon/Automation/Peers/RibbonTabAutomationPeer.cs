// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonTabAutomationPeer.cs.
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Exposes a <see cref="RibbonTab"/> to UI Automation: its groups, which only the selected tab has, and its header.</summary>
public class RibbonTabAutomationPeer : ItemsControlAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="RibbonTabAutomationPeer"/> class.</summary>
    /// <param name="owner">The tab.</param>
    public RibbonTabAutomationPeer(RibbonTab owner)
        : base(owner)
    {
    }

    /// <summary>Gets the tab.</summary>
    private RibbonTab OwningTab => (RibbonTab)Owner;

    /// <summary>Gets the peer of the header of the tab, which is the data peer of the header; null when the tab has no header.</summary>
    private RibbonTabHeaderDataAutomationPeer HeaderPeer => OwningTab.RibbonTabHeader is { } header ? CreatePeerForElement(header)?.EventsSource as RibbonTabHeaderDataAutomationPeer : null;

    /// <summary>Raises the property changed event of the expand collapse state when the drop down of the minimized ribbon opens or closes.</summary>
    /// <param name="oldValue">Whether the drop down was open.</param>
    /// <param name="newValue">Whether the drop down is open.</param>
    internal void RaiseTabExpandCollapseAutomationEvent(bool oldValue, bool newValue) =>
        EventsSource?.RaisePropertyChangedEvent(
            ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
            oldValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed,
            newValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);

    /// <summary>Gets the visible bounding rectangle of the tab: that of its header while it is not selected, as only the header of such a tab can be seen.</summary>
    /// <returns>The rectangle.</returns>
    internal override Rect GetVisibleBoundingRectCore()
    {
        // If this is not the selected tab, return the visible bounding rectangle of just the header.
        var headerPeer = HeaderPeer;
        return !OwningTab.IsSelected && headerPeer is not null ? headerPeer.GetVisibleBoundingRect() : base.GetVisibleBoundingRectCore();
    }

    /// <summary>Raises the event that tells the tab was selected or is no longer selected.</summary>
    internal void RaiseTabSelectionEvents()
    {
        if (EventsSource is not { } dataPeer)
        {
            return;
        }

        dataPeer.RaiseAutomationEvent(OwningTab.IsSelected ? AutomationEvents.SelectionItemPatternOnElementSelected : AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection);
    }

    /// <summary>Gets the children of the tab: its header, then its groups while the tab is selected.</summary>
    /// <returns>The children.</returns>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        // The groups are children of the selected tab only.
        var children = OwningTab.IsSelected ? base.GetChildrenCore() : null;
        if (HeaderPeer is not { } headerPeer)
        {
            return children;
        }

        children ??= [];
        children.Insert(0, headerPeer);
        return children;
    }

    /// <summary>Gets the class name of the tab.</summary>
    /// <returns>The name of the type of the tab.</returns>
    protected override string GetClassNameCore() => Owner.GetType().Name;

    /// <summary>Gets the bounding rectangle of the tab: that of its header while it is not selected, else that of the tab and its header.</summary>
    /// <returns>The rectangle.</returns>
    protected override Rect GetBoundingRectangleCore()
    {
        // If this is not the selected tab, return the bounding rectangle of just the header.
        var headerPeer = HeaderPeer;
        if (!OwningTab.IsSelected && headerPeer is not null)
        {
            return headerPeer.GetBoundingRectangle();
        }

        var rectangle = base.GetBoundingRectangleCore();
        if (headerPeer is not null)
        {
            rectangle.Union(headerPeer.GetBoundingRectangle());
        }

        return rectangle;
    }

    /// <summary>Creates the peer of the item of a group of the tab.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The peer.</returns>
    protected override ItemAutomationPeer CreateItemAutomationPeer(object item) => new RibbonGroupDataAutomationPeer(item, this);
}
