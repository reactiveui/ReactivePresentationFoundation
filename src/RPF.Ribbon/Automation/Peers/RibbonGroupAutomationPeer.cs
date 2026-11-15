// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonGroupAutomationPeer.cs.
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Exposes a ribbon group to UI Automation: its controls, and its header or, when it is collapsed, the button that opens its drop down.</summary>
public class RibbonGroupAutomationPeer : ItemsControlAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="RibbonGroupAutomationPeer"/> class.</summary>
    /// <param name="owner">The group.</param>
    public RibbonGroupAutomationPeer(RibbonGroup owner)
        : base(owner)
    {
    }

    /// <summary>Gets the peer of the header of the group, which is a presenter or, in a collapsed group, a drop down button.</summary>
    private RibbonGroupHeaderAutomationPeer HeaderPeer
    {
        get
        {
            // The header is replaced when the template of the group is replaced while the group resizes.
            if (field?.Owner.IsDescendantOf(Owner) == true)
            {
                return field;
            }

            // The template of the group may not be applied yet, so its parts may not exist.
            var owningGroup = (RibbonGroup)Owner;
            var header = owningGroup.IsCollapsed ? owningGroup.CollapsedDropDownButton : owningGroup.HeaderContentPresenter;
            if (header is not null)
            {
                field = new(header);
            }

            return field;
        }
    }

    /// <summary>Gets the pattern of the group; the group has no scroll pattern, though an items control has one.</summary>
    /// <param name="patternInterface">The pattern.</param>
    /// <returns>The object that implements the pattern, or null.</returns>
    public override object GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.Scroll ? null : base.GetPattern(patternInterface);

    /// <summary>Raises the property changed event of the expand collapse state when the drop down opens or closes.</summary>
    /// <param name="oldValue">Whether the drop down was open.</param>
    /// <param name="newValue">Whether the drop down is open.</param>
    internal void RaiseExpandCollapseAutomationEvent(bool oldValue, bool newValue) =>
        EventsSource?.RaisePropertyChangedEvent(
            ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
            oldValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed,
            newValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);

    /// <summary>Gets the children of the group: its controls and its header.</summary>
    /// <returns>The children.</returns>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = base.GetChildrenCore();
        var headerPeer = HeaderPeer;
        if (headerPeer is null)
        {
            return children;
        }

        children ??= [];
        children.Add(headerPeer);
        return children;
    }

    /// <summary>Gets the class name of the group.</summary>
    /// <returns>The name of the type of the group.</returns>
    protected override string GetClassNameCore() => Owner.GetType().Name;

    /// <summary>Does not move the focus: a group is not focusable, but UI Automation asks it to take the focus.</summary>
    protected override void SetFocusCore()
    {
    }

    /// <summary>Creates the peer of the item of a control of the group.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The peer.</returns>
    protected override ItemAutomationPeer CreateItemAutomationPeer(object item) => new RibbonControlDataAutomationPeer(item, this);
}
