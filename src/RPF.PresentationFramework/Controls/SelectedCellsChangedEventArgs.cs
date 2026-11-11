// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;

namespace System.Windows.Controls;

/// <summary>Provides data for <see cref="DataGrid.SelectedCellsChanged"/>.</summary>
public class SelectedCellsChangedEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="SelectedCellsChangedEventArgs"/> class.</summary>
    /// <param name="addedCells">The cells that became selected.</param>
    /// <param name="removedCells">The cells that became unselected.</param>
    public SelectedCellsChangedEventArgs(List<DataGridCellInfo> addedCells, List<DataGridCellInfo> removedCells)
    {
        ArgumentNullException.ThrowIfNull(addedCells);
        ArgumentNullException.ThrowIfNull(removedCells);
        AddedCells = new ReadOnlyCollection<DataGridCellInfo>(addedCells);
        RemovedCells = new ReadOnlyCollection<DataGridCellInfo>(removedCells);
    }

    /// <summary>Initializes a new instance of the <see cref="SelectedCellsChangedEventArgs"/> class.</summary>
    /// <param name="addedCells">The cells that became selected.</param>
    /// <param name="removedCells">The cells that became unselected.</param>
    public SelectedCellsChangedEventArgs(ReadOnlyCollection<DataGridCellInfo> addedCells, ReadOnlyCollection<DataGridCellInfo> removedCells)
    {
        ArgumentNullException.ThrowIfNull(addedCells);
        ArgumentNullException.ThrowIfNull(removedCells);
        AddedCells = addedCells;
        RemovedCells = removedCells;
    }

    /// <summary>Gets the cells that became selected.</summary>
    public IList<DataGridCellInfo> AddedCells { get; }

    /// <summary>Gets the cells that became unselected.</summary>
    public IList<DataGridCellInfo> RemovedCells { get; }
}
