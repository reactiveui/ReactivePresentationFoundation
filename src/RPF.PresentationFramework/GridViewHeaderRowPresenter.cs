// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <summary>Presents the column headers of a <see cref="GridView"/>.</summary>
/// <remarks>
/// The presenter generates one header per column plus a trailing padding header that fills the remaining width.
/// Dragging a header to another position, the floating header and the column header context menu are not implemented;
/// <see cref="AllowsColumnReorder"/> is kept for API compatibility.
/// </remarks>
public class GridViewHeaderRowPresenter : GridViewRowPresenterBase
{
    /// <summary>Identifies the <see cref="ColumnHeaderContainerStyle"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnHeaderContainerStyleProperty = GridView.ColumnHeaderContainerStyleProperty.AddOwner(
        typeof(GridViewHeaderRowPresenter),
        new FrameworkPropertyMetadata(null, static (d, _) => ((GridViewHeaderRowPresenter)d).UpdateGeneratedHeaders()));

    /// <summary>Identifies the <see cref="ColumnHeaderTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnHeaderTemplateProperty = GridView.ColumnHeaderTemplateProperty.AddOwner(
        typeof(GridViewHeaderRowPresenter),
        new FrameworkPropertyMetadata(null, static (d, _) => ((GridViewHeaderRowPresenter)d).UpdateGeneratedHeaders()));

    /// <summary>Identifies the <see cref="ColumnHeaderTemplateSelector"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnHeaderTemplateSelectorProperty = GridView.ColumnHeaderTemplateSelectorProperty.AddOwner(
        typeof(GridViewHeaderRowPresenter),
        new FrameworkPropertyMetadata(null, static (d, _) => ((GridViewHeaderRowPresenter)d).UpdateGeneratedHeaders()));

    /// <summary>Identifies the <see cref="ColumnHeaderStringFormat"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnHeaderStringFormatProperty = GridView.ColumnHeaderStringFormatProperty.AddOwner(
        typeof(GridViewHeaderRowPresenter),
        new FrameworkPropertyMetadata(null, static (d, _) => ((GridViewHeaderRowPresenter)d).UpdateGeneratedHeaders()));

    /// <summary>Identifies the <see cref="AllowsColumnReorder"/> dependency property.</summary>
    public static readonly DependencyProperty AllowsColumnReorderProperty = GridView.AllowsColumnReorderProperty.AddOwner(
        typeof(GridViewHeaderRowPresenter),
        new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="ColumnHeaderContextMenu"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnHeaderContextMenuProperty = GridView.ColumnHeaderContextMenuProperty.AddOwner(
        typeof(GridViewHeaderRowPresenter),
        new FrameworkPropertyMetadata(null, static (d, _) => ((GridViewHeaderRowPresenter)d).UpdateGeneratedHeaders()));

    /// <summary>Identifies the <see cref="ColumnHeaderToolTip"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnHeaderToolTipProperty = GridView.ColumnHeaderToolTipProperty.AddOwner(
        typeof(GridViewHeaderRowPresenter),
        new FrameworkPropertyMetadata(null, static (d, _) => ((GridViewHeaderRowPresenter)d).UpdateGeneratedHeaders()));

    /// <summary>Stores the minimum width of the padding header.</summary>
    private const double PaddingHeaderMinWidth = 2;

    /// <summary>Stores the header that fills the width after the last column.</summary>
    private GridViewColumnHeader? _paddingHeader;

    /// <summary>Stores whether this presenter is inside its measure pass.</summary>
    private bool _measuring;

    /// <summary>Gets or sets the style applied to generated column headers.</summary>
    public Style? ColumnHeaderContainerStyle { get => (Style?)GetValue(ColumnHeaderContainerStyleProperty); set => SetValue(ColumnHeaderContainerStyleProperty, value); }

    /// <summary>Gets or sets the template applied to the content of generated column headers.</summary>
    public DataTemplate? ColumnHeaderTemplate { get => (DataTemplate?)GetValue(ColumnHeaderTemplateProperty); set => SetValue(ColumnHeaderTemplateProperty, value); }

    /// <summary>Gets or sets the selector that picks the template of generated column headers.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DataTemplateSelector? ColumnHeaderTemplateSelector
    {
        get => (DataTemplateSelector?)GetValue(ColumnHeaderTemplateSelectorProperty);
        set => SetValue(ColumnHeaderTemplateSelectorProperty, value);
    }

    /// <summary>Gets or sets the format applied to a string header.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? ColumnHeaderStringFormat { get => (string?)GetValue(ColumnHeaderStringFormatProperty); set => SetValue(ColumnHeaderStringFormatProperty, value); }

    /// <summary>Gets or sets a value indicating whether columns can be reordered.</summary>
    public bool AllowsColumnReorder { get => (bool)GetValue(AllowsColumnReorderProperty)!; set => SetValue(AllowsColumnReorderProperty, value); }

    /// <summary>Gets or sets the context menu of generated column headers.</summary>
    public ContextMenu? ColumnHeaderContextMenu { get => (ContextMenu?)GetValue(ColumnHeaderContextMenuProperty); set => SetValue(ColumnHeaderContextMenuProperty, value); }

    /// <summary>Gets or sets the tooltip of generated column headers.</summary>
    public object? ColumnHeaderToolTip { get => GetValue(ColumnHeaderToolTipProperty); set => SetValue(ColumnHeaderToolTipProperty, value); }

    /// <summary>Gets the column headers in column order, excluding the padding header.</summary>
    internal List<GridViewColumnHeader> ActualColumnHeaders
    {
        get
        {
            EnsureVisualTree();
            var headers = new List<GridViewColumnHeader>(InternalChildren.Count);
            foreach (UIElement child in InternalChildren)
            {
                if (child is GridViewColumnHeader { Role: GridViewColumnHeaderRole.Normal } header)
                {
                    headers.Add(header);
                }
            }

            return headers;
        }
    }

    /// <inheritdoc/>
    internal override void RebuildChildren()
    {
        InternalChildren.ClearInternal();
        _paddingHeader = null;
        if (Columns is not { } columns)
        {
            return;
        }

        GridViewColumnHeader? previous = null;
        foreach (var column in columns)
        {
            var header = CreateHeader(column);
            header.PreviousVisualHeader = previous;
            previous = header;
            _ = InternalChildren.AddInternal(header);
        }

        _paddingHeader = new GridViewColumnHeader { IsInternalGenerated = true, IsHitTestVisible = false };
        _paddingHeader.SetValue(GridViewColumnHeader.RolePropertyKey, GridViewColumnHeaderRole.Padding);
        _ = InternalChildren.AddInternal(_paddingHeader);
    }

    /// <inheritdoc/>
    internal override void OnColumnPropertyChanged(GridViewColumn column, string? propertyName)
    {
        if (propertyName is not (nameof(GridViewColumn.ActualWidth) or nameof(GridViewColumn.Width)))
        {
            NeedUpdateVisualTree = true;
        }

        if (propertyName == nameof(GridViewColumn.ActualWidth) && _measuring)
        {
            return;
        }

        InvalidateMeasure();
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        RegisterWithView();
        EnsureVisualTree();
        if (Columns is not { } columns)
        {
            return default;
        }

        _measuring = true;
        try
        {
            return MeasureHeaders(columns, availableSize);
        }
        finally
        {
            _measuring = false;
        }
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Columns is not { } columns)
        {
            return finalSize;
        }

        var x = 0.0;
        for (var i = 0; i < columns.Count && i < InternalChildren.Count; i++)
        {
            var width = columns[i].ActualWidth;
            InternalChildren[i].Arrange(new(x, 0, width, finalSize.Height));
            x += width;
        }

        _paddingHeader?.Arrange(new(x, 0, Math.Max(PaddingHeaderMinWidth, finalSize.Width - x), finalSize.Height));
        return finalSize;
    }

    /// <inheritdoc/>
    protected override AutomationPeer? OnCreateAutomationPeer() => new GridViewHeaderRowPresenterAutomationPeer(this);

    /// <summary>Makes the grid view of the list view that shows the presenter in its template know the presenter.</summary>
    private void RegisterWithView()
    {
        var owner = TemplatedParent;
        while (owner is FrameworkElement { TemplatedParent: not null } element && owner is not ItemsControl)
        {
            owner = element.TemplatedParent;
        }

        if (owner is not ListView { View: GridView view })
        {
            return;
        }

        view.HeaderRowPresenter = this;
    }

    /// <summary>Measures every header and grows auto-sized columns.</summary>
    /// <param name="columns">The columns.</param>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The desired size of the header row.</returns>
    private Size MeasureHeaders(GridViewColumnCollection columns, Size availableSize)
    {
        var accumulated = 0.0;
        var height = 0.0;
        for (var i = 0; i < columns.Count && i < InternalChildren.Count; i++)
        {
            var column = columns[i];
            var header = InternalChildren[i];
            var auto = double.IsNaN(column.Width);
            header.Measure(new(auto ? double.PositiveInfinity : column.Width, availableSize.Height));
            if (auto)
            {
                _ = column.EnsureWidth(header.DesiredSize.Width);
            }

            accumulated += column.ActualWidth;
            height = Math.Max(height, header.DesiredSize.Height);
        }

        _paddingHeader?.Measure(new(PaddingHeaderMinWidth, height));
        return new(accumulated + PaddingHeaderMinWidth, height);
    }

    /// <summary>Creates the header of a column.</summary>
    /// <param name="column">The column.</param>
    /// <returns>The header container.</returns>
    private GridViewColumnHeader CreateHeader(GridViewColumn column)
    {
        GridViewColumnHeader header = column.Header as GridViewColumnHeader ?? new() { IsInternalGenerated = true, Content = column.Header };
        header.SetValue(GridViewColumnHeader.ColumnPropertyKey, column);
        header.SetValue(GridViewColumnHeader.RolePropertyKey, GridViewColumnHeaderRole.Normal);
        ApplyHeaderProperties(header, column);
        return header;
    }

    /// <summary>Applies the column and presenter appearance to a generated header.</summary>
    /// <param name="header">The header.</param>
    /// <param name="column">The column of the header.</param>
    private void ApplyHeaderProperties(GridViewColumnHeader header, GridViewColumn column)
    {
        if (!header.IsInternalGenerated)
        {
            return;
        }

        header.UpdateProperty(StyleProperty, column.HeaderContainerStyle ?? ColumnHeaderContainerStyle);
        header.UpdateProperty(ContentControl.ContentTemplateProperty, column.HeaderTemplate ?? ColumnHeaderTemplate);
        header.UpdateProperty(ContentControl.ContentTemplateSelectorProperty, column.HeaderTemplateSelector ?? ColumnHeaderTemplateSelector);
        header.UpdateProperty(ContentControl.ContentStringFormatProperty, column.HeaderStringFormat ?? ColumnHeaderStringFormat);
        header.UpdateProperty(ContextMenuProperty, ColumnHeaderContextMenu);
        header.UpdateProperty(ToolTipProperty, ColumnHeaderToolTip);
    }

    /// <summary>Applies the presenter appearance to every generated header.</summary>
    private void UpdateGeneratedHeaders()
    {
        if (Columns is not { } columns)
        {
            return;
        }

        for (var i = 0; i < columns.Count && i < InternalChildren.Count; i++)
        {
            if (InternalChildren[i] is GridViewColumnHeader header)
            {
                ApplyHeaderProperties(header, columns[i]);
            }
        }
    }
}
