// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonMenuItem.cs.
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using MS.Internal;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Holds the drop down of the item: its placement, its resizing, the dismissal of popups, the key tips and the context menu.</content>
public partial class RibbonMenuItem
{
    /// <summary>The bounds of the screen the drop down is on.</summary>
    private Rect _screenBounds;

    /// <summary>The root of the popup of the drop down.</summary>
    private UIElement _popupRoot;

    /// <summary>The distance from the top edge of the popup to the top edge of the item; NaN while the popup was not placed yet.</summary>
    private double _popupOffsetY;

    /// <summary>Resizes the drop down of the item for a client of automation.</summary>
    /// <param name="newWidth">The new width.</param>
    /// <param name="newHeight">The new height.</param>
    /// <returns>True when the drop down was resized.</returns>
    internal bool ResizePopupInternal(double newWidth, double newHeight)
    {
        if (double.IsNaN(_itemsPresenter.Width) || double.IsNaN(_itemsPresenter.Height))
        {
            RibbonDropDownHelper.OnPopupResizeStarted(_itemsPresenter);
        }

        var horizontalDelta = newWidth - _itemsPresenter.Width;
        var verticalDelta = newHeight - _itemsPresenter.Height;
        return ResizeBy(horizontalDelta, verticalDelta);
    }

    /// <summary>Responds to a request to dismiss the popups: closes the submenu unless the request is cancelled or the mouse is over it.</summary>
    /// <param name="e">The event data.</param>
    internal virtual void OnDismissPopup(RibbonDismissPopupEventArgs e)
    {
        // A split menu item gets the request when its header is clicked, which must not dismiss the popups above when the item stays open on a click.
        RibbonHelper.HandleDismissPopup(e, value => IsSubmenuOpen = value, _ => StaysOpenOnClick && e.DismissMode == RibbonDismissPopupMode.Always, RibbonHelper.TryGetChild(_popup), this);
    }

    /// <summary>Places the key tip of the item at the side bar of the menu.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnActivatingKeyTip(ActivatingKeyTipEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, this))
        {
            return;
        }

