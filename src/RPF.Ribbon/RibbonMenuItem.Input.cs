// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonMenuItem.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Holds the template parts, the mouse and keyboard input and the selection of the item.</content>
public partial class RibbonMenuItem
{
    /// <summary>The timer that opens the submenu after the delay of the menus.</summary>
    private DispatcherTimer _openSubmenuTimer;

    /// <summary>The timer that closes the submenu after the delay of the menus.</summary>
    private DispatcherTimer _closeSubmenuTimer;

    /// <summary>The thumb that resizes the drop down.</summary>
    private Thumb _resizeThumb;

    /// <summary>The presenter of the items.</summary>
    private ItemsPresenter _itemsPresenter;

    /// <summary>The popup of the submenu.</summary>
    private Popup _popup;

    /// <summary>The border behind the images of the items.</summary>
    private UIElement _sideBarBorder;

    /// <summary>The scroll viewer around the items.</summary>
    private ScrollViewer _submenuScrollViewer;

    /// <summary>The menu item or gallery of the items that is the selection.</summary>
    private FrameworkElement _ribbonCurrentSelection;

    /// <summary>The key that was pressed to open the submenu, whose release is ignored.</summary>
    private Key _handleNextUpKey;

    /// <summary>Gets or sets a value indicating whether the item is the current item of its parent, which the focus drives but not the other way round.</summary>
    internal bool RibbonIsSelected
    {
        get => (bool)GetValue(RibbonIsSelectedProperty);
        set => SetValue(RibbonIsSelectedProperty, value);
    }

    /// <summary>Gets or sets the item or gallery of the items that is the current selection.</summary>
    private FrameworkElement RibbonCurrentSelection
    {
        get => _ribbonCurrentSelection;
        set
        {
            if (ReferenceEquals(_ribbonCurrentSelection, value))
            {
                return;
            }

            SetRibbonIsSelected(_ribbonCurrentSelection, false);
            _ribbonCurrentSelection = value;
            SetRibbonIsSelected(_ribbonCurrentSelection, true);
        }
    }

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        // A new template has just been applied, so a host of the items of the old template is stale.
        if (InternalItemsHost is not null && !IsAncestorOf(InternalItemsHost))
        {
            InternalItemsHost = null;
        }

        base.OnApplyTemplate();
        AttachResizeThumb(GetTemplateChild(ResizeThumbTemplatePartName) as Thumb);
        _itemsPresenter = GetTemplateChild(ItemsPresenterTemplatePartName) as ItemsPresenter;
        AttachPopup(GetTemplateChild(PopupTemplatePartName) as Popup);
        _sideBarBorder = GetTemplateChild(SideBarBorderTemplatePartName) as UIElement;

        // Coercing gives the item its default context menu when none was set.
        PropertyHelper.TransferProperty(this, ContextMenuProperty);
        PropertyHelper.TransferProperty(this, RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty);
        ItemContainerGenerator.StatusChanged += OnItemContainerGeneratorStatusChanged;
        _submenuScrollViewer = GetTemplateChild(SubMenuScrollViewerTemplatePartName) as ScrollViewer;
        if (_submenuScrollViewer is null)
        {
            return;
        }

