// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonMenuItemDataAutomationPeer.cs.
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>An automation peer for the data item of a <see cref="RibbonMenuItem"/>.</summary>
public class RibbonMenuItemDataAutomationPeer : ItemAutomationPeer, IExpandCollapseProvider, IInvokeProvider, IToggleProvider, ITransformProvider
{
    /// <summary>Initializes a new instance of the <see cref="RibbonMenuItemDataAutomationPeer"/> class.</summary>
    /// <param name="item">The data item.</param>
    /// <param name="itemsControlPeer">The peer of the control that holds the item.</param>
    public RibbonMenuItemDataAutomationPeer(object item, ItemsControlAutomationPeer itemsControlPeer)
        : base(item, itemsControlPeer)
    {
    }

    /// <inheritdoc/>
    ExpandCollapseState IExpandCollapseProvider.ExpandCollapseState => GetExpandCollapseState();

    /// <inheritdoc/>
    ToggleState IToggleProvider.ToggleState => GetMenuItem().IsChecked ? ToggleState.On : ToggleState.Off;

    /// <inheritdoc/>
    bool ITransformProvider.CanMove => false;

    /// <inheritdoc/>
    bool ITransformProvider.CanResize => GetWrapper() is RibbonMenuItem owner && IsEnabled() && (owner.CanUserResizeVertically || owner.CanUserResizeHorizontally);

    /// <inheritdoc/>
    bool ITransformProvider.CanRotate => false;

    /// <inheritdoc/>
    public override object GetPattern(PatternInterface patternInterface) => GetWrapper() switch
    {
        null => null,
        RibbonMenuItem menuItemOwner => GetMenuItemPattern(menuItemOwner, patternInterface),
        _ => GetWrapperPeer()?.GetPattern(patternInterface),
    };

    /// <inheritdoc/>
    void IExpandCollapseProvider.Expand() => SetSubmenuOpen(true);

    /// <inheritdoc/>
    void IExpandCollapseProvider.Collapse() => SetSubmenuOpen(false);

    /// <inheritdoc/>
    void IInvokeProvider.Invoke()
    {
        VerifyEnabled();
        GetMenuItem().ClickItemInternal();
    }

    /// <inheritdoc/>
    void IToggleProvider.Toggle()
    {
        VerifyEnabled();
        var menuItemOwner = GetMenuItem();
        if (!menuItemOwner.IsCheckable)
        {
            throw new InvalidOperationException();
        }

        menuItemOwner.IsChecked = !menuItemOwner.IsChecked;
    }

    /// <inheritdoc/>
    void ITransformProvider.Move(double x, double y) => throw new InvalidOperationException();

    /// <inheritdoc/>
    void ITransformProvider.Resize(double width, double height)
    {
        VerifyEnabled();
        var menuItemOwner = GetMenuItem();
        if (((ITransformProvider)this).CanResize && width > 0 && height > 0 && menuItemOwner.ResizePopupInternal(width, height))
        {
            return;
        }

        throw new InvalidOperationException();
    }

    /// <inheritdoc/>
    void ITransformProvider.Rotate(double degrees) => throw new InvalidOperationException();

    /// <inheritdoc/>
    protected override string GetClassNameCore() => GetWrapperPeer()?.GetClassName() ?? "RibbonMenuItem";

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => GetWrapperPeer()?.GetAutomationControlType() ?? AutomationControlType.MenuItem;

    /// <summary>Determines whether the role of an item is a header: it has items that open in a submenu.</summary>
    /// <param name="menuItem">The item.</param>
    /// <returns>True for a top level or a submenu header.</returns>
    private static bool HasHeaderRole(RibbonMenuItem menuItem) => menuItem.Role is MenuItemRole.TopLevelHeader or MenuItemRole.SubmenuHeader;

    /// <summary>Determines whether the role of an item is a leaf: it has no submenu to open.</summary>
    /// <param name="menuItem">The item.</param>
    /// <returns>True for a top level or a submenu item.</returns>
    private static bool HasLeafRole(RibbonMenuItem menuItem) => menuItem.Role is MenuItemRole.TopLevelItem or MenuItemRole.SubmenuItem;

    /// <summary>Determines whether the submenu of an item is open and the user may resize it.</summary>
    /// <param name="menuItem">The item.</param>
    /// <returns>True when the user may resize the open submenu.</returns>
    private static bool IsResizable(RibbonMenuItem menuItem) => menuItem.IsSubmenuOpen && (menuItem.CanUserResizeHorizontally || menuItem.CanUserResizeVertically);

    /// <summary>Gets the pattern of a menu item that holds the data item.</summary>
    /// <param name="menuItemOwner">The menu item.</param>
    /// <param name="patternInterface">The pattern.</param>
    /// <returns>The provider of the pattern, or null.</returns>
    private object GetMenuItemPattern(RibbonMenuItem menuItemOwner, PatternInterface patternInterface) => patternInterface switch
    {
        PatternInterface.ExpandCollapse => HasHeaderRole(menuItemOwner) && menuItemOwner.HasItems ? this : null,
        PatternInterface.Toggle => menuItemOwner.IsCheckable ? this : null,
        PatternInterface.Invoke => HasLeafRole(menuItemOwner) && !menuItemOwner.HasItems ? this : null,
        PatternInterface.Transform => IsResizable(menuItemOwner) ? this : null,
        _ => GetWrapperPeer()?.GetPattern(patternInterface),
    };

    /// <summary>Gets the state of the item: a leaf, or expanded or collapsed when it has a submenu.</summary>
    /// <returns>The state.</returns>
    private ExpandCollapseState GetExpandCollapseState()
    {
        var menuItemOwner = GetMenuItem();
        if (HasLeafRole(menuItemOwner) || !menuItemOwner.HasItems)
        {
            return ExpandCollapseState.LeafNode;
        }

        return menuItemOwner.IsSubmenuOpen ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;
    }

    /// <summary>Throws when the item is disabled.</summary>
    private void VerifyEnabled()
    {
        if (IsEnabled())
        {
            return;
        }

        throw new ElementNotEnabledException();
    }

    /// <summary>Gets the menu item that holds the data item.</summary>
    /// <returns>The menu item.</returns>
    private RibbonMenuItem GetMenuItem() => GetWrapper() switch
    {
        null => throw new ElementNotAvailableException(),
        RibbonMenuItem menuItemOwner => menuItemOwner,
        _ => throw new InvalidOperationException(),
    };

    /// <summary>Opens or closes the submenu of the menu item that holds the data item.</summary>
    /// <param name="open">Whether to open the submenu.</param>
    private void SetSubmenuOpen(bool open)
    {
        VerifyEnabled();
        var menuItemOwner = GetMenuItem();
        if (!HasHeaderRole(menuItemOwner) || !menuItemOwner.HasItems)
        {
            throw new InvalidOperationException();
        }

        menuItemOwner.IsSubmenuOpen = open;
    }
}
