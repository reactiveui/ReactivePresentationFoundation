// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace System.Windows.Automation.Peers;

/// <summary>
/// Exposes a cell of a <see cref="DataGrid"/> to automation clients, also while the cell is not realized.
/// The Value pattern writes through <see cref="DataGridColumn.OnPastingCellClipboardContent(object, object)"/>.
/// </summary>
public sealed class DataGridCellItemAutomationPeer : AutomationPeer, ITableItemProvider, IInvokeProvider, IScrollItemProvider,
    ISelectionItemProvider, IValueProvider, IVirtualizedItemProvider
{
    /// <summary>The position in a set, and the size of a set, that the cell does not report.</summary>
    private const int UnsetSetValue = -1;

    /// <summary>Stores the data item of the row.</summary>
    private readonly WeakReference<object> _item;

    /// <summary>Stores the column.</summary>
    private readonly DataGridColumn _column;

    /// <summary>Initializes a new instance of the <see cref="DataGridCellItemAutomationPeer"/> class.</summary>
    /// <param name="item">The data item of the row.</param>
    /// <param name="dataGridColumn">The column.</param>
    public DataGridCellItemAutomationPeer(object item, DataGridColumn dataGridColumn)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(dataGridColumn);
        _item = new(item);
        _column = dataGridColumn;
    }

    /// <inheritdoc/>
    int IGridItemProvider.Row => OwningDataGrid?.Items.IndexOf(Item) ?? -1;

    /// <inheritdoc/>
    int IGridItemProvider.Column => OwningDataGrid?.Columns.IndexOf(_column) ?? -1;

    /// <inheritdoc/>
    int IGridItemProvider.RowSpan => 1;

    /// <inheritdoc/>
    int IGridItemProvider.ColumnSpan => 1;

    /// <inheritdoc/>
    IRawElementProviderSimple IGridItemProvider.ContainingGrid => ContainingGrid;

    /// <inheritdoc/>
    bool ISelectionItemProvider.IsSelected => OwningDataGrid is { } grid && Item is { } item && grid.SelectedCells.Contains(new(item, _column));

    /// <inheritdoc/>
    IRawElementProviderSimple ISelectionItemProvider.SelectionContainer => ContainingGrid;

    /// <inheritdoc/>
    bool IValueProvider.IsReadOnly => IsReadOnly;

    /// <inheritdoc/>
    string IValueProvider.Value => Item is { } item ? _column.OnCopyingCellClipboardContent(item)?.ToString() ?? string.Empty : string.Empty;

    /// <summary>Gets the data item of the row.</summary>
    internal object? Item => _item.TryGetTarget(out var item) ? item : null;

    /// <summary>Gets the column.</summary>
    internal DataGridColumn Column => _column;

    /// <summary>Gets or sets the peer of the row that contains the cell.</summary>
    internal DataGridItemAutomationPeer? OwningItemPeer { get; set; }

    /// <summary>Gets the grid that contains the cell.</summary>
    private DataGrid? OwningDataGrid => OwningItemPeer?.ItemsControlAutomationPeer.Owner as DataGrid;

    /// <summary>Gets the realized cell, or null when it is virtualized.</summary>
    private DataGridCell? OwningCell => OwningDataGrid?.RowFromItem(Item)?.TryGetCell(_column);

    /// <summary>Gets the peer of the realized cell.</summary>
    private AutomationPeer? OwningCellPeer => OwningCell is { } cell ? UIElementAutomationPeer.CreatePeerForElement(cell) : null;

    /// <summary>Gets a value indicating whether the cell cannot be edited.</summary>
    private bool IsReadOnly => OwningDataGrid is not { } grid || grid.IsReadOnly || _column.IsReadOnly;

    /// <summary>Gets a value indicating whether the grid selects single cells.</summary>
    private bool IsCellSelectionUnit => OwningDataGrid is { SelectionUnit: not DataGridSelectionUnit.FullRow };

    /// <summary>Gets the provider of the grid.</summary>
    private IRawElementProviderSimple ContainingGrid => ProviderFromPeer(OwningItemPeer!.ItemsControlAutomationPeer)!;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface switch
    {
        PatternInterface.Invoke when !IsReadOnly => this,
        PatternInterface.SelectionItem when IsCellSelectionUnit => this,
        PatternInterface.ScrollItem or PatternInterface.GridItem or PatternInterface.TableItem or PatternInterface.Value => this,
        PatternInterface.VirtualizedItem when OwningCellPeer is null => this,
        _ => null,
    };

    /// <inheritdoc/>
    void IInvokeProvider.Invoke()
    {
        if (IsReadOnly)
        {
            return;
        }

        EnsureEnabled();
        var grid = OwningDataGrid!;
        if (Item is not { } item)
        {
            throw new ElementNotAvailableException();
        }

        if (OwningCell is null)
        {
            grid.ScrollIntoView(item, _column);
        }

        if (OwningCell is not { } cell)
        {
            throw new InvalidOperationException("The cell could not be edited.");
        }

        if (cell.IsEditing)
        {
            return;
        }

        grid.SetCellSelected(new(item, _column), true, false);
        ThrowIfFailed(grid.BeginEdit(), "The cell could not be edited.");
    }

    /// <inheritdoc/>
    void IScrollItemProvider.ScrollIntoView()
    {
        if (Item is not { } item)
        {
            return;
        }

        OwningDataGrid?.ScrollIntoView(item, _column);
    }

    /// <inheritdoc/>
    void IVirtualizedItemProvider.Realize() => ((IScrollItemProvider)this).ScrollIntoView();

    /// <inheritdoc/>
    void ISelectionItemProvider.Select() => ChangeSelection(true, false);

    /// <inheritdoc/>
    void ISelectionItemProvider.AddToSelection() => ChangeSelection(true, true);

    /// <inheritdoc/>
    void ISelectionItemProvider.RemoveFromSelection() => ChangeSelection(false, true);

    /// <inheritdoc/>
    void IValueProvider.SetValue(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (IsReadOnly)
        {
            throw new ElementNotEnabledException();
        }

        EnsureEnabled();
        if (Item is not { } item)
        {
            throw new ElementNotAvailableException();
        }

        _column.OnPastingCellClipboardContent(item, value);
    }

    /// <inheritdoc/>
    IRawElementProviderSimple[] ITableItemProvider.GetColumnHeaderItems()
    {
        var presenter = OwningDataGrid is { ColumnHeadersPresenter: { } headers } grid && (grid.HeadersVisibility & DataGridHeadersVisibility.Column) != 0
            ? UIElementAutomationPeer.CreatePeerForElement(headers) as DataGridColumnHeadersPresenterAutomationPeer
            : null;
        return presenter?.FindOrCreateItemAutomationPeer(_column) is { } header ? [ProviderFromPeer(header)!] : [];
    }

    /// <inheritdoc/>
    IRawElementProviderSimple[] ITableItemProvider.GetRowHeaderItems() =>
        OwningItemPeer?.RowHeaderAutomationPeer is { } header && ProviderFromPeer(header) is { } provider ? [provider] : [];

    /// <summary>Throws when an operation did not succeed.</summary>
    /// <param name="success">Whether the operation succeeded.</param>
    /// <param name="message">The message of the exception.</param>
    internal static void ThrowIfFailed(bool success, string message)
    {
        if (success)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <inheritdoc/>
    internal override AutomationPeer? ResolveParent() => OwningItemPeer;

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Custom;

    /// <inheritdoc/>
    protected override string GetLocalizedControlTypeCore() => "data item";

    /// <inheritdoc/>
    protected override string GetClassNameCore() => Read(static peer => peer.GetClassName(), string.Empty);

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        var name = OwningCellPeer?.GetName();
        return string.IsNullOrEmpty(name) ? $"Item: {Item}, Column DisplayIndex: {_column.DisplayIndex}" : name;
    }

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore() => OwningCellPeer?.GetChildren() ?? [];

    /// <inheritdoc/>
    protected override string GetAcceleratorKeyCore() => Read(static peer => peer.GetAcceleratorKey(), string.Empty);

    /// <inheritdoc/>
    protected override string GetAccessKeyCore() => Read(static peer => peer.GetAccessKey(), string.Empty);

    /// <inheritdoc/>
    protected override string GetAutomationIdCore() => Read(static peer => peer.GetAutomationId(), string.Empty);

    /// <inheritdoc/>
    protected override Rect GetBoundingRectangleCore() => Read(static peer => peer.GetBoundingRectangle(), default);

    /// <inheritdoc/>
    protected override Point GetClickablePointCore() => Read(static peer => peer.GetClickablePoint(), new(double.NaN, double.NaN));

    /// <inheritdoc/>
    protected override string GetHelpTextCore() => Read(static peer => peer.GetHelpText(), string.Empty);

    /// <inheritdoc/>
    protected override string GetItemStatusCore() => Read(static peer => peer.GetItemStatus(), string.Empty);

    /// <inheritdoc/>
    protected override string GetItemTypeCore() => Read(static peer => peer.GetItemType(), string.Empty);

    /// <inheritdoc/>
    protected override AutomationPeer? GetLabeledByCore() => Read(static peer => peer.GetLabeledBy(), null);

    /// <inheritdoc/>
    protected override AutomationOrientation GetOrientationCore() => Read(static peer => peer.GetOrientation(), AutomationOrientation.None);

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore() => Read(static peer => peer.HasKeyboardFocus(), false);

    /// <inheritdoc/>
    protected override AutomationHeadingLevel GetHeadingLevelCore() => Read(static peer => peer.GetHeadingLevel(), AutomationHeadingLevel.None);

    /// <inheritdoc/>
    protected override AutomationLiveSetting GetLiveSettingCore() => Read(static peer => peer.GetLiveSetting(), AutomationLiveSetting.Off);

    /// <inheritdoc/>
    protected override int GetPositionInSetCore() => Read(static peer => peer.GetPositionInSet(), UnsetSetValue);

    /// <inheritdoc/>
    protected override int GetSizeOfSetCore() => Read(static peer => peer.GetSizeOfSet(), UnsetSetValue);

    /// <inheritdoc/>
    protected override bool IsContentElementCore() => OwningCellPeer?.IsContentElement() ?? true;

    /// <inheritdoc/>
    protected override bool IsDialogCore() => Read(static peer => peer.IsDialog(), false);

    /// <inheritdoc/>
    protected override bool IsControlElementCore() => OwningCellPeer?.IsControlElement() ?? true;

    /// <inheritdoc/>
    protected override bool IsEnabledCore() => Read(static peer => peer.IsEnabled(), true);

    /// <inheritdoc/>
    protected override bool IsKeyboardFocusableCore() => Read(static peer => peer.IsKeyboardFocusable(), false);

    /// <inheritdoc/>
    protected override bool IsOffscreenCore() => Read(static peer => peer.IsOffscreen(), true);

    /// <inheritdoc/>
    protected override bool IsPasswordCore() => Read(static peer => peer.IsPassword(), false);

    /// <inheritdoc/>
    protected override bool IsRequiredForFormCore() => Read(static peer => peer.IsRequiredForForm(), false);

    /// <inheritdoc/>
    protected override void SetFocusCore()
    {
        if (OwningCellPeer is not { } peer)
        {
            throw new ElementNotAvailableException();
        }

        peer.SetFocus();
    }

    /// <summary>Reads a value from the peer of the realized cell.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="read">The reader.</param>
    /// <param name="fallback">The value to return for a cell that is not realized.</param>
    /// <returns>The value.</returns>
    private T Read<T>(Func<AutomationPeer, T> read, T fallback)
    {
        return OwningCellPeer is { } peer ? read(peer) : fallback;
    }

    /// <summary>Throws when the grid is disabled.</summary>
    private void EnsureEnabled()
    {
        if (OwningItemPeer?.ItemsControlAutomationPeer.IsEnabled() == true)
        {
            return;
        }

        throw new ElementNotEnabledException();
    }

    /// <summary>Selects or unselects the cell.</summary>
    /// <param name="selected">True to select.</param>
    /// <param name="additive">True to keep other selected cells.</param>
    private void ChangeSelection(bool selected, bool additive)
    {
        if (!IsCellSelectionUnit)
        {
            throw new InvalidOperationException("A cell cannot be selected when whole rows are selected.");
        }

        EnsureEnabled();
        if (Item is not { } item)
        {
            throw new ElementNotAvailableException();
        }

        var grid = OwningDataGrid!;
        if (selected && additive && grid.SelectionMode == DataGridSelectionMode.Single && grid.SelectedCells.Count > 0 && !grid.SelectedCells.Contains(new(item, _column)))
        {
            throw new InvalidOperationException("The grid does not allow more than one selected cell.");
        }

        grid.SetCellSelected(new(item, _column), selected, additive);
    }
}
