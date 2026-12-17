// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Data;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks DataRowView indexers against their WPF descriptor behavior.</summary>
[NotInParallel]
public sealed class BindingDataRowViewIndexerTests
{
    /// <summary>The feature switch for reflection-based CLR lookup.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>The path to the named column.</summary>
    private const string NamePath = "[Name]";

    /// <summary>The alternate column name.</summary>
    private const string OtherColumn = "Other";

    /// <summary>The initial name value.</summary>
    private const string InitialName = "alice";

    /// <summary>The edited value.</summary>
    private const string Edited = "edited";

    /// <summary>The changed value.</summary>
    private const string Changed = "changed";

    /// <summary>The parameterized indexer path.</summary>
    private const string ParameterizedIndexer = "[(0)]";

    /// <summary>The first row name.</summary>
    private const string FirstName = "first name";

    /// <summary>The second row name.</summary>
    private const string SecondName = "second name";

    /// <summary>The second row alternate value.</summary>
    private const string SecondOther = "second other";

    /// <summary>String indexers select a named column, including ordinal text resolved to a column name.</summary>
    /// <param name="path">The indexer path.</param>
    /// <param name="columnName">The resolved column name.</param>
    /// <param name="expected">The initial value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(NamePath, "Name", InitialName)]
    [Arguments("[1]", "Name", InitialName)]
    public async Task StringIndexerUsesNamedDescriptorAndObservesChanges(string path, string columnName, string expected)
    {
        using var table = new DataTable();
        _ = table.Columns.Add(OtherColumn, typeof(string));
        _ = table.Columns.Add("Name", typeof(string));
        _ = table.Rows.Add("other", InitialName);
        var row = table.DefaultView[0];
        var target = new TextBox();
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding(path)
        {
            Source = row,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });

        var initial = target.Text;
        row[columnName] = "updated";
        var notified = target.Text;
        target.SetCurrentValue(TextBox.TextProperty, Edited);
        expression.UpdateSource();

        await Assert.That(initial).IsEqualTo(expected);
        await Assert.That(notified).IsEqualTo("updated");
        await Assert.That(row[columnName]).IsEqualTo(Edited);
        await Assert.That(expression.ResolvedSource).IsSameReferenceAs(row);
        await Assert.That(expression.ResolvedSourcePropertyName).IsEqualTo(columnName);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>A DataRowView descriptor works without reflection fallback or row registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NamedIndexerWorksWithoutReflectionFallback()
    {
        using var table = new DataTable();
        _ = table.Columns.Add("Name", typeof(string));
        _ = table.Rows.Add(InitialName);
        var row = table.DefaultView[0];
        var target = new TextBox();
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            using var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding(NamePath)
            {
                Source = row,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            });

            var initial = target.Text;
            row["Name"] = Changed;
            var notified = target.Text;
            target.SetCurrentValue(TextBox.TextProperty, Edited);
            expression.UpdateSource();

            await Assert.That(initial).IsEqualTo(InitialName);
            await Assert.That(notified).IsEqualTo(Changed);
            await Assert.That(row["Name"]).IsEqualTo(Edited);
            await Assert.That(expression.ResolvedSourcePropertyName).IsEqualTo("Name");
            await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A column literally named zero takes precedence over ordinal zero.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NumericColumnNameTakesPrecedenceOverOrdinal()
    {
        using var table = new DataTable();
        _ = table.Columns.Add("First", typeof(string));
        _ = table.Columns.Add("0", typeof(string));
        _ = table.Rows.Add("ordinal", "named");
        var row = table.DefaultView[0];
        var target = new TextBox();
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding("[0]") { Source = row });

        row["0"] = Changed;

        await Assert.That(target.Text).IsEqualTo(Changed);
        await Assert.That(expression.ResolvedSourcePropertyName).IsEqualTo("0");
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>A string parameter resolves to a descriptor while an integer remains an indexer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParameterTypeControlsDescriptorConversion()
    {
        using var table = new DataTable();
        _ = table.Columns.Add("First", typeof(string));
        _ = table.Columns.Add("Name", typeof(string));
        _ = table.Rows.Add("first", InitialName);
        var row = table.DefaultView[0];
        var stringTarget = new TextBox();
        var integerTarget = new TextBox();
        using var stringExpression = (BindingExpression)BindingOperations.SetBinding(stringTarget, TextBox.TextProperty, new Binding
        {
            Source = row,
            Path = new(ParameterizedIndexer, "1"),
        });
        using var integerExpression = (BindingExpression)BindingOperations.SetBinding(integerTarget, TextBox.TextProperty, new Binding
        {
            Source = row,
            Path = new(ParameterizedIndexer, 1),
        });

        var initialString = stringTarget.Text;
        var initialInteger = integerTarget.Text;
        row["Name"] = Changed;

        await Assert.That(initialString).IsEqualTo(InitialName);
        await Assert.That(initialInteger).IsEqualTo(InitialName);
        await Assert.That(stringTarget.Text).IsEqualTo(Changed);
        await Assert.That(integerTarget.Text).IsEqualTo(InitialName);
        await Assert.That(stringExpression.ResolvedSourcePropertyName).IsEqualTo("Name");
        await Assert.That(integerExpression.ResolvedSourcePropertyName).IsEqualTo(ParameterizedIndexer);
    }

