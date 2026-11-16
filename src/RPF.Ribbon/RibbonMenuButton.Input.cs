// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonMenuButton.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Holds the template parts, the keyboard input, the selection and the opening and closing of the drop down.</content>
public partial class RibbonMenuButton
{
    /// <summary>The scroll viewer around the items.</summary>
    private ScrollViewer _submenuScrollViewer;

    /// <summary>The toggle button of the template.</summary>
    private RibbonToggleButton _partToggleButton;

    /// <summary>The thumb that resizes the drop down.</summary>
    private Thumb _resizeThumb;

    /// <summary>The presenter of the items.</summary>
    private FrameworkElement _itemsPresenter;

    /// <summary>The popup of the drop down.</summary>
    private Popup _popup;

    /// <summary>The menu item or gallery of the items that is the selection.</summary>
    private FrameworkElement _ribbonCurrentSelection;

    /// <summary>The bounds of the screen the drop down is on.</summary>
    private Rect _screenBounds;

    /// <summary>The root of the popup of the drop down.</summary>
    private UIElement _popupRoot;

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        // A new template has just been applied, so a host of the items of the old template is stale.
        if (InternalItemsHost is not null && !IsAncestorOf(InternalItemsHost))
        {
            InternalItemsHost = null;
        }

        CoerceValue(ControlSizeDefinitionProperty);
        base.OnApplyTemplate();
        AttachResizeThumb(GetTemplateChild(ResizeThumbTemplatePartName) as Thumb);
        _itemsPresenter = GetTemplateChild(ItemsPresenterTemplatePartName) as FrameworkElement;
        _partToggleButton = GetTemplateChild(ToggleButtonTemplatePartName) as RibbonToggleButton;
        _popup = GetTemplateChild(PopupTemplatePartName) as Popup;
        _popupRoot = null;
        TransferPseudoInheritedProperties();

        // Coercing gives the button its default context menu when none was set.
        PropertyHelper.TransferProperty(this, ContextMenuProperty);
        PropertyHelper.TransferProperty(this, RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty);
        TemplateApplied = true;
        ItemContainerGenerator.StatusChanged += OnItemContainerGeneratorStatusChanged;
        _submenuScrollViewer = GetTemplateChild(SubMenuScrollViewerTemplatePartName) as ScrollViewer;
        if (_submenuScrollViewer is null)
        {
            return;
        }

