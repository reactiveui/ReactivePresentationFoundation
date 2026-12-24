// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace System.Windows.Automation.Peers;

/// <summary>
/// Exposes a data item (a row) of a <see cref="DataGrid"/> to automation clients.
/// <see cref="IItemContainerProvider.FindItemByProperty"/> supports name, automation ID, control type and selection searches, or property ID zero for the next cell.
/// </summary>
public sealed class DataGridItemAutomationPeer : ItemAutomationPeer, IInvokeProvider, IScrollItemProvider, ISelectionItemProvider, ISelectionProvider, IItemContainerProvider
{
    /// <summary>The supported control type property.</summary>
    private const int ControlTypePropertyId = 30_003;

    /// <summary>The supported name property.</summary>
    private const int NamePropertyId = 30_005;

    /// <summary>The supported automation ID property.</summary>
    private const int AutomationIdPropertyId = 30_011;

    /// <summary>The supported selection property.</summary>
    private const int IsSelectedPropertyId = 30_079;

    /// <summary>The UI Automation control type identifier base.</summary>
    private const int ControlTypeBase = 50_000;

    /// <summary>Stores the peers of the cells by column.</summary>
    private readonly Dictionary<DataGridColumn, DataGridCellItemAutomationPeer> _cellPeers = [];

    /// <summary>Stores the peer of the grid.</summary>
    private readonly DataGridAutomationPeer _dataGridPeer;

    /// <summary>Initializes a new instance of the <see cref="DataGridItemAutomationPeer"/> class.</summary>
    /// <param name="item">The data item.</param>
    /// <param name="dataGridPeer">The peer of the grid.</param>
    public DataGridItemAutomationPeer(object item, DataGridAutomationPeer dataGridPeer)
        : base(item, dataGridPeer)
    {
        ArgumentNullException.ThrowIfNull(dataGridPeer);
        _dataGridPeer = dataGridPeer;
    }

    /// <inheritdoc/>
    bool ISelectionItemProvider.IsSelected => Item is { } item && OwningDataGrid.SelectedItems.Contains(item);

    /// <inheritdoc/>
    IRawElementProviderSimple ISelectionItemProvider.SelectionContainer => ProviderFromPeer(_dataGridPeer)!;

    /// <inheritdoc/>
    bool ISelectionProvider.CanSelectMultiple => OwningDataGrid.SelectionMode == DataGridSelectionMode.Extended;

    /// <inheritdoc/>
    bool ISelectionProvider.IsSelectionRequired => false;

    /// <summary>Gets the peer of the row header, or null when it is hidden or the row is not realized.</summary>
    internal AutomationPeer? RowHeaderAutomationPeer => GetWrapperPeer() is DataGridRowAutomationPeer row ? row.RowHeaderAutomationPeer : null;

    /// <summary>Gets the grid.</summary>
    private DataGrid OwningDataGrid => (DataGrid)_dataGridPeer.Owner;

    /// <summary>Gets a value indicating whether the connected grid owns this row peer.</summary>
    private bool IsConnectedRow => Item is { } item && _dataGridPeer.ItemPeers.TryGetValue(item, out var owner)
        && ReferenceEquals(owner, this) && _dataGridPeer.HasConnectedRoot;

    /// <summary>Gets a value indicating whether whole rows can be selected.</summary>
    private bool IsRowSelectionUnit => OwningDataGrid.SelectionUnit is DataGridSelectionUnit.FullRow or DataGridSelectionUnit.CellOrRowHeader;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface switch
    {
        PatternInterface.Invoke when !OwningDataGrid.IsReadOnly => this,
        PatternInterface.ScrollItem or PatternInterface.Selection or PatternInterface.ItemContainer => this,
        PatternInterface.SelectionItem when IsRowSelectionUnit => this,
        _ => base.GetPattern(patternInterface),
    };

    /// <inheritdoc/>
    IRawElementProviderSimple? IItemContainerProvider.FindItemByProperty(IRawElementProviderSimple? startAfter, int propertyId, object? value)
    {
        ResetChildrenCache();
        if (!IsSearchPropertySupported(propertyId))
        {
            throw new ArgumentException("The property is not supported for finding cells.");
        }

        // A manually constructed row may share the wrapper's children without belonging to the provider tree.
        if (!IsConnectedRow)
        {
            return null;
        }

        var columns = OwningDataGrid.Columns;
        var start = 0;
        if (startAfter is not null && PeerFromProvider(startAfter) is DataGridCellItemAutomationPeer previous)
        {
            start = columns.IndexOf(previous.Column) + 1;
            if (start == 0 || start == columns.Count)
            {
                return null;
            }
        }

        for (var index = start; index < columns.Count; index++)
        {
            var peer = GetOrCreateCellItemPeer(columns[index]);
            if (MatchesSearch(peer, propertyId, value))
            {
                return ProviderFromPeer(peer);
            }
        }

        return null;
    }

    /// <inheritdoc/>
    void IInvokeProvider.Invoke()
    {
        EnsureEnabled();
        if (Item is not { } item)
        {
            throw new ElementNotAvailableException();
        }

        var grid = OwningDataGrid;
        var success = false;
        if (((IEditableCollectionView)grid.Items).CurrentEditItem == item)
        {
            success = grid.CommitEdit();
        }
        else if (grid.Columns.Count > 0)
        {
            grid.SetCellSelected(new(item, grid.Columns[0]), true, false);
            success = grid.BeginEdit();
        }

        DataGridCellItemAutomationPeer.ThrowIfFailed(success, "The row could not be edited.");
    }

