// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Ribbon.cs.
using System.Windows.Input;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>The keyboard navigation of the ribbon: Escape, and Ctrl with the left and right arrow keys, which move through the toolbar, the headers and the groups.</content>
public partial class Ribbon
{
    /// <summary>The number of scopes the control navigation tries before it gives up.</summary>
    private const int NavigationScopeCount = 3;

    /// <summary>The parts of the ribbon the control navigation moves through.</summary>
    private enum ArrowKeyControlNavigationScope
    {
        /// <summary>The quick access toolbar.</summary>
        QuickAccessToolbar,

        /// <summary>The headers of the tabs.</summary>
        TabHeaders,

        /// <summary>The groups of the selected tab.</summary>
        Tab,
    }

    /// <summary>What a step of the navigation through the items of a control did.</summary>
    private enum NavigationStep
    {
        /// <summary>The step is not at an end of the items.</summary>
        Inside,

        /// <summary>The step went past an end and continues at the other end.</summary>
        Wrapped,

        /// <summary>The focus moved to the extra control.</summary>
        Succeeded,

        /// <summary>The navigation ends without moving the focus.</summary>
        Failed,
    }

    /// <summary>Gets the header of the selected tab; null while the headers are not visible.</summary>
    private RibbonTabHeader SelectedTabHeader
    {
        get => _tabHeaderItemsControl is { IsVisible: true } tabHeaderItemsControl && SelectedIndex >= 0
            ? tabHeaderItemsControl.ItemContainerGenerator.ContainerFromIndex(SelectedIndex) as RibbonTabHeader
            : null;
    }

    /// <summary>Handles Escape and Ctrl with the left and right arrow keys, and the keys that close the drop down.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled)
        {
            return;
        }

        RibbonHelper.HandleDropDownKeyDown(this, e, () => IsDropDownOpen, value => IsDropDownOpen = value, _retainFocusOnEscape ? SelectedTabHeader : null, _itemsPresenter);
        if (e.Handled)
        {
            return;
        }

        if (e.Key == Key.Escape)
        {
            RestoreFocusAndCapture(false);
            return;
        }

        if (e.Key is not (Key.Left or Key.Right) || (e.KeyboardDevice.Modifiers & ModifierKeys.Control) != ModifierKeys.Control)
        {
            return;
        }

