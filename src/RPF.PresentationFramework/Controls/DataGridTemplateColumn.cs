// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Represents a <see cref="DataGrid"/> column that hosts template-specified content in its cells.</summary>
public class DataGridTemplateColumn : DataGridColumn
{
    /// <summary>Identifies the <see cref="CellTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty CellTemplateProperty = DependencyProperty.Register(nameof(CellTemplate), typeof(DataTemplate), typeof(DataGridTemplateColumn), new(null));

    /// <summary>Identifies the <see cref="CellTemplateSelector"/> dependency property.</summary>
    public static readonly DependencyProperty CellTemplateSelectorProperty =
        DependencyProperty.Register(nameof(CellTemplateSelector), typeof(DataTemplateSelector), typeof(DataGridTemplateColumn), new(null));

    /// <summary>Identifies the <see cref="CellEditingTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty CellEditingTemplateProperty =
        DependencyProperty.Register(nameof(CellEditingTemplate), typeof(DataTemplate), typeof(DataGridTemplateColumn), new(null));

    /// <summary>Identifies the <see cref="CellEditingTemplateSelector"/> dependency property.</summary>
    public static readonly DependencyProperty CellEditingTemplateSelectorProperty =
        DependencyProperty.Register(nameof(CellEditingTemplateSelector), typeof(DataTemplateSelector), typeof(DataGridTemplateColumn), new(null));

    /// <summary>Gets or sets the template that displays a cell that is being edited.</summary>
    public DataTemplate? CellEditingTemplate { get => (DataTemplate?)GetValue(CellEditingTemplateProperty); set => SetValue(CellEditingTemplateProperty, value); }

    /// <summary>Gets or sets the selector that chooses the template of a cell that is being edited.</summary>
    public DataTemplateSelector? CellEditingTemplateSelector
    {
        get => (DataTemplateSelector?)GetValue(CellEditingTemplateSelectorProperty);
        set => SetValue(CellEditingTemplateSelectorProperty, value);
    }

    /// <summary>Gets or sets the template that displays a cell.</summary>
    public DataTemplate? CellTemplate { get => (DataTemplate?)GetValue(CellTemplateProperty); set => SetValue(CellTemplateProperty, value); }

    /// <summary>Gets or sets the selector that chooses the template of a cell.</summary>
    public DataTemplateSelector? CellTemplateSelector { get => (DataTemplateSelector?)GetValue(CellTemplateSelectorProperty); set => SetValue(CellTemplateSelectorProperty, value); }

    /// <inheritdoc/>
    protected override FrameworkElement GenerateElement(DataGridCell cell, object dataItem) => LoadTemplateContent(false, dataItem);

    /// <inheritdoc/>
    protected override FrameworkElement GenerateEditingElement(DataGridCell cell, object dataItem) => LoadTemplateContent(true, dataItem);

    /// <inheritdoc/>
    protected override void RefreshCellContent(FrameworkElement element, string propertyName)
    {
        if (element is not ContentPresenter presenter
            || propertyName is not (nameof(CellTemplate) or nameof(CellTemplateSelector) or nameof(CellEditingTemplate) or nameof(CellEditingTemplateSelector)))
        {
            return;
        }

        ApplyTemplate(presenter, propertyName.StartsWith("CellEditing", StringComparison.Ordinal));
    }

    /// <summary>Creates a content presenter that shows the row item with the cell templates.</summary>
    /// <param name="isEditing">Whether the editing templates apply.</param>
    /// <param name="dataItem">The row item.</param>
    /// <returns>The presenter.</returns>
    private ContentPresenter LoadTemplateContent(bool isEditing, object dataItem)
    {
        var presenter = new ContentPresenter { Content = dataItem };
        ApplyTemplate(presenter, isEditing);
        return presenter;
    }

    /// <summary>Applies the cell templates to a presenter.</summary>
    /// <param name="presenter">The presenter.</param>
    /// <param name="isEditing">Whether the editing templates apply.</param>
    private void ApplyTemplate(ContentPresenter presenter, bool isEditing)
    {
        var template = isEditing ? CellEditingTemplate : CellTemplate;
        var selector = isEditing ? CellEditingTemplateSelector : CellTemplateSelector;
        if (template is null && selector is null && isEditing)
        {
            template = CellTemplate;
            selector = CellTemplateSelector;
        }

        presenter.ContentTemplate = template;
        presenter.ContentTemplateSelector = selector;
    }
}
