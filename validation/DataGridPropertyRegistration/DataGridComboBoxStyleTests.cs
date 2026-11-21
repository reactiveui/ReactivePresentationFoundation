// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.DataGridPropertyRegistration.Tests;

/// <summary>Checks the default styles of the combo box column.</summary>
public sealed class DataGridComboBoxStyleTests
{
    /// <summary>The shared default style targets combo boxes and disables currency synchronization.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultStylesUseTheWpfComboBoxContract()
    {
        var style = DataGridComboBoxColumn.DefaultElementStyle;
        var column = new DataGridComboBoxColumn();
        var synchronizationDisabled = false;
        foreach (var entry in style.Setters)
        {
            if (entry is Setter setter && setter.Property == Selector.IsSynchronizedWithCurrentItemProperty && setter.Value is false)
            {
                synchronizationDisabled = true;
            }
        }

        await Assert.That(style.TargetType).IsEqualTo(typeof(ComboBox));
        await Assert.That(style.IsSealed).IsTrue();
        await Assert.That(synchronizationDisabled).IsTrue();
        await Assert.That(DataGridComboBoxColumn.DefaultEditingElementStyle).IsSameReferenceAs(style);
        await Assert.That(column.ElementStyle).IsSameReferenceAs(style);
        await Assert.That(column.EditingElementStyle).IsSameReferenceAs(style);
    }

    /// <summary>A null column style does not assign a local style to either generated element.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullStylesAreNotReplacedWithDefaults()
    {
        var column = new ExposedColumn { ElementStyle = null, EditingElementStyle = null };
        var display = column.CreateDisplay();
        var editor = column.CreateEditor();
        await Assert.That(display.ReadLocalValue(FrameworkElement.StyleProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(editor.ReadLocalValue(FrameworkElement.StyleProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Exposes the generated elements for a style contract check.</summary>
    private sealed class ExposedColumn : DataGridComboBoxColumn
    {
        /// <summary>Creates the display element.</summary>
        /// <returns>The generated element.</returns>
        internal FrameworkElement CreateDisplay() => GenerateElement(new(), new());

        /// <summary>Creates the editing element.</summary>
        /// <returns>The generated element.</returns>
        internal FrameworkElement CreateEditor() => GenerateEditingElement(new(), new());
    }
}