        e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipLeftAtTargetCenter;
        e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipTopAtTargetCenter;
        e.KeyTipHorizontalOffset = 0;
        e.KeyTipVerticalOffset = 0;
        e.PlacementTarget = _sideBarBorder;
    }

    /// <summary>Opens the submenu and moves into it, or clicks the item when it has no submenu.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnKeyTipAccessed(KeyTipAccessedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, this))
        {
            return;
        }

        if (!CanOpenSubMenu)
        {
            OnClick();
            e.Handled = true;
            return;
        }

        FocusOrSelect();
        IsSubmenuOpen = true;
        _ = RibbonHelper.NavigateToNextMenuItemOrGallery(this, -1, BringIndexIntoView);
        if (RibbonHelper.TryGetChild(_popup) is { } popupChild)
        {
            KeyTipService.SetIsKeyTipScope(popupChild, true);
            e.TargetKeyTipScope = popupChild;
        }

        e.Handled = true;
    }

    /// <summary>Updates the drop down, the timers and the automation when the submenu opens or closes.</summary>
    /// <param name="sender">The item.</param>
    /// <param name="e">The event data.</param>
    private static void OnIsSubmenuOpenChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var menuItem = (RibbonMenuItem)sender;

        // The closing event of the context menu is not raised when the drop down is closed by an action of the context menu, or when the context menu
        // of a parent was opened on the item, so the flag is reset here.
        menuItem.InContextMenu = false;
        if ((bool)e.OldValue)
        {
            StopTimer(ref menuItem._closeSubmenuTimer);

            // The mouse leave that follows when the mouse is in the subtree is ignored, to keep the highlight.
            menuItem.IgnoreNextMouseLeave |= menuItem.IsMouseOver && menuItem.CanOpenSubMenu;
        }
        else
        {
            StopTimer(ref menuItem._openSubmenuTimer);
            menuItem.PrepareDropDown();
        }

        menuItem.RibbonCurrentSelection = null;
        (UIElementAutomationPeer.FromElement(menuItem) as RibbonMenuItemAutomationPeer)?.RaiseExpandCollapseAutomationEvent((bool)e.OldValue, (bool)e.NewValue);
    }

    /// <summary>Closes the popups around the item when a click happens outside of the captured element.</summary>
    /// <param name="sender">The item.</param>
    /// <param name="e">The event data.</param>
    private static void OnClickThroughThunk(object sender, MouseButtonEventArgs e)
    {
        var menuItem = (RibbonMenuItem)sender;
        RibbonHelper.HandleClickThrough(menuItem, e, RibbonHelper.TryGetChild(menuItem._popup));
    }

    /// <summary>Responds to a request to dismiss the popups.</summary>
    /// <param name="sender">The item.</param>
    /// <param name="e">The event data.</param>
    private static void OnDismissPopupThunk(object sender, RibbonDismissPopupEventArgs e) => ((RibbonMenuItem)sender).OnDismissPopup(e);

    /// <summary>Responds to the activation of the key tip of the item.</summary>
    /// <param name="sender">The item.</param>
    /// <param name="e">The event data.</param>
    private static void OnActivatingKeyTipThunk(object sender, ActivatingKeyTipEventArgs e) => ((RibbonMenuItem)sender).OnActivatingKeyTip(e);

    /// <summary>Responds to the access of the key tip of the item.</summary>
    /// <param name="sender">The item.</param>
    /// <param name="e">The event data.</param>
    private static void OnKeyTipAccessedThunk(object sender, KeyTipAccessedEventArgs e) => ((RibbonMenuItem)sender).OnKeyTipAccessed(e);

    /// <summary>Remembers that the context menu of an item with a submenu opened, so that the submenu is not dismissed by the loss of the focus.</summary>
    /// <param name="sender">The item.</param>
    /// <param name="e">The event data.</param>
    private static void OnContextMenuOpeningThunk(object sender, ContextMenuEventArgs e)
    {
        var menuItem = (RibbonMenuItem)sender;
        menuItem.InContextMenu |= menuItem.CanOpenSubMenu;
    }

    /// <summary>Remembers that the context menu closed.</summary>
    /// <param name="sender">The item.</param>
    /// <param name="e">The event data.</param>
    private static void OnContextMenuClosingThunk(object sender, ContextMenuEventArgs e) => ((RibbonMenuItem)sender).InContextMenu = false;

    /// <summary>
    /// Hides the tooltip. It opens as soon as the mouse is over the item and stays invisible during its initial delay, while the submenu opens
    /// after a delay and covers it, so the tooltip of the item is disabled while the submenu is open, which does not close one that is open.
    /// </summary>
    /// <param name="sender">The popup.</param>
    /// <param name="e">The event data.</param>
    private void OnPopupOpened(object sender, EventArgs e)
    {
        (ToolTip as RibbonToolTip)?.IsOpen = false;
    }

    /// <summary>Starts the resizing: clears the selection and closes the submenus of the items.</summary>
    /// <param name="sender">The thumb.</param>
    /// <param name="e">The event data.</param>
    private void OnPopupResizeStarted(object sender, DragStartedEventArgs e)
    {
        RibbonDropDownHelper.OnPopupResizeStarted(_itemsPresenter);
        if (RibbonCurrentSelection is not null)
        {
            var selectedMenuItem = RibbonCurrentSelection as RibbonMenuItem;
            RibbonCurrentSelection = null;
            selectedMenuItem?.IsSubmenuOpen = false;
        }

        e.Handled = true;
    }

    /// <summary>Resizes the drop down while the thumb is dragged.</summary>
    /// <param name="sender">The thumb.</param>
    /// <param name="e">The event data.</param>
    private void OnPopupResize(object sender, DragDeltaEventArgs e)
    {
        _ = ResizeBy(e.HorizontalChange, e.VerticalChange);
        e.Handled = true;
    }

    /// <summary>Resizes the drop down by deltas.</summary>
    /// <param name="horizontalDelta">The change of the width.</param>
    /// <param name="verticalDelta">The change of the height.</param>
    /// <returns>True when the drop down was resized.</returns>
    private bool ResizeBy(double horizontalDelta, double verticalDelta) =>
        RibbonDropDownHelper.ResizePopup(
            new(
                _itemsPresenter,
                RibbonDropDownHelper.GetMinDropDownSize(InternalItemsHost, _popup, BorderThickness),
                CanUserResizeHorizontally,
                CanUserResizeVertically,
                IsDropDownPositionedLeft,
                false,
                _screenBounds,
                _popupRoot),
            horizontalDelta,
            verticalDelta);

    /// <summary>Gives the drop down its original size and placement before it opens, and finds out later where it opened.</summary>
    private void PrepareDropDown()
    {
        // The drop down shows in its original size and placement.
        if (_itemsPresenter is not null)
        {
            _itemsPresenter.ClearValue(HeightProperty);
            _itemsPresenter.ClearValue(WidthProperty);
        }

        _popupOffsetY = double.NaN;

        // The height of the drop down is its initial height, which the resizing changes later.
        if (_itemsPresenter is not null && HasGallery)
        {
            _itemsPresenter.Height = DropDownHeight;
        }

        // The position is updated later, because the resize thumb would change place and be seen doing it after the popup opens.
        _ = Dispatcher.InvokeAsync(UpdateDropDownPosition, DispatcherPriority.Loaded);
    }

    /// <summary>Finds out whether the drop down opened to the left of the item, and where its top edge is.</summary>
    private void UpdateDropDownPosition()
    {
        if (!IsSubmenuOpen)
        {
            return;
        }

        if (RibbonHelper.TryGetChild(_popup) is { } popupChild)
        {
            var targetTopLeftCorner = RibbonDropDownHelper.PointToDesktop(this, default);
            var popupTopLeftCorner = RibbonDropDownHelper.PointToDesktop(popupChild, default);
            var isDropDownPhysicallyPositionedLeft = DoubleUtil.LessThanOrClose(popupTopLeftCorner.X, targetTopLeftCorner.X);
            IsDropDownPositionedLeft = (isDropDownPhysicallyPositionedLeft && FlowDirection == FlowDirection.LeftToRight)
                || (!isDropDownPhysicallyPositionedLeft && FlowDirection == FlowDirection.RightToLeft);
            _popupOffsetY = targetTopLeftCorner.Y - popupTopLeftCorner.Y;
        }

        // The screen of the drop down and the root of the popup are remembered.
        _screenBounds = RibbonDropDownHelper.GetScreenBounds(_itemsPresenter, _popup);
        _popupRoot ??= _itemsPresenter is null ? null : TreeHelper.FindVisualRoot(_itemsPresenter) as UIElement;
    }

    /// <summary>Places the popup to the logical right of the item, or the logical left when it does not fit, and keeps its top edge while it is resized.</summary>
    /// <param name="popupSize">The size of the popup.</param>
    /// <param name="targetSize">The size of the item.</param>
    /// <param name="offset">The offset of the popup.</param>
    /// <returns>The possible placements, the best first.</returns>
    private CustomPopupPlacement[] PlacePopup(Size popupSize, Size targetSize, Point offset)
    {
        var leftToRight = FlowDirection == FlowDirection.LeftToRight;
        var popupChildMargin = 0.0;
        if (_popup.Child is FrameworkElement popupChild)
        {
            popupChildMargin = leftToRight ? popupChild.Margin.Left : popupChild.Margin.Right;
        }

        var logicalRight = leftToRight ? targetSize.Width : -targetSize.Width - popupSize.Width - popupChildMargin;
        var logicalLeft = leftToRight ? -popupSize.Width - popupChildMargin : -popupChildMargin;
        if (double.IsNaN(_popupOffsetY))
        {
            // The popup opens for the first time, to the logical right of the item or to its logical left.
            return [new(new(logicalRight, offset.Y), PopupPrimaryAxis.Vertical), new(new(logicalLeft, offset.Y), PopupPrimaryAxis.Vertical)];
        }

        // While the popup is resized, or when its contents change in size, its top edge does not move.
        var topEdge = _popupOffsetY + offset.Y;
        return [new(new(IsDropDownPositionedLeft ? logicalLeft : logicalRight, -topEdge), PopupPrimaryAxis.Vertical)];
    }
}
