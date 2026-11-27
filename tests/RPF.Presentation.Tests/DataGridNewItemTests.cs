// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Windows.Data;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the new item row of the data grid: the placeholder, adding, committing and canceling a new item.</summary>
[NotInParallel]
public sealed class DataGridNewItemTests
{
    /// <summary>Stores the number two.</summary>
    private const int Two = 2;

    /// <summary>Stores the number three.</summary>
    private const int Three = 3;

    /// <summary>The placeholder is the last item of a grid that can add rows, and its row is flagged as a new item.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PlaceholderRowIsShownAtTheEnd()
    {
        var (grid, _) = CreateGrid();

        var placeholderRow = (DataGridRow)grid.ItemContainerGenerator.ContainerFromIndex(Two)!;

        await Assert.That(grid.CanUserAddRows).IsTrue();
        await Assert.That(grid.Items.Count).IsEqualTo(Three);
        await Assert.That(grid.Items[Two]).IsSameReferenceAs(CollectionView.NewItemPlaceholder);
        await Assert.That(placeholderRow.IsNewItem).IsTrue();
        await Assert.That(placeholderRow.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(((DataGridRow)grid.ItemContainerGenerator.ContainerFromIndex(0)!).IsNewItem).IsFalse();
    }

    /// <summary>Turning CanUserAddRows off removes the placeholder and turning it on brings it back.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanUserAddRowsTogglesThePlaceholder()
    {
        var (grid, _) = CreateGrid();

        grid.CanUserAddRows = false;
        var without = grid.Items.Count;
        grid.CanUserAddRows = true;

        await Assert.That(without).IsEqualTo(Two);
        await Assert.That(grid.Items.Count).IsEqualTo(Three);
    }

    /// <summary>A fixed size source, a read-only grid and a disabled grid cannot add rows.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanUserAddRowsIsCoercedByTheView()
    {
        var fixedGrid = new DataGrid { ItemsSource = new[] { new Person { Name = "Ada" } } };
        ItemsLayout.Run(fixedGrid);
        var (grid, _) = CreateGrid();

        grid.IsReadOnly = true;
        var readOnly = grid.CanUserAddRows;
        var readOnlyCount = grid.Items.Count;
        grid.IsReadOnly = false;
        var writable = grid.CanUserAddRows;
        grid.IsEnabled = false;
        var disabled = grid.CanUserAddRows;
        grid.IsEnabled = true;

        await Assert.That(fixedGrid.CanUserAddRows).IsFalse();
        await Assert.That(fixedGrid.Items.Count).IsEqualTo(1);
        await Assert.That(readOnly).IsFalse();
        await Assert.That(readOnlyCount).IsEqualTo(Two);
        await Assert.That(writable).IsTrue();
        await Assert.That(disabled).IsFalse();
        await Assert.That(grid.CanUserAddRows).IsTrue();
        await Assert.That(grid.Items.Count).IsEqualTo(Three);
    }

    /// <summary>Beginning an edit of the placeholder adds an item, raises the add events and hides the placeholder.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BeginEditOnThePlaceholderAddsAnItem()
    {
        var (grid, source) = CreateGrid();
        var adding = 0;
        var initializing = 0;
        grid.AddingNewItem += (_, _) => adding++;
        grid.InitializingNewItem += (_, e) =>
        {
            initializing++;
            ((Person)e.NewItem).Name = "Initial";
        };
        grid.CurrentCell = new(CollectionView.NewItemPlaceholder, grid.Columns[0]);

        var began = grid.BeginEdit();
        var newItem = source[Two];
        var newRow = (DataGridRow)grid.ItemContainerGenerator.ContainerFromItem(newItem)!;
        var placeholderRow = (DataGridRow)grid.ItemContainerGenerator.ContainerFromItem(CollectionView.NewItemPlaceholder)!;

        await Assert.That(began).IsTrue();
        await Assert.That(source.Count).IsEqualTo(Three);
        await Assert.That(adding).IsEqualTo(1);
        await Assert.That(initializing).IsEqualTo(1);
        await Assert.That(newItem.Name).IsEqualTo("Initial");
        await Assert.That(grid.CurrentItem).IsSameReferenceAs(newItem);
        await Assert.That(newRow.IsNewItem).IsTrue();
        await Assert.That(newRow.IsEditing).IsTrue();
        await Assert.That(placeholderRow.Visibility).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>The AddingNewItem event can supply the item.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AddingNewItemCanSupplyTheItem()
    {
        var (grid, source) = CreateGrid();
        var supplied = new Person { Name = "Supplied" };
        grid.AddingNewItem += (_, e) => e.NewItem = supplied;
        grid.CurrentCell = new(CollectionView.NewItemPlaceholder, grid.Columns[0]);

        _ = grid.BeginEdit();

        await Assert.That(source[Two]).IsSameReferenceAs(supplied);
    }

    /// <summary>Committing the edit keeps the new item and shows the placeholder again.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CommitEditKeepsTheNewItem()
    {
        var (grid, source) = CreateGrid();
        grid.CurrentCell = new(CollectionView.NewItemPlaceholder, grid.Columns[0]);
        _ = grid.BeginEdit();
        var newItem = source[Two];

        var committed = grid.CommitEdit();
        var placeholderRow = (DataGridRow)grid.ItemContainerGenerator.ContainerFromItem(CollectionView.NewItemPlaceholder)!;

        await Assert.That(committed).IsTrue();
        await Assert.That(source.Count).IsEqualTo(Three);
        await Assert.That(source[Two]).IsSameReferenceAs(newItem);
        await Assert.That(grid.Items.Count).IsEqualTo(Three + 1);
        await Assert.That(placeholderRow.Visibility).IsEqualTo(Visibility.Visible);
    }

    /// <summary>Canceling the cell and then the row removes the new item and makes the placeholder current.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelEditRemovesTheNewItem()
    {
        var (grid, source) = CreateGrid();
        grid.CurrentCell = new(CollectionView.NewItemPlaceholder, grid.Columns[0]);
        _ = grid.BeginEdit();

        var cellCanceled = grid.CancelEdit(DataGridEditingUnit.Cell);
        var stillThere = source.Count;
        var rowCanceled = grid.CancelEdit();
        var placeholderRow = (DataGridRow)grid.ItemContainerGenerator.ContainerFromItem(CollectionView.NewItemPlaceholder)!;

        await Assert.That(cellCanceled).IsTrue();
        await Assert.That(stillThere).IsEqualTo(Three);
        await Assert.That(rowCanceled).IsTrue();
        await Assert.That(source.Count).IsEqualTo(Two);
        await Assert.That(grid.Items.Count).IsEqualTo(Three);
        await Assert.That(grid.CurrentItem).IsSameReferenceAs(CollectionView.NewItemPlaceholder);
        await Assert.That(placeholderRow.Visibility).IsEqualTo(Visibility.Visible);
    }

    /// <summary>A cancelled BeginningEdit on the placeholder leaves the source unchanged.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelingBeginningEditOnThePlaceholderAddsNothing()
    {
        var (grid, source) = CreateGrid();
        grid.BeginningEdit += static (_, e) => e.Cancel = true;
        grid.CurrentCell = new(CollectionView.NewItemPlaceholder, grid.Columns[0]);

        var began = grid.BeginEdit();

        await Assert.That(began).IsFalse();
        await Assert.That(source.Count).IsEqualTo(Two);
        await Assert.That(grid.Items.Count).IsEqualTo(Three);
        await Assert.That(grid.CurrentItem).IsSameReferenceAs(CollectionView.NewItemPlaceholder);
    }

    /// <summary>Enter commits the new item and moves to the placeholder, Escape cancels it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnterAndEscapeEndTheNewItemEdit()
    {
        var (grid, source) = CreateGrid();
        grid.CurrentCell = new(CollectionView.NewItemPlaceholder, grid.Columns[0]);
        _ = grid.BeginEdit();

        PressKey(grid, Key.Escape);
        var afterFirstEscape = source.Count;
        PressKey(grid, Key.Escape);
        var afterSecondEscape = source.Count;
        grid.CurrentCell = new(CollectionView.NewItemPlaceholder, grid.Columns[0]);
        _ = grid.BeginEdit();
        PressKey(grid, Key.Enter);

        await Assert.That(afterFirstEscape).IsEqualTo(Three);
        await Assert.That(afterSecondEscape).IsEqualTo(Two);
        await Assert.That(source.Count).IsEqualTo(Three);
        await Assert.That(grid.CurrentItem).IsSameReferenceAs(CollectionView.NewItemPlaceholder);
        await Assert.That(grid.Items.Count).IsEqualTo(Three + 1);
    }

    /// <summary>Tab in the last cell of the new row commits it and moves to the placeholder row.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TabPastTheLastCellCommitsTheNewItem()
    {
        var (grid, source) = CreateGrid();
        grid.CurrentCell = new(CollectionView.NewItemPlaceholder, grid.Columns[0]);
        _ = grid.BeginEdit();
        var newItem = source[Two];
        grid.CurrentCell = new(newItem, grid.Columns[1]);
        _ = grid.BeginEdit();

        PressKey(grid, Key.Tab);

        await Assert.That(source.Count).IsEqualTo(Three);
        await Assert.That(grid.CurrentItem).IsSameReferenceAs(CollectionView.NewItemPlaceholder);
        await Assert.That(grid.CurrentColumn).IsSameReferenceAs(grid.Columns[0]);
        await Assert.That(grid.Items.Count).IsEqualTo(Three + 1);
    }

    /// <summary>Moving the current cell to another row commits the new item.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangingTheRowCommitsTheNewItem()
    {
        var (grid, source) = CreateGrid();
        grid.CurrentCell = new(CollectionView.NewItemPlaceholder, grid.Columns[0]);
        _ = grid.BeginEdit();

        grid.CurrentCell = new(source[0], grid.Columns[0]);

        await Assert.That(source.Count).IsEqualTo(Three);
        await Assert.That(grid.Items.Count).IsEqualTo(Three + 1);
        await Assert.That(((DataGridRow)grid.ItemContainerGenerator.ContainerFromItem(CollectionView.NewItemPlaceholder)!).Visibility).IsEqualTo(Visibility.Visible);
    }

    /// <summary>The placeholder cannot be deleted.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeleteSkipsThePlaceholder()
    {
        var (grid, source) = CreateGrid();
        _ = grid.SelectedItems.Add(CollectionView.NewItemPlaceholder);

        DataGrid.DeleteCommand.Execute(null, grid);

        await Assert.That(source.Count).IsEqualTo(Two);
        await Assert.That(grid.Items.Count).IsEqualTo(Three);
    }

    /// <summary>Raises a key press on the grid.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="key">The key.</param>
    private static void PressKey(DataGrid grid, Key key) =>
        grid.RaiseEvent(new KeyEventArgs(key) { RoutedEvent = Keyboard.KeyDownEvent, Source = grid });

    /// <summary>Creates a laid out grid with two columns and two items.</summary>
    /// <returns>The grid and its source.</returns>
    private static (DataGrid Grid, ObservableCollection<Person> Source) CreateGrid()
    {
        var source = new ObservableCollection<Person> { new() { Name = "Ada" }, new() { Name = "Bob" } };
        var grid = new DataGrid { AutoGenerateColumns = false, ItemsSource = source };
        grid.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new Binding("Name") });
        grid.Columns.Add(new DataGridTextColumn { Header = "Age", Binding = new Binding("Age") });
        ItemsLayout.Run(grid);
        return (grid, source);
    }

    /// <summary>A row item that can be created without arguments.</summary>
    private sealed class Person
    {
        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the age.</summary>
        public int Age { get; set; }
    }
}
