// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using BenchmarkDotNet.Attributes;

namespace RPF.DataGridAutomation.Benchmarks;

/// <summary>Measures row child enumeration through the public automation entry point.</summary>
public class RowChildrenBenchmarks
{
    /// <summary>The width of a column.</summary>
    private const int ColumnWidth = 100;

    /// <summary>The viewport width.</summary>
    private const int ViewWidth = 500;

    /// <summary>The viewport height.</summary>
    private const int ViewHeight = 250;

    /// <summary>The canonical row peer.</summary>
    private DataGridItemAutomationPeer _peer = null!;

    /// <summary>Gets or sets the number of columns.</summary>
    [Params(2, 18, 100)]
    public int Columns { get; set; }

    /// <summary>Creates and lays out a grid before measuring its automation peer.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var grid = new DataGrid { AutoGenerateColumns = false, CanUserAddRows = false, EnableColumnVirtualization = true, Width = ViewWidth, Height = ViewHeight };
        for (var i = 0; i < Columns; i++)
        {
            grid.Columns.Add(new DataGridTextColumn { Width = ColumnWidth });
        }

        _ = grid.Items.Add("row");
        var host = new StackPanel();
        _ = host.Children.Add(grid);
        host.Measure(new(ViewWidth, ViewHeight));
        host.Arrange(new(0, 0, ViewWidth, ViewHeight));
        host.UpdateLayout();
        var peer = new DataGridAutomationPeer(grid);
        foreach (var child in peer.GetChildren())
        {
            if (child is DataGridItemAutomationPeer item)
            {
                _peer = item;
                break;
            }
        }

        var hasCell = false;
        foreach (var child in _peer.GetChildren())
        {
            if (child is DataGridCellItemAutomationPeer)
            {
                hasCell = true;
                break;
            }
        }

        if (!hasCell)
        {
            throw new InvalidOperationException("The benchmark requires realized cell peers.");
        }
    }

    /// <summary>Enumerates the realized row children.</summary>
    /// <returns>The number of child peers.</returns>
    [Benchmark]
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    public int Children()
    {
        _peer.ResetChildrenCache();
        return _peer.GetChildren().Count;
    }

    /// <summary>Searches for the first cell through ItemContainer.</summary>
    /// <returns>The first provider.</returns>
    [Benchmark]
    public System.Windows.Automation.Provider.IRawElementProviderSimple? FirstCell() =>
        ((System.Windows.Automation.Provider.IItemContainerProvider)_peer).FindItemByProperty(null, 0, null);

    /// <summary>Scans all columns for an absent automation name.</summary>
    /// <returns>The matching provider, or null.</returns>
    [Benchmark]
    public System.Windows.Automation.Provider.IRawElementProviderSimple? MissingCellName() =>
        ((System.Windows.Automation.Provider.IItemContainerProvider)_peer).FindItemByProperty(null, System.Windows.Automation.AutomationElementIdentifiers.NameProperty.Id, "absent-cell-name");
}
