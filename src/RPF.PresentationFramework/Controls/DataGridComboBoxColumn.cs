// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Windows.Controls.Primitives;
using System.Windows.Data;

namespace System.Windows.Controls;

/// <summary>Represents a <see cref="DataGrid"/> column that hosts <see cref="ComboBox"/> controls in its cells.</summary>
public class DataGridComboBoxColumn : DataGridColumn
{
    /// <summary>Identifies the <see cref="ElementStyle"/> dependency property.</summary>
    public static readonly DependencyProperty ElementStyleProperty = DataGridBoundColumn.ElementStyleProperty.AddOwner(
        typeof(DataGridComboBoxColumn),
        new FrameworkPropertyMetadata(DefaultElementStyle));

    /// <summary>Identifies the <see cref="EditingElementStyle"/> dependency property.</summary>
    public static readonly DependencyProperty EditingElementStyleProperty = DataGridBoundColumn.EditingElementStyleProperty.AddOwner(
        typeof(DataGridComboBoxColumn),
        new FrameworkPropertyMetadata(DefaultEditingElementStyle));

    /// <summary>Identifies the <see cref="ItemsSource"/> dependency property.</summary>
    public static readonly DependencyProperty ItemsSourceProperty = ItemsControl.ItemsSourceProperty.AddOwner(typeof(DataGridComboBoxColumn));

    /// <summary>Identifies the <see cref="DisplayMemberPath"/> dependency property.</summary>
    public static readonly DependencyProperty DisplayMemberPathProperty = ItemsControl.DisplayMemberPathProperty.AddOwner(typeof(DataGridComboBoxColumn));

    /// <summary>Identifies the <see cref="SelectedValuePath"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedValuePathProperty = Selector.SelectedValuePathProperty.AddOwner(typeof(DataGridComboBoxColumn));

    /// <summary>Stores the binding to the selected item.</summary>
    private BindingBase? _selectedItemBinding;

    /// <summary>Stores the binding to the selected value.</summary>
    private BindingBase? _selectedValueBinding;

    /// <summary>Stores the binding to the text.</summary>
    private BindingBase? _textBinding;

    /// <summary>Gets the key of the style that a combo box text element uses.</summary>
    public static ComponentResourceKey TextBlockComboBoxStyleKey { get; } = new(typeof(DataGrid), "TextBlockComboBoxStyleKey");

    /// <summary>Gets the style applied to the text element of a cell when the column does not specify one.</summary>
    public static Style DefaultElementStyle => DataGridStyles.ComboBoxElement;

    /// <summary>Gets the style applied to the editing combo box of a cell when the column does not specify one.</summary>
    public static Style DefaultEditingElementStyle => DataGridStyles.ComboBoxEditing;

    /// <inheritdoc/>
    public override BindingBase? ClipboardContentBinding
    {
        get => base.ClipboardContentBinding ?? _textBinding ?? _selectedValueBinding ?? _selectedItemBinding;
        set => base.ClipboardContentBinding = value;
    }

    /// <summary>Gets or sets the path of the item property that is displayed.</summary>
    public string DisplayMemberPath { get => (string)GetValue(DisplayMemberPathProperty); set => SetValue(DisplayMemberPathProperty, value); }

    /// <summary>Gets or sets the style applied to the editing combo box.</summary>
    public Style? EditingElementStyle { get => (Style?)GetValue(EditingElementStyleProperty); set => SetValue(EditingElementStyleProperty, value); }

    /// <summary>Gets or sets the style applied to the text element.</summary>
    public Style? ElementStyle { get => (Style?)GetValue(ElementStyleProperty); set => SetValue(ElementStyleProperty, value); }

    /// <summary>Gets or sets the items the combo boxes offer.</summary>
    public IEnumerable? ItemsSource { get => (IEnumerable?)GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }

    /// <summary>Gets or sets the binding to the selected item.</summary>
    public virtual BindingBase? SelectedItemBinding
    {
        get => _selectedItemBinding;
        set
        {
            if (ReferenceEquals(_selectedItemBinding, value))
            {
                return;
            }

            var oldBinding = _selectedItemBinding;
            _selectedItemBinding = value;
            OnSelectedItemBindingChanged(oldBinding, value);
        }
    }

    /// <summary>Gets or sets the binding to the selected value.</summary>
    public virtual BindingBase? SelectedValueBinding
    {
        get => _selectedValueBinding;
        set
        {
            if (ReferenceEquals(_selectedValueBinding, value))
            {
                return;
            }

            var oldBinding = _selectedValueBinding;
            _selectedValueBinding = value;
            OnSelectedValueBindingChanged(oldBinding, value);
        }
    }

    /// <summary>Gets or sets the path of the item property that is used as the selected value.</summary>
    public string SelectedValuePath { get => (string)GetValue(SelectedValuePathProperty); set => SetValue(SelectedValuePathProperty, value); }

    /// <summary>Gets or sets the binding to the text.</summary>
    public virtual BindingBase? TextBinding
    {
        get => _textBinding;
        set
        {
            if (ReferenceEquals(_textBinding, value))
            {
                return;
            }

            var oldBinding = _textBinding;
            _textBinding = value;
            OnTextBindingChanged(oldBinding, value);
        }
    }

