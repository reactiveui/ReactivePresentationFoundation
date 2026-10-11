// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="MenuItem"/> to automation clients.</summary>
public class MenuItemAutomationPeer : FrameworkElementAutomationPeer, IExpandCollapseProvider, IInvokeProvider, IToggleProvider
{
    /// <summary>The message of the exception thrown when a pattern operation does not apply to the item.</summary>
    private const string OperationCannotBePerformed = "The operation cannot be performed.";

    /// <summary>The prefix of the access key of an item that sits in the menu bar.</summary>
    private const string AltPrefix = "Alt+";

    /// <summary>Initializes a new instance of the <see cref="MenuItemAutomationPeer"/> class.</summary>
    /// <param name="owner">The menu item.</param>
    public MenuItemAutomationPeer(MenuItem owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    ExpandCollapseState IExpandCollapseProvider.ExpandCollapseState => GetExpandCollapseState();

    /// <inheritdoc/>
    ToggleState IToggleProvider.ToggleState => ((MenuItem)Owner).IsChecked ? ToggleState.On : ToggleState.Off;

    /// <inheritdoc/>
    internal override bool NameIsContentText => true;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        var owner = (MenuItem)Owner;
        return patternInterface switch
        {
            PatternInterface.ExpandCollapse => owner.Role is MenuItemRole.TopLevelHeader or MenuItemRole.SubmenuHeader && owner.HasItems ? this : null,
            PatternInterface.Toggle => owner.IsCheckable ? this : null,
            PatternInterface.Invoke => owner.Role is MenuItemRole.TopLevelItem or MenuItemRole.SubmenuItem && !owner.HasItems ? this : null,
            PatternInterface.SynchronizedInput => base.GetPattern(patternInterface),
            _ => null,
        };
    }

    /// <inheritdoc/>
    void IExpandCollapseProvider.Collapse() => SetSubmenuOpen(false);

    /// <inheritdoc/>
    void IExpandCollapseProvider.Expand() => SetSubmenuOpen(true);

    /// <inheritdoc/>
    void IInvokeProvider.Invoke()
    {
        EnsureEnabled();
        ((MenuItem)Owner).PerformAutomationActivate();
    }

    /// <inheritdoc/>
    void IToggleProvider.Toggle()
    {
        EnsureEnabled();
        var owner = (MenuItem)Owner;
        if (!owner.IsCheckable)
        {
            throw new InvalidOperationException(OperationCannotBePerformed);
        }

        owner.SetCurrentValue(MenuItem.IsCheckedProperty, !owner.IsChecked);
    }

    /// <summary>Raises the property change of the expanded state.</summary>
    /// <param name="oldValue">Whether the submenu was open.</param>
    /// <param name="newValue">Whether the submenu is open.</param>
    internal void RaiseExpandCollapseAutomationEvent(bool oldValue, bool newValue)
    {
        // The children of the item depend on whether its submenu is open.
        ResetChildrenCache();
        RaisePropertyChangedEvent(
            ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
            oldValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed,
            newValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);
    }

    /// <summary>Raises the property change of the toggle state.</summary>
    /// <param name="oldValue">Whether the item was checked.</param>
    /// <param name="newValue">Whether the item is checked.</param>
    internal void RaiseToggleStatePropertyChangedEvent(bool oldValue, bool newValue) =>
        RaisePropertyChangedEvent(
            TogglePatternIdentifiers.ToggleStateProperty,
            oldValue ? ToggleState.On : ToggleState.Off,
            newValue ? ToggleState.On : ToggleState.Off);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.MenuItem;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(MenuItem);

    /// <inheritdoc/>
    protected override string GetNameCore() => base.GetNameCore() is { Length: > 0 } name ? name : AutomationText.FromContent(((MenuItem)Owner).Header);

    /// <inheritdoc/>
    protected override string GetAccessKeyCore()
    {
        var accessKey = base.GetAccessKeyCore();
        return accessKey.Length > 0 && ((MenuItem)Owner).Role is MenuItemRole.TopLevelHeader or MenuItemRole.TopLevelItem ? AltPrefix + accessKey : accessKey;
    }

