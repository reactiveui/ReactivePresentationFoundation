// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks that the typed enum registration supplies the values of an auto-generated DataGrid column.</summary>
[NotInParallel]
public sealed class DataGridEnumColumnRegistrationTests
{
    /// <summary>The runtime switch that stops the grid from reading enum values with dynamic code.</summary>
    private const string DynamicCodeSwitch = "RPF.DataGridEnumDynamicCodeFallbackEnabled";

    /// <summary>The values of the registered enum.</summary>
    private static readonly Registered[] Values = [Registered.Low, Registered.High];

    /// <summary>An enum registered with its values.</summary>
    private enum Registered
    {
        /// <summary>The first value.</summary>
        Low,

        /// <summary>The second value.</summary>
        High,
    }

    /// <summary>An enum that nothing registered.</summary>
    private enum Unregistered
    {
        /// <summary>A sample value.</summary>
        Only,
    }

    /// <summary>A registered enum gets its combo box values from the typed table when dynamic code is not used.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredEnumColumnUsesTheTypedTable()
    {
        var hadSwitch = AppContext.TryGetSwitch(DynamicCodeSwitch, out var previous);
        ReflectionFallbackCacheIsolation.SetSwitch(DynamicCodeSwitch, false);
        try
        {
            RuntimeEnumRegistration<Registered>.Register(static () => Enum.GetValues<Registered>());
            var grid = new DataGrid { ItemsSource = new[] { new RegisteredRow() } };
            var column = (DataGridComboBoxColumn)grid.Columns[0];
            await Assert.That((Registered[])column.ItemsSource!).IsEquivalentTo(Values);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(DynamicCodeSwitch, !hadSwitch || previous);
        }
    }

    /// <summary>An enum without a registration still reports the missing registration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnregisteredEnumColumnReportsTheMissingRegistration()
    {
        var hadSwitch = AppContext.TryGetSwitch(DynamicCodeSwitch, out var previous);
        ReflectionFallbackCacheIsolation.SetSwitch(DynamicCodeSwitch, false);
        try
        {
            await Assert.That(static () => new DataGrid { ItemsSource = new[] { new UnregisteredRow() } }).Throws<InvalidOperationException>();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(DynamicCodeSwitch, !hadSwitch || previous);
        }
    }

    /// <summary>A grid row with a registered enum property.</summary>
    private sealed class RegisteredRow
    {
        /// <summary>Gets or sets the level.</summary>
        public Registered Level { get; set; }
    }

    /// <summary>A grid row with an enum property that nothing registered.</summary>
    private sealed class UnregisteredRow
    {
        /// <summary>Gets or sets the level.</summary>
        public Unregistered Level { get; set; }
    }
}
