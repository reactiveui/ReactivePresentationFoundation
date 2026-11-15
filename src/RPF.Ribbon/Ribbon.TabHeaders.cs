// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Ribbon.cs.
using System.Collections.ObjectModel;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Input;
using MS.Internal;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>
/// The members of the ribbon that its tabs, tab headers and the panels of the tab headers call. The ribbon is not ported yet, so these are the
/// smallest faithful versions of the members of WPF; the parts of the ribbon that WPF creates in its template are set from the outside here.
/// </content>
public partial class Ribbon
{
    /// <summary>The number of clicks of a double click.</summary>
    private const int DoubleClickCount = 2;

    /// <summary>The click count of the third click of a series.</summary>
    private const int TripleClickCount = 3;

    /// <summary>Whether the last click on a tab header was on the tab that was already selected.</summary>
    private bool _selectedTabClicked;

    /// <summary>Gets the headers of the tabs, which the tab header items control presents. WPF fills it while the ribbon is created from its template.</summary>
    internal ObservableCollection<object> TabHeaderItemsSource { get; } = [];

    /// <summary>Gets the map from the position of a tab in the collection to the position of its header on screen; the panel of the tab headers fills it while it arranges.</summary>
    internal Dictionary<int, int> TabIndexToDisplayIndexMap { get; } = [];

    /// <summary>Gets the map from the position of a tab header on screen to the position of its tab in the collection; the panel of the tab headers fills it while it arranges.</summary>
    internal Dictionary<int, int> TabDisplayIndexToIndexMap { get; } = [];

    /// <summary>Gets or sets the items control that hosts the tab headers. WPF finds it in the template of the ribbon, which is not ported yet.</summary>
    internal RibbonTabHeaderItemsControl RibbonTabHeaderItemsControl { get; set; }

    /// <summary>Gets or sets the items control that hosts the headers of the contextual tab groups. WPF finds it in the template of the ribbon, which is not ported yet.</summary>
    internal RibbonContextualTabGroupItemsControl ContextualTabGroupItemsControl { get; set; }

    /// <summary>Gets or sets the panel that lays out the title bar. WPF finds it in the template of the ribbon, which is not ported yet.</summary>
    internal RibbonTitlePanel RibbonTitlePanel { get; set; }

