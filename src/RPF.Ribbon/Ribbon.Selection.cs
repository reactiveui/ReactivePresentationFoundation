// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Ribbon.cs.
using System.Collections.Specialized;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using MS.Internal;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>The tabs of the ribbon: their containers, their selection, the selection by the mouse wheel and the headers of the tabs.</content>
public partial class Ribbon
{
    /// <summary>Selects the first visible tab again, after the selection was cleared.</summary>
    internal void ResetSelection()
    {
        SelectedIndex = -1;
        InitializeSelection();
    }

    /// <summary>Gets the position of a tab in the collection from the position of its header on screen.</summary>
    /// <param name="displayIndex">The position on screen.</param>
    /// <returns>The position in the collection; -1 when no header was arranged there.</returns>
    internal int GetTabIndexForDisplayIndex(int displayIndex) => TabDisplayIndexToIndexMap.TryGetValue(displayIndex, out var index) ? index : -1;

    /// <summary>Gets the position of the header of a tab on screen from the position of the tab in the collection.</summary>
    /// <param name="index">The position in the collection.</param>
    /// <returns>The position on screen; -1 when the header was not arranged.</returns>
    internal int GetTabDisplayIndexForIndex(int index) => TabIndexToDisplayIndexMap.TryGetValue(index, out var displayIndex) ? displayIndex : -1;

    /// <summary>Selects the tab before or after the selected one when the mouse wheel turns, while the ribbon is not minimized.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (!IsMinimized && SelectedIndex >= 0 && (Mouse.Captured == this || Mouse.Captured is null))
        {
            _mouseWheelCumulativeDelta += e.Delta;

            // Slow down the mouse wheel selection by waiting to change the selection until a cumulative delta is attained.
            if (DoubleUtil.GreaterThan(Math.Abs(_mouseWheelCumulativeDelta), MouseWheelSelectionChangeThreshold))
            {
                SelectNeighbourTab(_mouseWheelCumulativeDelta < 0 ? 1 : -1);
                _mouseWheelCumulativeDelta = 0;
            }

            e.Handled = true;
        }

