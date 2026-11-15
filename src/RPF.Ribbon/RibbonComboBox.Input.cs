// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonComboBox.cs.
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Holds the keys and the mouse of the combo box, the commit and the cancelling of an edit, and the key tips.</content>
public partial class RibbonComboBox
{
    /// <summary>Handles the keys that open and close the drop down, and the keys that commit or cancel the choice.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Handled)
        {
            return;
        }

        var handled = CancelChangesForKey(e.Key);
        RibbonHelper.HandleDropDownKeyDown(this, e, () => IsDropDownOpen, value => IsDropDownOpen = value, GetTargetFocusOnFalse(), RibbonHelper.TryGetChild(Popup));
        if (e.Handled)
        {
            return;
        }

        handled |= CommitChangesForKey(e);
        if (handled)
        {
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    /// <summary>Moves the highlight through the items of the first gallery with the keys, while the combo box, its text box or its toggle button has the focus.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (!NavigateInFirstGallery)
        {
            base.OnPreviewKeyDown(e);
            return;
        }

        // The keys of the parts of the combo box outside of the popup are handled here; elsewhere in the gallery they navigate as they are.
        e.Handled |= NavigateByKey(e, GetNavigationKey(e.Key), GetFocusedGalleryItem());
    }

    /// <summary>Opens the drop down when the space or enter key is released on the combo box or its toggle button.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnKeyUp(KeyEventArgs e)
    {
        if ((ReferenceEquals(e.OriginalSource, this) || ReferenceEquals(e.OriginalSource, PartToggleButton)) && e.Key is Key.Space or Key.Enter)
        {
            IsDropDownOpen = true;
            e.Handled = true;
            return;
        }

        if (e.Handled)
        {
            return;
        }

        base.OnKeyUp(e);
    }

    /// <summary>Commits the pending changes when the keyboard focus leaves the combo box.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
        if ((bool)e.OldValue)
        {
            // The pending changes are committed whenever the focus moves outside of the combo box. The escape key cancelled them already while it was
            // pressed, so committing them has no effect then.
            _ = Dispatcher.BeginInvoke(CommitWhenFocusLeft, DispatcherPriority.Normal);
        }