    /// <summary>When the row changes, the originally resolved column name survives a different column order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacedRowRetainsResolvedColumnName()
    {
        using var first = new DataTable();
        _ = first.Columns.Add(OtherColumn, typeof(string));
        _ = first.Columns.Add("Name", typeof(string));
        _ = first.Rows.Add("first other", FirstName);
        using var second = new DataTable();
        _ = second.Columns.Add("Name", typeof(string));
        _ = second.Columns.Add(OtherColumn, typeof(string));
        _ = second.Rows.Add(SecondName, SecondOther);
        var target = new TextBox { DataContext = first.DefaultView[0] };
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding("[1]")
        {
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });

        var initial = target.Text;
        target.DataContext = second.DefaultView[0];
        var replacement = target.Text;
        target.SetCurrentValue(TextBox.TextProperty, Edited);
        expression.UpdateSource();

        await Assert.That(initial).IsEqualTo(FirstName);
        await Assert.That(replacement).IsEqualTo(SecondName);
        await Assert.That(second.Rows[0]["Name"]).IsEqualTo(Edited);
        await Assert.That(second.Rows[0][OtherColumn]).IsEqualTo(SecondOther);
        await Assert.That(expression.ResolvedSourcePropertyName).IsEqualTo("Name");
    }

    /// <summary>A shared path retains its first resolved column name across separate bindings.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SharedPathRetainsResolvedColumnNameAcrossBindings()
    {
        using var first = new DataTable();
        _ = first.Columns.Add(OtherColumn, typeof(string));
        _ = first.Columns.Add("Name", typeof(string));
        _ = first.Rows.Add("first other", FirstName);
        using var second = new DataTable();
        _ = second.Columns.Add("Name", typeof(string));
        _ = second.Columns.Add(OtherColumn, typeof(string));
        _ = second.Rows.Add(SecondName, SecondOther);
        var path = new PropertyPath("[1]");
        var firstTarget = new TextBox();
        var secondTarget = new TextBox();
        using var firstExpression = (BindingExpression)BindingOperations.SetBinding(firstTarget, TextBox.TextProperty, new Binding { Source = first.DefaultView[0], Path = path });
        using var secondExpression = (BindingExpression)BindingOperations.SetBinding(secondTarget, TextBox.TextProperty, new Binding { Source = second.DefaultView[0], Path = path });

        await Assert.That(firstTarget.Text).IsEqualTo(FirstName);
        await Assert.That(secondTarget.Text).IsEqualTo(SecondName);
        await Assert.That(secondExpression.ResolvedSourcePropertyName).IsEqualTo("Name");
    }

    /// <summary>An unknown column retains its indexer accessor and uses the configured fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingColumnRetainsIndexer()
    {
        using var table = new DataTable();
        _ = table.Columns.Add("Name", typeof(string));
        _ = table.Rows.Add(InitialName);
        var target = new TextBox();
        using var expression = BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding("[Missing]")
        {
            Source = table.DefaultView[0],
            FallbackValue = "fallback",
        });

        await Assert.That(target.Text).IsEqualTo("fallback");
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>A read-only column can be read but cannot attach a TwoWay descriptor binding.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadOnlyColumnRejectsTwoWayBinding()
    {
        using var table = new DataTable();
        var column = table.Columns.Add("Name", typeof(string));
        _ = table.Rows.Add(InitialName);
        column.ReadOnly = true;
        var row = table.DefaultView[0];
        var target = new TextBox();
        using var expression = BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding(NamePath) { Source = row, Mode = BindingMode.OneWay });

        await Assert.That(target.Text).IsEqualTo(InitialName);
        await Assert.That(() => BindingOperations.SetBinding(new TextBox(), TextBox.TextProperty, new Binding(NamePath)
        {
            Source = row,
            Mode = BindingMode.TwoWay,
        })).Throws<InvalidOperationException>();
    }
}
