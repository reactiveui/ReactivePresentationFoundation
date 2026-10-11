// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonQuickAccessToolBarAutomationPeer.cs.
using System.Windows.Automation.Provider;
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Exposes a quick access toolbar to UI Automation as a tool bar: its controls and the customize menu button, and the overflow popup as expandable content.</summary>
public class RibbonQuickAccessToolBarAutomationPeer : ItemsControlAutomationPeer, IExpandCollapseProvider
{
    /// <summary>Initializes a new instance of the <see cref="RibbonQuickAccessToolBarAutomationPeer"/> class.</summary>
    /// <param name="owner">The toolbar.</param>
    public RibbonQuickAccessToolBarAutomationPeer(RibbonQuickAccessToolBar owner)
        : base(owner)
    {
    }

    /// <summary>Gets the state of the overflow popup: expanded while it is open, collapsed otherwise.</summary>
    public ExpandCollapseState ExpandCollapseState => OwningToolBar.HasOverflowItems && OwningToolBar.IsOverflowOpen ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

    /// <summary>Gets the toolbar.</summary>
    private RibbonQuickAccessToolBar OwningToolBar => (RibbonQuickAccessToolBar)Owner;

    /// <summary>Gets the pattern of the toolbar: it can expand while controls are in the overflow popup.</summary>
    /// <param name="patternInterface">The pattern.</param>
    /// <returns>The object that implements the pattern, or null.</returns>
    public override object GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.ExpandCollapse && OwningToolBar.HasOverflowItems ? this : base.GetPattern(patternInterface);

    /// <summary>Closes the overflow popup.</summary>
    /// <exception cref="InvalidOperationException">There are no controls in the overflow popup.</exception>
    public void Collapse()
    {
        if (!OwningToolBar.HasOverflowItems)
        {
            throw new InvalidOperationException(RibbonStrings.OperationCannotBePerformed);
        }

        OwningToolBar.IsOverflowOpen = false;
    }

    /// <summary>Opens the overflow popup.</summary>
    /// <exception cref="InvalidOperationException">There are no controls in the overflow popup.</exception>
    public void Expand()
    {
        if (!OwningToolBar.HasOverflowItems)
        {
            throw new InvalidOperationException(RibbonStrings.OperationCannotBePerformed);
        }

        OwningToolBar.IsOverflowOpen = true;
    }

    /// <summary>Raises the property changed event of the expand collapse state when the overflow popup opens or closes.</summary>
    /// <param name="oldValue">Whether the popup was open.</param>
    /// <param name="newValue">Whether the popup is open.</param>
    internal void RaiseExpandCollapseAutomationEvent(bool oldValue, bool newValue) =>
        EventsSource?.RaisePropertyChangedEvent(
            ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
            oldValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed,
            newValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);

    /// <summary>Adds the peer of the customize menu button to the peers of the controls.</summary>
    /// <returns>The children.</returns>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = base.GetChildrenCore();
        var customizeMenuButton = OwningToolBar.CustomizeMenuButton;
        if (customizeMenuButton is null)
        {
            return children;
        }

        var customizePeer = CreatePeerForElement(customizeMenuButton);
        if (customizePeer is null)
        {
            return children;
        }

        children ??= [];
        children.Add(customizePeer);
        return children;
    }

    /// <summary>Creates the peer of an item.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The peer.</returns>
    protected override ItemAutomationPeer CreateItemAutomationPeer(object item) => new RibbonControlDataAutomationPeer(item, this);

    /// <summary>Gets the class name of the toolbar.</summary>
    /// <returns>The name of the type of the toolbar.</returns>
    protected override string GetClassNameCore() => Owner.GetType().Name;

    /// <summary>Gets the control type: a tool bar.</summary>
    /// <returns>The control type.</returns>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ToolBar;
}
