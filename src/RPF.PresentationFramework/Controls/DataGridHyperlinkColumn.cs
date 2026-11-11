// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Data;
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Represents a <see cref="DataGrid"/> column that hosts hyperlinks in its cells.</summary>
public class DataGridHyperlinkColumn : DataGridBoundColumn
{
    /// <summary>Identifies the <see cref="TargetName"/> dependency property.</summary>
    public static readonly DependencyProperty TargetNameProperty = Hyperlink.TargetNameProperty.AddOwner(typeof(DataGridHyperlinkColumn), new FrameworkPropertyMetadata(string.Empty));

    /// <summary>Stores the binding that supplies the text of the hyperlinks.</summary>
    private BindingBase? _contentBinding;

    /// <summary>Gets the style applied to the text element of a cell when the column does not specify one.</summary>
    public static Style DefaultElementStyle => DataGridStyles.TextBlock;

    /// <summary>Gets the style applied to the editing text box of a cell when the column does not specify one.</summary>
    public static Style DefaultEditingElementStyle => DataGridStyles.TextBox;

    /// <summary>Gets or sets the binding that supplies the text of the hyperlinks.</summary>
    public BindingBase? ContentBinding
    {
        get => _contentBinding;
        set
        {
            if (ReferenceEquals(_contentBinding, value))
            {
                return;
            }

            var oldBinding = _contentBinding;
            _contentBinding = value;
            OnContentBindingChanged(oldBinding, value);
        }
    }

    /// <summary>Gets or sets the name of the frame or window that opens the navigation target.</summary>
    public string TargetName { get => (string)GetValue(TargetNameProperty); set => SetValue(TargetNameProperty, value); }

    /// <inheritdoc/>
    protected override FrameworkElement GenerateElement(DataGridCell cell, object dataItem)
    {
        var run = new Run();
        var hyperlink = new Hyperlink(run);
        ApplyBinding(_contentBinding ?? Binding, run, Run.TextProperty);
        ApplyBinding(Binding, hyperlink, Hyperlink.NavigateUriProperty);
        DataGridStyles.Sync(this, TargetNameProperty, hyperlink, Hyperlink.TargetNameProperty);
        var textBlock = new TextBlock();
        textBlock.Inlines.Add(hyperlink);
        ApplyStyle(textBlock, isEditing: false, DefaultElementStyle);
        return textBlock;
    }

    /// <inheritdoc/>
    protected override FrameworkElement GenerateEditingElement(DataGridCell cell, object dataItem)
    {
        var textBox = new TextBox();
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
        if (propertyName == nameof(TargetName) && element is TextBlock { Inlines.FirstInline: Hyperlink hyperlink })
        {
            hyperlink.TargetName = TargetName;
            return;
        }

        base.RefreshCellContent(element, propertyName);
    }

    /// <summary>Called when <see cref="ContentBinding"/> changed.</summary>
    /// <param name="oldBinding">The previous binding.</param>
    /// <param name="newBinding">The new binding.</param>
    protected virtual void OnContentBindingChanged(BindingBase? oldBinding, BindingBase? newBinding) => NotifyPropertyChanged(nameof(ContentBinding));
}