        base.OnIsKeyboardFocusWithinChanged(e);
    }

    /// <summary>Gives the focus to the combo box when its text box is clicked, unless the drop down is open and stays open on an edit.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
        var onTextBox = IsEditable && e.OriginalSource is Visual originalSource && EditableTextBoxSite is { } textBox && textBox.IsAncestorOf(originalSource);
        if (onTextBox && IsDropDownOpen && StaysOpenOnEdit)
        {
            // Clicking the text box does not close the combo box, so the base class is not called. The event is not handled, because the text box
            // needs it.
            return;
        }

        if (onTextBox && !IsKeyboardFocusWithin)
        {
            // The text box does not move its cursor, because the event is handled.
            _ = Focus();
            e.Handled = true;
        }

        base.OnPreviewMouseDown(e);
    }

    /// <summary>Searches the categories of the first gallery for the text that is typed while the focus is in the combo box.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnTextInput(TextCompositionEventArgs e)
    {
        // Text from the combo box and from an item of the gallery is processed.
        if (string.IsNullOrEmpty(e.Text) || !IsTextSearchEnabled || !NavigateInFirstGallery)
        {
            return;
        }

        // The event is always handled, to show that the combo box did something: an access key must not be invoked because nothing matched.
        _ = TextSearchInternal.EnsureInstance(_firstGallery).DoHierarchicalSearch(e.Text);
        e.Handled = true;
    }

    /// <summary>Places the key tip at the text box, or the image of a combo box that is not large.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnActivatingKeyTip(ActivatingKeyTipEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, this))
        {
            return;
        }

        RibbonHelper.SetKeyTipPlacementForTextBox(this, e, EditableTextBoxSite);
    }

    /// <summary>Gives the focus to the text box of an editable combo box, and opens the drop down of the combo box that is not editable.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnKeyTipAccessed(KeyTipAccessedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, this) || !IsEditable)
        {
            base.OnKeyTipAccessed(e);
            return;
        }

        FocusTextBox();
        e.Handled = true;
    }

    /// <summary>Opens the drop down of the group the combo box is in, and gives the focus to the text box, with its text selected.</summary>
    private void FocusTextBox()
    {
        if (EditableTextBoxSite is not { } textBox)
        {
            return;
        }

        RibbonHelper.OpenParentRibbonGroupDropDownSync(this, TemplateApplied);
        _ = textBox.Focus();
        textBox.SelectAll();
    }

    /// <summary>Mirrors the left and the right key when the flow direction is right to left.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The key that moves the way the key points on the screen.</returns>
    private Key GetNavigationKey(Key key) => FlowDirection != FlowDirection.RightToLeft
        ? key
        : key switch
        {
            Key.Left => Key.Right,
            Key.Right => Key.Left,
            _ => key,
        };

    /// <summary>Gets the item of the first gallery the keys start from: the highlighted item, else the selected item. The open drop down has one.</summary>
    /// <returns>The item, or null.</returns>
    private RibbonGalleryItem GetFocusedGalleryItem()
    {
        if (!IsDropDownOpen || _firstGallery is null)
        {
            return null;
        }

        return _firstGallery.HighlightedContainer ?? (_firstGallery.SelectedContainers.Count > 0 ? _firstGallery.SelectedContainers[0] : null);
    }

    /// <summary>Cancels the changes for the escape key and the F4 key, which a combo box with a choice that is not committed takes.</summary>
    /// <param name="key">The key.</param>
    /// <returns>True when the key must be handled, which it is for an editable combo box that is closed.</returns>
    private bool CancelChangesForKey(Key key)
    {
        var cancels = IsSelectedItemCached && key switch
        {
            Key.Escape => IsDropDownOpen || IsEditable,
            Key.F4 => IsDropDownOpen,
            _ => false,
        };
        if (!cancels)
        {
            return false;
        }

        CommitOrCancelChanges(false);

        // An editable combo box that is closed handles the escape key itself.
        return key == Key.Escape && IsEditable && !IsDropDownOpen;
    }

    /// <summary>Commits the changes for the enter key and the F10 key, and dismisses the popups the combo box is in.</summary>
    /// <param name="e">The event data.</param>
    /// <returns>True when the key was taken.</returns>
    private bool CommitChangesForKey(KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is not (Key.Enter or Key.F10) || !(IsEditable || IsDropDownOpen))
        {
            return false;
        }

        CommitOrCancelChanges(true);
        RaiseEvent(new RibbonDismissPopupEventArgs());
        return true;
    }

    /// <summary>Gets the element that takes the focus when a key closes the drop down: the text box of an editable combo box, or the toggle button.</summary>
    /// <returns>The element, or null.</returns>
    private UIElement GetTargetFocusOnFalse()
    {
        if (IsEditable)
        {
            return EditableTextBoxSite;
        }

        return RetainFocusOnEscape ? PartToggleButton : null;
    }

    /// <summary>Moves the highlight through the first gallery for a key.</summary>
    /// <param name="e">The event data.</param>
    /// <param name="key">The key, mirrored when the flow direction is right to left.</param>
    /// <param name="focusedGalleryItem">The item that is highlighted or selected in the open drop down, or null.</param>
    /// <returns>True when the key was handled.</returns>
    private bool NavigateByKey(KeyEventArgs e, Key key, RibbonGalleryItem focusedGalleryItem) => key switch
    {
        Key.Tab => IsDropDownOpen && NavigateByTab(focusedGalleryItem),
        Key.Up => IsDropDownOpen && NavigateVertically(e, focusedGalleryItem, FocusNavigationDirection.Up),
        Key.Down => NavigateDown(e, focusedGalleryItem),
        Key.Right => NavigateHorizontally(focusedGalleryItem, FocusNavigationDirection.Right),
        Key.Left => NavigateHorizontally(focusedGalleryItem, FocusNavigationDirection.Left),
        Key.PageUp => IsDropDownOpen && NavigateByPage(focusedGalleryItem, FocusNavigationDirection.Up),
        Key.PageDown => IsDropDownOpen && NavigateByPage(focusedGalleryItem, FocusNavigationDirection.Down),
        _ => false,
    };

    /// <summary>Moves the focus out of the first gallery, or into the drop down, for the tab key.</summary>
    /// <param name="focusedGalleryItem">The item that is highlighted or selected, or null.</param>
    /// <returns>True when the key was handled.</returns>
    private bool NavigateByTab(RibbonGalleryItem focusedGalleryItem)
    {
        var shiftPressed = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;
        if (focusedGalleryItem is null)
        {
            // The focus moves to the beginning or the end of the popup.
            return NavigateIntoPopup(shiftPressed);
        }

        // The focus moves to the next or the previous element.
        _ = focusedGalleryItem.MoveFocus(new(shiftPressed ? FocusNavigationDirection.Previous : FocusNavigationDirection.Next));
        return true;
    }

    /// <summary>Moves the focus to the last or the first item of the popup, from outside the first gallery.</summary>
    /// <param name="toEnd">True to move to the last item, false to move to the first.</param>
    /// <returns>True when the focus moved.</returns>
    private bool NavigateIntoPopup(bool toEnd) => toEnd
        ? RibbonHelper.NavigateToPreviousMenuItemOrGallery(this, Items.Count, BringIndexIntoView)
        : RibbonHelper.NavigateToNextMenuItemOrGallery(this, -1, BringIndexIntoView);

    /// <summary>Highlights the item above or below the highlighted one, or moves out of the first gallery, in the open drop down.</summary>
    /// <param name="e">The event data.</param>
    /// <param name="focusedGalleryItem">The item that is highlighted or selected, or null.</param>
    /// <param name="direction">The direction: up or down.</param>
    /// <returns>True: the key is always handled.</returns>
    private bool NavigateVertically(KeyEventArgs e, RibbonGalleryItem focusedGalleryItem, FocusNavigationDirection direction)
    {
        // Without an item the focus moves to the bottom or the top of the popup, else the highlight moves to the item above or below the current one.
        var handled = focusedGalleryItem is null
            ? NavigateIntoPopup(direction == FocusNavigationDirection.Up)
            : RibbonHelper.NavigateAndHighlightGalleryItem(focusedGalleryItem, direction);
        if (handled)
        {
            return true;
        }

        // The highlight moves out of the first gallery.
        _firstGallery.OnNavigationKeyDown(e, focusedGalleryItem);
        return true;
    }

    /// <summary>Opens the drop down of an editable combo box, or highlights the item below the highlighted one.</summary>
    /// <param name="e">The event data.</param>
    /// <param name="focusedGalleryItem">The item that is highlighted or selected, or null.</param>
    /// <returns>True when the key was handled.</returns>
    private bool NavigateDown(KeyEventArgs e, RibbonGalleryItem focusedGalleryItem)
    {
        if (IsDropDownOpen)
        {
            return NavigateVertically(e, focusedGalleryItem, FocusNavigationDirection.Down);
        }

        if (!IsEditable)
        {
            return false;
        }

        IsDropDownOpen = true;
        return true;
    }

    /// <summary>Highlights the item to the left or the right of the highlighted one in the open drop down of a combo box that is not editable.</summary>
    /// <param name="focusedGalleryItem">The item that is highlighted or selected, or null.</param>
    /// <param name="direction">The direction: left or right.</param>
    /// <returns>True when the key was handled.</returns>
    private bool NavigateHorizontally(RibbonGalleryItem focusedGalleryItem, FocusNavigationDirection direction)
    {
        if (!IsDropDownOpen || IsEditable)
        {
            return false;
        }

        _ = RibbonHelper.NavigateAndHighlightGalleryItem(focusedGalleryItem, direction);
        return true;
    }

    /// <summary>Highlights the item a page above or below the highlighted one in the open drop down.</summary>
    /// <param name="focusedGalleryItem">The item that is highlighted or selected, or null.</param>
    /// <param name="direction">The direction: up or down.</param>
    /// <returns>True: the key is always handled.</returns>
    private bool NavigateByPage(RibbonGalleryItem focusedGalleryItem, FocusNavigationDirection direction)
    {
        _ = RibbonHelper.NavigatePageAndHighlightRibbonGalleryItem(_firstGallery, focusedGalleryItem, direction);
        return true;
    }

    /// <summary>Commits the pending changes once the keyboard focus is outside of the combo box.</summary>
    private void CommitWhenFocusLeft()
    {
        if (IsKeyboardFocusWithin)
        {
            return;
        }

        CommitOrCancelChanges(true);
    }

    /// <summary>Takes the highlighted item as the selection, or puts the selection back, and updates the text.</summary>
    /// <param name="commitChanges">True to keep the choice the user made, false to cancel it.</param>
    private void CommitOrCancelChanges(bool commitChanges)
    {
        if (commitChanges)
        {
            DiscardCachedSelectedItem();
        }
        else
        {
            RestoreCachedSelectedItem();
        }

        SelectedItemUpdated();
    }

    /// <summary>Puts the selection of the first gallery aside and clears it, so that the user can choose an item without changing it, and highlights it.</summary>
    private void CacheSelectedItem()
    {
        if (_firstGallery is null || IsSelectedItemCached)
        {
            return;
        }

        try
        {
            // The selection of the gallery is cleared for a moment.
            _firstGallery.ShouldExecuteCommand = false;
            IsSelectedItemCached = true;
            _cachedSelectedItem = _firstGallery.SelectedItem;
            _firstGallery.SelectedItem = null;
        }
        finally
        {
            _firstGallery.ShouldExecuteCommand = true;
        }

        _firstGallery.HighlightedItem = _cachedSelectedItem;
    }

    /// <summary>Puts the selection that was put aside back, and clears the highlight.</summary>
    private void RestoreCachedSelectedItem()
    {
        if (_firstGallery is null || !IsSelectedItemCached)
        {
            return;
        }

        try
        {
            _firstGallery.ShouldExecuteCommand = false;
            SelectedItem = _cachedSelectedItem;
            _cachedSelectedItem = null;
            IsSelectedItemCached = false;
        }
        finally
        {
            _firstGallery.ShouldExecuteCommand = true;
        }

        HighlightedItem = null;
    }

    /// <summary>Drops the selection that was put aside: the highlighted item becomes the selection, when there is one.</summary>
    private void DiscardCachedSelectedItem()
    {
        if (!IsSelectedItemCached)
        {
            return;
        }

        // The selection is the highlighted item, else the item that was selected before.
        if (HighlightedItem is { } highlightedItem)
        {
            SelectedItem = highlightedItem;
            HighlightedItem = null;
        }
        else
        {
            SelectedItem = _cachedSelectedItem;
        }

        _cachedSelectedItem = null;
        IsSelectedItemCached = false;
    }
}
