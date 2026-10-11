// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Ribbon.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Input;
using MS.Internal;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>The headers of the tabs: the clicks on them, the layout of the strip they are in and its scrolling.</content>
public partial class Ribbon
{
    /// <summary>The number of clicks of a double click.</summary>
    private const int DoubleClickCount = 2;

    /// <summary>The click count of the third click of a series.</summary>
    private const int TripleClickCount = 3;

    /// <summary>Selects the tab of a tab header that was clicked, and minimizes, restores or opens the ribbon the way the number of clicks asks for.</summary>
    /// <param name="tabHeader">The tab header that was clicked.</param>
    /// <param name="e">The event data.</param>
    internal void NotifyMouseClickedOnTabHeader(RibbonTabHeader tabHeader, MouseButtonEventArgs e)
    {
        if (_tabHeaderItemsControl is null)
        {
            return;
        }

        var index = _tabHeaderItemsControl.ItemContainerGenerator.IndexFromContainer(tabHeader);
        if (e.ClickCount == 1)
        {
            HandleSingleClickOnTabHeader(index);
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
        var headerItemsHost = _tabHeaderItemsControl?.InternalItemsHost;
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

    /// <summary>Lets the panels of the headers draw again with the new border brush of the ribbon.</summary>
    /// <param name="d">The ribbon.</param>
    /// <param name="e">The change.</param>
    private static void OnBorderBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ribbon = (Ribbon)d;
        (ribbon._tabHeaderItemsControl?.InternalItemsHost as RibbonTabHeadersPanel)?.OnNotifyRibbonBorderBrushChanged();
        (ribbon._groupHeaderItemsControl?.InternalItemsHost as RibbonContextualTabGroupsPanel)?.OnNotifyRibbonBorderBrushChanged();
    }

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

    /// <summary>Collapses the contextual tab groups while the tab headers do not fit.</summary>
    /// <param name="d">The scroll viewer.</param>
    /// <param name="e">The change.</param>
    private void OnTabHeadersScrollChanged(object d, ScrollChangedEventArgs e)
    {
        // When scrollbars appear for the tab headers, the contextual tab groups collapse.
        ContextualTabGroupItemsControl?.ForceCollapse = !DoubleUtil.GreaterThanOrClose(e.ViewportWidth, e.ExtentWidth);
    }
}
