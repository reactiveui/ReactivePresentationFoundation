// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Ribbon.cs.
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using MS.Internal;
using Microsoft.Windows.Controls;
using RPF.Presentation;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>The minimized ribbon: the popup that shows the groups of the selected tab, its dismissal, its focus and its context menu.</content>
public partial class Ribbon
{
    /// <summary>The space the shadow of the popup takes at the right edge.</summary>
    private const double PopupShadowWidth = 5;

    /// <summary>Gives up the keyboard focus and the mouse capture of the ribbon, unless key tips are shown.</summary>
    /// <param name="force">Whether to give them up while key tips are shown as well.</param>
    internal void RestoreFocusAndCapture(bool force)
    {
        // Restore the focus only if not in key tip mode or if forced to.
        if (!force && KeyTipService.Current.State != KeyTipService.KeyTipState.None)
        {
            return;
        }

        RibbonHelper.RestoreFocusAndCapture(this, this);
    }

    /// <summary>Gives up the keyboard focus and the mouse capture when a context menu closed and the ribbon shows no drop down.</summary>
    internal void RestoreFocusOnContextMenuClose()
    {
        if (IsDropDownOpen)
        {
            return;
        }

        RestoreFocusAndCapture(false);
    }

    /// <summary>Closes the popup of the minimized ribbon when the mouse is pressed outside of the popup and of the tab headers.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseDown(e);
        _retainFocusOnEscape = false;
        var source = e.OriginalSource as DependencyObject;
        if (!IsDropDownOpen || RibbonHelper.IsAncestorOf(RibbonHelper.TryGetChild(_itemsPresenterPopup), source) || RibbonHelper.IsAncestorOf(_tabHeaderItemsControl, source))
        {
            return;
        }