    /// <inheritdoc/>
    protected override int GetSizeOfSetCore()
    {
        var sizeOfSet = base.GetSizeOfSetCore();
        if (sizeOfSet >= 0 || ItemsControl.ItemsControlFromItemContainer(Owner) is not { } parent)
        {
            return sizeOfSet;
        }

        sizeOfSet = ItemAutomationPeer.GetSizeOfSetFromItemsControl(parent, ItemOf(parent));
        var items = parent.Items;
        for (var index = 0; index < items.Count; index++)
        {
            if (items[index] is Separator)
            {
                sizeOfSet--;
            }
        }

        return sizeOfSet;
    }

    /// <inheritdoc/>
    protected override int GetPositionInSetCore()
    {
        var positionInSet = base.GetPositionInSetCore();
        if (positionInSet >= 0 || ItemsControl.ItemsControlFromItemContainer(Owner) is not { } parent)
        {
            return positionInSet;
        }

        var item = ItemOf(parent);
        positionInSet = ItemAutomationPeer.GetPositionInSetFromItemsControl(parent, item);
        var items = parent.Items;
        for (var index = 0; index < items.Count; index++)
        {
            var current = items[index];
            if (ReferenceEquals(current, item) || ReferenceEquals(current, Owner))
            {
                break;
            }

            if (current is Separator)
            {
                positionInSet--;
            }
        }

        return positionInSet;
    }

    /// <summary>Gets the peers of the item containers of an open submenu, which live in a popup and so are not visual children.</summary>
    /// <returns>The children.</returns>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = base.GetChildrenCore();
        var owner = (MenuItem)Owner;
        if (GetExpandCollapseState() != ExpandCollapseState.Expanded || owner.Items.IsEmpty)
        {
            return children;
        }

        var count = owner.Items.Count;
        children = [with(capacity: count)];
        for (var index = 0; index < count; index++)
        {
            if (owner.ItemContainerGenerator.ContainerFromIndex(index) is UIElement container && CreatePeerForElement(container) is { } peer)
            {
                children.Add(peer);
            }
        }

        return children;
    }

    /// <summary>Gets the expand and collapse state of the item.</summary>
    /// <returns>The state; a leaf node for items that have no submenu.</returns>
    private ExpandCollapseState GetExpandCollapseState()
    {
        var owner = (MenuItem)Owner;
        if (owner.Role is MenuItemRole.TopLevelItem or MenuItemRole.SubmenuItem || !owner.HasItems)
        {
            return ExpandCollapseState.LeafNode;
        }

        return owner.IsSubmenuOpen ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;
    }

    /// <summary>Gets the item the owner stands for in the collection of its parent.</summary>
    /// <param name="parent">The parent items control.</param>
    /// <returns>The data item, or the owner when it is its own container.</returns>
    private object ItemOf(ItemsControl parent) => parent.ItemContainerGenerator.ItemFromContainer(Owner) is { } item && !ReferenceEquals(item, DependencyProperty.UnsetValue) ? item : Owner;

    /// <summary>Throws when the item is disabled.</summary>
    /// <exception cref="ElementNotEnabledException">The item is disabled.</exception>
    private void EnsureEnabled()
    {
        if (!IsEnabled())
        {
            throw new ElementNotEnabledException();
        }
    }

    /// <summary>Opens or closes the submenu of a header.</summary>
    /// <param name="open">Whether the submenu should be open.</param>
    /// <exception cref="InvalidOperationException">The item is not a header with items.</exception>
    private void SetSubmenuOpen(bool open)
    {
        EnsureEnabled();
        var owner = (MenuItem)Owner;
        if (owner.Role is not (MenuItemRole.TopLevelHeader or MenuItemRole.SubmenuHeader) || !owner.HasItems)
        {
            throw new InvalidOperationException(OperationCannotBePerformed);
        }

        owner.SetCurrentValue(MenuItem.IsSubmenuOpenProperty, open);
    }
}