        e.Handled = OnArrowControlKeyDown(e.Key);
    }

    /// <summary>Navigates through the items of an items control, such as a tab or the quick access toolbar, when the left or right arrow key is pressed with Ctrl.</summary>
    /// <typeparam name="T">The type of the items control.</typeparam>
    /// <param name="navigation">What to navigate through, and where to start.</param>
    /// <param name="getFocusedItemIndex">Gets the position of the item that has the focus.</param>
    /// <param name="trySetFocusAtItemIndex">Tries to give the focus to the item at a position.</param>
    /// <returns>Whether the focus moved.</returns>
    private static bool ArrowKeyControlNavigate<T>(in ItemNavigation<T> navigation, Func<T, int> getFocusedItemIndex, Func<T, int, bool> trySetFocusAtItemIndex)
        where T : Control
    {
        var targetControl = navigation.Target;
        if (!CanNavigateIn(targetControl))
        {
            return false;
        }

        var currentIndex = DeterminePreStartIndexForArrowControlNavigation(navigation, getFocusedItemIndex);
        if (currentIndex == int.MinValue)
        {
            return false;
        }

        // Iterate through the items in the requested order and try to give the focus to one of them. Cycle if needed.
        var increment = navigation.LeftToRight ? 1 : -1;
        for (var attemptCount = 0; attemptCount <= navigation.ItemCount; attemptCount++)
        {
            currentIndex += increment;
            var step = StepAroundEnds(ref currentIndex, navigation);
            if (step is NavigationStep.Succeeded or NavigationStep.Failed)
            {
                return step == NavigationStep.Succeeded;
            }

            if (step == NavigationStep.Inside && trySetFocusAtItemIndex(targetControl, currentIndex))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the part of the ribbon the keyboard focus is in.</summary>
    /// <param name="quickAccessToolBar">The toolbar; null when there is none or it is not loaded.</param>
    /// <param name="tabHeaderItemsControl">The control that shows the headers of the tabs.</param>
    /// <param name="selectedTab">The selected tab.</param>
    /// <returns>The part; null when the focus is in none of them.</returns>
    private static ArrowKeyControlNavigationScope? GetStartingScope(RibbonQuickAccessToolBar quickAccessToolBar, RibbonTabHeaderItemsControl tabHeaderItemsControl, RibbonTab selectedTab)
    {
        if (quickAccessToolBar is { IsKeyboardFocusWithin: true })
        {
            return ArrowKeyControlNavigationScope.QuickAccessToolbar;
        }

        if (tabHeaderItemsControl is { IsKeyboardFocusWithin: true })
        {
            return ArrowKeyControlNavigationScope.TabHeaders;
        }

        return selectedTab is { IsKeyboardFocusWithin: true } ? ArrowKeyControlNavigationScope.Tab : null;
    }

    /// <summary>Determines whether the left and right arrow navigation can go through the items of a control: the control is visible and the focus is not in a popup of it.</summary>
    /// <param name="targetControl">The items control.</param>
    /// <returns>Whether the navigation can go on.</returns>
    private static bool CanNavigateIn(Control targetControl) =>
        targetControl is { IsVisible: true } && (!targetControl.IsKeyboardFocusWithin || TreeHelper.IsVisualAncestorOf(targetControl, Keyboard.FocusedElement as DependencyObject));

    /// <summary>Handles a step that went past an end of the items: it gives the focus to the extra control, or continues at the other end.</summary>
    /// <typeparam name="T">The type of the items control.</typeparam>
    /// <param name="currentIndex">The position the step went to; the position to continue at when the step wrapped.</param>
    /// <param name="navigation">What is navigated through.</param>
    /// <returns>What the step did.</returns>
    private static NavigationStep StepAroundEnds<T>(ref int currentIndex, in ItemNavigation<T> navigation)
        where T : Control
    {
        if (navigation.LeftToRight)
        {
            return currentIndex == navigation.ItemCount ? StepPastLastItem(ref currentIndex, navigation) : NavigationStep.Inside;
        }

        return currentIndex >= 0 && currentIndex != navigation.ItemCount ? NavigationStep.Inside : StepBeforeFirstItem(ref currentIndex, navigation);
    }

    /// <summary>Handles a step to the next item that went past the last one: it gives the focus to the extra control, or continues at the first item.</summary>
    /// <typeparam name="T">The type of the items control.</typeparam>
    /// <param name="currentIndex">The position the step went to; the position to continue at.</param>
    /// <param name="navigation">What is navigated through.</param>
    /// <returns>What the step did.</returns>
    private static NavigationStep StepPastLastItem<T>(ref int currentIndex, in ItemNavigation<T> navigation)
        where T : Control
    {
        if (navigation.ExtraControl is { IsVisible: true } extraControl && extraControl.MoveFocus(new(FocusNavigationDirection.First)))
        {
            return NavigationStep.Succeeded;
        }

        currentIndex = -1;
        return navigation.Cycle ? NavigationStep.Wrapped : NavigationStep.Failed;
    }

    /// <summary>Handles a step to the previous item that went before the first one: it gives the focus to the extra control, or continues at the last item.</summary>
    /// <typeparam name="T">The type of the items control.</typeparam>
    /// <param name="currentIndex">The position the step went to; the position to continue at.</param>
    /// <param name="navigation">What is navigated through.</param>
    /// <returns>What the step did.</returns>
    private static NavigationStep StepBeforeFirstItem<T>(ref int currentIndex, in ItemNavigation<T> navigation)
        where T : Control
    {
        if (currentIndex < 0 && !navigation.Cycle)
        {
            return NavigationStep.Failed;
        }

        if (navigation.ExtraControl is { IsVisible: true } extraControl && extraControl.MoveFocus(new(FocusNavigationDirection.First)))
        {
            return NavigationStep.Succeeded;
        }

        currentIndex = navigation.ItemCount;
        return NavigationStep.Wrapped;
    }

    /// <summary>
    /// Determines the position to start the left or right arrow navigation from, which is before the first item or after the last, or the item that has the focus.
    /// </summary>
    /// <typeparam name="T">The type of the items control.</typeparam>
    /// <param name="navigation">What is navigated through, and where to start.</param>
    /// <param name="getFocusedItemIndex">Gets the position of the item that has the focus.</param>
    /// <returns>The position; <see cref="int.MinValue"/> when there is nothing to navigate from.</returns>
    private static int DeterminePreStartIndexForArrowControlNavigation<T>(in ItemNavigation<T> navigation, Func<T, int> getFocusedItemIndex)
        where T : Control
    {
        if (!navigation.StartFromCurrent)
        {
            return navigation.LeftToRight ? -1 : navigation.ItemCount + 1;
        }

        // Cannot start from the current item if there is no focus within.
        if (!navigation.Target.IsKeyboardFocusWithin)
        {
            return int.MinValue;
        }

        if (navigation.ExtraControl is { IsVisible: true, IsKeyboardFocusWithin: true })
        {
            return StartFromExtraControl(navigation.LeftToRight, navigation.Cycle, navigation.ItemCount);
        }

        var startIndex = getFocusedItemIndex(navigation.Target);
        return startIndex < 0 ? int.MinValue : startIndex;
    }

    /// <summary>Determines the position to start from while the extra control after the items has the focus.</summary>
    /// <param name="leftToRight">Whether the navigation moves to the next item.</param>
    /// <param name="cycle">Whether to continue at the other end.</param>
    /// <param name="itemCount">The number of items.</param>
    /// <returns>The position before the first item or after the last; <see cref="int.MinValue"/> when moving on would leave the ribbon.</returns>
    private static int StartFromExtraControl(bool leftToRight, bool cycle, int itemCount)
    {
        if (!leftToRight)
        {
            return itemCount;
        }

        return cycle ? -1 : int.MinValue;
    }

    /// <summary>Finds the element a navigation step started from, in the toolbar, the tab headers or the selected tab, and navigates from it.</summary>
    /// <param name="key">The arrow key.</param>
    /// <returns>Whether the focus moved.</returns>
    private bool OnArrowControlKeyDown(Key key)
    {
        var quickAccessToolBar = QuickAccessToolBar;
        if (quickAccessToolBar is { IsLoaded: false })
        {
            quickAccessToolBar = null;
        }

        var tabHeaderItemsControl = RibbonTabHeaderItemsControl;
        var selectedTab = SelectedIndex >= 0 ? ItemContainerGenerator.ContainerFromIndex(SelectedIndex) as RibbonTab : null;
        var startingScope = GetStartingScope(quickAccessToolBar, tabHeaderItemsControl, selectedTab);
        return startingScope is { } scope && ArrowKeyControlNavigate(key == Key.Left, quickAccessToolBar, selectedTab, scope);
    }

    /// <summary>Gives the focus to the header of the selected tab.</summary>
    /// <returns>Whether the header has the focus.</returns>
    private bool FocusSelectedTabHeader()
    {
        var tabHeader = SelectedTabHeader;
        _ = tabHeader?.Focus();
        return tabHeader is { IsKeyboardFocusWithin: true };
    }

    /// <summary>Navigates through the groups of the selected tab when the left or right arrow key is pressed with Ctrl.</summary>
    /// <param name="tab">The tab.</param>
    /// <param name="leftToRight">Whether to move to the next group, else the previous one.</param>
    /// <param name="startFromCurrent">Whether to start from the group that has the focus, else from an end.</param>
    /// <param name="cycle">Whether to continue at the other end.</param>
    /// <returns>Whether the focus moved.</returns>
    private bool TabArrowKeyControlNavigate(RibbonTab tab, bool leftToRight, bool startFromCurrent, bool cycle) =>
        tab is not null
        && ArrowKeyControlNavigate(new ItemNavigation<RibbonTab>(tab, leftToRight, startFromCurrent, cycle, tab.Items.Count, null), GetFocusedRibbonGroupIndex, TrySetFocusOnRibbonGroupAtIndex);

    /// <summary>Gets the position of the group of a tab that has the keyboard focus.</summary>
    /// <param name="tab">The tab.</param>
    /// <returns>The position; -1 when no group of the tab has the focus.</returns>
    private int GetFocusedRibbonGroupIndex(RibbonTab tab)
    {
        var ribbonGroup = TreeHelper.FindVisualAncestor<RibbonGroup>(Keyboard.FocusedElement as DependencyObject);
        return ribbonGroup is null ? -1 : tab.ItemContainerGenerator.IndexFromContainer(ribbonGroup);
    }

    /// <summary>Gives the focus to the first control of the group at a position.</summary>
    /// <param name="tab">The tab.</param>
    /// <param name="index">The position of the group.</param>
    /// <returns>Whether the group has the focus.</returns>
    private bool TrySetFocusOnRibbonGroupAtIndex(RibbonTab tab, int index)
    {
        if (tab.ItemContainerGenerator.ContainerFromIndex(index) is not RibbonGroup { IsVisible: true } group)
        {
            return false;
        }

        _ = group.MoveFocus(new(FocusNavigationDirection.First));
        return group.IsKeyboardFocusWithin;
    }

    /// <summary>Navigates through the items of the quick access toolbar, including its customize menu, when the left or right arrow key is pressed with Ctrl.</summary>
    /// <param name="leftToRight">Whether to move to the next item, else the previous one.</param>
    /// <param name="startFromCurrent">Whether to start from the item that has the focus, else from an end.</param>
    /// <param name="cycle">Whether to continue at the other end.</param>
    /// <returns>Whether the focus moved.</returns>
    private bool QatArrowKeyControlNavigate(bool leftToRight, bool startFromCurrent, bool cycle)
    {
        var quickAccessToolBar = QuickAccessToolBar;
        return quickAccessToolBar is not null
            && ArrowKeyControlNavigate(
                new ItemNavigation<RibbonQuickAccessToolBar>(quickAccessToolBar, leftToRight, startFromCurrent, cycle, quickAccessToolBar.Items.Count, quickAccessToolBar.CustomizeMenuButton),
                GetFocusedQatItemIndex,
                TrySetFocusOnQatItemAtIndex);
    }

    /// <summary>Gives the focus to the item of the quick access toolbar at a position.</summary>
    /// <param name="quickAccessToolBar">The toolbar.</param>
    /// <param name="index">The position of the item.</param>
    /// <returns>Whether the item has the focus.</returns>
    private bool TrySetFocusOnQatItemAtIndex(RibbonQuickAccessToolBar quickAccessToolBar, int index)
    {
        if (quickAccessToolBar.ItemContainerGenerator.ContainerFromIndex(index) is not RibbonControl { IsVisible: true } ribbonControl || (index != 0 && !ribbonControl.HostsRibbonGroup()))
        {
            return false;
        }

        _ = ribbonControl.MoveFocus(new(FocusNavigationDirection.First));
        return ribbonControl.IsKeyboardFocusWithin;
    }

    /// <summary>Gets the position of the item of the quick access toolbar that has the keyboard focus.</summary>
    /// <param name="quickAccessToolBar">The toolbar.</param>
    /// <returns>The position; -1 when no item has the focus.</returns>
    private int GetFocusedQatItemIndex(RibbonQuickAccessToolBar quickAccessToolBar)
    {
        var ribbonControl = TreeHelper.FindVisualAncestor<RibbonControl>(Keyboard.FocusedElement as DependencyObject);
        return ribbonControl is null ? -1 : quickAccessToolBar.ItemContainerGenerator.IndexFromContainer(ribbonControl);
    }

    /// <summary>Navigates through the ribbon when the left or right arrow key is pressed with Ctrl: through the toolbar, the headers of the tabs and the groups of the tab.</summary>
    /// <param name="navigateLeft">Whether the key is the left arrow key.</param>
    /// <param name="quickAccessToolBar">The toolbar; null when there is none or it is not loaded.</param>
    /// <param name="selectedTab">The selected tab.</param>
    /// <param name="startingNavigationScope">The part of the ribbon the focus is in.</param>
    /// <returns>Whether the focus moved.</returns>
    private bool ArrowKeyControlNavigate(bool navigateLeft, RibbonQuickAccessToolBar quickAccessToolBar, RibbonTab selectedTab, ArrowKeyControlNavigationScope startingNavigationScope)
    {
        // If the focused element is in uninteresting popups then fail.
        if (Keyboard.FocusedElement is DependencyObject focusedElement
            && !TreeHelper.IsVisualAncestorOf(this, focusedElement)
            && _itemsPresenterPopup?.Child is { } popupChild
            && !TreeHelper.IsVisualAncestorOf(popupChild, focusedElement))
        {
            return false;
        }

        var isRtl = FlowDirection == FlowDirection.RightToLeft;
        var currentNavigationScope = startingNavigationScope;
        for (var attemptCount = 0; attemptCount < NavigationScopeCount; attemptCount++)
        {
            var moved = currentNavigationScope switch
            {
                ArrowKeyControlNavigationScope.QuickAccessToolbar => NavigateFromQuickAccessToolBar(navigateLeft, isRtl, quickAccessToolBar, selectedTab, out currentNavigationScope),
                ArrowKeyControlNavigationScope.TabHeaders => NavigateFromTabHeaders(navigateLeft, isRtl, selectedTab, out currentNavigationScope),
                _ => NavigateFromTab(navigateLeft, isRtl, selectedTab, out currentNavigationScope),
            };
            if (moved)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Moves the focus on from the quick access toolbar: through the rest of its items, then to the selected tab or its header.</summary>
    /// <param name="navigateLeft">Whether the key is the left arrow key.</param>
    /// <param name="isRtl">Whether the flow direction is right to left.</param>
    /// <param name="quickAccessToolBar">The toolbar; null when there is none.</param>
    /// <param name="selectedTab">The selected tab.</param>
    /// <param name="nextScope">The part of the ribbon to try next when the focus did not move.</param>
    /// <returns>Whether the focus moved.</returns>
    private bool NavigateFromQuickAccessToolBar(bool navigateLeft, bool isRtl, RibbonQuickAccessToolBar quickAccessToolBar, RibbonTab selectedTab, out ArrowKeyControlNavigationScope nextScope)
    {
        // Try to navigate through the remaining toolbar items if the focus is already in the toolbar.
        if (quickAccessToolBar is { IsVisible: true, IsKeyboardFocusWithin: true } && QatArrowKeyControlNavigate(navigateLeft == isRtl, true, IsMinimized && !IsDropDownOpen))
        {
            nextScope = ArrowKeyControlNavigationScope.QuickAccessToolbar;
            return true;
        }

        if (navigateLeft)
        {
            // Try to navigate into the groups of the selected tab.
            nextScope = ArrowKeyControlNavigationScope.Tab;
            return TabArrowKeyControlNavigate(selectedTab, isRtl, false, IsDropDownOpen);
        }

        // Navigate to the header of the selected tab.
        nextScope = ArrowKeyControlNavigationScope.TabHeaders;
        return FocusSelectedTabHeader();
    }

    /// <summary>Moves the focus on from the headers of the tabs: to the toolbar when going left, else into the groups of the selected tab.</summary>
    /// <param name="navigateLeft">Whether the key is the left arrow key.</param>
    /// <param name="isRtl">Whether the flow direction is right to left.</param>
    /// <param name="selectedTab">The selected tab.</param>
    /// <param name="nextScope">The part of the ribbon to try next when the focus did not move.</param>
    /// <returns>Whether the focus moved.</returns>
    private bool NavigateFromTabHeaders(bool navigateLeft, bool isRtl, RibbonTab selectedTab, out ArrowKeyControlNavigationScope nextScope)
    {
        if (navigateLeft)
        {
            // Try to navigate into the items of the toolbar.
            nextScope = ArrowKeyControlNavigationScope.QuickAccessToolbar;
            return QatArrowKeyControlNavigate(isRtl, false, IsMinimized && !IsDropDownOpen);
        }

        // Try to navigate to the groups of the selected tab.
        nextScope = ArrowKeyControlNavigationScope.Tab;
        return TabArrowKeyControlNavigate(selectedTab, !isRtl, false, IsDropDownOpen);
    }

    /// <summary>Moves the focus on from the groups of the selected tab: through the rest of them, then to the header of the tab when going left, else to the toolbar.</summary>
    /// <param name="navigateLeft">Whether the key is the left arrow key.</param>
    /// <param name="isRtl">Whether the flow direction is right to left.</param>
    /// <param name="selectedTab">The selected tab.</param>
    /// <param name="nextScope">The part of the ribbon to try next when the focus did not move.</param>
    /// <returns>Whether the focus moved.</returns>
    private bool NavigateFromTab(bool navigateLeft, bool isRtl, RibbonTab selectedTab, out ArrowKeyControlNavigationScope nextScope)
    {
        // Try to navigate through the remaining groups if the focus is already in the selected tab.
        if (selectedTab is { IsVisible: true, IsKeyboardFocusWithin: true } && TabArrowKeyControlNavigate(selectedTab, navigateLeft == isRtl, true, IsDropDownOpen))
        {
            nextScope = ArrowKeyControlNavigationScope.Tab;
            return true;
        }

        if (navigateLeft)
        {
            // Navigate to the header of the selected tab.
            nextScope = ArrowKeyControlNavigationScope.TabHeaders;
            return FocusSelectedTabHeader();
        }

        // Try to navigate in the items of the toolbar.
        nextScope = ArrowKeyControlNavigationScope.QuickAccessToolbar;
        return QatArrowKeyControlNavigate(!isRtl, false, IsMinimized && !IsDropDownOpen);
    }

    /// <summary>What the left and right arrow navigation moves through, and where it starts.</summary>
    /// <typeparam name="T">The type of the items control.</typeparam>
    /// <param name="Target">The items control.</param>
    /// <param name="LeftToRight">Whether to move to the next item, else the previous one.</param>
    /// <param name="StartFromCurrent">Whether to start from the item that has the focus, else from an end.</param>
    /// <param name="Cycle">Whether to continue at the other end.</param>
    /// <param name="ItemCount">The number of items.</param>
    /// <param name="ExtraControl">A control after the items that the navigation passes through, such as the customize menu; null for none.</param>
    private readonly record struct ItemNavigation<T>(T Target, bool LeftToRight, bool StartFromCurrent, bool Cycle, int ItemCount, Control ExtraControl)
        where T : Control;
}
