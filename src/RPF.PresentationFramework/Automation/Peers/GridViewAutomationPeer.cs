// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Media;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="GridView"/> to automation clients as a table.</summary>
public class GridViewAutomationPeer : IViewAutomationPeer, ITableProvider
{
    /// <summary>Stores the view.</summary>
    private readonly GridView _owner;

    /// <summary>Stores the list view that shows the view.</summary>
    private readonly ListView _listView;

    /// <summary>Stores the number of items when the row count was last reported.</summary>
    private int _oldItemsCount;

    /// <summary>Stores the number of columns when the column count was last reported.</summary>
    private int _oldColumnsCount;

    /// <summary>Initializes a new instance of the <see cref="GridViewAutomationPeer"/> class.</summary>
    /// <param name="owner">The grid view.</param>
    /// <param name="listview">The list view that shows the grid view.</param>
    public GridViewAutomationPeer(GridView owner, ListView listview)
    {
        _owner = owner ?? throw new ArgumentNullException(nameof(owner));
        _listView = listview ?? throw new ArgumentNullException(nameof(listview));
        _oldColumnsCount = owner.Columns.Count;
        _oldItemsCount = listview.Items.Count;
        ((INotifyCollectionChanged)owner.Columns).CollectionChanged += OnColumnCollectionChanged;
    }

    /// <inheritdoc/>
    RowOrColumnMajor ITableProvider.RowOrColumnMajor => RowOrColumnMajor.RowMajor;

    /// <inheritdoc/>
    int IGridProvider.ColumnCount => _owner.HeaderRowPresenter?.ActualColumnHeaders.Count ?? _owner.Columns.Count;

    /// <inheritdoc/>
    int IGridProvider.RowCount => _listView.Items.Count;

    /// <summary>Finds the first descendant visual of a type.</summary>
    /// <param name="parent">The visual to search below.</param>
    /// <param name="type">The type to find.</param>
    /// <returns>The first matching descendant, or null.</returns>
    internal static Visual? FindVisualByType(Visual? parent, Type type)
    {
        if (parent is null)
        {
            return null;
        }

        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            var visual = (Visual?)VisualTreeHelper.GetChild(parent, i);
            if (visual is not null && !type.IsInstanceOfType(visual))
            {
                visual = FindVisualByType(visual, type);
            }

            if (visual is not null)
            {
                return visual;
            }
        }

        return null;
    }

    /// <inheritdoc/>
    IRawElementProviderSimple[] ITableProvider.GetColumnHeaders()
    {
        if (_owner.HeaderRowPresenter is not { } presenter || UIElementAutomationPeer.FromElement(_listView) is not ListViewAutomationPeer listPeer)
        {
            return [];
        }

        var providers = new List<IRawElementProviderSimple>(presenter.ActualColumnHeaders.Count);
        foreach (var header in presenter.ActualColumnHeaders)
        {
            if (UIElementAutomationPeer.CreatePeerForElement(header) is { } peer && listPeer.Wrap(peer) is { } provider)
            {
                providers.Add(provider);
            }
        }

        return [.. providers];
    }

    /// <inheritdoc/>
    IRawElementProviderSimple[] ITableProvider.GetRowHeaders() => [];

    /// <inheritdoc/>
    IRawElementProviderSimple IGridProvider.GetItem(int row, int column)
    {
        var grid = (IGridProvider)this;
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(row, grid.RowCount);
        ArgumentOutOfRangeException.ThrowIfNegative(column);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(column, grid.ColumnCount);
        if (FindContainer(row) is not { } item
            || UIElementAutomationPeer.FromElement(_listView) is not ListViewAutomationPeer listPeer
            || UIElementAutomationPeer.FromElement(item) is not { } itemPeer)
        {
            return null!;
        }

        var cells = (itemPeer.EventsSource ?? itemPeer).GetChildren();
        return cells.Count > column ? listPeer.Wrap(cells[column])! : null!;
    }

    /// <inheritdoc/>
    AutomationControlType IViewAutomationPeer.GetAutomationControlType() => AutomationControlType.DataGrid;

    /// <inheritdoc/>
    object? IViewAutomationPeer.GetPattern(PatternInterface patternInterface) => patternInterface is PatternInterface.Grid or PatternInterface.Table ? this : null;

    /// <inheritdoc/>
    List<AutomationPeer> IViewAutomationPeer.GetChildren(List<AutomationPeer> children)
    {
        if (_owner.HeaderRowPresenter is { } presenter && UIElementAutomationPeer.CreatePeerForElement(presenter) is { } peer)
        {
            children.Insert(0, peer);
        }

        return children;
    }

    /// <inheritdoc/>
    ItemAutomationPeer? IViewAutomationPeer.CreateItemAutomationPeer(object item) =>
        UIElementAutomationPeer.FromElement(_listView) is ListViewAutomationPeer listPeer ? new GridViewItemAutomationPeer(item, listPeer) : null;

    /// <inheritdoc/>
    void IViewAutomationPeer.ItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        if (UIElementAutomationPeer.FromElement(_listView) is { } peer && _oldItemsCount != _listView.Items.Count)
        {
            peer.RaisePropertyChangedEvent(GridPatternIdentifiers.RowCountProperty, _oldItemsCount, _listView.Items.Count);
        }

        _oldItemsCount = _listView.Items.Count;
    }

    /// <inheritdoc/>
    void IViewAutomationPeer.ViewDetached() => ((INotifyCollectionChanged)_owner.Columns).CollectionChanged -= OnColumnCollectionChanged;

    /// <summary>Gets the item container of a row, scrolling the row into view when it has no container yet.</summary>
    /// <param name="row">The index of the row.</param>
    /// <returns>The container, or null.</returns>
    private ListViewItem? FindContainer(int row)
    {
        if (_listView.ItemContainerGenerator.ContainerFromIndex(row) is ListViewItem container)
        {
            return container;
        }

        if (_listView.ItemsHostPanel is not VirtualizingPanel panel)
        {
            return null;
        }

        panel.BringIndexIntoViewPublic(row);
        _listView.UpdateLayout();
        return _listView.ItemContainerGenerator.ContainerFromIndex(row) as ListViewItem;
    }

    /// <summary>Invalidates the row peers.</summary>
    /// <param name="sender">The column collection.</param>
    /// <param name="e">The change description.</param>
    private void OnColumnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (UIElementAutomationPeer.FromElement(_listView) is not { } listPeer)
        {
            return;
        }

        if (_oldColumnsCount != _owner.Columns.Count)
        {
            listPeer.RaisePropertyChangedEvent(GridPatternIdentifiers.ColumnCountProperty, _oldColumnsCount, _owner.Columns.Count);
        }

        _oldColumnsCount = _owner.Columns.Count;

        foreach (var child in listPeer.GetChildren())
        {
            child.InvalidatePeer();
        }
    }
}
