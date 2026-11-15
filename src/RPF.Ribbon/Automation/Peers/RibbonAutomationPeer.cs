// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonAutomationPeer.cs.
using System.Runtime.CompilerServices;
using System.Windows.Automation.Provider;
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Exposes a <see cref="Ribbon"/> to UI Automation. It supports the selection, expand collapse and scroll patterns.</summary>
public class RibbonAutomationPeer : SelectorAutomationPeer, IExpandCollapseProvider, ISelectionProvider
{
    /// <summary>Initializes a new instance of the <see cref="RibbonAutomationPeer"/> class.</summary>
    /// <param name="owner">The ribbon.</param>
    public RibbonAutomationPeer(Ribbon owner)
        : base(owner)
    {
    }

    /// <summary>Gets the state of the ribbon: collapsed while it is minimized.</summary>
    public ExpandCollapseState ExpandCollapseState => OwningRibbon.IsMinimized ? ExpandCollapseState.Collapsed : ExpandCollapseState.Expanded;

    /// <summary>Gets a value indicating whether the ribbon requires a selection: it always has one tab selected.</summary>
    bool ISelectionProvider.IsSelectionRequired => true;

    /// <summary>Gets a value indicating whether the ribbon allows more than one tab to be selected: it does not.</summary>
    bool ISelectionProvider.CanSelectMultiple => false;

    /// <summary>Gets the ribbon.</summary>
    private Ribbon OwningRibbon => (Ribbon)Owner;

    /// <summary>Gets the pattern: expanding and collapsing, and the scrolling of the tab headers; none while the ribbon is collapsed.</summary>
    /// <param name="patternInterface">The pattern.</param>
    /// <returns>The object that implements the pattern, or null.</returns>
    public override object GetPattern(PatternInterface patternInterface)
    {
        if (OwningRibbon.IsCollapsed)
        {
            return null;
        }

        if (patternInterface == PatternInterface.ExpandCollapse)
        {
            return this;
        }

        // The peer of the tab header items control implements the scroll pattern, which scrolls through the tab headers.
        var tabHeaders = OwningRibbon.RibbonTabHeaderItemsControl;
        var tabHeadersPeer = patternInterface == PatternInterface.Scroll && tabHeaders is not null ? CreatePeerForElement(tabHeaders) : null;
        return tabHeadersPeer is null ? base.GetPattern(patternInterface) : tabHeadersPeer.GetPattern(patternInterface);
    }

    /// <summary>Collapses the ribbon: it is minimized.</summary>
    public void Collapse() => OwningRibbon.IsMinimized = true;

    /// <summary>Expands the ribbon: it is no longer minimized.</summary>
    public void Expand() => OwningRibbon.IsMinimized = false;

    /// <summary>Raises the property changed event of the expand collapse state when the ribbon was minimized or restored.</summary>
    /// <param name="oldValue">Whether the ribbon was expanded.</param>
    /// <param name="newValue">Whether the ribbon is expanded.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void RaiseExpandCollapseAutomationEvent(bool oldValue, bool newValue) =>
        RaisePropertyChangedEvent(
            ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
            oldValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed,
            newValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);

    /// <summary>Gets the class name of the ribbon.</summary>
    /// <returns>The name of the type of the ribbon.</returns>
    protected override string GetClassNameCore() => Owner.GetType().Name;

    /// <summary>Gets the control type: a tab.</summary>
    /// <returns>The control type.</returns>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Tab;

    /// <summary>
    /// Gets the children: the quick access toolbar, the title, the contextual tab groups, the application menu, the tabs and the help pane. The tab headers
    /// are children of their tabs. A collapsed ribbon has none.
    /// </summary>
    /// <returns>The children; null while the ribbon is collapsed.</returns>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        // If the ribbon is collapsed, nothing shows in the UI Automation tree.
        if (OwningRibbon.IsCollapsed)
        {
            return [];
        }

        // The quick access toolbar, the title and the headers of the contextual tab groups, then the application menu.
        var children = new List<AutomationPeer>();
        AddPeer(children, OwningRibbon.QuickAccessToolBar);
        AddTitlePeer(children);
        AddPeer(children, OwningRibbon.ContextualTabGroupItemsControl);
        AddPeer(children, OwningRibbon.ApplicationMenu);

        // The tab header items control is no child, but its headers are children of their tabs, so their peers are created and refreshed here.
        // A new peer is used each time so that the children are updated: a peer that exists already keeps the children it has.
        if (OwningRibbon.RibbonTabHeaderItemsControl is { } headerItemsControl)
        {
            _ = new RibbonTabHeaderItemsControlAutomationPeer(headerItemsControl).GetChildren();
        }

        // The tabs, whose children are updated so that the peers of the headers connect to their tab.
        var ribbonTabs = base.GetChildrenCore() ?? [];
        children.AddRange(ribbonTabs);
        foreach (var tab in ribbonTabs)
        {
            _ = tab.GetChildren();
        }

        // The help pane appears next to the tab headers.
        AddHelpPanePeer(children);
        return children;
    }

    /// <summary>Does nothing: the ribbon cannot be focused, but the patterns call to focus it, and the base peer fails when it cannot.</summary>
    protected override void SetFocusCore()
    {
    }

    /// <summary>Tells whether the ribbon is off screen: it is while it is collapsed.</summary>
    /// <returns>Whether the ribbon is off screen.</returns>
    protected override bool IsOffscreenCore() => OwningRibbon.IsCollapsed || base.IsOffscreenCore();

    /// <summary>Creates the peer of the item of a tab.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The peer.</returns>
    protected override ItemAutomationPeer CreateItemAutomationPeer(object item) => new RibbonTabDataAutomationPeer(item, this);

    /// <summary>Adds the peer of an element to the children, when it has one.</summary>
    /// <param name="children">The children.</param>
    /// <param name="element">The element.</param>
    private static void AddPeer(List<AutomationPeer> children, UIElement element)
    {
        if (element is null || CreatePeerForElement(element) is not { } peer)
        {
            return;
        }

        children.Add(peer);
    }

    /// <summary>Adds the peer of the title, which is the peer of the title host, or a title peer when the host has none.</summary>
    /// <param name="children">The children.</param>
    private void AddTitlePeer(List<AutomationPeer> children)
    {
        if (OwningRibbon.TitleHost is not { } titleHost)
        {
            return;
        }

        var peer = CreatePeerForElement(titleHost);
        peer ??= titleHost is FrameworkElement titleFrameworkElement ? new RibbonTitleAutomationPeer(titleFrameworkElement) : new UIElementAutomationPeer(titleHost);

        children.Add(peer);
    }

    /// <summary>Adds the peer of the help pane host.</summary>
    /// <param name="children">The children.</param>
    private void AddHelpPanePeer(List<AutomationPeer> children)
    {
        if (OwningRibbon.HelpPaneHost is not { } helpPaneHost)
        {
            return;
        }

        var peer = CreatePeerForElement(helpPaneHost);
        peer ??= helpPaneHost is FrameworkElement helpPaneFrameworkElement ? new FrameworkElementAutomationPeer(helpPaneFrameworkElement) : new UIElementAutomationPeer(helpPaneHost);

        children.Add(peer);
    }
}
