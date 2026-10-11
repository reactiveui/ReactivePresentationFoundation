// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using BenchmarkDotNet.Attributes;

namespace RPF.HotPaths.Benchmarks;

/// <summary>Measures a routed command requery of menu items whose commands are bound on their menu.</summary>
public class MenuRequeryBenchmarks
{
    /// <summary>The menu that owns the command bindings and the items.</summary>
    private readonly Menu _menu = new();

    /// <summary>The number of queries answered since the last check.</summary>
    private int _queries;

    /// <summary>Gets or sets the number of bound commands.</summary>
    [Params(200)]
    public int Commands { get; set; }

    /// <summary>Creates the menu items and their bindings outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        for (var index = 0; index < Commands; index++)
        {
            var command = new RoutedCommand(index.ToString(CultureInfo.InvariantCulture), typeof(MenuRequeryBenchmarks));
            _ = _menu.CommandBindings.Add(new(command, null, OnCanExecute));
            _ = _menu.Items.Add(new MenuItem { Command = command });
        }

        if (RequeryMenu() != Commands)
        {
            throw new InvalidOperationException("The requery did not query every command.");
        }
    }

    /// <summary>Suggests a requery and runs the queued notification of every menu item.</summary>
    /// <returns>The number of answered queries.</returns>
    [Benchmark]
    public int RequeryMenu()
    {
        _queries = 0;
        CommandManager.InvalidateRequerySuggested();
        Dispatcher.CurrentDispatcher.Pump();
        return _queries;
    }

    /// <summary>Answers a query of a bound command.</summary>
    /// <param name="sender">The element that owns the binding.</param>
    /// <param name="e">The query.</param>
    private void OnCanExecute(object sender, CanExecuteRoutedEventArgs e)
    {
        _queries++;
        e.CanExecute = true;
    }
}