    /// <inheritdoc/>
    internal override void InvokeRefreshCellContent(DataGridCell cell, string propertyName)
    {
        if (propertyName is nameof(ElementStyle) or nameof(EditingElementStyle))
        {
            if ((propertyName == nameof(ElementStyle)) != cell.IsEditing)
            {
                cell.RefreshContent();
            }

            return;
        }

        base.InvokeRefreshCellContent(cell, propertyName);
    }

    /// <inheritdoc/>
    protected override FrameworkElement GenerateElement(DataGridCell cell, object dataItem)
    {
        var comboBox = new TextBlockComboBox();
        ApplyCellStyle(comboBox, ElementStyle);
        ApplyComboBoxProperties(comboBox);
        return comboBox;
    }

    /// <inheritdoc/>
    protected override FrameworkElement GenerateEditingElement(DataGridCell cell, object dataItem)
    {
        var comboBox = new ComboBox();
        ApplyCellStyle(comboBox, EditingElementStyle);
        ApplyComboBoxProperties(comboBox);
        return comboBox;
    }

    /// <inheritdoc/>
    protected override object? PrepareCellForEdit(FrameworkElement editingElement, RoutedEventArgs editingEventArgs)
    {
        if (editingElement is not ComboBox comboBox)
        {
            return null;
        }

        _ = comboBox.Focus();
        if (SelectedItemBinding is not null)
        {
            return comboBox.SelectedItem;
        }

        return SelectedValueBinding is not null ? comboBox.SelectedValue : comboBox.Text;
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1181", Justification = "WPF declares this protected override; its editable-text flow-direction handling remains incomplete.")]
    protected override void CancelCellEdit(FrameworkElement editingElement, object? uneditedValue) => base.CancelCellEdit(editingElement, uneditedValue);

    /// <inheritdoc/>
    protected override bool CommitCellEdit(FrameworkElement editingElement)
    {
        if (editingElement is not ComboBox comboBox)
        {
            return true;
        }

        var valid = true;
        foreach (var property in new[] { Selector.SelectedItemProperty, Selector.SelectedValueProperty, ComboBox.TextProperty })
        {
            var expression = BindingOperations.GetBindingExpression(comboBox, property);
            expression?.UpdateSource();
            valid &= expression?.HasError != true;
        }

        return valid;
    }

    /// <inheritdoc/>
    protected override void RefreshCellContent(FrameworkElement element, string propertyName)
    {
        if (element is not ComboBox comboBox)
        {
            return;
        }

        ApplyComboBoxProperties(comboBox);
    }

    /// <inheritdoc/>
    protected override bool OnCoerceIsReadOnly(bool baseValue) => baseValue;

    /// <summary>Called when <see cref="SelectedItemBinding"/> changed.</summary>
    /// <param name="oldBinding">The previous binding.</param>
    /// <param name="newBinding">The new binding.</param>
    protected virtual void OnSelectedItemBindingChanged(BindingBase? oldBinding, BindingBase? newBinding) => NotifyPropertyChanged(nameof(SelectedItemBinding));

    /// <summary>Called when <see cref="SelectedValueBinding"/> changed.</summary>
    /// <param name="oldBinding">The previous binding.</param>
    /// <param name="newBinding">The new binding.</param>
    protected virtual void OnSelectedValueBindingChanged(BindingBase? oldBinding, BindingBase? newBinding) => NotifyPropertyChanged(nameof(SelectedValueBinding));

    /// <summary>Called when <see cref="TextBinding"/> changed.</summary>
    /// <param name="oldBinding">The previous binding.</param>
    /// <param name="newBinding">The new binding.</param>
    protected virtual void OnTextBindingChanged(BindingBase? oldBinding, BindingBase? newBinding) => NotifyPropertyChanged(nameof(TextBinding));

    /// <summary>Applies a style to a generated element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="style">The column style, or null.</param>
    private static void ApplyCellStyle(FrameworkElement element, Style? style)
    {
        if (style is null)
        {
            return;
        }

        element.Style = style;
    }

    /// <summary>Copies the column settings to a combo box.</summary>
    /// <param name="comboBox">The combo box.</param>
    private void ApplyComboBoxProperties(ComboBox comboBox)
    {
        comboBox.ItemsSource = ItemsSource;
        comboBox.DisplayMemberPath = DisplayMemberPath;
        comboBox.SelectedValuePath = SelectedValuePath;
        DataGridBoundColumn.ApplyBinding(_selectedItemBinding, comboBox, Selector.SelectedItemProperty);
        DataGridBoundColumn.ApplyBinding(_selectedValueBinding, comboBox, Selector.SelectedValueProperty);
        DataGridBoundColumn.ApplyBinding(_textBinding, comboBox, ComboBox.TextProperty);
    }

    /// <summary>Uses the theme's text-like template for a non-editing combo box.</summary>
    private sealed class TextBlockComboBox : ComboBox
    {
        /// <summary>Assigns the WPF theme key and excludes the display element from tab navigation.</summary>
        static TextBlockComboBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(TextBlockComboBox), new FrameworkPropertyMetadata(TextBlockComboBoxStyleKey));
            System.Windows.Input.KeyboardNavigation.IsTabStopProperty.OverrideMetadata(typeof(TextBlockComboBox), new FrameworkPropertyMetadata(false));
        }
    }
}
