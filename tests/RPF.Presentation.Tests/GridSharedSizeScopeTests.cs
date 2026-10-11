// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Tests that the tracks of grids that name the same group inside a shared size scope get the same size, as in WPF.</summary>
public sealed class GridSharedSizeScopeTests
{
    /// <summary>The name of the shared group.</summary>
    private const string Group = "Label";

    /// <summary>The size of the content of the first grid.</summary>
    private const double Narrow = 30;

    /// <summary>The size of the content of the second grid.</summary>
    private const double Wide = 70;

    /// <summary>A size smaller than the content of either grid.</summary>
    private const double Tiny = 20;

    /// <summary>A fixed length between the sizes of the contents.</summary>
    private const double Fixed = 50;

    /// <summary>The size the panel is laid out in.</summary>
    private const double Available = 300;

    /// <summary>The number of layout passes that settle a group: one to measure, one to adopt the shared size, one to confirm it.</summary>
    private const int SettlingPasses = 3;

    /// <summary>Verifies the columns of a group take the width of the widest content, and their grids ask for it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ColumnsOfAGroupShareTheWidestContent()
    {
        var (panel, first, second) = CreateColumns(true);
        Settle(panel);

        await Assert.That(first.ColumnDefinitions[0].ActualWidth).IsEqualTo(Wide);
        await Assert.That(second.ColumnDefinitions[0].ActualWidth).IsEqualTo(Wide);
        await Assert.That(first.ColumnDefinitions[1].Offset).IsEqualTo(Wide);
        await Assert.That(first.DesiredSize.Width).IsEqualTo(Wide + Narrow);
    }

    /// <summary>Verifies columns that name a group keep their own width without a scope, and after the scope is taken away.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WithoutAScopeColumnsKeepTheirOwnWidth()
    {
        var (panel, first, second) = CreateColumns(false);
        Settle(panel);
        var unscoped = first.ColumnDefinitions[0].ActualWidth;
        Grid.SetIsSharedSizeScope(panel, true);
        Settle(panel);
        var scoped = first.ColumnDefinitions[0].ActualWidth;
        Grid.SetIsSharedSizeScope(panel, false);
        Settle(panel);

        await Assert.That(unscoped).IsEqualTo(Narrow);
        await Assert.That(scoped).IsEqualTo(Wide);
        await Assert.That(first.ColumnDefinitions[0].ActualWidth).IsEqualTo(Narrow);
        await Assert.That(second.ColumnDefinitions[0].ActualWidth).IsEqualTo(Wide);
    }

    /// <summary>Verifies the group follows its content: it shrinks when the widest content does, and grows with another one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GroupFollowsItsContent()
    {
        var (panel, first, second) = CreateColumns(true);
        Settle(panel);
        ((Border)second.Children[0]).Width = Tiny;
        Settle(panel);
        var shrunk = second.ColumnDefinitions[0].ActualWidth;
        ((Border)first.Children[0]).Width = Available;
        Settle(panel);

        await Assert.That(shrunk).IsEqualTo(Narrow);
        await Assert.That(first.ColumnDefinitions[0].ActualWidth).IsEqualTo(Available);
        await Assert.That(second.ColumnDefinitions[0].ActualWidth).IsEqualTo(Available);
    }

    /// <summary>Verifies a column leaves the group when it names none, and a grid leaves the scope when it leaves the tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LeavingTheGroupOrTheScopeReleasesTheOthers()
    {
        var (panel, first, second) = CreateColumns(true);
        Settle(panel);
        second.ColumnDefinitions[0].SharedSizeGroup = null;
        Settle(panel);
        var afterLeavingGroup = first.ColumnDefinitions[0].ActualWidth;
        second.ColumnDefinitions[0].SharedSizeGroup = Group;
        Settle(panel);
        var rejoined = first.ColumnDefinitions[0].ActualWidth;
        panel.Children.Remove(second);
        Settle(panel);

        await Assert.That(afterLeavingGroup).IsEqualTo(Narrow);
        await Assert.That(rejoined).IsEqualTo(Wide);
        await Assert.That(first.ColumnDefinitions[0].ActualWidth).IsEqualTo(Narrow);
    }

