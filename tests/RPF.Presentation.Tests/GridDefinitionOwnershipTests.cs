// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF's ownership rules for the grid definition collections and the logical children of a grid.</summary>
public sealed class GridDefinitionOwnershipTests
{
    /// <summary>The WPF message for a collection assigned to a second grid.</summary>
    private const string ColumnsInOtherGrid = "'value' already belongs to another 'ColumnDefinitionCollection'.";

    /// <summary>The WPF message for a row collection assigned to a second grid.</summary>
    private const string RowsInOtherGrid = "'value' already belongs to another 'RowDefinitionCollection'.";

    /// <summary>The WPF message of an enumerator that has not started.</summary>
    private const string NotStarted = "Enumeration has not started. Call MoveNext.";

    /// <summary>The WPF message of an enumerator past the end.</summary>
    private const string ReachedEnd = "Enumeration already finished.";

    /// <summary>The WPF message of an enumerator whose collection changed.</summary>
    private const string VersionChanged = "Collection was modified; enumeration operation may not execute.";

    /// <summary>The number of logical children of the grid the enumerator test starts with: one column and one child.</summary>
    private const int StartChildren = 2;

    /// <summary>A collection of another grid is refused, and neither grid changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionsOfAnotherGridAreRefused()
    {
        var source = new Grid();
        var column = new ColumnDefinition();
        var row = new RowDefinition();
        source.ColumnDefinitions.Add(column);
        source.RowDefinitions.Add(row);
        var target = new Grid();
        var targetColumns = target.ColumnDefinitions;
        var targetRows = target.RowDefinitions;

        var columnError = Capture(() => target.ColumnDefinitions = source.ColumnDefinitions);
        var rowError = Capture(() => target.RowDefinitions = source.RowDefinitions);

        await Assert.That(columnError).IsTypeOf<ArgumentException>();
        await Assert.That(columnError!.Message).IsEqualTo(ColumnsInOtherGrid);
        await Assert.That(rowError).IsTypeOf<ArgumentException>();
        await Assert.That(rowError!.Message).IsEqualTo(RowsInOtherGrid);
        await Assert.That(target.ColumnDefinitions).IsSameReferenceAs(targetColumns);
        await Assert.That(target.RowDefinitions).IsSameReferenceAs(targetRows);
        await Assert.That(source.ColumnDefinitions[0]).IsSameReferenceAs(column);
        await Assert.That(((FrameworkContentElement)column).Parent).IsSameReferenceAs(source);
        await Assert.That(((FrameworkContentElement)row).Parent).IsSameReferenceAs(source);
    }

    /// <summary>Assigning a grid its own collection changes nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OwnCollectionAssignmentIsIgnored()
    {
        var grid = new Grid();
        var column = new ColumnDefinition();
        grid.ColumnDefinitions.Add(column);
        var columns = grid.ColumnDefinitions;

        grid.ColumnDefinitions = columns;

        await Assert.That(grid.ColumnDefinitions).IsSameReferenceAs(columns);
        await Assert.That(((FrameworkContentElement)column).Parent).IsSameReferenceAs(grid);
    }

    /// <summary>A detached collection keeps its definitions without a parent, takes edits without the old grid, and a new grid adopts it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DetachedCollectionsCanBeAdopted()
    {
        var source = new Grid();
        var column = new ColumnDefinition();
        source.ColumnDefinitions.Add(column);
        var columns = source.ColumnDefinitions;

        source.ColumnDefinitions = null!;
        var added = new ColumnDefinition();
        columns.Add(added);

        await Assert.That(((FrameworkContentElement)column).Parent).IsNull();
        await Assert.That(((FrameworkContentElement)added).Parent).IsNull();
        await Assert.That(columns.Count).IsEqualTo(columns.IndexOf(added) + 1);
        await Assert.That(columns.IndexOf(added)).IsEqualTo(1);
        await Assert.That(source.ColumnDefinitions).IsNotSameReferenceAs(columns);
        await Assert.That(source.ColumnDefinitions.Count).IsEqualTo(0);

        var target = new Grid();
        var replaced = target.ColumnDefinitions;
        var previous = new ColumnDefinition();
        replaced.Add(previous);
        target.ColumnDefinitions = columns;

        await Assert.That(target.ColumnDefinitions).IsSameReferenceAs(columns);
        await Assert.That(((FrameworkContentElement)column).Parent).IsSameReferenceAs(target);
        await Assert.That(((FrameworkContentElement)added).Parent).IsSameReferenceAs(target);
        await Assert.That(((FrameworkContentElement)previous).Parent).IsNull();
        await Assert.That(replaced.Count).IsEqualTo(1);
        await Assert.That(Capture(() => source.ColumnDefinitions = columns)!.Message).IsEqualTo(ColumnsInOtherGrid);
    }