        // Close the drop down if the click happened anywhere outside the popup and the tab header items control.
        IsDropDownOpen = false;
    }

    /// <summary>Gives the focus and the capture back to the ribbon when the mouse was pressed in it and no popup is open.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);

        // Restore the focus and capture if the event is not handled, the drop down is not open, the button changed is not the right mouse button
        // and the original source belongs to the visual tree of the ribbon.
        if (e.Handled || IsDropDownOpen || e.ChangedButton == MouseButton.Right || !TreeHelper.IsVisualAncestorOf(this, e.OriginalSource as DependencyObject))
        {
            return;
        }

        RestoreFocusAndCapture(false);
    }

    /// <summary>Hands a click outside the captured element to the helper that dismisses the popups.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="e">The event data.</param>
    private static void OnClickThroughThunk(object sender, MouseButtonEventArgs e) =>
        RibbonHelper.HandleClickThrough(sender, e, RibbonHelper.TryGetChild(((Ribbon)sender)._itemsPresenterPopup));

    /// <summary>Hands the loss of the mouse capture to the helper that closes the drop down.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="e">The event data.</param>
    private static void OnLostMouseCaptureThunk(object sender, MouseEventArgs e)
    {
        var ribbon = (Ribbon)sender;
        RibbonHelper.HandleLostMouseCapture(
            ribbon,
            e,
            () => ribbon.IsDropDownOpen && !ribbon._inContextMenu,
            value => ribbon.IsDropDownOpen = value,
            ribbon,
            RibbonHelper.TryGetChild(ribbon._itemsPresenterPopup));
    }

    /// <summary>Closes the drop down when the popups are dismissed.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="e">The event data.</param>
    private static void OnDismissPopupThunk(object sender, RibbonDismissPopupEventArgs e)
    {
        var ribbon = (Ribbon)sender;
        RibbonHelper.HandleDismissPopup(e, ribbon.DismissPopupAction, static _ => false, RibbonHelper.TryGetChild(ribbon._itemsPresenterPopup), ribbon._tabHeaderItemsControl);
    }

    /// <summary>Remembers the element a context menu is opened on, and that the drop down must stay open while it is.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="e">The event data.</param>
    private static void OnContextMenuOpeningThunk(object sender, ContextMenuEventArgs e)
    {
        var ribbon = (Ribbon)sender;
        ribbon.ContextMenuOriginalSource = e.OriginalSource as UIElement;
        ribbon._inContextMenu = true;
    }

    /// <summary>Forgets the element a context menu was opened on, and gives the focus and the capture back to the drop down.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="e">The event data.</param>
    private static void OnContextMenuClosingThunk(object sender, ContextMenuEventArgs e)
    {
        var ribbon = (Ribbon)sender;
        ribbon._inContextMenu = false;
        ribbon.ContextMenuOriginalSource = null;
        if (!ribbon.IsDropDownOpen)
        {
            return;
        }

        RibbonHelper.AsyncSetFocusAndCapture(ribbon, () => ribbon.IsDropDownOpen, ribbon, RibbonHelper.TryGetChild(ribbon._itemsPresenterPopup));
    }

    /// <summary>Moves the focus and the capture into the popup, and tells automation when the popup of a tab opened or closed.</summary>
    /// <param name="sender">The ribbon whose popup opened or closed.</param>
    /// <param name="e">The change.</param>
    private static void OnIsDropDownOpenChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var ribbon = (Ribbon)sender;
        if (ribbon.IsMinimized)
        {
            // If the drop down is closed due to an action of a context menu, or if the context menu of a parent was opened by right clicking this
            // instance, then the context menu closed event is never raised. Hence the flag is reset.
            ribbon._inContextMenu = false;
            ribbon.ContextMenuOriginalSource = null;
        }

        RibbonHelper.HandleIsDropDownChanged(ribbon, () => ribbon.IsDropDownOpen, ribbon, RibbonHelper.TryGetChild(ribbon._itemsPresenterPopup));
        if (ribbon.IsDropDownOpen)
        {
            ribbon._retainFocusOnEscape = RibbonHelper.IsKeyboardMostRecentInputDevice();
            ribbon.OnRibbonTabPopupOpening();
        }

        // Raise UI Automation events.
        if (ribbon.SelectedItem is not { } selectedItem || ribbon.ItemContainerGenerator.ContainerFromItem(selectedItem) is not RibbonTab selectedTab)
        {
            return;
        }

        (UIElementAutomationPeer.CreatePeerForElement(selectedTab) as RibbonTabAutomationPeer)?.RaiseTabExpandCollapseAutomationEvent((bool)e.OldValue, (bool)e.NewValue);
    }

    /// <summary>Coerces the value of the drop down: it is open only while the ribbon is minimized, loaded and arranged.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="value">The value that was set.</param>
    /// <returns>The coerced value.</returns>
    private static object OnCoerceIsDropDownOpen(DependencyObject sender, object value)
    {
        var ribbon = (Ribbon)sender;
        if (!ribbon.IsMinimized)
        {
            return false;
        }

        if (!ribbon.IsLoaded || (ribbon._itemsPresenterPopup is not null && !((UIElement)ribbon._itemsPresenterPopup.Parent).IsArrangeValid))
        {
            _ = ribbon.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, (DispatcherOperationCallback)ribbon.RecoerceIsDropDownOpen, ribbon);
            return false;
        }

        return value;
    }

    /// <summary>Coerces the minimized state: a ribbon whose tabs are not generated is not minimized.</summary>
    /// <param name="d">The ribbon.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>The coerced value.</returns>
    private static object CoerceIsMinimized(DependencyObject d, object baseValue)
    {
        var ribbon = (Ribbon)d;
        return (bool)baseValue && ribbon.ItemContainerGenerator.Status != GeneratorStatus.ContainersGenerated ? false : baseValue;
    }

    /// <summary>Closes or opens the popup the minimized state asks for, and tells automation that the ribbon was minimized or restored.</summary>
    /// <param name="sender">The ribbon that is minimized or restored.</param>
    /// <param name="e">The change.</param>
    private static void OnIsMinimizedChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var ribbon = (Ribbon)sender;
        ribbon.UpdateItemsPresenterHost();
        ribbon.CoerceValue(IsDropDownOpenProperty);
        if (ribbon.IsMinimized && !ribbon.IsDropDownOpen)
        {
            // If the drop down is closed due to an action of a context menu, then the context menu closed event is never raised. Hence the flag
            // is reset.
            ribbon._inContextMenu = false;
            ribbon.ContextMenuOriginalSource = null;
        }

        // Raise UI Automation events.
        (UIElementAutomationPeer.FromElement(ribbon) as RibbonAutomationPeer)?.RaiseExpandCollapseAutomationEvent(!(bool)e.OldValue, !(bool)e.NewValue);
    }

    /// <summary>Coerces the drop down again, once the ribbon is loaded and arranged.</summary>
    /// <param name="arg">The ribbon.</param>
    /// <returns>Null.</returns>
    private object RecoerceIsDropDownOpen(object arg)
    {
        CoerceValue(IsDropDownOpenProperty);
        return null;
    }

    /// <summary>Opens or closes the drop down for a dismissal of the popups, and gives the focus back to the ribbon when it was not minimized.</summary>
    /// <param name="value">Whether the drop down is open.</param>
    private void DismissPopupAction(bool value)
    {
        IsDropDownOpen = value;
        if (value || IsMinimized)
        {
            return;
        }

        RestoreFocusAndCapture(false);
    }

    /// <summary>
    /// Shows the groups of the selected tab in the ribbon while it is not minimized, and in the popup while it is. WPF moves them with a trigger of the template
    /// that binds the content of the popup to the border of the groups by name, which RPF does not resolve from inside a popup.
    /// </summary>
    private void UpdateItemsPresenterHost()
    {
        if (GetTemplateChild(GroupsBorderName) is not Border groupsBorder
            || GetTemplateChild(MainItemsPresenterHostName) is not ContentControl mainHost
            || GetTemplateChild(PopupItemsPresenterHostName) is not ContentControl popupHost)
        {
            return;
        }

        var (from, to) = IsMinimized ? (mainHost, popupHost) : (popupHost, mainHost);
        if (ReferenceEquals(to.Content, groupsBorder))
        {
            return;
        }

        from.Content = null;
        to.Content = groupsBorder;
    }

    /// <summary>Sets the width of the popup of the tab when the ribbon is minimized, which is the part of the ribbon that is on the screen.</summary>
    private void OnRibbonTabPopupOpening()
    {
        if (!IsMinimized || _itemsPresenterPopup is null)
        {
            return;
        }

        _itemsPresenterPopup.Width = CalculatePopupWidth();
    }

    /// <summary>Calculates the width of the popup of the minimized ribbon: the width of the part of the element it opens in that is on the screen.</summary>
    /// <returns>The width of the popup.</returns>
    private double CalculatePopupWidth()
    {
        // The width of the intersection of the placement target of the popup with the screen it is on.
        var popupPlacementTarget = (FrameworkElement)_itemsPresenterPopup.Parent;
        var startPoint = RibbonDropDownHelper.PointToDesktop(popupPlacementTarget, default);
        var endPoint = RibbonDropDownHelper.PointToDesktop(popupPlacementTarget, new(popupPlacementTarget.ActualWidth, popupPlacementTarget.ActualHeight));
        var screenRect = (Window.GetWindow(popupPlacementTarget)?.NativeHost as IPopupWindowHost)?.WorkArea ?? SystemParameters.WorkArea;
        var popupRect = new Rect(startPoint, endPoint);
        if (screenRect.IsEmpty)
        {
            return popupPlacementTarget.RenderSize.Width;
        }

        screenRect.Intersect(popupRect);
        if (screenRect.IsEmpty)
        {
            return 0;
        }

        // Account for the shadow of the popup when it is not cut off.
        return screenRect.Width + (DoubleUtil.AreClose(screenRect.Right, popupRect.Right) ? PopupShadowWidth : 0);
    }
}
