// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Identifies a cell by its data item and column.</summary>
public readonly struct DataGridCellInfo : IEquatable<DataGridCellInfo>
{
    /// <summary>Initializes a new instance of the <see cref="DataGridCellInfo"/> struct.</summary>
    /// <param name="item">The data item of the row.</param>
    /// <param name="column">The column of the cell.</param>
    public DataGridCellInfo(object item, DataGridColumn column)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(column);
        Item = item;
        Column = column;
    }

    /// <summary>Initializes a new instance of the <see cref="DataGridCellInfo"/> struct.</summary>
    /// <param name="cell">The cell to describe.</param>
    public DataGridCellInfo(DataGridCell cell)
    {
        ArgumentNullException.ThrowIfNull(cell);
        Item = DataGridRow.GetRowContainingElement(cell)?.Item;
        Column = cell.Column;
    }

    /// <summary>Gets the data item of the row.</summary>
    public object? Item { get; }

    /// <summary>Gets the column of the cell.</summary>
    public DataGridColumn? Column { get; }

    /// <summary>Gets a value indicating whether the cell identifies an item and a column.</summary>
    public bool IsValid => Item is not null && Column is not null;

    /// <summary>Determines whether two values identify the same cell.</summary>
    /// <param name="cell1">The first value.</param>
    /// <param name="cell2">The second value.</param>
    /// <returns>True when both identify the same cell.</returns>
    public static bool operator ==(DataGridCellInfo cell1, DataGridCellInfo cell2) => cell1.Equals(cell2);

    /// <summary>Determines whether two values identify different cells.</summary>
    /// <param name="cell1">The first value.</param>
    /// <param name="cell2">The second value.</param>
    /// <returns>True when they identify different cells.</returns>
    public static bool operator !=(DataGridCellInfo cell1, DataGridCellInfo cell2) => !cell1.Equals(cell2);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is DataGridCellInfo other && Equals(other);

    /// <inheritdoc/>
    public bool Equals(DataGridCellInfo other) => ReferenceEquals(Column, other.Column) && Equals(Item, other.Item);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Item, Column);
}
