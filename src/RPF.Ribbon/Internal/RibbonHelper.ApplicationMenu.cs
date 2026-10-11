// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonHelper.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Holds the helpers of the application menu and its items.</content>
internal static partial class RibbonHelper
{
    /// <summary>The path from the application menu to a property of its submenu placeholder.</summary>
    private const string PlaceholderPropertyPath = "(0).(1)";

    /// <summary>Gives the container of an item of an application menu or an application menu item its level.</summary>
    /// <param name="parentIsTopLevel">True when the parent of the container is a top level item.</param>
    /// <param name="element">The container.</param>
    internal static void SetApplicationMenuLevel(bool parentIsTopLevel, DependencyObject element)
    {
        var level = parentIsTopLevel ? RibbonApplicationMenuItemLevel.Middle : RibbonApplicationMenuItemLevel.Sub;
        if (element is RibbonApplicationMenuItem menuItem)
        {
            menuItem.Level = level;
            return;
        }

        (element as RibbonApplicationSplitMenuItem)?.Level = level;
    }

    /// <summary>
    /// Keeps the submenu of a top level item open while the timer that closes it runs and the selection has moved to another item with a submenu,
    /// so that the auxiliary pane does not flicker when the selection moves between two top level items.
    /// </summary>
    /// <param name="menuItem">The top level item.</param>
    /// <param name="parentItemsControl">The items control the item is in.</param>
    /// <param name="baseValue">The value to coerce.</param>
    /// <returns>The value.</returns>
    internal static bool CoerceIsSubmenuOpenForTopLevelItem(RibbonMenuItem menuItem, ItemsControl parentItemsControl, bool baseValue)
    {
        return baseValue
            || (menuItem.CloseSubmenuTimer is { IsEnabled: true }
                && parentItemsControl is RibbonApplicationMenu applicationMenu
                && applicationMenu.RibbonCurrentSelection is RibbonMenuItem { CanOpenSubMenu: true } currentMenuItem
                && !ReferenceEquals(currentMenuItem, menuItem));
    }

    /// <summary>Binds the placement, the width and the height of the popup of a top level item to the submenu placeholder of the application menu.</summary>
    /// <param name="menuItem">The top level item.</param>
    /// <param name="parentItemsControl">The application menu.</param>
    internal static void HookPopupForTopLevelMenuItem(RibbonMenuItem menuItem, ItemsControl parentItemsControl)
    {
        if (menuItem.Popup is not { } popup || parentItemsControl is null)
        {
            return;
        }

        // The submenu placeholder is an internal property, which a path by name does not find.
        _ = BindingOperations.SetBinding(popup, Popup.PlacementTargetProperty, CreatePlaceholderBinding(parentItemsControl, null));
        _ = BindingOperations.SetBinding(popup, FrameworkElement.WidthProperty, CreatePlaceholderBinding(parentItemsControl, FrameworkElement.ActualWidthProperty));
        var heightBinding = CreatePlaceholderBinding(parentItemsControl, FrameworkElement.ActualHeightProperty);
        _ = BindingOperations.SetBinding(popup, FrameworkElement.HeightProperty, heightBinding);
        _ = BindingOperations.SetBinding(menuItem, RibbonMenuItem.DropDownHeightProperty, heightBinding);
    }

    /// <summary>Takes the bindings of the popup of a top level item away.</summary>
    /// <param name="menuItem">The top level item.</param>
    internal static void UnhookPopupForTopLevelMenuItem(RibbonMenuItem menuItem)
    {
        if (menuItem.Popup is not { } popup)
        {
            return;
        }

        popup.ClearValue(Popup.PlacementTargetProperty);
        popup.ClearValue(FrameworkElement.WidthProperty);
        popup.ClearValue(FrameworkElement.HeightProperty);
        menuItem.CoerceValue(RibbonMenuItem.DropDownHeightProperty);
    }

    /// <summary>
    /// Moves the focus from the last item of the items pane to the auxiliary pane or the footer pane, and from the first item to the footer pane or
    /// the auxiliary pane, when the up or down key is pressed on an item that is not open.
    /// </summary>
    /// <param name="e">The event data.</param>
    /// <param name="menuItem">The item that has the focus.</param>
    internal static void OnApplicationMenuItemUpDownKeyDown(KeyEventArgs e, RibbonMenuItem menuItem)
    {
        if (e.Handled || menuItem.IsSubmenuOpen || e.Key is not (Key.Up or Key.Down))
        {
            return;
        }

        if (ItemsControl.ItemsControlFromItemContainer(menuItem) is not RibbonApplicationMenu applicationMenu || !IsEndFocusableMenuItem(menuItem, e.Key == Key.Up))
        {
            return;
        }

        // From the last item the focus goes to the first element of the auxiliary pane and then of the footer pane; from the first item it goes to
        // the last element of the footer pane and then of the auxiliary pane.
        e.Handled = e.Key == Key.Down
            ? applicationMenu.AuxiliaryPaneMoveFocus(FocusNavigationDirection.First) || applicationMenu.FooterPaneMoveFocus(FocusNavigationDirection.First)
            : applicationMenu.FooterPaneMoveFocus(FocusNavigationDirection.Last) || applicationMenu.AuxiliaryPaneMoveFocus(FocusNavigationDirection.Last);
    }

    /// <summary>Determines whether an item is the first or the last focusable item of its parent.</summary>
    /// <param name="menuItem">The item.</param>
    /// <param name="isFirst">True to test for the first item, false for the last.</param>
    /// <returns>True when no focusable item is before (or after) the item.</returns>
    private static bool IsEndFocusableMenuItem(RibbonMenuItem menuItem, bool isFirst)
    {
        if (ItemsControl.ItemsControlFromItemContainer(menuItem) is not { } parentItemsControl)
        {
            return true;
        }

        var parentItemCount = parentItemsControl.Items.Count;
        var itemIndex = parentItemsControl.ItemContainerGenerator.IndexFromContainer(menuItem);
        var increment = isFirst ? -1 : 1;
        for (var i = itemIndex + increment; i < parentItemCount && i >= 0; i += increment)
        {
            if (parentItemsControl.ItemContainerGenerator.ContainerFromIndex(i) is UIElement { IsVisible: true, IsEnabled: true, Focusable: true })
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Creates the binding to the submenu placeholder of an application menu, or to a property of it.</summary>
    /// <param name="applicationMenu">The application menu.</param>
    /// <param name="innerProperty">The property of the placeholder; null for the placeholder itself.</param>
    /// <returns>The binding.</returns>
    private static Binding CreatePlaceholderBinding(ItemsControl applicationMenu, DependencyProperty innerProperty) => new()
    {
        Source = applicationMenu,
        Path = innerProperty is null ? new(RibbonApplicationMenu.SubmenuPlaceholderProperty) : new(PlaceholderPropertyPath, RibbonApplicationMenu.SubmenuPlaceholderProperty, innerProperty),
    };
}
