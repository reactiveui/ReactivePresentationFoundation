// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using BenchmarkDotNet.Attributes;

namespace RPF.GridDefinitions.Benchmarks;

/// <summary>Measures editing, lookup and enumeration of the column definitions of a grid and the layout that follows an edit.</summary>
public class GridDefinitionBenchmarks
{
    /// <summary>The width and height of the layout slot.</summary>
    private const double Extent = 800;

    /// <summary>The smaller width used to force a new measure.</summary>
    private const double Narrow = 600;

    /// <summary>Every second layout column is an auto column; the others are star columns.</summary>
    private const int AutoEvery = 2;

    /// <summary>The length of a star column.</summary>
    private static readonly GridLength Star = new(1, GridUnitType.Star);

    /// <summary>The grid whose columns are edited and enumerated.</summary>
    private Grid _grid = null!;

    /// <summary>The grid that is laid out after an edit, with one child per column.</summary>
    private Grid _layoutGrid = null!;

    /// <summary>The definitions in <see cref="_grid"/>.</summary>
    private ColumnDefinition[] _columns = null!;

    /// <summary>Definitions outside any grid, added and removed by the editing cases.</summary>
    private ColumnDefinition[] _spare = null!;

    /// <summary>Whether the narrow width is used.</summary>
    private bool _narrow;

    /// <summary>Gets or sets the number of columns.</summary>
    [Params(4, 32)]
    public int Count { get; set; }

    /// <summary>Creates the grids and the definitions.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _grid = new();
        _columns = new ColumnDefinition[Count];
        _spare = new ColumnDefinition[Count];
        for (var i = 0; i < Count; i++)
        {
            _columns[i] = new();
            _grid.ColumnDefinitions.Add(_columns[i]);
            _spare[i] = new() { Width = new(i + 1) };
        }

        _layoutGrid = new();
        for (var i = 0; i < Count; i++)
        {
            _layoutGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = i % AutoEvery == 0 ? GridLength.Auto : Star });
            var child = new Border { Width = i + 1 };
            Grid.SetColumn(child, i);
            _ = _layoutGrid.Children.Add(child);
        }

        _ = Layout(_layoutGrid, Extent);
    }

    /// <summary>Adds a definition per column to an empty collection and clears it.</summary>
    /// <returns>The count before clearing.</returns>
    [Benchmark]
    public double AddAndClear()
    {
        var definitions = new Grid().ColumnDefinitions;
        for (var i = 0; i < _spare.Length; i++)
        {
            definitions.Add(_spare[i]);
        }

        var count = definitions.Count;
        definitions.Clear();
        return count;
    }

    /// <summary>Inserts a definition at the front of the populated collection and removes it again.</summary>
    /// <returns>The count after inserting.</returns>
    [Benchmark]
    public double InsertAndRemoveAtFront()
    {
        var definitions = _grid.ColumnDefinitions;
        definitions.Insert(0, _spare[0]);
        var count = definitions.Count;
        definitions.RemoveAt(0);
        return count;
    }

    /// <summary>Looks up the index of every definition and reads it back through the indexer.</summary>
    /// <returns>The sum of the indexes.</returns>
    [Benchmark]
    public double IndexOfEach()
    {
        var definitions = _grid.ColumnDefinitions;
        var sum = 0;
        for (var i = 0; i < _columns.Length; i++)
        {
            var index = definitions.IndexOf(_columns[i]);
            sum += ReferenceEquals(definitions[index], _columns[i]) ? index : 0;
        }

        return sum;
    }

    /// <summary>Enumerates the definitions with foreach.</summary>
    /// <returns>The number of definitions seen.</returns>
    [Benchmark]
    public double Enumerate()
    {
        var count = 0;
        foreach (var definition in _grid.ColumnDefinitions)
        {
            count += definition.Parent is null ? 0 : 1;
        }

        return count;
    }

    /// <summary>Removes the last column of the laid-out grid, measures and arranges it, adds the column back and lays it out again.</summary>
    /// <returns>The desired width after both layouts.</returns>
    [Benchmark]
    public double EditAndMeasure()
    {
        var definitions = _layoutGrid.ColumnDefinitions;
        var last = definitions[definitions.Count - 1];
        definitions.RemoveAt(definitions.Count - 1);
        var width = Layout(_layoutGrid, Extent);
        definitions.Add(last);
        return width + Layout(_layoutGrid, Extent);
    }

    /// <summary>Enumerates the logical children of the laid-out grid, which are its definitions and its children.</summary>
    /// <returns>The number of logical children seen.</returns>
    [Benchmark]
    public double LogicalChildren()
    {
        var count = 0;
        foreach (var child in LogicalTreeHelper.GetChildren(_layoutGrid))
        {
            count += child is null ? 0 : 1;
        }

        return count;
    }

    /// <summary>Lays the grid out again at an alternating width without editing the definitions.</summary>
    /// <returns>The desired width.</returns>
    [Benchmark]
    public double Relayout()
    {
        _narrow = !_narrow;
        return Layout(_layoutGrid, _narrow ? Narrow : Extent);
    }

    /// <summary>Measures and arranges a grid.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="width">The available width.</param>
    /// <returns>The desired width.</returns>
    private static double Layout(Grid grid, double width)
    {
        grid.Measure(new(width, Extent));
        grid.Arrange(new(0, 0, width, Extent));
        return grid.DesiredSize.Width;
    }
}