    /// <summary>Verifies a removed column no longer holds the group to its width.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovedColumnLeavesTheGroup()
    {
        var (panel, first, second) = CreateColumns(true);
        Settle(panel);
        second.Children.Clear();
        second.ColumnDefinitions.RemoveAt(0);
        Settle(panel);

        await Assert.That(first.ColumnDefinitions[0].ActualWidth).IsEqualTo(Narrow);
    }

    /// <summary>Verifies a fixed length in the group is the length of every column of the group, whatever their content is.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FixedLengthIsSharedByTheGroup()
    {
        var (panel, first, second) = CreateColumns(true);
        first.ColumnDefinitions[0].Width = new(Fixed);
        Settle(panel);

        await Assert.That(first.ColumnDefinitions[0].ActualWidth).IsEqualTo(Fixed);
        await Assert.That(second.ColumnDefinitions[0].ActualWidth).IsEqualTo(Fixed);
    }

    /// <summary>Verifies a proportional column that names a group is sized to content, not to a share of the space.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProportionalColumnInAGroupIsSizedToContent()
    {
        var (panel, first, second) = CreateColumns(true);
        first.ColumnDefinitions[0].Width = new(1, GridUnitType.Star);
        second.ColumnDefinitions[0].Width = new(1, GridUnitType.Star);
        Settle(panel);

        await Assert.That(first.ColumnDefinitions[0].ActualWidth).IsEqualTo(Wide);
        await Assert.That(second.ColumnDefinitions[0].ActualWidth).IsEqualTo(Wide);
    }

    /// <summary>Verifies rows share their height the same way, and a scope inside a scope keeps its groups to itself.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RowsShareAndNestedScopesAreSeparate()
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        Grid.SetIsSharedSizeScope(panel, true);
        var first = CreateRow(Narrow);
        var second = CreateRow(Wide);
        var inner = new StackPanel();
        Grid.SetIsSharedSizeScope(inner, true);
        var nested = CreateRow(Tiny);
        _ = inner.Children.Add(nested);
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);
        _ = panel.Children.Add(inner);
        Settle(panel);

        await Assert.That(first.RowDefinitions[0].ActualHeight).IsEqualTo(Wide);
        await Assert.That(second.RowDefinitions[0].ActualHeight).IsEqualTo(Wide);
        await Assert.That(nested.RowDefinitions[0].ActualHeight).IsEqualTo(Tiny);
    }

    /// <summary>Lays a panel out until the groups inside it have settled.</summary>
    /// <param name="panel">The panel.</param>
    private static void Settle(StackPanel panel)
    {
        for (var pass = 0; pass < SettlingPasses; pass++)
        {
            panel.Measure(new(Available, Available));
            panel.Arrange(new(0, 0, Available, Available));
            panel.UpdateLayout();
        }
    }

    /// <summary>Creates a panel with two grids whose first column names the group and holds content of a different width.</summary>
    /// <param name="scoped">Whether the panel is a shared size scope.</param>
    /// <returns>The panel and its two grids.</returns>
    private static (StackPanel Panel, Grid First, Grid Second) CreateColumns(bool scoped)
    {
        var panel = new StackPanel();
        Grid.SetIsSharedSizeScope(panel, scoped);
        var first = CreateColumnGrid(Narrow);
        var second = CreateColumnGrid(Wide);
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);
        return (panel, first, second);
    }

    /// <summary>Creates a grid with an automatic column that names the group and a second column of the narrow width.</summary>
    /// <param name="contentWidth">The width of the content of the first column.</param>
    /// <returns>The grid.</returns>
    private static Grid CreateColumnGrid(double contentWidth)
    {
        var grid = new Grid { HorizontalAlignment = HorizontalAlignment.Left };
        grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto, SharedSizeGroup = Group });
        grid.ColumnDefinitions.Add(new() { Width = new(Narrow) });
        _ = grid.Children.Add(new Border { Width = contentWidth, Height = Tiny });
        return grid;
    }

    /// <summary>Creates a grid with an automatic row that names the group.</summary>
    /// <param name="contentHeight">The height of the content of the row.</param>
    /// <returns>The grid.</returns>
    private static Grid CreateRow(double contentHeight)
    {
        var grid = new Grid { VerticalAlignment = VerticalAlignment.Top };
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto, SharedSizeGroup = Group });
        _ = grid.Children.Add(new Border { Width = Tiny, Height = contentHeight });
        return grid;
    }
}
