// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the validation of the rows of the data grid: the row validation rules, the error template of the row header and the panel of the rows.</summary>
[NotInParallel]
public sealed class DataGridRowValidationTests
{
    /// <summary>The age that the row validation rule rejects.</summary>
    private const int InvalidAge = -5;

    /// <summary>The age that the test commits.</summary>
    private const int ValidAge = 41;

    /// <summary>The age of the first test person.</summary>
    private const int FirstAge = 30;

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

    /// <summary>The error template of the grid replaces the one that the theme gives the rows, and clearing it brings the one of the theme back.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RowValidationErrorTemplateReachesTheRows()
    {
        var (grid, _) = CreateGrid(false);
        var themed = RowAt(grid, 0).ValidationErrorTemplate;
        var template = new ControlTemplate(typeof(Control)) { VisualTree = new(typeof(Border)) };

        grid.RowValidationErrorTemplate = template;
        var replaced = RowAt(grid, 0).ValidationErrorTemplate;
        grid.ClearValue(DataGrid.RowValidationErrorTemplateProperty);

        await Assert.That(themed).IsNotNull();
        await Assert.That(replaced).IsSameReferenceAs(template);
        await Assert.That(RowAt(grid, 0).ValidationErrorTemplate).IsSameReferenceAs(themed);
    }

    /// <summary>A row validation rule that fails blocks the commit of the row, marks the row and shows the error template in its header.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailingRuleBlocksTheCommitAndMarksTheRow()
    {
        var (grid, people) = CreateGrid(true);
        var row = RowAt(grid, 0);
        grid.CurrentCell = new(people[0], grid.Columns[1]);
        _ = grid.BeginEdit();
        ((TextBox)CellOf(row, 1).Content!).Text = InvalidAge.ToString(CultureInfo.InvariantCulture);

        var committed = grid.CommitEdit();
        ItemsLayout.Run((UIElement)VisualTreeHelper.GetParent(grid)!);

        await Assert.That(committed).IsFalse();
        await Assert.That(Validation.GetHasError(row)).IsTrue();
        await Assert.That(people[0].Age).IsEqualTo(FirstAge);
        await Assert.That(row.IsEditing).IsTrue();
        await Assert.That(ErrorMarkOf(row)!.Visibility).IsEqualTo(Visibility.Visible);
    }

    /// <summary>Cancelling the edit of an invalid row restores the values and removes the error, and a valid value commits.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelRestoresAnInvalidRow()
    {
        var (grid, people) = CreateGrid(true);
        var row = RowAt(grid, 0);
        grid.CurrentCell = new(people[0], grid.Columns[1]);
        _ = grid.BeginEdit();
        ((TextBox)CellOf(row, 1).Content!).Text = InvalidAge.ToString(CultureInfo.InvariantCulture);
        _ = grid.CommitEdit();

        var cancelled = grid.CancelEdit();
        var restored = people[0].Age;
        var hasError = Validation.GetHasError(row);
        _ = grid.BeginEdit();
        ((TextBox)CellOf(row, 1).Content!).Text = ValidAge.ToString(CultureInfo.InvariantCulture);
        var committed = grid.CommitEdit();

        await Assert.That(cancelled).IsTrue();
        await Assert.That(restored).IsEqualTo(FirstAge);
        await Assert.That(hasError).IsFalse();
        await Assert.That(committed).IsTrue();
        await Assert.That(people[0].Age).IsEqualTo(ValidAge);
        await Assert.That(Validation.GetHasError(row)).IsFalse();
    }

    /// <summary>Rules that are added to the grid reach rows that are already shown through the binding group that every row has, and removing them empties the rules.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RulesAreAppliedToRealizedRows()
    {
        var (grid, _) = CreateGrid(false);
        var row = RowAt(grid, 0);
        var before = row.BindingGroup!.ValidationRules.Count;

        grid.RowValidationRules.Add(new AgeRule());
        var group = row.BindingGroup;
        var ruleCount = group?.ValidationRules.Count;
        grid.RowValidationRules.Clear();

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(group).IsNotNull();
        await Assert.That(ruleCount).IsEqualTo(1);
        await Assert.That(row.BindingGroup!.ValidationRules.Count).IsEqualTo(0);
    }

