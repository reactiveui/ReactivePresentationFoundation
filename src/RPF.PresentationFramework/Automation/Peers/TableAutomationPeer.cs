// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;
using System.Windows.Documents;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="Table"/> to automation clients.</summary>
public class TableAutomationPeer : TextElementAutomationPeer, IGridProvider
{
    /// <summary>Initializes a new instance of the <see cref="TableAutomationPeer"/> class.</summary>
    /// <param name="owner">The table.</param>
    public TableAutomationPeer(Table owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    int IGridProvider.ColumnCount => ((Table)Owner).Columns.Count;

    /// <inheritdoc/>
    int IGridProvider.RowCount => GetRows().Count;

    /// <inheritdoc/>
    IRawElementProviderSimple IGridProvider.GetItem(int row, int column)
    {
        var rows = GetRows();
        var inside = (uint)row < (uint)rows.Count && (uint)column < (uint)rows[row].Cells.Count;
        return inside ? ProviderFromPeer(CreatePeerForElement(rows[row].Cells[column])!)! : null!;
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.Grid ? this : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Table;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(Table);

    /// <inheritdoc/>
    protected override bool IsControlElementCore() => true;

    /// <summary>Collects the rows of every row group in document order.</summary>
    /// <returns>The rows of the table.</returns>
    private List<TableRow> GetRows()
    {
        var rows = new List<TableRow>();
        foreach (var group in ((Table)Owner).RowGroups)
        {
            rows.AddRange(group.Rows);
        }

        return rows;
    }
}