    /// <inheritdoc/>
    void IScrollItemProvider.ScrollIntoView()
    {
        if (Item is not { } item)
        {
            return;
        }

        OwningDataGrid.ScrollIntoView(item);
    }

    /// <inheritdoc/>
    void ISelectionItemProvider.Select()
    {
        EnsureRowSelection();
        OwningDataGrid.SelectedItem = Item;
    }

    /// <inheritdoc/>
    void ISelectionItemProvider.AddToSelection()
    {
        EnsureRowSelection();
        var grid = OwningDataGrid;
        if (Item is not { } item || grid.SelectedItems.Contains(item))
        {
            return;
        }

        if (grid.SelectionMode == DataGridSelectionMode.Single && grid.SelectedItems.Count > 0)
        {
            throw new InvalidOperationException("The grid does not allow more than one selected row.");
        }

        if (!grid.Items.Contains(item))
        {
            return;
        }

        _ = grid.SelectedItems.Add(item);
    }

    /// <inheritdoc/>
    void ISelectionItemProvider.RemoveFromSelection()
    {
        EnsureRowSelection();
        if (Item is not { } item || !OwningDataGrid.SelectedItems.Contains(item))
        {
            return;
        }

        OwningDataGrid.SelectedItems.Remove(item);
    }

    /// <inheritdoc/>
    IRawElementProviderSimple[] ISelectionProvider.GetSelection()
    {
        var grid = OwningDataGrid;
        var selected = new List<IRawElementProviderSimple>();
        foreach (var info in grid.SelectedCells)
        {
            if (Equals(info.Item, Item) && info.Column is { } column && ProviderFromPeer(GetOrCreateCellItemPeer(column)) is { } provider)
            {
                selected.Add(provider);
            }
        }

        return [.. selected];
    }

    /// <summary>Gets the peer of the cell in a column, creating it when needed.</summary>
    /// <param name="column">The column.</param>
    /// <returns>The cell peer.</returns>
    internal DataGridCellItemAutomationPeer GetOrCreateCellItemPeer(DataGridColumn column)
    {
        ref var peer = ref CollectionsMarshal.GetValueRefOrAddDefault(_cellPeers, column, out _);
        return peer ??= new(Item!, column) { OwningItemPeer = this };
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.DataItem;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => GetWrapperPeer()?.GetClassName() ?? nameof(DataGridRow);

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        if (GetWrapperPeer() is not { } wrapper)
        {
            return [];
        }

        if (ReferenceEquals(wrapper.EventsSource, this))
        {
            wrapper.ResetChildrenCache();
        }

        return wrapper.GetChildren();
    }

    /// <inheritdoc/>
    protected override AutomationPeer? GetPeerFromPointCore(Point point) =>
        !IsOffscreen() && RowHeaderAutomationPeer?.GetPeerFromPoint(point) is { } found ? found : base.GetPeerFromPointCore(point);

    /// <summary>Determines whether the property supports item search.</summary>
    /// <param name="propertyId">The property identifier.</param>
    /// <returns>Whether search supports the property.</returns>
    private static bool IsSearchPropertySupported(int propertyId) =>
        propertyId is 0 or ControlTypePropertyId or NamePropertyId or AutomationIdPropertyId or IsSelectedPropertyId;

    /// <summary>Matches an unfiltered search or an available cell property.</summary>
    /// <param name="peer">The candidate cell.</param>
    /// <param name="propertyId">The property identifier, or zero for any cell.</param>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the cell matches.</returns>
    private static bool MatchesSearch(DataGridCellItemAutomationPeer peer, int propertyId, object? value) =>
        propertyId == 0 || (TryReadSearchProperty(peer, propertyId, out var current) && Equals(value, current));

    /// <summary>Reads a searchable property when the cell is available.</summary>
    /// <param name="peer">The cell peer.</param>
    /// <param name="propertyId">The property identifier.</param>
    /// <param name="value">The property value.</param>
    /// <returns>Whether the property was available.</returns>
    private static bool TryReadSearchProperty(DataGridCellItemAutomationPeer peer, int propertyId, out object? value)
    {
        try
        {
            value = propertyId switch
            {
                ControlTypePropertyId => ControlTypeBase + (int)peer.GetAutomationControlType(),
                NamePropertyId => peer.GetName(),
                AutomationIdPropertyId => peer.GetAutomationId(),
                IsSelectedPropertyId => (peer.GetPattern(PatternInterface.SelectionItem) as ISelectionItemProvider)?.IsSelected,
                _ => null,
            };

            return true;
        }
        catch (ElementNotAvailableException)
        {
            value = null;
            return false;
        }
    }

    /// <summary>Throws when the grid is disabled.</summary>
    private void EnsureEnabled()
    {
        if (_dataGridPeer.IsEnabled())
        {
            return;
        }

        throw new ElementNotEnabledException();
    }

    /// <summary>Throws when rows cannot be selected, then when the grid is disabled.</summary>
    private void EnsureRowSelection()
    {
        if (!IsRowSelectionUnit)
        {
            throw new InvalidOperationException("A row cannot be selected when cells are selected.");
        }

        EnsureEnabled();
    }
}
