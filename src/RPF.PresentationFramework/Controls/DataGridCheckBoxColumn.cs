// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <summary>Represents a <see cref="DataGrid"/> column that hosts <see cref="CheckBox"/> controls in its cells.</summary>
public class DataGridCheckBoxColumn : DataGridBoundColumn
{
    /// <summary>Identifies the <see cref="IsThreeState"/> dependency property.</summary>
    public static readonly DependencyProperty IsThreeStateProperty = ToggleButton.IsThreeStateProperty.AddOwner(typeof(DataGridCheckBoxColumn), new FrameworkPropertyMetadata(false));

    /// <summary>Gets the style applied to the check box of a cell when the column does not specify one.</summary>
    public static Style DefaultElementStyle => DataGridStyles.CheckBoxElement;

    /// <summary>Gets the style applied to the editing check box of a cell when the column does not specify one.</summary>
    public static Style DefaultEditingElementStyle => DataGridStyles.CheckBoxEditing;

    /// <summary>Gets or sets a value indicating whether the check boxes cycle through three states.</summary>
    public bool IsThreeState { get => (bool)GetValue(IsThreeStateProperty); set => SetValue(IsThreeStateProperty, value); }

    /// <inheritdoc/>
    protected override FrameworkElement GenerateElement(DataGridCell cell, object dataItem) => GenerateCheckBox(isEditing: false);

    /// <inheritdoc/>
    protected override FrameworkElement GenerateEditingElement(DataGridCell cell, object dataItem) => GenerateCheckBox(isEditing: true);

    /// <inheritdoc/>
    protected override object? PrepareCellForEdit(FrameworkElement editingElement, RoutedEventArgs editingEventArgs)
    {
        if (editingElement is not CheckBox checkBox)
        {
            return null;
        }

        _ = checkBox.Focus();
        return checkBox.IsChecked;
    }

    /// <inheritdoc/>
    protected override void RefreshCellContent(FrameworkElement element, string propertyName)
    {
        if (propertyName == nameof(IsThreeState) && element is CheckBox checkBox)
        {
            checkBox.IsThreeState = IsThreeState;
            return;
        }

        base.RefreshCellContent(element, propertyName);
    }

    /// <summary>Builds a check box for a cell.</summary>
    /// <param name="isEditing">Whether the editing element is required.</param>
    /// <returns>The check box.</returns>
    private CheckBox GenerateCheckBox(bool isEditing)
    {
        var checkBox = new CheckBox();
        ApplyStyle(checkBox, isEditing, isEditing ? DefaultEditingElementStyle : DefaultElementStyle);
        checkBox.IsThreeState = IsThreeState;
        ApplyBinding(Binding, checkBox, ToggleButton.IsCheckedProperty);
        return checkBox;
    }
}