    /// <summary>Gives the tabs the new tab header style or template of the ribbon.</summary>
    /// <param name="d">The ribbon.</param>
    /// <param name="e">The change.</param>
    internal static void OnTabHeaderPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ribbon = (Ribbon)d;
        for (var i = 0; i < ribbon.Items.Count; i++)
        {
            (ribbon.ItemContainerGenerator.ContainerFromIndex(i) as RibbonTab)?.NotifyPropertyChanged(e);
        }
    }

    /// <summary>Selects the first visible tab again, after the selection was cleared.</summary>
    internal void ResetSelection()
    {
        SelectedIndex = -1;
        InitializeSelection();
    }

    /// <summary>Selects the tab of a tab header that was clicked, and minimizes, restores or opens the ribbon the way the number of clicks asks for.</summary>
    /// <param name="tabHeader">The tab header that was clicked.</param>
    /// <param name="e">The event data.</param>
    internal void NotifyMouseClickedOnTabHeader(RibbonTabHeader tabHeader, MouseButtonEventArgs e)
    {
        if (RibbonTabHeaderItemsControl is null)
        {
            return;
        }

        if (e.ClickCount == 1)
        {
            HandleSingleClickOnTabHeader(RibbonTabHeaderItemsControl.ItemContainerGenerator.IndexFromContainer(tabHeader));
        }
        else if (e.ClickCount == DoubleClickCount)
        {
            HandleDoubleClickOnTabHeader();
        }
        else if (e.ClickCount == TripleClickCount)
        {
            HandleTripleClickOnTabHeader();
        }
    }

    /// <summary>Gives the headers of the tabs to the collection that the tab header items control presents, which has a space for a tab without a header.</summary>
    internal void RefreshHeaderCollection()
    {
        var itemCount = Items.Count;
        for (var i = 0; i < itemCount; i++)
        {
            var headerItem = (ItemContainerGenerator.ContainerFromIndex(i) as RibbonTab)?.Header ?? new SingleSpaceObject();
            if (i >= TabHeaderItemsSource.Count)
            {
                TabHeaderItemsSource.Add(headerItem);
            }
            else
            {
                TabHeaderItemsSource[i] = headerItem;
            }
        }

        while (TabHeaderItemsSource.Count > itemCount)
        {
            TabHeaderItemsSource.RemoveAt(itemCount);
        }
    }

    /// <summary>Refreshes the headers of the tabs once the tabs are generated, as the header of a tab changed.</summary>
    internal void NotifyTabHeaderChanged()
    {
        if (ItemContainerGenerator.Status != GeneratorStatus.ContainersGenerated)
        {
            return;
        }

        RefreshHeaderCollection();
    }

    /// <summary>Lays out the tab headers again, after the contextual tab group of a tab changed.</summary>
    internal void NotifyTabContextualTabGroupHeaderChanged()
    {
        var headerItemsHost = RibbonTabHeaderItemsControl?.InternalItemsHost;
        if (headerItemsHost is null)
        {
            return;
        }

        headerItemsHost.InvalidateMeasure();
        headerItemsHost.InvalidateArrange();
    }

    /// <summary>Follows the scrolling of the tab headers: the contextual tab groups collapse while they do not fit.</summary>
    /// <param name="oldScrollViewer">The scroll viewer that scrolled the tab headers before.</param>
    /// <param name="newScrollViewer">The scroll viewer that scrolls the tab headers now.</param>
    internal void NotifyTabHeadersScrollOwnerChanged(ScrollViewer oldScrollViewer, ScrollViewer newScrollViewer)
    {
        oldScrollViewer?.ScrollChanged -= OnTabHeadersScrollChanged;
        newScrollViewer?.ScrollChanged += OnTabHeadersScrollChanged;
    }

    /// <summary>Gets the position of a tab in the collection from the position of its header on screen.</summary>
    /// <param name="displayIndex">The position on screen.</param>
    /// <returns>The position in the collection; -1 when no header was arranged there.</returns>
    internal int GetTabIndexForDisplayIndex(int displayIndex) => TabDisplayIndexToIndexMap.TryGetValue(displayIndex, out var index) ? index : -1;

    /// <summary>Gets the position of the header of a tab on screen from the position of the tab in the collection.</summary>
    /// <param name="index">The position in the collection.</param>
    /// <returns>The position on screen; -1 when the header was not arranged.</returns>
    internal int GetTabDisplayIndexForIndex(int index) => TabIndexToDisplayIndexMap.TryGetValue(index, out var displayIndex) ? displayIndex : -1;

    /// <summary>
    /// Handles a single click: it selects the tab of the header, and opens the drop down of a minimized ribbon; a click on the tab that is selected
    /// already toggles the drop down.
    /// </summary>
    /// <param name="index">The position of the header that was clicked.</param>
    private void HandleSingleClickOnTabHeader(int index)
    {
        if (SelectedIndex < 0 || SelectedIndex != index)
        {
            SelectedIndex = index;
            if (IsMinimized)
            {
                IsDropDownOpen = true;
            }

            _selectedTabClicked = false;
            return;
        }

        if (IsMinimized)
        {
            IsDropDownOpen = !IsDropDownOpen;
        }

        _selectedTabClicked = true;
    }

    /// <summary>Handles a double click: on a tab that was clicked while selected, or on a minimized ribbon, it toggles the minimized state.</summary>
    private void HandleDoubleClickOnTabHeader()
    {
        if (!_selectedTabClicked && !IsMinimized)
        {
            _selectedTabClicked = true;
            return;
        }

        IsMinimized = !IsMinimized;
        IsDropDownOpen = false;
        _selectedTabClicked = false;
    }

    /// <summary>Handles a triple click: it toggles the minimized state when the tab was clicked while selected, else it opens the drop down.</summary>
    private void HandleTripleClickOnTabHeader()
    {
        if (!_selectedTabClicked)
        {
            IsDropDownOpen = true;
            return;
        }

        IsMinimized = !IsMinimized;
        IsDropDownOpen = false;
    }

    /// <summary>Selects the first visible tab when nothing is selected, preferring a tab that is not contextual.</summary>
    private void InitializeSelection()
    {
        if (SelectedIndex >= 0 || Items.IsEmpty)
        {
            return;
        }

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
        for (var i = 0; i < Items.Count; i++)
        {
            if (ItemContainerGenerator.ContainerFromIndex(i) is RibbonTab { IsVisible: true } tab && (!tab.IsContextualTab || ignoreContextualTabs))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Collapses the contextual tab groups while the tab headers do not fit.</summary>
    /// <param name="d">The scroll viewer.</param>
    /// <param name="e">The change.</param>
    private void OnTabHeadersScrollChanged(object d, ScrollChangedEventArgs e)
    {
        ContextualTabGroupItemsControl?.ForceCollapse = !DoubleUtil.GreaterThanOrClose(e.ViewportWidth, e.ExtentWidth);
    }

    /// <summary>The header of a tab that has none, which shows as a space.</summary>
    private sealed class SingleSpaceObject
    {
        /// <summary>Gets the text of the header.</summary>
        /// <returns>A space.</returns>
        public override string ToString() => " ";
    }
}
