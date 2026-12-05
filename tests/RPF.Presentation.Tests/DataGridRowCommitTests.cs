// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Controls.Primitives;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the data grid writes the cells of a row when the row is committed, through the binding group that every row gets from the item binding group.</summary>
[NotInParallel]
public sealed class DataGridRowCommitTests
{
    /// <summary>The name column.</summary>
    private const int NameColumn = 0;

    /// <summary>The city column.</summary>
    private const int CityColumn = 1;

    /// <summary>The text measurer restored after each test.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs a deterministic text measurer.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the preceding text measurer.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Every row has its own copy of the item binding group, which shares the proposed values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EveryRowHasItsOwnCopyOfTheItemBindingGroup()
    {
        var (grid, _) = CreateGrid();
        grid.RowValidationRules.Add(new SameValueRule());
        var first = RowAt(grid, 0).BindingGroup;
        var second = RowAt(grid, 1).BindingGroup;

        await Assert.That(grid.ItemBindingGroup).IsNotNull();
        await Assert.That(grid.ItemBindingGroup!.SharesProposedValues).IsTrue();
        await Assert.That(first).IsNotNull();
        await Assert.That(second).IsNotNull();
        await Assert.That(first).IsNotSameReferenceAs(second);
        await Assert.That(first).IsNotSameReferenceAs(grid.ItemBindingGroup);
        await Assert.That(first!.SharesProposedValues).IsTrue();
        await Assert.That(first.ValidationRules.Count).IsEqualTo(1);
        await Assert.That(second!.ValidationRules.Count).IsEqualTo(1);
    }

    /// <summary>An item binding group that was set on the grid is copied to the rows and the row validation rules leave it alone.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ItemBindingGroupOfTheUserIsCopied()
    {
        var master = new BindingGroup { Name = "mine" };
        var grid = CreateUnlaidGrid();
        grid.ItemBindingGroup = master;
        grid.RowValidationRules.Add(new SameValueRule());
        Present(grid, new ObservableCollection<Person> { new() { Name = "Ada" } });
        var group = RowAt(grid, 0).BindingGroup;

        await Assert.That(master.SharesProposedValues).IsTrue();
        await Assert.That(group!.Name).IsEqualTo("mine");
        await Assert.That(group.SharesProposedValues).IsTrue();
        await Assert.That(group.ValidationRules.Count).IsEqualTo(0);
    }

    /// <summary>Committing a cell validates it without writing the item, and the display shows the proposal until the row is committed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CellCommitDoesNotWriteTheItem()
    {
        var (grid, people) = CreateGrid();
        var row = RowAt(grid, 0);
        grid.CurrentCell = new(people[0], grid.Columns[NameColumn]);
        _ = grid.BeginEdit();
        ((TextBox)CellOf(row, NameColumn).Content!).Text = "Zed";

        var cellCommitted = grid.CommitEdit(DataGridEditingUnit.Cell, true);
        var sourceAfterCell = people[0].Name;
        var shown = (CellOf(row, NameColumn).Content as TextBlock)?.Text;
        var rowCommitted = grid.CommitEdit(DataGridEditingUnit.Row, true);

        await Assert.That(cellCommitted).IsTrue();
        await Assert.That(sourceAfterCell).IsEqualTo("Ada");
        await Assert.That(shown).IsEqualTo("Zed");
        await Assert.That(rowCommitted).IsTrue();
        await Assert.That(people[0].Name).IsEqualTo("Zed");
        await Assert.That(row.IsEditing).IsFalse();
        await Assert.That((CellOf(row, NameColumn).Content as TextBlock)?.Text).IsEqualTo("Zed");
    }

    /// <summary>A row rule sees the proposals of the cells that were committed earlier, and the values of all cells are written when the row passes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RowRuleSeesEveryProposalOfTheRow()
    {
        var (grid, people) = CreateGrid();
        grid.RowValidationRules.Add(new SameValueRule());
        var row = RowAt(grid, 0);
        grid.CurrentCell = new(people[0], grid.Columns[NameColumn]);
        _ = grid.BeginEdit();
        ((TextBox)CellOf(row, NameColumn).Content!).Text = "Same";
        var firstCell = grid.CommitEdit(DataGridEditingUnit.Cell, true);
        grid.CurrentCell = new(people[0], grid.Columns[CityColumn]);
        _ = grid.BeginEdit();
        ((TextBox)CellOf(row, CityColumn).Content!).Text = "Same";

        var rejected = grid.CommitEdit();
        var afterRejected = (people[0].Name, people[0].City);
        _ = grid.BeginEdit();
        ((TextBox)CellOf(row, CityColumn).Content!).Text = "Other";
        var accepted = grid.CommitEdit();

        await Assert.That(firstCell).IsTrue();
        await Assert.That(rejected).IsFalse();
        await Assert.That(afterRejected).IsEqualTo(("Ada", "Oslo"));
        await Assert.That(accepted).IsTrue();
        await Assert.That(people[0].Name).IsEqualTo("Same");
        await Assert.That(people[0].City).IsEqualTo("Other");
    }

    /// <summary>The item is told to begin, cancel and end its edit.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EditableItemBeginsCancelsAndEnds()
    {
        var (grid, people) = CreateGrid();
        var item = people[0];
        var row = RowAt(grid, 0);
        grid.CurrentCell = new(item, grid.Columns[NameColumn]);
        _ = grid.BeginEdit();
        var began = item.BeginCount;
        ((TextBox)CellOf(row, NameColumn).Content!).Text = "Zed";

        var cancelled = grid.CancelEdit();
        var cancelCount = item.CancelCount;
        _ = grid.BeginEdit();
        ((TextBox)CellOf(row, NameColumn).Content!).Text = "Yan";
        var committed = grid.CommitEdit();

        await Assert.That(began).IsGreaterThanOrEqualTo(1);
        await Assert.That(cancelled).IsTrue();
        await Assert.That(cancelCount).IsGreaterThanOrEqualTo(1);
        await Assert.That(committed).IsTrue();
        await Assert.That(item.EndCount).IsGreaterThanOrEqualTo(1);
        await Assert.That(item.Name).IsEqualTo("Yan");
    }

