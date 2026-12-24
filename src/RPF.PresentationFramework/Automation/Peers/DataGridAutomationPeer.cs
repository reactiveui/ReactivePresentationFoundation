// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace System.Windows.Automation.Peers;

/// <summary>
/// Exposes a <see cref="DataGrid"/> to automation clients. RPF has no scrolling host, so the Scroll pattern is not offered
/// and automation events for selection changes are not raised.
/// </summary>
public sealed class DataGridAutomationPeer : ItemsControlAutomationPeer, ISelectionProvider, ITableProvider
{
    /// <summary>Initializes a new instance of the <see cref="DataGridAutomationPeer"/> class.</summary>
    /// <param name="owner">The grid.</param>
    public DataGridAutomationPeer(DataGrid owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    int IGridProvider.ColumnCount => OwningDataGrid.Columns.Count;

    /// <inheritdoc/>
    int IGridProvider.RowCount => OwningDataGrid.Items.Count;

    /// <inheritdoc/>
    bool ISelectionProvider.CanSelectMultiple => OwningDataGrid.SelectionMode == DataGridSelectionMode.Extended;

    /// <inheritdoc/>
    bool ISelectionProvider.IsSelectionRequired => false;

    /// <inheritdoc/>
    RowOrColumnMajor ITableProvider.RowOrColumnMajor => RowOrColumnMajor.RowMajor;

    /// <summary>Gets a value indicating whether this grid belongs to a requested window automation tree.</summary>
    internal bool HasConnectedRoot => Window.GetWindow(OwningDataGrid) is { HasConnectedAutomationRoot: true }
        && ReferenceEquals(FromElement(OwningDataGrid), this);

    /// <summary>Gets the grid.</summary>
    private DataGrid OwningDataGrid => (DataGrid)Owner;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface is PatternInterface.Grid or PatternInterface.Selection or PatternInterface.Table ? this : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    IRawElementProviderSimple? IGridProvider.GetItem(int row, int column)
    {
        var grid = OwningDataGrid;
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        ArgumentOutOfRangeException.ThrowIfNegative(column);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(row, grid.Items.Count);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(column, grid.Columns.Count);
        return HasConnectedRoot && FindOrCreateItemAutomationPeer(grid.Items[row]!) is DataGridItemAutomationPeer item
            ? ProviderFromPeer(item.GetOrCreateCellItemPeer(grid.Columns[column]))
            : null;
    }

    /// <inheritdoc/>
    IRawElementProviderSimple[] ISelectionProvider.GetSelection()
    {
        var grid = OwningDataGrid;
        var selected = new List<IRawElementProviderSimple>();
        if (grid.SelectionUnit != DataGridSelectionUnit.FullRow)
        {
            AddSelectedCells(grid, selected);
        }

        if (grid.SelectionUnit != DataGridSelectionUnit.Cell)
        {
            AddSelectedRows(grid, selected);
        }

        return [.. selected];
    }

    /// <inheritdoc/>
    IRawElementProviderSimple[] ITableProvider.GetColumnHeaders()
    {
        var grid = OwningDataGrid;
        if ((grid.HeadersVisibility & DataGridHeadersVisibility.Column) == 0
            || grid.ColumnHeadersPresenter is not { } headersPresenter
            || UIElementAutomationPeer.CreatePeerForElement(headersPresenter) is not DataGridColumnHeadersPresenterAutomationPeer presenter)
        {
            return [];
        }

        var headers = new List<IRawElementProviderSimple>(grid.Columns.Count);
        foreach (var column in grid.Columns)
        {
            if (presenter.FindOrCreateItemAutomationPeer(column) is { } peer && ProviderFromPeer(peer) is { } provider)
            {
                headers.Add(provider);
            }
        }

        return [.. headers];
    }

    /// <inheritdoc/>
    IRawElementProviderSimple[] ITableProvider.GetRowHeaders()
    {
        var grid = OwningDataGrid;
        var headers = new List<IRawElementProviderSimple>();
        if ((grid.HeadersVisibility & DataGridHeadersVisibility.Row) == 0)
        {
            return [];
        }

        foreach (var item in grid.Items)
        {
            if (item is not null && FindOrCreateItemAutomationPeer(item) is DataGridItemAutomationPeer peer
                && peer.RowHeaderAutomationPeer is { } header && ProviderFromPeer(header) is { } provider)
            {
                headers.Add(provider);
            }
        }

        return [.. headers];
    }

    /// <inheritdoc/>
    protected override ItemAutomationPeer? CreateItemAutomationPeer(object item) => new DataGridItemAutomationPeer(item, this);

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = base.GetChildrenCore();
        var grid = OwningDataGrid;
        if ((grid.HeadersVisibility & DataGridHeadersVisibility.Column) != 0
            && grid.ColumnHeadersPresenter is { IsVisible: true } headers
            && CreatePeerForElement(headers) is { } presenter)
        {
            children.Insert(0, presenter);
        }

        return children;
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.DataGrid;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => Owner.GetType().Name;

    /// <summary>Adds the providers of the selected cells.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="selected">The list to extend.</param>
    private void AddSelectedCells(DataGrid grid, List<IRawElementProviderSimple> selected)
    {
        foreach (var info in grid.SelectedCells)
        {
            if (info.Item is { } item && info.Column is { } column
                && FindOrCreateItemAutomationPeer(item) is DataGridItemAutomationPeer peer
                && ProviderFromPeer(peer.GetOrCreateCellItemPeer(column)) is { } provider)
            {
                selected.Add(provider);
            }
        }
    }

    /// <summary>Adds the providers of the selected rows.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="selected">The list to extend.</param>
    private void AddSelectedRows(DataGrid grid, List<IRawElementProviderSimple> selected)
    {
        foreach (var item in grid.SelectedItems)
        {
            if (item is not null && FindOrCreateItemAutomationPeer(item) is { } peer && ProviderFromPeer(peer) is { } provider)
            {
                selected.Add(provider);
            }
        }
    }
}
