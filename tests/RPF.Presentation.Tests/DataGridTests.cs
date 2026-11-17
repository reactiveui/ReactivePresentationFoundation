// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the data grid, its columns, rows, cells and selection.</summary>
public sealed class DataGridTests
{
    /// <summary>Stores the number two.</summary>
    private const int Two = 2;

    /// <summary>Stores an absolute width.</summary>
    private const double Forty = 40;

    /// <summary>A star length reports its unit type and value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DataGridLengthReportsUnits()
    {
        var star = new DataGridLength(Two, DataGridLengthUnitType.Star);

        await Assert.That(star.IsStar).IsTrue();
        await Assert.That(star.Value).IsEqualTo((double)Two);
        await Assert.That(DataGridLength.Auto.IsAuto).IsTrue();
        await Assert.That(new DataGridLength(Forty).IsAbsolute).IsTrue();
    }

    /// <summary>Columns added to the grid get an owner and display index.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ColumnsGetOwnerAndDisplayIndex()
    {
        var grid = new DataGrid { AutoGenerateColumns = false };
        var first = new DataGridTextColumn { Header = "A" };
        var second = new DataGridCheckBoxColumn { Header = "B" };
        grid.Columns.Add(first);
        grid.Columns.Add(second);

        await Assert.That(grid.Columns.Count).IsEqualTo(Two);
        await Assert.That(first.DisplayIndex).IsEqualTo(0);
        await Assert.That(second.DisplayIndex).IsEqualTo(1);
    }

    /// <summary>Items generate rows whose cells come from the columns.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ItemsGenerateRowsAndCells()
    {
        var grid = new DataGrid { AutoGenerateColumns = false };
        grid.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new Binding("Name") });
        grid.ItemsSource = new[] { new Person("Ada"), new Person("Bob") };
        ItemsLayout.Run(grid);

        var row = grid.ItemContainerGenerator.ContainerFromIndex(0);

        await Assert.That(row).IsTypeOf<DataGridRow>();
        await Assert.That(((DataGridRow)row!).GetIndex()).IsEqualTo(0);
    }

    /// <summary>Selecting an item through SelectedItems selects the row.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectedItemsSelectRows()
    {
        var grid = new DataGrid { AutoGenerateColumns = false, SelectionMode = DataGridSelectionMode.Extended };
        var items = new[] { new Person("Ada"), new Person("Bob"), new Person("Cy") };
        grid.ItemsSource = items;
        ItemsLayout.Run(grid);

        _ = grid.SelectedItems.Add(items[0]);
        _ = grid.SelectedItems.Add(items[2]);

        await Assert.That(grid.SelectedItems.Count).IsEqualTo(Two);
        await Assert.That(grid.SelectedItem).IsSameReferenceAs(items[0]);
        await Assert.That(((DataGridRow)grid.ItemContainerGenerator.ContainerFromIndex(Two)!).IsSelected).IsTrue();
        await Assert.That(((DataGridRow)grid.ItemContainerGenerator.ContainerFromIndex(1)!).IsSelected).IsFalse();
    }

    /// <summary>SelectAll and UnselectAll change the whole selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectAllAndUnselectAll()
    {
        var grid = new DataGrid { AutoGenerateColumns = false };
        grid.ItemsSource = new[] { new Person("Ada"), new Person("Bob") };

        grid.SelectAll();
        await Assert.That(grid.SelectedItems.Count).IsEqualTo(Two);

        grid.UnselectAll();
        await Assert.That(grid.SelectedItems.Count).IsEqualTo(0);
    }

    /// <summary>Cell info compares by item and column.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CellInfoEquality()
    {
        var column = new DataGridTextColumn();
        var item = new Person("Ada");
        var info = new DataGridCellInfo(item, column);

        var same = new DataGridCellInfo(item, column);

        await Assert.That(info.IsValid).IsTrue();
        await Assert.That(info.Equals(same)).IsTrue();
        await Assert.That(info == same).IsTrue();
        await Assert.That(info.Item).IsSameReferenceAs(item);
    }

    /// <summary>Clipboard cell content keeps its parts.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClipboardCellContentKeepsParts()
    {
        var column = new DataGridTextColumn();
        var content = new DataGridClipboardCellContent("item", column, "text");

        var same = new DataGridClipboardCellContent("item", column, "text");

        await Assert.That(content.Content).IsEqualTo("text");
        await Assert.That(content.Column).IsSameReferenceAs(column);
        await Assert.That(content.Equals(same)).IsTrue();
    }

    /// <summary>A grid holds values in its read-only identifiers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultsMatchWpf()
    {
        var grid = new DataGrid();

        await Assert.That(grid.AutoGenerateColumns).IsTrue();
        await Assert.That(grid.CanUserAddRows).IsTrue();
        await Assert.That(grid.SelectionMode).IsEqualTo(DataGridSelectionMode.Extended);
        await Assert.That(grid.SelectionUnit).IsEqualTo(DataGridSelectionUnit.FullRow);
        await Assert.That(grid.HeadersVisibility).IsEqualTo(DataGridHeadersVisibility.All);
    }

    /// <summary>A simple person used as a row item.</summary>
    /// <param name="Name">The name.</param>
    private sealed record Person(string Name);
}