        base.OnPreviewMouseWheel(e);
    }

    /// <summary>Creates a tab as the container of an item.</summary>
    /// <returns>The tab.</returns>
    protected override DependencyObject GetContainerForItemOverride() => new RibbonTab();

    /// <summary>Determines whether an item is its own container: a tab is.</summary>
    /// <param name="item">The item.</param>
    /// <returns>True for a tab.</returns>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is RibbonTab;

    /// <summary>Prepares a tab to show an item. A tab is an items control, which does not take the item properties of the ribbon.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The item.</param>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is ItemsControl childItemsControl)
        {
            // The tab takes these from the ribbon when it is prepared, which is wrong as its items are no tabs.
            var saved = RibbonHelper.CaptureItemProperties(childItemsControl, childItemsControl is HeaderedItemsControl);
            base.PrepareContainerForItemOverride(element, item);
            RibbonHelper.RestoreItemPropertiesTakenFromParent(childItemsControl, this, saved);
        }
        else
        {
            base.PrepareContainerForItemOverride(element, item);
        }

        (element as RibbonTab)?.PrepareRibbonTab();
    }

    /// <summary>Selects a tab when the items change, and keeps the collection of the headers of the tabs in step.</summary>
    /// <param name="e">The change.</param>
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnItemsChanged(e);
        if (e.Action is NotifyCollectionChangedAction.Remove or NotifyCollectionChangedAction.Replace or NotifyCollectionChangedAction.Reset)
        {
            InitializeSelection();
        }

        // Only Move and Remove actions require us to explicitly refresh the header collection, since Add, Replace, and Reset actions already refresh
        // the header collection through container generation.
        var generated = ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated;
        if (!(generated && e.Action == NotifyCollectionChangedAction.Move) && e.Action != NotifyCollectionChangedAction.Remove)
        {
            return;
        }

        RefreshHeaderCollection();
    }

    /// <summary>Keeps a single tab selected, and moves the focus into the popup when the groups of the new tab show in it.</summary>
    /// <param name="e">The change.</param>
    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnSelectionChanged(e);
        if (e.AddedItems is not { Count: > 0 })
        {
            return;
        }

        // Selector.CanSelectMultiple is true by default and is internal. Force single selection by setting the selected item, which makes
        // RibbonTab.IsSelected work appropriately.
        SelectedItem = e.AddedItems[0];
        if (!IsDropDownOpen)
        {
            return;
        }

        // Recapture and focus when selection changes.
        RibbonHelper.AsyncSetFocusAndCapture(this, () => IsDropDownOpen, this, RibbonHelper.TryGetChild(_itemsPresenterPopup));
    }

    /// <summary>Selects the tab whose header is next to the header of the selected tab.</summary>
    /// <param name="step">1 for the header to the right, -1 for the header to the left.</param>
    private void SelectNeighbourTab(int step)
    {
        var displayIndex = GetTabDisplayIndexForIndex(SelectedIndex);
        if (displayIndex < 0)
        {
            return;
        }

        var newSelectedIndex = GetTabIndexForDisplayIndex(displayIndex + step);
        if (newSelectedIndex < 0)
        {
            return;
        }

        SelectedIndex = newSelectedIndex;
        _tabHeaderItemsControl?.ScrollIntoView(SelectedIndex);
    }

    /// <summary>Selects the first visible tab when nothing is selected, preferring a tab that is not contextual.</summary>
    private void InitializeSelection()
    {
        // Select the first tab if nothing is selected.
        if (SelectedIndex >= 0 || Items.IsEmpty)
        {
            return;
        }

        // The first visible tab that is not contextual, else the first visible contextual tab.
        var selectedIndex = GetFirstVisibleTabIndex(true);
        if (selectedIndex < 0)
        {
            selectedIndex = GetFirstVisibleTabIndex(false);
        }

        if (selectedIndex < 0)
        {
            return;
        }

        SelectedIndex = selectedIndex;
    }

    /// <summary>Finds the first visible tab.</summary>
    /// <param name="ignoreContextualTabs">Whether contextual tabs are skipped.</param>
    /// <returns>The position of the tab; -1 when there is none.</returns>
    private int GetFirstVisibleTabIndex(bool ignoreContextualTabs)
    {
        var itemCount = Items.Count;
        for (var i = 0; i < itemCount; i++)
        {
            if (ItemContainerGenerator.ContainerFromIndex(i) is RibbonTab { IsVisible: true } tab && (!tab.IsContextualTab || ignoreContextualTabs))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Gives the tab header items control the headers of the tabs, which has a space for a tab without a header.</summary>
    private void RefreshHeaderCollection()
    {
        var itemCount = Items.Count;
        for (var i = 0; i < itemCount; i++)
        {
            var headerItem = (ItemContainerGenerator.ContainerFromIndex(i) as RibbonTab)?.Header ?? new SingleSpaceObject();
            if (i >= _tabHeaderItemsSource.Count)
            {
                _tabHeaderItemsSource.Add(headerItem);
            }
            else
            {
                _tabHeaderItemsSource[i] = headerItem;
            }
        }

        while (_tabHeaderItemsSource.Count > itemCount)
        {
            _tabHeaderItemsSource.RemoveAt(itemCount);
        }
    }

    /// <summary>Selects the first tab and gives the tab header items control the headers once the tabs are generated.</summary>
    /// <param name="sender">The generator.</param>
    /// <param name="e">The event data.</param>
    private void OnItemContainerGeneratorStatusChanged(object sender, EventArgs e)
    {
        if (ItemContainerGenerator.Status != GeneratorStatus.ContainersGenerated)
        {
            return;
        }

        CoerceValue(IsMinimizedProperty);
        InitializeSelection();
        RefreshHeaderCollection();
    }

    /// <summary>Selects a tab again once the ribbon is visible, as the tabs of a ribbon that started invisible were not visible when it first selected one.</summary>
    /// <param name="sender">The ribbon.</param>
    /// <param name="e">The change.</param>
    private void HandleIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!IsVisible)
        {
            return;
        }

        // A dispatcher operation is used because the tabs might not be visible yet, which is common when the ribbon is hosted in WinForms.
        _ = Dispatcher.BeginInvoke(DispatcherPriority.Normal, (Action)InitializeSelection);
    }

    /// <summary>The header of a tab that has none, which shows as a space.</summary>
    private sealed class SingleSpaceObject
    {
        /// <summary>Gets the text of the header.</summary>
        /// <returns>A space.</returns>
        public override string ToString() => " ";
    }
}
