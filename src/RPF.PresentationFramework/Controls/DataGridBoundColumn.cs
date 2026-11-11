// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Data;

namespace System.Windows.Controls;

/// <summary>Represents a <see cref="DataGrid"/> column whose cells display a value obtained through a binding.</summary>
public abstract class DataGridBoundColumn : DataGridColumn
{
    /// <summary>Identifies the <see cref="ElementStyle"/> dependency property.</summary>
    public static readonly DependencyProperty ElementStyleProperty = DependencyProperty.Register(
        nameof(ElementStyle),
        typeof(Style),
        typeof(DataGridBoundColumn),
        new(null));

    /// <summary>Identifies the <see cref="EditingElementStyle"/> dependency property.</summary>
    public static readonly DependencyProperty EditingElementStyleProperty = DependencyProperty.Register(
        nameof(EditingElementStyle),
        typeof(Style),
        typeof(DataGridBoundColumn),
        new(null));

    /// <summary>Stores the binding that supplies the value of the cells.</summary>
    private BindingBase? _binding;

    /// <summary>Initializes a new instance of the <see cref="DataGridBoundColumn"/> class.</summary>
    protected DataGridBoundColumn()
    {
    }

    /// <summary>Gets or sets the binding that supplies the value of the cells.</summary>
    public virtual BindingBase? Binding
    {
        get => _binding;
        set
        {
            if (ReferenceEquals(_binding, value))
            {
                return;
            }

            var oldBinding = _binding;
            _binding = value;
            ClipboardContentBinding ??= value;
            OnBindingChanged(oldBinding, value);
        }
    }

    /// <inheritdoc/>
    public override BindingBase? ClipboardContentBinding { get => base.ClipboardContentBinding ?? _binding; set => base.ClipboardContentBinding = value; }

    /// <summary>Gets or sets the style applied to the element that edits a cell.</summary>
    public Style? EditingElementStyle { get => (Style?)GetValue(EditingElementStyleProperty); set => SetValue(EditingElementStyleProperty, value); }

    /// <summary>Gets or sets the style applied to the element that displays a cell.</summary>
    public Style? ElementStyle { get => (Style?)GetValue(ElementStyleProperty); set => SetValue(ElementStyleProperty, value); }

    /// <summary>Applies a binding to a property of an element, or clears an earlier one.</summary>
    /// <param name="binding">The binding, or null to clear.</param>
    /// <param name="target">The element that receives the binding.</param>
    /// <param name="property">The property that is bound.</param>
    internal static void ApplyBinding(BindingBase? binding, DependencyObject target, DependencyProperty property)
    {
        if (binding is null)
        {
            BindingOperations.ClearBinding(target, property);
            return;
        }

        _ = BindingOperations.SetBinding(target, property, binding);
    }

    /// <summary>Applies the element or editing style to a generated element.</summary>
    /// <param name="element">The generated element.</param>
    /// <param name="isEditing">Whether the element edits the cell.</param>
    /// <param name="defaultStyle">The style applied when the column does not specify one.</param>
    internal void ApplyStyle(FrameworkElement element, bool isEditing, Style? defaultStyle)
    {
        var style = isEditing ? EditingElementStyle : ElementStyle;
        style ??= defaultStyle;
        if (style is null)
        {
            return;
        }

        element.Style = style;
    }

    /// <summary>Called when <see cref="Binding"/> changed.</summary>
    /// <param name="oldBinding">The previous binding.</param>
    /// <param name="newBinding">The new binding.</param>
    protected virtual void OnBindingChanged(BindingBase? oldBinding, BindingBase? newBinding)
    {
        if (newBinding is Binding { Path: { } path } && string.IsNullOrEmpty(SortMemberPath))
        {
            SortMemberPath = path.Path;
        }

        NotifyPropertyChanged(nameof(Binding));
    }

    /// <inheritdoc/>
    protected override bool OnCoerceIsReadOnly(bool baseValue) => baseValue;

    /// <inheritdoc/>
    protected override void RefreshCellContent(FrameworkElement element, string propertyName)
    {
        if (propertyName is not (nameof(ElementStyle) or nameof(EditingElementStyle)))
        {
            return;
        }

        ApplyStyle(element, propertyName == nameof(EditingElementStyle), null);
    }
}
