// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using RPF.Presentation.Tests;

namespace RPF.DataGridPropertyRegistration.Tests;

/// <summary>Checks the original value captured when a combo-box cell begins editing.</summary>
public sealed class DataGridComboBoxEditTests
{
    /// <summary>A value distinct from its choice object.</summary>
    private const int ChoiceValue = 42;

    /// <summary>The selected-item binding takes precedence over the other bindings.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CapturesSelectedItemWhenItemBindingIsPresent()
    {
        var item = new Choice { Value = ChoiceValue };
        var combo = CreateCombo(item);
        var column = new ExposedColumn { SelectedItemBinding = new Binding("Item"), SelectedValueBinding = new Binding("Value"), TextBinding = new Binding("Text") };
        await Assert.That(column.Capture(combo)).IsSameReferenceAs(item);
    }

    /// <summary>The selected-value binding records the value rather than the selected item.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CapturesSelectedValueWhenValueBindingIsPresent()
    {
        var combo = CreateCombo(new Choice { Value = ChoiceValue });
        var column = new ExposedColumn { SelectedValueBinding = new Binding("Value"), TextBinding = new Binding("Text") };
        await Assert.That(column.Capture(combo)).IsEqualTo(ChoiceValue);
    }

    /// <summary>Without a selection binding the original text is captured.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CapturesTextWithoutSelectionBinding()
    {
        const string text = "Typed value";
        var combo = new ComboBox { Text = text };
        var column = new ExposedColumn { TextBinding = new Binding("Text") };
        await Assert.That(column.Capture(combo)).IsEqualTo(text);
        await Assert.That(new ExposedColumn().Capture(combo)).IsEqualTo(text);
    }

    /// <summary>A standalone editor without a binding group is not changed by cancellation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelWithoutGroupLeavesSelectionAndBindingIntact()
    {
        var item = new Choice { Value = ChoiceValue };
        var alternative = new Choice();
        var source = new Selection { Item = item };
        var combo = CreateCombo(item);
        combo.ItemsSource = new[] { item, alternative };
        var expression = BindingOperations.SetBinding(combo, Selector.SelectedItemProperty, new Binding(nameof(Selection.Item)) { Source = source });
        var column = new ExposedColumn();
        column.Cancel(combo, alternative);
        await Assert.That(combo.SelectedItem).IsSameReferenceAs(item);
        await Assert.That(BindingOperations.GetBindingExpressionBase(combo, Selector.SelectedItemProperty)).IsSameReferenceAs(expression);
    }

    /// <summary>Cancelling refreshes grouped bindings in the edited cell but leaves other cells untouched.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelRefreshesOnlyBindingsWithinEditedCell()
    {
        const int firstValue = 1;
        const int secondValue = 2;
        const string original = "original";
        const string pending = "pending";
        var first = new Choice { Value = firstValue };
        var second = new Choice { Value = secondValue };
        var source = new Selection { Value = firstValue, Text = original };
        var group = new BindingGroup();
        var panel = new StackPanel { DataContext = source, BindingGroup = group };
        var combo = new ComboBox { ItemsSource = new[] { first, second }, SelectedValuePath = nameof(Choice.Value) };
        var other = new TextBox();
        _ = panel.Children.Add(new DataGridCell { Content = combo });
        _ = panel.Children.Add(new DataGridCell { Content = other });
        ItemsLayout.Run(panel);
        var valueBinding = BindingOperations.SetBinding(
            combo,
            Selector.SelectedValueProperty,
            new Binding(nameof(Selection.Value)) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.Explicit });
        _ = BindingOperations.SetBinding(
            other,
            TextBox.TextProperty,
            new Binding(nameof(Selection.Text)) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.Explicit });
        combo.SetCurrentValue(Selector.SelectedValueProperty, secondValue);
        other.SetCurrentValue(TextBox.TextProperty, pending);
        var column = new ExposedColumn();
        column.Cancel(combo, firstValue);
        await Assert.That(group.BindingExpressions.Count).IsEqualTo(secondValue);
        await Assert.That(combo.SelectedValue).IsEqualTo(firstValue);
        await Assert.That(BindingOperations.GetBindingExpressionBase(combo, Selector.SelectedValueProperty)).IsSameReferenceAs(valueBinding);
        await Assert.That(other.Text).IsEqualTo(pending);
        await Assert.That(source.Value).IsEqualTo(firstValue);
        await Assert.That(source.Text).IsEqualTo(original);
    }

    /// <summary>Creates a selection whose item and selected value are different objects.</summary>
    /// <param name="item">The selected choice.</param>
    /// <returns>A configured combo box.</returns>
    private static ComboBox CreateCombo(Choice item) => new() { ItemsSource = new[] { item }, SelectedValuePath = nameof(Choice.Value), SelectedItem = item };

    /// <summary>A choice with a distinct selected value.</summary>
    private sealed class Choice
    {
        /// <summary>Gets or sets the value.</summary>
        public int Value { get; set; }
    }

    /// <summary>Stores the two bound source values.</summary>
    private sealed class Selection
    {
        /// <summary>Gets or sets a selected item.</summary>
        public Choice? Item { get; set; }

        /// <summary>Gets or sets a selected value.</summary>
        public int Value { get; set; }

        /// <summary>Gets or sets other text.</summary>
        public string Text { get; set; } = string.Empty;
    }

    /// <summary>Exposes the protected editing hook.</summary>
    private sealed class ExposedColumn : DataGridComboBoxColumn
    {
        /// <summary>Captures the initial editor value.</summary>
        /// <param name="editor">The editing element.</param>
        /// <returns>The unedited value.</returns>
        internal object? Capture(FrameworkElement editor) => PrepareCellForEdit(editor, new());

        /// <summary>Cancels the editor through the protected hook.</summary>
        /// <param name="editor">The editing element.</param>
        /// <param name="original">The initial value.</param>
        internal void Cancel(FrameworkElement editor, object? original) => CancelCellEdit(editor, original);
    }
}