    /// <summary>Cancelling the row restores every cell of it, those that were committed and the one that is edited.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelRestoresEveryCellOfTheRow()
    {
        var (grid, people) = CreateGrid();
        var row = RowAt(grid, 0);
        grid.CurrentCell = new(people[0], grid.Columns[NameColumn]);
        _ = grid.BeginEdit();
        ((TextBox)CellOf(row, NameColumn).Content!).Text = "Zed";
        _ = grid.CommitEdit(DataGridEditingUnit.Cell, true);
        grid.CurrentCell = new(people[0], grid.Columns[CityColumn]);
        _ = grid.BeginEdit();
        ((TextBox)CellOf(row, CityColumn).Content!).Text = "Rome";

        var cancelled = grid.CancelEdit();

        await Assert.That(cancelled).IsTrue();
        await Assert.That(people[0].Name).IsEqualTo("Ada");
        await Assert.That(people[0].City).IsEqualTo("Oslo");
        await Assert.That((CellOf(row, NameColumn).Content as TextBlock)?.Text).IsEqualTo("Ada");
        await Assert.That((CellOf(row, CityColumn).Content as TextBlock)?.Text).IsEqualTo("Oslo");
        await Assert.That(row.IsEditing).IsFalse();
    }

    /// <summary>Creates a laid out grid with a name column and a city column and two people.</summary>
    /// <returns>The grid and its people.</returns>
    private static (DataGrid Grid, ObservableCollection<Person> People) CreateGrid()
    {
        var people = new ObservableCollection<Person> { new() { Name = "Ada", City = "Oslo" }, new() { Name = "Bob", City = "Rome" } };
        var grid = CreateUnlaidGrid();
        Present(grid, people);
        return (grid, people);
    }

    /// <summary>Creates a grid with a name column and a city column.</summary>
    /// <returns>The grid.</returns>
    private static DataGrid CreateUnlaidGrid()
    {
        var grid = new DataGrid { AutoGenerateColumns = false, CanUserAddRows = false };
        grid.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new Binding("Name") });
        grid.Columns.Add(new DataGridTextColumn { Header = "City", Binding = new Binding("City") });
        return grid;
    }

    /// <summary>Gives a grid its items and lays it out.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="people">The items.</param>
    private static void Present(DataGrid grid, ObservableCollection<Person> people)
    {
        grid.ItemsSource = people;
        var host = new StackPanel();
        _ = host.Children.Add(grid);
        ItemsLayout.Run(host);
    }

    /// <summary>Gets a realized row.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="index">The index of the row.</param>
    /// <returns>The row.</returns>
    private static DataGridRow RowAt(DataGrid grid, int index) => (DataGridRow)grid.ItemContainerGenerator.ContainerFromIndex(index)!;

    /// <summary>Gets a realized cell of a row.</summary>
    /// <param name="row">The row.</param>
    /// <param name="column">The index of the column.</param>
    /// <returns>The cell.</returns>
    private static DataGridCell CellOf(DataGridRow row, int column) =>
        (DataGridCell)Find<DataGridCellsPresenter>(row)!.ItemContainerGenerator.ContainerFromIndex(column)!;

    /// <summary>Finds the first element of a type in the visual tree below an element.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="root">The root of the search.</param>
    /// <returns>The element, or null.</returns>
    private static T? Find<T>(DependencyObject root)
        where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            var found = child as T ?? Find<T>(child);
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>A person with a name and a city that counts the calls of the editable object interface.</summary>
    private sealed class Person : IEditableObject
    {
        /// <summary>The name before the edit began, or null when no edit is in progress.</summary>
        private (string Name, string City)? _saved;

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the city.</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets the number of calls of <see cref="BeginEdit"/>.</summary>
        public int BeginCount { get; private set; }

        /// <summary>Gets the number of calls of <see cref="CancelEdit"/>.</summary>
        public int CancelCount { get; private set; }

        /// <summary>Gets the number of calls of <see cref="EndEdit"/>.</summary>
        public int EndCount { get; private set; }

        /// <inheritdoc/>
        public void BeginEdit()
        {
            BeginCount++;
            _saved ??= (Name, City);
        }

        /// <inheritdoc/>
        public void CancelEdit()
        {
            CancelCount++;
            if (_saved is not { } saved)
            {
                return;
            }

            (Name, City) = saved;
            _saved = null;
        }

        /// <inheritdoc/>
        public void EndEdit()
        {
            EndCount++;
            _saved = null;
        }
    }

    /// <summary>A rule that rejects a person whose name and city are proposed to be the same.</summary>
    private sealed class SameValueRule : ValidationRule
    {
        /// <summary>Initializes a new instance of the <see cref="SameValueRule"/> class, which validates the converted proposals.</summary>
        public SameValueRule()
            : base(ValidationStep.ConvertedProposedValue, false)
        {
        }

        /// <inheritdoc/>
        public override ValidationResult Validate(object value, CultureInfo cultureInfo)
        {
            var group = (BindingGroup)value;
            if (group.Items.Count == 0)
            {
                return ValidationResult.ValidResult;
            }

            var item = group.Items[0]!;
            var name = group.GetValue(item, nameof(Person.Name));
            var city = group.GetValue(item, nameof(Person.City));
            return Equals(name, city) ? new ValidationResult(false, "The name and the city must differ.") : ValidationResult.ValidResult;
        }
    }
}
