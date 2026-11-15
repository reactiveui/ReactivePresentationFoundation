// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonApplicationMenu.cs.
using System.Windows.Input;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Moves the focus between the items pane, the auxiliary pane and the footer pane with the arrow keys.</content>
public partial class RibbonApplicationMenu
{
    /// <summary>Moves the focus into the auxiliary pane.</summary>
    /// <param name="direction">The direction: first or last element of the pane.</param>
    /// <returns>True when the focus moved.</returns>
    internal bool AuxiliaryPaneMoveFocus(FocusNavigationDirection direction) => MoveFocusInto(AuxiliaryPaneHost, direction);

    /// <summary>Moves the focus into the footer pane.</summary>
    /// <param name="direction">The direction: first or last element of the pane.</param>
    /// <returns>True when the focus moved.</returns>
    internal bool FooterPaneMoveFocus(FocusNavigationDirection direction) => MoveFocusInto(FooterPaneHost, direction);

    /// <summary>Moves the focus into the items pane.</summary>
    /// <param name="direction">The direction: first or last element of the pane.</param>
    /// <returns>True when the focus moved.</returns>
    internal bool ItemsPaneMoveFocus(FocusNavigationDirection direction) => SubMenuScrollViewer?.MoveFocus(new(direction)) == true;

    /// <summary>Moves the focus between the panes when the arrow keys are pressed at the edge of a pane.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (e.Handled)
        {
            return;
        }

        e.Handled = e.Key switch
        {
            Key.Down => HandleDownKey(e.OriginalSource as DependencyObject),
            Key.Up => HandleUpKey(e.OriginalSource as DependencyObject),
            Key.Left or Key.Right => HandleHorizontalKey(e.Key, e.OriginalSource as DependencyObject),
            _ => false,
        };
        base.OnPreviewKeyDown(e);
    }

    /// <summary>Moves the focus into a pane.</summary>
    /// <param name="host">The presenter of the content of the pane.</param>
    /// <param name="direction">The direction: first or last element of the pane.</param>
    /// <returns>True when the focus moved.</returns>
    private static bool MoveFocusInto(UIElement host, FocusNavigationDirection direction) =>
        host is { IsVisible: true, IsEnabled: true } && host.MoveFocus(new(direction));

    /// <summary>Determines whether the focus is on an element in a pane and cannot move any further in a direction.</summary>
    /// <param name="host">The presenter of the content of the pane.</param>
    /// <param name="element">The element that has the focus.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>True when the focus is on the last element of the pane in the direction.</returns>
    private static bool IsFocusAtPaneEnd(UIElement host, DependencyObject element, FocusNavigationDirection direction)
    {
        if (host is not { IsKeyboardFocusWithin: true } || !TreeHelper.IsVisualAncestorOf(host, element))
        {
            return false;
        }

        var nextFocus = RibbonHelper.PredictFocus(element, direction);
        return nextFocus is null || ReferenceEquals(nextFocus, element);
    }

    /// <summary>Moves the focus from the last element of the footer pane into the items pane, and then into the auxiliary pane.</summary>
    /// <param name="element">The element that has the focus.</param>
    /// <returns>True when the focus moved.</returns>
    private bool HandleDownKey(DependencyObject element) =>
        element is not null
        && IsFocusAtPaneEnd(FooterPaneHost, element, FocusNavigationDirection.Down)
        && (ItemsPaneMoveFocus(FocusNavigationDirection.First) || AuxiliaryPaneMoveFocus(FocusNavigationDirection.First));

    /// <summary>
    /// Moves the focus into the last element of the footer pane and then of the auxiliary pane when the popup has no focus, and from the first element of
    /// the auxiliary pane to the last element of the items pane and then of the footer pane.
    /// </summary>
    /// <param name="element">The element that has the focus.</param>
    /// <returns>True when the focus moved.</returns>
    private bool HandleUpKey(DependencyObject element)
    {
        return RibbonHelper.TryGetChild(Popup) is { IsKeyboardFocusWithin: false }
            ? FooterPaneMoveFocus(FocusNavigationDirection.Last) || AuxiliaryPaneMoveFocus(FocusNavigationDirection.Last)
            : element is not null
                && IsFocusAtPaneEnd(AuxiliaryPaneHost, element, FocusNavigationDirection.Up)
                && (ItemsPaneMoveFocus(FocusNavigationDirection.Last) || FooterPaneMoveFocus(FocusNavigationDirection.Last));
    }

    /// <summary>Moves the focus out of the auxiliary pane to the left, or out of the items pane to the right when the flow direction is from the right to the left.</summary>
    /// <param name="key">The left or right key.</param>
    /// <param name="element">The element that has the focus.</param>
    /// <returns>True when the focus moved.</returns>
    private bool HandleHorizontalKey(Key key, DependencyObject element)
    {
        if (element is null)
        {
            return false;
        }

        return (key == Key.Left) == (FlowDirection == FlowDirection.LeftToRight) ? LeaveAuxiliaryPane(element) : key == Key.Left && LeaveItemsPane(element);
    }

    /// <summary>Moves the focus from the left most element of the auxiliary pane to the nearest element to the left of the pane.</summary>
    /// <param name="element">The element that has the focus.</param>
    /// <returns>True when the focus moved.</returns>
    private bool LeaveAuxiliaryPane(DependencyObject element)
    {
        var host = AuxiliaryPaneHost;
        if (host is not { IsKeyboardFocusWithin: true } || !TreeHelper.IsVisualAncestorOf(host, element))
        {
            return false;
        }

        var nextFocus = RibbonHelper.PredictFocus(element, FocusNavigationDirection.Left);
        return nextFocus is not null && !TreeHelper.IsVisualAncestorOf(host, nextFocus) && RibbonHelper.Focus(nextFocus);
    }

    /// <summary>Moves the focus from an item of the items pane that has no submenu to the nearest element to its right.</summary>
    /// <param name="element">The element that has the focus.</param>
    /// <returns>True when the focus moved.</returns>
    private bool LeaveItemsPane(DependencyObject element)
    {
        var scrollViewer = SubMenuScrollViewer;
        if (scrollViewer is not { IsKeyboardFocusWithin: true } || !TreeHelper.IsVisualAncestorOf(scrollViewer, element))
        {
            return false;
        }

        var menuItem = element as RibbonMenuItem ?? TreeHelper.FindVisualAncestor<RibbonMenuItem>(element);
        return menuItem is { CanOpenSubMenu: false } && menuItem.PredictFocus(FocusNavigationDirection.Right) is { } nextFocus && RibbonHelper.Focus(nextFocus);
    }
}
