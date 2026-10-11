// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonMenuButton.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using MS.Internal;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Holds the drop down of the button: its opening, its resizing, the dismissal of popups, the key tips and the context menu.</content>
public partial class RibbonMenuButton
{
    /// <summary>Resizes the drop down of the button for a client of automation.</summary>
    /// <param name="newWidth">The new width.</param>
    /// <param name="newHeight">The new height.</param>
    /// <returns>True when the drop down was resized.</returns>
    internal bool ResizePopupInternal(double newWidth, double newHeight)
    {
        if (double.IsNaN(_itemsPresenter.Width) || double.IsNaN(_itemsPresenter.Height))
        {
            RibbonDropDownHelper.OnPopupResizeStarted(_itemsPresenter);
        }

        return ResizeBy(newWidth - _itemsPresenter.Width, newHeight - _itemsPresenter.Height);
    }

    /// <summary>Places the key tip of the button at the image of its toggle button.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnActivatingKeyTip(ActivatingKeyTipEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, this))
        {
            return;
        }

        RibbonHelper.SetKeyTipPlacementForButton(this, e, _partToggleButton?.Image);
    }

    /// <summary>Responds to a request to dismiss the popups: closes the drop down unless the request comes from the toggle button or the mouse is over it.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnDismissPopup(RibbonDismissPopupEventArgs e) =>
        RibbonHelper.HandleDismissPopup(e, value => IsDropDownOpen = value, d => ReferenceEquals(d, _partToggleButton), RibbonHelper.TryGetChild(_popup), this);

    /// <summary>Opens the drop down, and the drop down of the group of the button, and moves into the drop down.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnKeyTipAccessed(KeyTipAccessedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, this))
        {
            return;
        }

        RibbonHelper.OpenParentRibbonGroupDropDownSync(this, TemplateApplied);
        IsDropDownOpen = true;
        _ = RibbonHelper.NavigateToNextMenuItemOrGallery(this, -1, BringIndexIntoView);
        if (RibbonHelper.TryGetChild(_popup) is { } popupChild)
        {
            KeyTipService.SetIsKeyTipScope(popupChild, true);
            e.TargetKeyTipScope = popupChild;
        }

        e.Handled = true;
    }

    /// <summary>Opens the drop down once the button is loaded and visible.</summary>
    /// <param name="d">The button.</param>
    /// <param name="baseValue">The value to coerce.</param>
    /// <returns>False when the button is not loaded or not visible yet, the value otherwise.</returns>
    private static object CoerceIsDropDownOpen(DependencyObject d, object baseValue)
    {
        var menuButton = (RibbonMenuButton)d;
        if (!(bool)baseValue)
        {
            return baseValue;
        }

        if (!menuButton.IsLoaded)
        {
            menuButton.Loaded += menuButton.OpenOnLoad;
            return false;
        }

        if (menuButton.IsVisible)
        {
            return baseValue;
        }

        menuButton.IsVisibleChanged += menuButton.HandleIsVisibleChanged;
        return false;
    }

    /// <summary>Updates the state of the drop down when the property changes.</summary>
    /// <param name="d">The button.</param>
    /// <param name="e">The event data.</param>
    private static void OnIsDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((RibbonMenuButton)d).OnIsDropDownOpenChanged(e);

    /// <summary>Closes the drop down when the capture is lost to something outside it, and takes it back when it is lost inside it.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The event data.</param>
    private static void OnLostMouseCaptureThunk(object sender, MouseEventArgs e)
    {
        var menuButton = (RibbonMenuButton)sender;
        RibbonHelper.HandleLostMouseCapture(menuButton, e, () => menuButton.IsDropDownOpen && !menuButton.InContextMenu, value => menuButton.IsDropDownOpen = value, menuButton, menuButton);
    }

    /// <summary>Responds to a request to dismiss the popups.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The event data.</param>
    private static void OnDismissPopupThunk(object sender, RibbonDismissPopupEventArgs e) => ((RibbonMenuButton)sender).OnDismissPopup(e);

    /// <summary>Closes the drop down when a click happens outside of the captured element.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The event data.</param>
    private static void OnClickThroughThunk(object sender, MouseButtonEventArgs e)
    {
        var menuButton = (RibbonMenuButton)sender;
        RibbonHelper.HandleClickThrough(menuButton, e, RibbonHelper.TryGetChild(menuButton._popup));
    }

    /// <summary>
    /// Tells the menu base that the keyboard focus is within the button when the new focus is not a descendant of the button. A disabled button can get the
    /// focus, which would lead to a war over the focus and a stack overflow, so it does not start one.
    /// </summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The event data.</param>
    private static void OnGotKeyboardFocusThunk(object sender, KeyboardFocusChangedEventArgs e)
    {
        var menuButton = (RibbonMenuButton)sender;
        menuButton.RememberFocusBeforeButton(e.OldFocus);
        if (ReferenceEquals(e.OriginalSource, menuButton) || !menuButton.IsEnabled || TreeHelper.IsVisualAncestorOf(menuButton, e.OriginalSource as DependencyObject))
        {
            return;
        }

        menuButton.BaseOnIsKeyboardFocusWithin();
    }

    /// <summary>Forgets that the focus returns to the toggle button when the drop down closes.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The event data.</param>
    private static void OnMouseDownThunk(object sender, MouseButtonEventArgs e) => ((RibbonMenuButton)sender).OnAnyMouseDown(e);

    /// <summary>Remembers that the context menu of the button opened.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The event data.</param>
    private static void OnContextMenuOpeningThunk(object sender, ContextMenuEventArgs e) => ((RibbonMenuButton)sender).InContextMenu = true;

    /// <summary>Remembers that the context menu closed, and gives the focus and the capture back to the open drop down.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The event data.</param>
    private static void OnContextMenuClosingThunk(object sender, ContextMenuEventArgs e)
    {
        var menuButton = (RibbonMenuButton)sender;
        menuButton.InContextMenu = false;
        if (!menuButton.IsDropDownOpen)
        {
            return;
        }

        RibbonHelper.AsyncSetFocusAndCapture(menuButton, () => menuButton.IsDropDownOpen, menuButton, menuButton);
    }

    /// <summary>Responds to the activation of the key tip of the button.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The event data.</param>
    private static void OnActivatingKeyTipThunk(object sender, ActivatingKeyTipEventArgs e) => ((RibbonMenuButton)sender).OnActivatingKeyTip(e);

    /// <summary>Responds to the access of the key tip of the button.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The event data.</param>
    private static void OnKeyTipAccessedThunk(object sender, KeyTipAccessedEventArgs e) => ((RibbonMenuButton)sender).OnKeyTipAccessed(e);

    /// <summary>Prepares the drop down that is about to open: the focus, the size and the placement.</summary>
    private void OnDropDownOpening()
    {
        RetainFocusOnEscape = RibbonHelper.IsKeyboardMostRecentInputDevice();
        BaseOnIsKeyboardFocusWithin();
        OnDropDownOpened(EventArgs.Empty);

        // The drop down shows in its original size and placement.
        RibbonDropDownHelper.ClearLocalValues(_itemsPresenter, _popup);

        // The height of the drop down is its initial height, which the resizing changes later.
        if (_itemsPresenter is not null && HasGallery)
        {
            _itemsPresenter.Height = DropDownHeight;
        }

        // The position is updated later, because the resize thumb would change place and be seen doing it after the popup opens.
        _ = Dispatcher.InvokeAsync(UpdateDropDownPosition, DispatcherPriority.Loaded);
    }

    /// <summary>Releases the capture and the selection of the drop down that closed.</summary>
    private void OnDropDownClosing()
    {
        if (ReferenceEquals(Mouse.Captured, this))
        {
            // Closing the drop down did not release the capture, which the menu mode of the base class usually causes.
            _ = Mouse.Capture(null);
        }

        RibbonCurrentSelection = null;
        OnDropDownClosed(EventArgs.Empty);
    }

    /// <summary>Opens the drop down again once the button is loaded.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The event data.</param>
    private void OpenOnLoad(object sender, RoutedEventArgs e)
    {
        RibbonHelper.DelayCoerceProperty(this, IsDropDownOpenProperty);
        Loaded -= OpenOnLoad;
    }

    /// <summary>Opens the drop down again once the button is visible.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The event data.</param>
    private void HandleIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        RibbonHelper.DelayCoerceProperty(this, IsDropDownOpenProperty);
        IsVisibleChanged -= HandleIsVisibleChanged;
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
                false,
                IsDropDownPositionedAbove,
                _screenBounds,
                _popupRoot),
            horizontalDelta,
            verticalDelta);

    /// <summary>Finds out whether the drop down opened above the button, and keeps it there while it is resized.</summary>
    private void UpdateDropDownPosition()
    {
        if (!IsDropDownOpen)
        {
            return;
        }

        if (RibbonHelper.TryGetChild(_popup) is { } popupChild)
        {
            var targetTopLeftCorner = (_popup.PlacementTarget ?? this).PointToScreen(default);
            var popupBottomRightCorner = popupChild.PointToScreen(new(popupChild.RenderSize.Width, popupChild.RenderSize.Height));
            IsDropDownPositionedAbove = DoubleUtil.LessThanOrClose(popupBottomRightCorner.Y, targetTopLeftCorner.Y);
            if (IsDropDownPositionedAbove)
            {
                // The popup is anchored so that its position does not change when it is resized.
                _popup.Placement = PlacementMode.Top;
            }
        }

        // The screen of the drop down and the root of the popup are remembered.
        _screenBounds = RibbonDropDownHelper.GetScreenBounds(_itemsPresenter, _popup);
        _popupRoot ??= _itemsPresenter is null ? null : TreeHelper.FindVisualRoot(_itemsPresenter) as UIElement;
    }
}