        KeyTipService.SetCanClipKeyTip(_submenuScrollViewer, false);
    }

    /// <summary>Focuses the item or, when that fails, marks it as selected.</summary>
    internal void FocusOrSelect()
    {
        // The focus makes the item selected, but the item is selected even when it cannot take the focus, which lets menus work without focus.
        if (!IsKeyboardFocusWithin)
        {
            _ = Focus();
        }

        if (!RibbonIsSelected)
        {
            RibbonIsSelected = true;
        }

        // A selected item is highlighted.
        IsHighlighted |= RibbonIsSelected;
    }

    /// <summary>Closes the submenu when the left key was pressed in it.</summary>
    /// <param name="originalSource">The element that got the key.</param>
    /// <returns>True when the key was handled.</returns>
    internal bool HandleLeftKeyDown(DependencyObject originalSource)
    {
        var popupChild = RibbonHelper.TryGetChild(_popup);
        if (popupChild is null || originalSource is null || (popupChild.IsKeyboardFocusWithin && !TreeHelper.IsVisualAncestorOf(popupChild, originalSource)) || !IsSubmenuOpen)
        {
            return false;
        }

        _ = Focus();
        CloseSubmenu();
        return true;
    }

    /// <summary>Scrolls the item at an index into view.</summary>
    /// <param name="index">The index.</param>
    internal void BringIndexIntoView(int index) => InternalItemsHost?.BringIndexIntoViewInternal(index);

    /// <summary>Starts the timer that closes the submenu, or stops the one that opens it when the submenu is closed.</summary>
    internal void SetTimerToCloseSubmenu()
    {
        if (!IsSubmenuOpen)
        {
            StopTimer(ref _openSubmenuTimer);
            return;
        }

        if (_closeSubmenuTimer is null)
        {
            _closeSubmenuTimer = new(DispatcherPriority.Normal);
            _closeSubmenuTimer.Tick += OnCloseSubmenuTimerTick;
        }
        else
        {
            _closeSubmenuTimer.Stop();
        }

        StartTimer(_closeSubmenuTimer);
    }

    /// <summary>Focuses or selects the item and opens its submenu after the delay of the menus; the items of a menu are opened like the items of a submenu.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnMouseEnter(MouseEventArgs e)
    {
        FocusOrSelect();
        if (CanOpenSubMenu)
        {
            SetTimerToOpenSubmenu();
        }

        UpdateIsPressed();
    }

    /// <summary>Keeps the submenu open when the mouse moves away, which the menu item of WPF closes.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnMouseLeave(MouseEventArgs e)
    {
        if (IgnoreNextMouseLeave)
        {
            IgnoreNextMouseLeave = false;
            return;
        }

        if (!IsSubmenuOpen)
        {
            // Either the item is a leaf, or the mouse left the header before the delay of the menus.
            IsHighlighted = false;
            RibbonIsSelected = false;
            ReturnFocusToParent();
        }

        UpdateIsPressed();
    }

    /// <summary>Handles the keys that open the submenu, move through its items and close it.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (CanOpenSubMenu)
        {
            RibbonHelper.HandleDropDownKeyDown(this, e, () => IsSubmenuOpen, value => IsSubmenuOpen = value, this, RibbonHelper.TryGetChild(_popup));
        }

        if (e.Handled)
        {
            return;
        }

        if (CanOpenSubMenu || IsSubmenuOpen)
        {
            e.Handled = HandleNavigationKey(e);
        }
        else if (e.Key == Key.Space)
        {
            OnClick();
            e.Handled = true;
        }

        if (e.Handled || e.Key is Key.Left or Key.Right or Key.Tab)
        {
            return;
        }

        base.OnKeyDown(e);
    }

    /// <summary>Swallows the release of the key that opened the submenu, which a gallery item that took the focus would select itself with.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnPreviewKeyUp(KeyEventArgs e)
    {
        if (e.Key == _handleNextUpKey)
        {
            e.Handled = true;
            _handleNextUpKey = Key.None;
        }

        base.OnPreviewKeyUp(e);
    }

    /// <summary>Selects the item when an element within it got the focus; the selection logic of the menu item is not used.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
        RibbonIsSelected |= IsKeyboardFocusWithin;
    }

    /// <summary>Gives the focus back to the selection of the open submenu; the selection logic of the menu item is not used.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        var ribbonCurrentSelection = RibbonCurrentSelection;
        if (ribbonCurrentSelection is null || !IsSubmenuOpen)
        {
            return;
        }

        // The submenu is open and has a selection, but no focus within: the selection takes the focus.
        if (RibbonHelper.TryGetChild(_popup) is not { IsKeyboardFocusWithin: false })
        {
            return;
        }

        _ = ribbonCurrentSelection.Focus();
    }

    /// <summary>Deselects the item later when the focus left it, unless its context menu is open.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        if (!ReferenceEquals(e.OriginalSource, this))
        {
            return;
        }

        _ = Dispatcher.InvokeAsync(
            () => RibbonIsSelected &= IsKeyboardFocusWithin || InContextMenu,
            DispatcherPriority.Input);
    }

    /// <summary>Handles the press of the left button: the submenu of a top level header stays open, which the menu item of WPF closes.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (MenuRole == MenuItemRole.TopLevelHeader && IsSubmenuOpen)
        {
            UpdateIsPressed();
            e.Handled = true;
        }

        base.OnMouseLeftButtonDown(e);
    }

    /// <summary>Dismisses the popups around the item when it is clicked, unless it keeps them open.</summary>
    protected override void OnClick()
    {
        base.OnClick();
        if (StaysOpenOnClick || MenuRole is not (MenuItemRole.SubmenuItem or MenuItemRole.TopLevelItem))
        {
            return;
        }

        RaiseEvent(new RibbonDismissPopupEventArgs());
    }

    /// <summary>Sets whether an item or a gallery of the items is the selection.</summary>
    /// <param name="element">The item or the gallery.</param>
    /// <param name="value">Whether it is selected.</param>
    private static void SetRibbonIsSelected(FrameworkElement element, bool value)
    {
        if (element is RibbonMenuItem menuItem)
        {
            menuItem.RibbonIsSelected = value;
            return;
        }

        (element as RibbonGallery)?.RibbonIsSelected = value;
    }

    /// <summary>Highlights the item with the selection and tells the parent about the change.</summary>
    /// <param name="d">The item.</param>
    /// <param name="e">The event data.</param>
    private static void OnRibbonIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var menuItem = (RibbonMenuItem)d;
        menuItem.IsHighlighted = (bool)e.NewValue;
        if (menuItem.RibbonIsSelected)
        {
            StopTimer(ref menuItem._closeSubmenuTimer);
        }
        else
        {
            menuItem.SetTimerToCloseSubmenu();
        }

        menuItem.RaiseEvent(new RoutedPropertyChangedEventArgs<bool>((bool)e.OldValue, (bool)e.NewValue, RibbonMenuButton.RibbonIsSelectedChangedEvent));
    }

    /// <summary>Makes an item or gallery of the items the selection when it became selected, and clears the selection when it no longer is.</summary>
    /// <param name="sender">The item.</param>
    /// <param name="e">The event data.</param>
    private static void OnRibbonIsSelectedChanged(object sender, RoutedPropertyChangedEventArgs<bool> e)
    {
        if (ReferenceEquals(sender, e.OriginalSource))
        {
            return;
        }

        var menuItem = (RibbonMenuItem)sender;
        var selectionItem = e.OriginalSource as FrameworkElement;
        if (e.NewValue)
        {
            if (selectionItem is not null && ReferenceEquals(menuItem, ItemsControlFromItemContainer(selectionItem)))
            {
                menuItem.RibbonCurrentSelection = selectionItem;
            }
        }
        else if (ReferenceEquals(menuItem.RibbonCurrentSelection, selectionItem))
        {
            menuItem.RibbonCurrentSelection = null;
        }

        e.Handled = true;
    }

    /// <summary>Stops a timer.</summary>
    /// <param name="timer">The timer; null after the call.</param>
    private static void StopTimer(ref DispatcherTimer timer)
    {
        timer?.Stop();
        timer = null;
    }

    /// <summary>Swaps the keys left and right.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The other horizontal key for a horizontal key, the same key otherwise.</returns>
    private static Key SwapHorizontalKey(Key key) => key switch
    {
        Key.Right => Key.Left,
        Key.Left => Key.Right,
        _ => key,
    };

    /// <summary>Takes over the thumb of the template that resizes the drop down, and lets go of the one of the previous template.</summary>
    /// <param name="thumb">The thumb, or null.</param>
    private void AttachResizeThumb(Thumb thumb)
    {
        if (_resizeThumb is not null)
        {
            _resizeThumb.DragStarted -= OnPopupResizeStarted;
            _resizeThumb.DragDelta -= OnPopupResize;
        }

        _resizeThumb = thumb;
        if (_resizeThumb is null)
        {
            return;
        }

        _resizeThumb.DragStarted += OnPopupResizeStarted;
        _resizeThumb.DragDelta += OnPopupResize;
    }

    /// <summary>Takes over the popup of the template, and lets go of the one of the previous template.</summary>
    /// <param name="popup">The popup, or null.</param>
    private void AttachPopup(Popup popup)
    {
        if (_popup is not null)
        {
            _popup.Opened -= OnPopupOpened;
            _popup.CustomPopupPlacementCallback -= PlacePopup;
        }

        _popup = popup;
        if (_popup is null)
        {
            return;
        }

        _popup.Opened += OnPopupOpened;
        _popup.CustomPopupPlacementCallback += PlacePopup;
    }

    /// <summary>Gives the focus to the items control of the item when the focus is in the item.</summary>
    private void ReturnFocusToParent()
    {
        if (!IsKeyboardFocusWithin)
        {
            return;
        }

        _ = ItemsControlFromItemContainer(this)?.Focus();
    }

    /// <summary>Handles a key for the item whose submenu is open or can be opened.</summary>
    /// <param name="e">The event data.</param>
    /// <returns>True when the key was handled.</returns>
    private bool HandleNavigationKey(KeyEventArgs e)
    {
        // The keys left and right are swapped for a flow direction from the right to the left.
        var key = FlowDirection == FlowDirection.RightToLeft ? SwapHorizontalKey(e.Key) : e.Key;
        return key switch
        {
            Key.Enter or Key.Space or Key.Right => HandleOpenKey(e, key),
            Key.Left => HandleLeftKeyDown(e.OriginalSource as DependencyObject),
            _ => IsSubmenuOpen && HandleListKey(e, key),
        };
    }

    /// <summary>Handles the keys that move through the items of the open submenu.</summary>
    /// <param name="e">The event data.</param>
    /// <param name="key">The key.</param>
    /// <returns>True when the key was handled.</returns>
    private bool HandleListKey(KeyEventArgs e, Key key)
    {
        var focusedIndex = e.OriginalSource is DependencyObject source ? ItemContainerGenerator.IndexFromContainer(source) : -1;

        // An element within the popup that is not a container, such as the filter button of a gallery, keeps the default keyboard navigation.
        var navigateFromFocused = focusedIndex >= 0 || RibbonHelper.TryGetChild(_popup) is not { IsKeyboardFocusWithin: true };
        return key switch
        {
            Key.Down => NavigateVertically(FocusNavigationDirection.Down, focusedIndex, navigateFromFocused),
            Key.Up => NavigateVertically(FocusNavigationDirection.Up, focusedIndex, navigateFromFocused),
            Key.Tab => HandleTabKey(focusedIndex),
            Key.Home => RibbonHelper.NavigateToNextMenuItemOrGallery(this, -1, BringIndexIntoView),
            Key.End => RibbonHelper.NavigateToPreviousMenuItemOrGallery(this, -1, BringIndexIntoView),
            _ => false,
        };
    }

    /// <summary>Handles the keys that open the submenu, which move into it when it is open.</summary>
    /// <param name="e">The event data.</param>
    /// <param name="key">The key, as it is after the swap for the flow direction.</param>
    /// <returns>True when the key was handled.</returns>
    private bool HandleOpenKey(KeyEventArgs e, Key key)
    {
        if (!IsSubmenuOpen)
        {
            OpenRibbonSubmenuWithKeyboard();
            if (key != Key.Right)
            {
                _handleNextUpKey = key;
            }

            return true;
        }

        if (_ribbonCurrentSelection is not null)
        {
            return false;
        }

        if (e.Key == Key.Right)
        {
            return RibbonHelper.NavigateToNextMenuItemOrGallery(this, -1, BringIndexIntoView);
        }

        CloseSubmenu();
        return true;
    }

    /// <summary>Moves through the items of the open submenu, or the focus when the focus is in an item.</summary>
    /// <param name="direction">The direction: up or down.</param>
    /// <param name="focusedIndex">The index of the item that has the focus, or -1.</param>
    /// <param name="navigateFromFocused">Whether to move from the focused item.</param>
    /// <returns>True when the key was handled.</returns>
    private bool NavigateVertically(FocusNavigationDirection direction, int focusedIndex, bool navigateFromFocused)
    {
        if (!navigateFromFocused)
        {
            _ = RibbonHelper.MoveFocus(direction);
            return true;
        }

        return direction == FocusNavigationDirection.Down
            ? RibbonHelper.NavigateToNextMenuItemOrGallery(this, focusedIndex, BringIndexIntoView)
            : RibbonHelper.NavigateToPreviousMenuItemOrGallery(this, focusedIndex, BringIndexIntoView);
    }

    /// <summary>Moves the focus to the next or the previous item when the tab key is pressed outside the popup.</summary>
    /// <param name="focusedIndex">The index of the item that has the focus, or -1.</param>
    /// <returns>True when the key was handled.</returns>
    private bool HandleTabKey(int focusedIndex)
    {
        if (_popup?.IsKeyboardFocusWithin != false)
        {
            return false;
        }

        return (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift
            ? RibbonHelper.NavigateToPreviousMenuItemOrGallery(this, focusedIndex, BringIndexIntoView)
            : RibbonHelper.NavigateToNextMenuItemOrGallery(this, focusedIndex, BringIndexIntoView);
    }

    /// <summary>Updates the pressed state: the item is pressed while the left button is down and the mouse is over it.</summary>
    private void UpdateIsPressed()
    {
        var itemBounds = new Rect(default, RenderSize);
        IsPressed = Mouse.LeftButton == MouseButtonState.Pressed && IsMouseOver && itemBounds.Contains(Mouse.GetPosition(this));
    }

    /// <summary>Starts the timer that opens the submenu, or stops the one that closes it when the submenu is open.</summary>
    private void SetTimerToOpenSubmenu()
    {
        if (IsSubmenuOpen)
        {
            StopTimer(ref _closeSubmenuTimer);
            return;
        }

        if (_openSubmenuTimer is null)
        {
            _openSubmenuTimer = new(DispatcherPriority.Normal);
            _openSubmenuTimer.Tick += OnOpenSubmenuTimerTick;
        }
        else
        {
            _openSubmenuTimer.Stop();
        }

        StartTimer(_openSubmenuTimer);
    }

    /// <summary>Opens the submenu when the timer elapsed.</summary>
    /// <param name="sender">The timer.</param>
    /// <param name="e">The event data.</param>
    private void OnOpenSubmenuTimerTick(object sender, EventArgs e)
    {
        StopTimer(ref _openSubmenuTimer);
        OpenSubmenu();
        KeyTipService.DismissKeyTips();
    }

    /// <summary>Closes the submenu when the timer elapsed.</summary>
    /// <param name="sender">The timer.</param>
    /// <param name="e">The event data.</param>
    private void OnCloseSubmenuTimerTick(object sender, EventArgs e)
    {
        StopTimer(ref _closeSubmenuTimer);
        CloseSubmenu();
    }

    /// <summary>Starts a timer with the delay of the menus.</summary>
    /// <param name="timer">The timer.</param>
    private void StartTimer(DispatcherTimer timer)
    {
        var delay = SystemParameters.MenuShowDelay;
        timer.Interval = TimeSpan.FromMilliseconds(ReferenceEquals(timer, _closeSubmenuTimer) ? delay + CloseSubmenuTimerDelayBuffer : delay);
        timer.Start();
    }

    /// <summary>Opens the submenu and selects its first item.</summary>
    private void OpenRibbonSubmenuWithKeyboard()
    {
        OpenSubmenu();
        _ = RibbonHelper.NavigateToNextMenuItemOrGallery(this, -1, BringIndexIntoView);
    }

    /// <summary>Opens the submenu when the item can open one.</summary>
    private void OpenSubmenu()
    {
        IsSubmenuOpen |= CanOpenSubMenu;
    }

    /// <summary>Closes the submenu.</summary>
    private void CloseSubmenu() => IsSubmenuOpen = false;
}