    /// <summary>An adopted collection lays out its new grid.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AdoptedCollectionsLayOutTheGrid()
    {
        const double Width = 40;
        const double Extent = 300;
        var source = new Grid();
        source.ColumnDefinitions.Add(new() { Width = new(Width) });
        source.ColumnDefinitions.Add(new());
        var columns = source.ColumnDefinitions;
        source.ColumnDefinitions = null!;

        var target = new Grid();
        var child = new Border();
        Grid.SetColumn(child, 1);
        _ = target.Children.Add(child);
        target.Measure(new(Extent, Extent));
        target.Arrange(new(0, 0, Extent, Extent));
        target.ColumnDefinitions = columns;
        target.Measure(new(Extent, Extent));
        target.Arrange(new(0, 0, Extent, Extent));

        await Assert.That(child.ActualWidth).IsEqualTo(Extent - Width);
        await Assert.That(columns[0].ActualWidth).IsEqualTo(Width);
    }

    /// <summary>A grid without children or definitions has no logical children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyGridHasNoLogicalChildren()
    {
        var grid = new Grid();
        _ = grid.ColumnDefinitions;
        _ = grid.RowDefinitions;

        await Assert.That(Children(grid).Count).IsEqualTo(0);
    }

    /// <summary>The logical children are the column definitions, the row definitions and then the children, as WPF orders them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LogicalChildrenListDefinitionsBeforeChildren()
    {
        var grid = new Grid();
        var first = new ColumnDefinition();
        var second = new ColumnDefinition();
        var row = new RowDefinition();
        var child = new Border();
        var other = new Border();
        _ = grid.Children.Add(child);
        grid.RowDefinitions.Add(row);
        grid.ColumnDefinitions.Add(first);
        grid.ColumnDefinitions.Add(second);
        _ = grid.Children.Add(other);

        var children = Children(grid);
        object[] expected = [first, second, row, child, other];

        await Assert.That(children.Count).IsEqualTo(expected.Length);
        for (var index = 0; index < expected.Length; index++)
        {
            await Assert.That(children[index]).IsSameReferenceAs(expected[index]);
        }

        await Assert.That(LogicalTreeHelper.GetParent(first)).IsSameReferenceAs(grid);
        await Assert.That(LogicalTreeHelper.GetParent(child)).IsSameReferenceAs(grid);
    }

    /// <summary>A grid with only children lists the children; a grid that is an items host lists only its definitions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildrenOnlyAndItemsHostGrids()
    {
        var plain = new Grid();
        var child = new Border();
        _ = plain.Children.Add(child);
        var plainChildren = Children(plain);

        var host = new Grid();
        _ = host.Children.Add(new Border());
        var column = new ColumnDefinition();
        host.ColumnDefinitions.Add(column);
        host.IsItemsHost = true;
        var hostChildren = Children(host);

        await Assert.That(plainChildren.Count).IsEqualTo(1);
        await Assert.That(plainChildren[0]).IsSameReferenceAs(child);
        await Assert.That(hostChildren.Count).IsEqualTo(1);
        await Assert.That(hostChildren[0]).IsSameReferenceAs(column);
    }

    /// <summary>The logical enumerator reports WPF's bounds and fails once a definition collection changes, but not when a child is added.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LogicalEnumeratorMatchesWpf()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new());
        _ = grid.Children.Add(new Border());

        var enumerator = LogicalTreeHelper.GetChildren(grid).GetEnumerator();
        var notStarted = Capture(() => _ = enumerator.Current);
        var steps = 0;
        while (enumerator.MoveNext())
        {
            steps++;
        }

        var reachedEnd = Capture(() => _ = enumerator.Current);

        var growing = LogicalTreeHelper.GetChildren(grid).GetEnumerator();
        _ = grid.Children.Add(new Border());
        var grown = 0;
        while (growing.MoveNext())
        {
            grown++;
        }

        var changing = LogicalTreeHelper.GetChildren(grid).GetEnumerator();
        grid.RowDefinitions.Add(new());
        var unchanged = changing.MoveNext();
        grid.ColumnDefinitions.Add(new());
        var changed = Capture(() => changing.MoveNext());
        var reset = Capture(changing.Reset);

        await Assert.That(notStarted!.Message).IsEqualTo(NotStarted);
        await Assert.That(steps).IsEqualTo(StartChildren);
        await Assert.That(reachedEnd!.Message).IsEqualTo(ReachedEnd);
        await Assert.That(grown).IsEqualTo(StartChildren);
        await Assert.That(unchanged).IsTrue();
        await Assert.That(changed).IsTypeOf<InvalidOperationException>();
        await Assert.That(changed!.Message).IsEqualTo(VersionChanged);
        await Assert.That(reset!.Message).IsEqualTo(VersionChanged);
    }

    /// <summary>Named definitions are found through the logical tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamedDefinitionsAreFoundThroughTheLogicalTree()
    {
        var root = new Border();
        var grid = new Grid();
        root.Child = grid;
        var column = new ColumnDefinition { Name = "Named" };
        grid.ColumnDefinitions.Add(column);

        await Assert.That(LogicalTreeHelper.FindLogicalNode(root, "Named")).IsSameReferenceAs(column);
    }

    /// <summary>Lists the logical children of a grid.</summary>
    /// <param name="grid">The grid.</param>
    /// <returns>The children in order.</returns>
    private static List<object> Children(Grid grid)
    {
        var list = new List<object>();
        foreach (var child in LogicalTreeHelper.GetChildren(grid))
        {
            list.Add(child);
        }

        return list;
    }

    /// <summary>Runs an action and returns the exception it throws.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The exception, or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}
