// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF;

namespace RPF.DataGridPropertyRegistration.Tests;

/// <summary>Checks enum column generation through the real DataGrid.</summary>
[NotInParallel]
public sealed class DataGridEnumColumnTests
{
    /// <summary>An enum used by both nullable and non-nullable columns.</summary>
    public enum State
    {
        /// <summary>The first state.</summary>
        First,
        /// <summary>The second state.</summary>
        Second,
    }

    /// <summary>Creates typed enum columns through the registered path.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredValuesGenerateEnumColumns()
    {
        const string feature = "RPF.DataGridEnumDynamicCodeFallbackEnabled";
        const int expectedColumns = 2;
        var previous = !AppContext.TryGetSwitch(feature, out var enabled) || enabled;
        try
        {
            AppContext.SetSwitch(feature, false);
            DataGridEnumValuesRegistration<State>.Register();
            var grid = new DataGrid { ItemsSource = new[] { new Row() } };
            var columns = new List<DataGridComboBoxColumn>();
            foreach (var column in grid.Columns)
            {
                if (column is DataGridComboBoxColumn combo)
                {
                    columns.Add(combo);
                }
            }

            await Assert.That(columns.Count).IsEqualTo(expectedColumns);
            foreach (var column in columns)
            {
                await Assert.That(column.ItemsSource!.GetType()).IsEqualTo(typeof(State[]));
                var values = (State[])column.ItemsSource!;
                await Assert.That(values.Length).IsEqualTo(expectedColumns);
                await Assert.That(values[0]).IsEqualTo(State.First);
                await Assert.That(values[1]).IsEqualTo(State.Second);
            }
        }
        finally
        {
            AppContext.SetSwitch(feature, previous);
        }
    }

    /// <summary>A row with two enum-valued properties.</summary>
    public sealed class Row
    {
        /// <summary>Gets or sets the current state.</summary>
        public State Current { get; set; }

        /// <summary>Gets or sets the optional state.</summary>
        public State? Optional { get; set; }
    }
}