        KeyTipService.SetCanClipKeyTip(_submenuScrollViewer, false);
    }

    /// <summary>Moves the focus through the items of the open drop down.</summary>
    /// <param name="e">The event data.</param>
    internal void OnNavigationKeyDown(KeyEventArgs e)
    {
        var focusedIndex = e.OriginalSource is DependencyObject source ? ItemContainerGenerator.IndexFromContainer(source) : -1;

        // An element within the popup that is not a container, such as the filter button of a gallery, keeps the default keyboard navigation.
        var navigateFromFocused = focusedIndex >= 0 || RibbonHelper.TryGetChild(_popup) is not { IsKeyboardFocusWithin: true };
        e.Handled = IsDropDownOpen && e.Key switch
        {
            Key.Home => RibbonHelper.NavigateToNextMenuItemOrGallery(this, -1, BringIndexIntoView),
            Key.End => RibbonHelper.NavigateToPreviousMenuItemOrGallery(this, -1, BringIndexIntoView),
            Key.Down => NavigateVertically(FocusNavigationDirection.Down, focusedIndex, navigateFromFocused),
            Key.Up => NavigateVertically(FocusNavigationDirection.Up, focusedIndex, navigateFromFocused),
            Key.Tab => NavigateByTab(),
            _ => false,
        };
    }

    /// <summary>Handles the keys that open and close the drop down and move through its items.</summary>
    /// <param name="e">The event data.</param>
    /// <remarks>The base class is not called, because its logic interferes with the logic of the button.</remarks>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        RibbonHelper.HandleDropDownKeyDown(
            this,
            e,
            () => IsDropDownOpen,
            value => IsDropDownOpen = value,
            RetainFocusOnEscape ? _partToggleButton : null,
            RibbonHelper.TryGetChild(_popup));
        if (e.Handled)
        {
            return;
        }

        OnNavigationKeyDown(e);
    }

    /// <summary>Remembers that the space or enter key goes to the toggle button, which would open the drop down when the key is pressed instead of released.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        HandleSpaceEnterUp = false;
        if ((ReferenceEquals(e.OriginalSource, _partToggleButton) || ReferenceEquals(e.OriginalSource, this)) && e.Key is Key.Space or Key.Enter)
        {
            // The toggle button does not get the key.
            HandleSpaceEnterUp = true;
            e.Handled = true;
        }

        base.OnPreviewKeyDown(e);
    }

    /// <summary>Opens the drop down when the space or enter key is released.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnKeyUp(KeyEventArgs e)
    {
        var opens = !IsDropDownOpen && HandleSpaceEnterUp && (ReferenceEquals(e.OriginalSource, this) || ReferenceEquals(e.OriginalSource, _partToggleButton)) && e.Key is Key.Space or Key.Enter;
        if (opens)
        {
            IsDropDownOpen = true;
            _ = RibbonHelper.NavigateToNextMenuItemOrGallery(this, -1, BringIndexIntoView);
            e.Handled = true;
        }

        HandleSpaceEnterUp = false;
        base.OnKeyUp(e);
    }

    /// <summary>Forgets the toggle button of the previous template.</summary>
    /// <param name="oldTemplate">The template that was replaced.</param>
    /// <param name="newTemplate">The new template.</param>
    protected override void OnTemplateChanged(ControlTemplate oldTemplate, ControlTemplate newTemplate)
    {
        TemplateApplied = false;
        base.OnTemplateChanged(oldTemplate, newTemplate);
        if (oldTemplate is null || _partToggleButton is null)
        {
            return;
        }

        RibbonHelper.ClearPseudoInheritedProperties(_partToggleButton);
        _partToggleButton = null;
    }

    /// <summary>
    /// Closes the drop down when the button is pressed with the drop down open, which the toggle button would not do because the drop down has the capture.
    /// </summary>
    /// <param name="e">The event data.</param>
    protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseDown(e);
        if (!IsDropDownOpen || !RibbonHelper.IsMousePhysicallyOver(this))
        {
            return;
        }

        IsDropDownOpen = false;
        e.Handled = true;
    }

    /// <summary>
    /// Tells the menu base that the keyboard focus is within the button only once the drop down opens or an element within it gets the focus,
    /// but when the focus leaves, it is told at once.
    /// </summary>
    /// <param name="e">The event data.</param>
    protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
        if (IsKeyboardFocusWithin)
        {
            return;
        }

        PseudoIsKeyboardFocusWithin = false;
        base.OnIsKeyboardFocusWithinChanged(e);
        LeaveMenuModeOfFocus();
    }

    /// <summary>Gives the focus to the selection of the open drop down when the button got the focus and the drop down has none.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        var ribbonCurrentSelection = RibbonCurrentSelection;
        if (ribbonCurrentSelection is null || !IsDropDownOpen)
        {
            return;
        }

        // An application may move the focus in a handler of the event that ran earlier, and a disabled button may get the focus. The selection
        // takes the focus only when the focus is still in the button and the popup has none, to avoid a war over the focus.
        if (!IsEnabled || !IsKeyboardFocusWithin || RibbonHelper.TryGetChild(_popup) is not { IsKeyboardFocusWithin: false })
        {
            return;
        }

        _ = ribbonCurrentSelection.Focus();
    }

    /// <summary>The base closes the menu mode on any mouse click, which the button does not want.</summary>
    /// <param name="e">The event data.</param>
    protected override void HandleMouseButton(MouseButtonEventArgs e)
    {
        e.Handled |= e.OriginalSource is FrameworkElement source && (ReferenceEquals(source, this) || ReferenceEquals(source.TemplatedParent, this));
    }

    /// <summary>Makes an item or gallery of the items the selection when it became selected, and clears the selection when it no longer is.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The event data.</param>
    private static void OnRibbonIsSelectedChanged(object sender, RoutedPropertyChangedEventArgs<bool> e)
    {
        if (e.OriginalSource is not FrameworkElement selectionItem)
        {
            return;
        }

        var menu = (RibbonMenuButton)sender;

        // A selected child of the button becomes its selection. When the selection changes from one menu item to another, the old one closes its submenu.
        if (e.NewValue)
        {
            if (ReferenceEquals(menu, ItemsControlFromItemContainer(selectionItem)))
            {
                menu.RibbonCurrentSelection = selectionItem;
            }
        }
        else if (ReferenceEquals(menu.RibbonCurrentSelection, selectionItem))
        {
            menu.RibbonCurrentSelection = null;
        }

        e.Handled = true;
    }

    /// <summary>Lets go of the thumb of the previous template and takes over the one of the new template, which resizes the drop down.</summary>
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

    /// <summary>Tells the menu base for the first time that the keyboard focus is within the button, which was deferred, and enters menu mode.</summary>
    private void BaseOnIsKeyboardFocusWithin()
    {
        if (PseudoIsKeyboardFocusWithin || !IsKeyboardFocusWithin)
        {
            return;
        }

        PseudoIsKeyboardFocusWithin = true;
        base.OnIsKeyboardFocusWithinChanged(new(IsKeyboardFocusWithinProperty, false, true));

        EnterMenuModeOfFocus();
    }

    /// <summary>Remembers the element that had the keyboard focus before the focus came to the button, unless it is in the button.</summary>
    /// <param name="oldFocus">The element that had the keyboard focus.</param>
    private void RememberFocusBeforeButton(IInputElement oldFocus)
    {
        if (oldFocus is null || IsFocusWithinMenu(oldFocus))
        {
            return;
        }

        _focusBeforeButton = oldFocus;
    }

    /// <summary>
    /// Enters menu mode when the keyboard focus came within the button, as the menu base of WPF does. The menu base of RPF enters it from its items, which the items of the
    /// ribbon do not use.
    /// </summary>
    private void EnterMenuModeOfFocus()
    {
        if (IsMenuMode)
        {
            return;
        }

        EnterMenuMode(false, _focusBeforeButton);
    }

    /// <summary>
    /// Leaves the menu mode when the keyboard focus left the button, unless its context menu is open. The menu base of WPF does it unless the menu lost the capture
    /// to a context menu. Not calling the base of the menu base would leave the menu mode pushed, so it is popped, as WPF does.
    /// </summary>
    private void LeaveMenuModeOfFocus()
    {
        if (IsMenuMode && !InContextMenu)
        {
            IsMenuMode = false;
        }

        // Not calling the base when the focus came within can leave the menu mode pushed without IsMenuMode being true.
        if (!HasPushedMenuMode)
        {
            return;
        }

        PopMenuMode();
    }

    /// <summary>Moves through the items of the open drop down, or the focus when the focus is in an item.</summary>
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

        // The event may have bubbled up from a menu item that could not navigate to the next item, such as a gallery.
        return direction == FocusNavigationDirection.Down
            ? RibbonHelper.NavigateToNextMenuItemOrGallery(this, focusedIndex, BringIndexIntoView)
            : RibbonHelper.NavigateToPreviousMenuItemOrGallery(this, focusedIndex, BringIndexIntoView);
    }

    /// <summary>Moves the focus to the first or the last item when the tab key is pressed within the button.</summary>
    /// <returns>True when the key was handled.</returns>
    private bool NavigateByTab()
    {
        var focusedElement = Keyboard.FocusedElement as DependencyObject;
        if (!IsFocused && (focusedElement is null || !TreeHelper.IsVisualAncestorOf(this, focusedElement)))
        {
            return false;
        }

        return (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift
            ? RibbonHelper.NavigateToPreviousMenuItemOrGallery(this, Items.Count, BringIndexIntoView)
            : RibbonHelper.NavigateToNextMenuItemOrGallery(this, -1, BringIndexIntoView);
    }
}