    /// <summary>The items panel of the grid hosts the rows.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ItemsPanelHostsTheRows()
    {
        var (defaultGrid, _) = CreateGrid(false);
        var grid = new DataGrid { AutoGenerateColumns = false, CanUserAddRows = false };
        grid.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new Binding("Name") });
        grid.ItemsPanel = new(new FrameworkElementFactory(typeof(ProbeRowsPresenter)));
        grid.ItemsSource = new[] { new Person { Name = "Ada" } };
        var host = new StackPanel();
        _ = host.Children.Add(grid);
        ItemsLayout.Run(host);

        await Assert.That(Find<ProbeRowsPresenter>(defaultGrid)).IsNull();
        await Assert.That(Find<DataGridRowsPresenter>(defaultGrid)).IsNotNull();
        await Assert.That(Find<ProbeRowsPresenter>(grid)).IsNotNull();
        await Assert.That(RowAt(grid, 0)).IsNotNull();
        await Assert.That(new ProbeRowsPresenter().IsProbe).IsTrue();
    }

    /// <summary>Creates a laid out grid with a name column and an age column and two people.</summary>
    /// <param name="withRule">True to add the age rule to the row validation rules.</param>
    /// <returns>The grid and its people.</returns>
    private static (DataGrid Grid, ObservableCollection<Person> People) CreateGrid(bool withRule)
    {
        var people = new ObservableCollection<Person> { new() { Name = "Ada", Age = FirstAge }, new() { Name = "Bob", Age = FirstAge } };
        var grid = new DataGrid { AutoGenerateColumns = false, CanUserAddRows = false };
        grid.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new Binding("Name") });
        grid.Columns.Add(new DataGridTextColumn { Header = "Age", Binding = new Binding("Age") });
        if (withRule)
        {
            grid.RowValidationRules.Add(new AgeRule());
        }

        grid.ItemsSource = people;
        var host = new StackPanel();
        _ = host.Children.Add(grid);
        ItemsLayout.Run(host);
        return (grid, people);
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

    /// <summary>Gets the control of the row header that shows the validation error template of the row.</summary>
    /// <param name="row">The row.</param>
    /// <returns>The control, or null.</returns>
    private static Control? ErrorMarkOf(DataGridRow row)
    {
        var header = Find<DataGridRowHeader>(row);
        return header is null ? null : FindWithTemplate(header, row.ValidationErrorTemplate);
    }

    /// <summary>Finds the control below an element that has a template.</summary>
    /// <param name="root">The root of the search.</param>
    /// <param name="template">The template.</param>
    /// <returns>The control, or null.</returns>
    private static Control? FindWithTemplate(DependencyObject root, ControlTemplate? template)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is Control control && ReferenceEquals(control.Template, template))
            {
                return control;
            }

            if (FindWithTemplate(child, template) is { } found)
            {
                return found;
            }
        }

        return null;
    }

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

    /// <summary>A person with a name and an age.</summary>
    private sealed class Person
    {
        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the age.</summary>
        public int Age { get; set; }
    }

    /// <summary>A rule that rejects a person with a negative age.</summary>
    private sealed class AgeRule : ValidationRule
    {
        /// <summary>Initializes a new instance of the <see cref="AgeRule"/> class, which validates the converted proposals.</summary>
        public AgeRule()
            : base(ValidationStep.ConvertedProposedValue, false)
        {
        }

        /// <inheritdoc/>
        public override ValidationResult Validate(object value, CultureInfo cultureInfo)
        {
            var group = (BindingGroup)value;
            return group.Items.Count > 0 && group.TryGetValue(group.Items[0]!, nameof(Person.Age), out var age) && age is int years && years < 0
                ? new ValidationResult(false, "The age must not be negative.")
                : ValidationResult.ValidResult;
        }
    }

    /// <summary>A rows presenter that tells the tests that it is the panel of the grid.</summary>
    private sealed class ProbeRowsPresenter : DataGridRowsPresenter
    {
        /// <summary>Gets a value indicating that this is the probe.</summary>
        public bool IsProbe => true;
    }
}
