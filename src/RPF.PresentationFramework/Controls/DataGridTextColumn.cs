// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Represents a <see cref="DataGrid"/> column that hosts textual content in its cells.</summary>
public class DataGridTextColumn : DataGridBoundColumn
{
    /// <summary>Identifies the <see cref="FontFamily"/> dependency property.</summary>
    public static readonly DependencyProperty FontFamilyProperty = TextElement.FontFamilyProperty.AddOwner(typeof(DataGridTextColumn));

    /// <summary>Identifies the <see cref="FontSize"/> dependency property.</summary>
    public static readonly DependencyProperty FontSizeProperty = TextElement.FontSizeProperty.AddOwner(typeof(DataGridTextColumn));

    /// <summary>Identifies the <see cref="FontStyle"/> dependency property.</summary>
    public static readonly DependencyProperty FontStyleProperty = TextElement.FontStyleProperty.AddOwner(typeof(DataGridTextColumn));

    /// <summary>Identifies the <see cref="FontWeight"/> dependency property.</summary>
    public static readonly DependencyProperty FontWeightProperty = TextElement.FontWeightProperty.AddOwner(typeof(DataGridTextColumn));

    /// <summary>Identifies the <see cref="Foreground"/> dependency property.</summary>
    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(typeof(DataGridTextColumn));

    /// <summary>Gets the style applied to the text element of a cell when the column does not specify one.</summary>
    public static Style DefaultElementStyle => DataGridStyles.TextBlock;

    /// <summary>Gets the style applied to the editing text box of a cell when the column does not specify one.</summary>
    public static Style DefaultEditingElementStyle => DataGridStyles.TextBox;

    /// <summary>Gets or sets the font family of the cell text.</summary>
    public FontFamily FontFamily { get => (FontFamily)GetValue(FontFamilyProperty); set => SetValue(FontFamilyProperty, value); }

    /// <summary>Gets or sets the font size of the cell text.</summary>
    [TypeConverter(typeof(FontSizeConverter))]
    public double FontSize { get => (double)GetValue(FontSizeProperty); set => SetValue(FontSizeProperty, value); }

    /// <summary>Gets or sets the font style of the cell text.</summary>
    public FontStyle FontStyle { get => (FontStyle)GetValue(FontStyleProperty); set => SetValue(FontStyleProperty, value); }

    /// <summary>Gets or sets the font weight of the cell text.</summary>
    public FontWeight FontWeight { get => (FontWeight)GetValue(FontWeightProperty); set => SetValue(FontWeightProperty, value); }

    /// <summary>Gets or sets the brush of the cell text.</summary>
    public Brush Foreground { get => (Brush)GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }

    /// <inheritdoc/>
    protected override FrameworkElement GenerateElement(DataGridCell cell, object dataItem)
    {
        var textBlock = new TextBlock();
        SyncProperties(textBlock);
        ApplyStyle(textBlock, isEditing: false, DefaultElementStyle);
        ApplyBinding(Binding, textBlock, TextBlock.TextProperty);
        return textBlock;
    }

    /// <inheritdoc/>
    protected override FrameworkElement GenerateEditingElement(DataGridCell cell, object dataItem)
    {
        var textBox = new TextBox();
        SyncProperties(textBox);
        ApplyStyle(textBox, isEditing: true, DefaultEditingElementStyle);
        ApplyBinding(Binding, textBox, TextBox.TextProperty);
        return textBox;
    }

    /// <inheritdoc/>
    protected override object? PrepareCellForEdit(FrameworkElement editingElement, RoutedEventArgs editingEventArgs)
    {
        if (editingElement is not TextBox textBox)
        {
            return null;
        }

        _ = textBox.Focus();
        var original = textBox.Text;
        textBox.SelectAll();
        return original;
    }

    /// <inheritdoc/>
    protected override void CancelCellEdit(FrameworkElement editingElement, object? uneditedValue)
    {
        if (editingElement is not TextBox textBox)
        {
            return;
        }

        textBox.Text = uneditedValue as string ?? string.Empty;
    }

    /// <inheritdoc/>
    protected override bool CommitCellEdit(FrameworkElement editingElement)
    {
        var expression = editingElement is TextBox textBox ? BindingOperations.GetBindingExpression(textBox, TextBox.TextProperty) : null;
        expression?.UpdateSource();
        return expression?.HasError != true;
    }

    /// <inheritdoc/>
    protected override void RefreshCellContent(FrameworkElement element, string propertyName)
    {
        if (propertyName is nameof(FontFamily) or nameof(FontSize) or nameof(FontStyle) or nameof(FontWeight) or nameof(Foreground))
        {
            SyncProperties(element);
            return;
        }

        base.RefreshCellContent(element, propertyName);
    }

    /// <summary>Copies the font settings of the column to a cell element.</summary>
    /// <param name="element">The cell element.</param>
    private void SyncProperties(FrameworkElement element)
    {
        DataGridStyles.Sync(this, FontFamilyProperty, element, TextElement.FontFamilyProperty);
        DataGridStyles.Sync(this, FontSizeProperty, element, TextElement.FontSizeProperty);
        DataGridStyles.Sync(this, FontStyleProperty, element, TextElement.FontStyleProperty);
        DataGridStyles.Sync(this, FontWeightProperty, element, TextElement.FontWeightProperty);
        DataGridStyles.Sync(this, ForegroundProperty, element, TextElement.ForegroundProperty);
    }
}
