// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Data;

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

    /// <summary>Exposes the protected editing hook.</summary>
    private sealed class ExposedColumn : DataGridComboBoxColumn
    {
        /// <summary>Captures the initial editor value.</summary>
        /// <param name="editor">The editing element.</param>
        /// <returns>The unedited value.</returns>
        internal object? Capture(FrameworkElement editor) => PrepareCellForEdit(editor, new());
    }
}
