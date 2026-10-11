// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Collections.ObjectModel;
using System.Windows.Automation.Provider;
using System.Windows.Data;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes <see cref="GroupItem"/> types to UI Automation.</summary>
/// <remarks>
/// The peer exposes the ExpandCollapse pattern of the expander that the template of the group item contains. The position and size in the set
/// are resolved from the owning items control's groups.
/// </remarks>
public class GroupItemAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="GroupItemAutomationPeer"/> class.</summary>
    /// <param name="owner">The <see cref="GroupItem"/> to associate with this peer.</param>
    public GroupItemAutomationPeer(GroupItem owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.ExpandCollapse && ExpanderPeer() is { } expanderPeer ? expanderPeer : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(GroupItem);

    /// <inheritdoc/>
    protected override int GetPositionInSetCore()
    {
        var position = base.GetPositionInSetCore();
        return position != 0 || FindSiblings() is not { } siblings ? position : siblings.IndexOf(((GroupItem)Owner).Content) + 1;
    }

    /// <inheritdoc/>
    protected override int GetSizeOfSetCore()
    {
        var size = base.GetSizeOfSetCore();
        return size != 0 ? size : FindSiblings()?.Count ?? 0;
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = new List<AutomationPeer>();
        var host = ((GroupItem)Owner).ItemsHost;
        for (var index = 0; index < host.Children.Count; index++)
        {
            if (UIElementAutomationPeer.CreatePeerForElement(host.Children[index]) is { } peer)
            {
                children.Add(peer);
            }
        }

        return children;
    }

    /// <inheritdoc/>
    protected override void SetFocusCore()
    {
        if (Owner.Focusable)
        {
            base.SetFocusCore();
            return;
        }

        var children = GetChildren();
        for (var index = 0; index < children.Count; index++)
        {
            if (!children[index].IsKeyboardFocusable())
            {
                continue;
            }

            children[index].SetFocus();
            return;
        }
    }

    /// <inheritdoc/>
    protected override bool IsKeyboardFocusableCore() => base.IsKeyboardFocusableCore() || Owner.IsKeyboardFocusWithin;

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore() => base.HasKeyboardFocusCore() || Owner.IsKeyboardFocusWithin;

    /// <summary>Searches a group level, and the levels below it, for the level that lists a group.</summary>
    /// <param name="level">The level to search.</param>
    /// <param name="group">The group to find.</param>
    /// <returns>The level that lists the group, or null when it is not found.</returns>
    private static ReadOnlyObservableCollection<object>? FindLevel(ReadOnlyObservableCollection<object> level, CollectionViewGroup group)
    {
        if (level.Contains(group))
        {
            return level;
        }

        for (var index = 0; index < level.Count; index++)
        {
            if (level[index] is CollectionViewGroup { IsBottomLevel: false } child && FindLevel(child.Items, group) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Gets the peer of the expander of the template, which provides the ExpandCollapse pattern in the name of this peer.</summary>
    /// <returns>The expander peer, or null when the template has no expander or its peer does not expand and collapse.</returns>
    private IExpandCollapseProvider? ExpanderPeer()
    {
        if (((GroupItem)Owner).Expander is not { } expander || UIElementAutomationPeer.CreatePeerForElement(expander) is not { } peer || peer is not IExpandCollapseProvider provider)
        {
            return null;
        }

        peer.EventsSource = this;
        return provider;
    }

    /// <summary>Finds the groups that are siblings of the represented group.</summary>
    /// <returns>The groups of the level containing the represented group, or null when it is not found.</returns>
    private ReadOnlyObservableCollection<object>? FindSiblings()
    {
        var groupItem = (GroupItem)Owner;
        return groupItem.Content is CollectionViewGroup group && groupItem.Owner?.Items.Groups is { } groups ? FindLevel(groups, group) : null;
    }
}
