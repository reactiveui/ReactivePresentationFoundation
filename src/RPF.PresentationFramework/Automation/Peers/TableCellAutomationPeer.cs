// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;
using System.Windows.Documents;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="TableCell"/> to automation clients.</summary>
public class TableCellAutomationPeer : TextElementAutomationPeer, IGridItemProvider
{
    /// <summary>Initializes a new instance of the <see cref="TableCellAutomationPeer"/> class.</summary>
    /// <param name="owner">The table cell.</param>
    public TableCellAutomationPeer(TableCell owner)
        : base(owner)
    {
    }

    /// <summary>Gets the cell this peer describes.</summary>
    private TableCell Cell => (TableCell)Owner;

    /// <inheritdoc/>
    int IGridItemProvider.Column => GetRow() is { } row ? row.Cells.IndexOf(Cell) : -1;

    /// <inheritdoc/>
    int IGridItemProvider.ColumnSpan => Cell.ColumnSpan;

    /// <inheritdoc/>
    IRawElementProviderSimple IGridItemProvider.ContainingGrid => GetTable() is { } table ? ProviderFromPeer(CreatePeerForElement(table)!)! : null!;

    /// <inheritdoc/>
    int IGridItemProvider.Row => GetRowIndex();

    /// <inheritdoc/>
    int IGridItemProvider.RowSpan => Cell.RowSpan;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.GridItem ? this : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.DataItem;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(TableCell);

    /// <inheritdoc/>
    protected override string GetLocalizedControlTypeCore() => "cell";

    /// <inheritdoc/>
    protected override bool IsControlElementCore() => true;

    /// <summary>Gets the row that contains this cell.</summary>
    /// <returns>The row, or null when the cell is not in a row.</returns>
    private TableRow? GetRow() => Cell.Parent as TableRow;

    /// <summary>Gets the table that contains this cell.</summary>
    /// <returns>The table, or null when the cell is not in a table.</returns>
    private Table? GetTable() => (GetRow()?.Parent as TableRowGroup)?.Parent as Table;

    /// <summary>Gets the position of this cell's row within its table.</summary>
    /// <returns>The zero-based row index, or -1 when the row is not in a table.</returns>
    private int GetRowIndex()
    {
        if (GetTable() is not { } table || GetRow() is not { } row)
        {
            return -1;
        }

        var index = 0;
        foreach (var group in table.RowGroups)
        {
            foreach (var candidate in group.Rows)
            {
                if (ReferenceEquals(candidate, row))
                {
                    return index;
                }

                index++;
            }
        }

        return -1;
    }
}
