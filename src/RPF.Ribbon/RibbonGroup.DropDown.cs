// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonGroup.cs.
using System.Collections;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media;
using MS.Internal;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>The drop down of a collapsed group: dismissing it, its context menu, and the key tips of the group.</content>
public partial class RibbonGroup
{
    /// <summary>The divisor that finds the middle of an element.</summary>
    private const double Halving = 2;

    /// <summary>Raises the activating key tip event handling of the group.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnActivatingKeyTip(ActivatingKeyTipEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, this))
        {
            ActivateOwnKeyTip(e);
            return;
        }

        if (_itemsPresenter is null)
        {
            return;
        }

        var placementTarget = e.PlacementTarget ?? RibbonHelper.GetContainingUIElement(e.OriginalSource as DependencyObject);
        if (placementTarget is null || !TreeHelper.IsVisualAncestorOf(_itemsPresenter, placementTarget))
        {
            return;
        }

        // The key tips of the descendants can be nudged to the top or bottom axis of the group.
        e.OwnerRibbonGroup = this;
    }

    /// <summary>Opens the drop down of a collapsed group, or hands the key tips of the tab over to the controls of the group.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnKeyTipAccessed(KeyTipAccessedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, this))
        {
            return;
        }

        if (IsCollapsed)
        {
            IsDropDownOpen = true;
            var popupChild = RibbonHelper.TryGetChild(_collapsedGroupPopup);
            if (popupChild is not null)
            {
                KeyTipService.SetIsKeyTipScope(popupChild, true);
                e.TargetKeyTipScope = popupChild;
            }
        }
        else if (ItemsControlFromItemContainer(this) is RibbonTab tab && KeyTipService.GetIsKeyTipScope(tab))
        {
            e.TargetKeyTipScope = tab;
        }

        e.Handled = true;
    }

    /// <summary>Closes the drop down when the mouse is pressed on the button that opened it.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseDown(e);
        if (!IsDropDownOpen || !RibbonHelper.IsMousePhysicallyOver(_collapsedDropDownButton))
        {
            return;
        }

        IsDropDownOpen = false;
        e.Handled = true;
    }

    /// <summary>Handles the keys that open and close the drop down of a collapsed group.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || !IsCollapsed)
        {
            return;
        }

        RibbonHelper.HandleDropDownKeyDown(this, e, () => IsDropDownOpen, value => IsDropDownOpen = value, _retainFocusOnEscape ? _collapsedDropDownButton : null, _itemsPresenter);
    }

    /// <summary>Moves the focus and the capture into the drop down, and shows the header as the tooltip of a collapsed group.</summary>
    /// <param name="sender">The group.</param>
    /// <param name="e">The change.</param>
    private static void OnIsDropDownOpenChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var group = (RibbonGroup)sender;

        // A drop down closed by an action of a context menu, or by the context menu of a parent that was opened on the group, never raises
        // the closing event of the context menu, so the flag is reset here.
        group._inContextMenu = false;
        if (group._collapsedGroupPopup is not null)
        {
            var popupChild = RibbonHelper.TryGetChild(group._collapsedGroupPopup);
            RibbonHelper.HandleIsDropDownChanged(group, () => group.IsDropDownOpen, popupChild, popupChild);
        }

        if ((bool)e.NewValue)
        {
            group._retainFocusOnEscape = RibbonHelper.IsKeyboardMostRecentInputDevice();
        }

        group.CoerceValue(ToolTipProperty);
        RibbonHelper.SetContentAsToolTip(group, group.VisualChild, group.Header, group.IsCollapsed && !group.IsDropDownOpen);
        (UIElementAutomationPeer.FromElement(group) as RibbonGroupAutomationPeer)?.RaiseExpandCollapseAutomationEvent((bool)e.OldValue, (bool)e.NewValue);
    }

    /// <summary>Opens the drop down only for a group that is collapsed, loaded and visible; it opens later when it is not yet loaded or visible.</summary>
    /// <param name="d">The group.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>Whether the drop down is open.</returns>
    private static bool CoerceIsDropDownOpen(DependencyObject d, object baseValue)
    {
        var group = (RibbonGroup)d;
        if ((bool)baseValue)
        {
            if (!group.IsLoaded)
            {
                group.Loaded += group.OpenOnLoad;
                return false;
            }

            if (!group.IsVisible)
            {
                group.IsVisibleChanged += group.HandleIsVisibleChanged;
                return false;
            }
        }

        return group.IsCollapsed && (bool)baseValue;
    }

    /// <summary>Hands the loss of the mouse capture to the helper that closes the drop down.</summary>
    /// <param name="sender">The group.</param>
    /// <param name="e">The event data.</param>
    private static void OnLostMouseCaptureThunk(object sender, MouseEventArgs e)
    {
        var group = (RibbonGroup)sender;
        var popupChild = RibbonHelper.TryGetChild(group._collapsedGroupPopup);
        RibbonHelper.HandleLostMouseCapture(group, e, () => group.IsDropDownOpen && !group._inContextMenu, value => group.IsDropDownOpen = value, popupChild, popupChild);
    }

    /// <summary>Hands a click outside the captured element to the helper that dismisses the popups.</summary>
    /// <param name="sender">The group.</param>
    /// <param name="e">The event data.</param>
    private static void OnClickThroughThunk(object sender, MouseButtonEventArgs e) =>
        RibbonHelper.HandleClickThrough(sender, e, RibbonHelper.TryGetChild(((RibbonGroup)sender)._collapsedGroupPopup));

    /// <summary>Closes the drop down when the popups are dismissed.</summary>
    /// <param name="sender">The group.</param>
    /// <param name="e">The event data.</param>
    private static void OnDismissPopupThunk(object sender, RibbonDismissPopupEventArgs e)
    {
        var group = (RibbonGroup)sender;
        RibbonHelper.HandleDismissPopup(
            e,
            value => group.IsDropDownOpen = value,
            d => ReferenceEquals(d, group._collapsedDropDownButton),
            RibbonHelper.TryGetChild(group._collapsedGroupPopup),
            group);
    }

    /// <summary>Stops Escape from returning the focus to the button that opened the drop down once the mouse is used.</summary>
    /// <param name="sender">The group.</param>
    /// <param name="e">The event data.</param>
    private static void OnMouseDownThunk(object sender, MouseButtonEventArgs e) => ((RibbonGroup)sender)._retainFocusOnEscape = false;

    /// <summary>Notes that a context menu of the group is open, so that it does not close the drop down.</summary>
    /// <param name="sender">The group.</param>
    /// <param name="e">The event data.</param>
    private static void OnContextMenuOpeningThunk(object sender, ContextMenuEventArgs e) => ((RibbonGroup)sender)._inContextMenu = true;

    /// <summary>Gives the focus and the capture back to the drop down when the context menu of the group closes.</summary>
    /// <param name="sender">The group.</param>
    /// <param name="e">The event data.</param>
    private static void OnContextMenuClosingThunk(object sender, ContextMenuEventArgs e)
    {
        var group = (RibbonGroup)sender;
        group._inContextMenu = false;
        if (!group.IsDropDownOpen)
        {
            return;
        }

        var popupChild = RibbonHelper.TryGetChild(group._collapsedGroupPopup);
        RibbonHelper.AsyncSetFocusAndCapture(group, () => group.IsDropDownOpen, popupChild, popupChild);
    }

    /// <summary>Hands the activating key tip event to the virtual method.</summary>
    /// <param name="sender">The group.</param>
    /// <param name="e">The event data.</param>
    private static void OnActivatingKeyTipThunk(object sender, ActivatingKeyTipEventArgs e) => ((RibbonGroup)sender).OnActivatingKeyTip(e);

    /// <summary>Hands the key tip accessed event to the virtual method.</summary>
    /// <param name="sender">The group.</param>
    /// <param name="e">The event data.</param>
    private static void OnKeyTipAccessedThunk(object sender, KeyTipAccessedEventArgs e) => ((RibbonGroup)sender).OnKeyTipAccessed(e);

    /// <summary>Tries again to open the drop down, now that the group is loaded.</summary>
    /// <param name="sender">The group.</param>
    /// <param name="e">The event data.</param>
    private void OpenOnLoad(object sender, RoutedEventArgs e)
    {
        RibbonHelper.DelayCoerceProperty(this, IsDropDownOpenProperty);
        Loaded -= OpenOnLoad;
    }

    /// <summary>Tries again to open the drop down, now that the group is visible.</summary>
    /// <param name="sender">The group.</param>
    /// <param name="e">The change.</param>
    private void HandleIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        RibbonHelper.DelayCoerceProperty(this, IsDropDownOpenProperty);
        IsVisibleChanged -= HandleIsVisibleChanged;
    }

    /// <summary>Places the key tip of the group: hidden while it is not collapsed, below the group when it is.</summary>
    /// <param name="e">The event data.</param>
    private void ActivateOwnKeyTip(ActivatingKeyTipEventArgs e)
    {
        if (!IsCollapsed)
        {
            // The key tip is hidden while the group shows its controls.
            e.KeyTipVisibility = Visibility.Hidden;
            return;
        }

        if (IsInQuickAccessToolBar)
        {
            e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter;
            e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipTopAtTargetCenter;
            e.KeyTipHorizontalOffset = 0;
            e.KeyTipVerticalOffset = 0;
            return;
        }

        if (Ribbon is not { } ribbon)
        {
            return;
        }

        if (ribbon.IsMinimized)
        {
            SetMinimizedRibbonKeyTipPlacement(ribbon, e);
        }
        else
        {
            SetUnminimizedRibbonKeyTipPlacement(ribbon, e);
        }
    }

    /// <summary>Places the key tip below the group in a ribbon that shows its tabs, hidden when the group is out of the ribbon.</summary>
    /// <param name="ribbon">The ribbon.</param>
    /// <param name="e">The event data.</param>
    private void SetUnminimizedRibbonKeyTipPlacement(Ribbon ribbon, ActivatingKeyTipEventArgs e)
    {
        var groupToRibbon = TransformToAncestor(ribbon);
        if (groupToRibbon is null)
        {
            e.KeyTipVisibility = Visibility.Hidden;
            return;
        }

        var groupOrigin = groupToRibbon.Transform(default);
        var horizontalOffset = groupOrigin.X + (ActualWidth / Halving);
        if (!DoubleUtil.GreaterThanOrClose(horizontalOffset, 0.0) || !DoubleUtil.LessThanOrClose(horizontalOffset, ribbon.ActualWidth))
        {
            e.KeyTipVisibility = Visibility.Hidden;
            return;
        }

        e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipCenterAtTargetLeft;
        e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipTopAtTargetTop;
        e.KeyTipHorizontalOffset = horizontalOffset;
        e.KeyTipVerticalOffset = groupOrigin.Y + ActualHeight + KeyTipVerticalOffsetDelta;
        e.PlacementTarget = ribbon;
    }

    /// <summary>Places the key tip below the group in the popup that shows the groups of a minimized ribbon.</summary>
    /// <param name="ribbon">The ribbon.</param>
    /// <param name="e">The event data.</param>
    private void SetMinimizedRibbonKeyTipPlacement(Ribbon ribbon, ActivatingKeyTipEventArgs e)
    {
        var ribbonPopupChild = RibbonHelper.TryGetChild(ribbon.ItemsPresenterPopup);
        if (ribbonPopupChild is null)
        {
            return;
        }

        var popupChildOrigin = ribbon.PointFromScreen(ribbonPopupChild.PointToScreen(default));
        var groupToPopup = TransformToAncestor(ribbonPopupChild);
        if (groupToPopup is null)
        {
            e.KeyTipVisibility = Visibility.Hidden;
            return;
        }

        var horizontalOffset = groupToPopup.Transform(default).X + (ActualWidth / Halving);
        if (!DoubleUtil.GreaterThanOrClose(horizontalOffset, 0.0) || !DoubleUtil.LessThanOrClose(horizontalOffset, ribbonPopupChild.RenderSize.Width))
        {
            e.KeyTipVisibility = Visibility.Hidden;
            return;
        }

        e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipCenterAtTargetLeft;
        e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipTopAtTargetTop;
        e.KeyTipHorizontalOffset = horizontalOffset + popupChildOrigin.X;
        e.KeyTipVerticalOffset = ribbonPopupChild.RenderSize.Height + popupChildOrigin.Y + KeyTipVerticalOffsetDelta;
        e.PlacementTarget = ribbon;
    }

    /// <summary>Lists the controls of a group that have a key tip, which get theirs shown together with the one of the group.</summary>
    private sealed class RibbonGroupCustomKeyTipSiblings : IEnumerable<DependencyObject>
    {
        /// <summary>The group.</summary>
        private readonly RibbonGroup _ribbonGroup;

        /// <summary>Initializes a new instance of the <see cref="RibbonGroupCustomKeyTipSiblings"/> class.</summary>
        /// <param name="group">The group.</param>
        public RibbonGroupCustomKeyTipSiblings(RibbonGroup group) => _ribbonGroup = group;

        /// <summary>Enumerates the items of the group that have a key tip, including those in a control group that is not a key tip scope; none in the quick access toolbar.</summary>
        /// <returns>The enumerator.</returns>
        public IEnumerator<DependencyObject> GetEnumerator()
        {
            if (_ribbonGroup.IsInQuickAccessToolBar)
            {
                yield break;
            }

            foreach (var item in _ribbonGroup.Items)
            {
                if (item is not DependencyObject element)
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(KeyTipService.GetKeyTip(element)))
                {
                    yield return element;
                }

                if (element is not RibbonControlGroup controlGroup || KeyTipService.GetIsKeyTipScope(controlGroup))
                {
                    continue;
                }

                foreach (var controlGroupItem in controlGroup.Items)
                {
                    if (controlGroupItem is DependencyObject controlGroupElement && !string.IsNullOrEmpty(KeyTipService.GetKeyTip(controlGroupElement)))
                    {
                        yield return controlGroupElement;
                    }
                }
            }
        }

        /// <summary>Enumerates the elements.</summary>
        /// <returns>The enumerator.</returns>
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
