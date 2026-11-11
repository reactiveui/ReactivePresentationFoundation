// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <summary>Presents the cells of one row of a <see cref="GridView"/>.</summary>
/// <remarks>
/// Cells are generated from the <see cref="GridViewColumn.DisplayMemberBinding"/> or the cell template of each column.
/// The row presenter does not take part in column reordering.
/// </remarks>
public class GridViewRowPresenter : GridViewRowPresenterBase
{
    /// <summary>Identifies the <see cref="Content"/> dependency property.</summary>
    public static readonly DependencyProperty ContentProperty = ContentControl.ContentProperty.AddOwner(
        typeof(GridViewRowPresenter),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure, static (d, e) => ((GridViewRowPresenter)d).OnContentChanged(e.NewValue)));

    /// <summary>Stores the horizontal margin applied to every cell.</summary>
    private const double CellMargin = 6;

    /// <summary>Stores the width added after the last cell.</summary>
    private const double TrailingWidth = 2;

    /// <summary>Stores whether this presenter is inside its measure pass.</summary>
    private bool _measuring;

    /// <summary>Gets or sets the data item presented by the row.</summary>
    public object? Content { get => GetValue(ContentProperty); set => SetValue(ContentProperty, value); }

    /// <summary>Gets the generated cells in column order.</summary>
    internal IReadOnlyList<UIElement> ActualCells
    {
        get
        {
            EnsureVisualTree();
            var cells = new List<UIElement>(InternalChildren.Count);
            foreach (UIElement child in InternalChildren)
            {
                cells.Add(child);
            }

            return cells;
        }
    }

    /// <inheritdoc/>
    public override string ToString() => $"{GetType()} Content:{Content} Columns.Count:{Columns?.Count ?? 0}";

    /// <inheritdoc/>
    internal override void RebuildChildren()
    {
        InternalChildren.ClearInternal();
        if (Columns is not { } columns)
        {
            return;
        }

        foreach (var column in columns)
        {
            _ = InternalChildren.AddInternal(CreateCell(column));
        }
    }

    /// <inheritdoc/>
    internal override void OnColumnPropertyChanged(GridViewColumn column, string? propertyName)
    {
        if (propertyName is nameof(GridViewColumn.DisplayMemberBinding) or nameof(GridViewColumn.CellTemplate) or nameof(GridViewColumn.CellTemplateSelector))
        {
            NeedUpdateVisualTree = true;
            InvalidateMeasure();
            return;
        }

        if (propertyName is not (nameof(GridViewColumn.ActualWidth) or nameof(GridViewColumn.Width)) || (propertyName == nameof(GridViewColumn.ActualWidth) && _measuring))
        {
            return;
        }

        InvalidateMeasure();
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        EnsureVisualTree();
        if (Columns is not { } columns)
        {
            return default;
        }

        _measuring = true;
        try
        {
            return MeasureCells(columns, availableSize);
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
            var width = Math.Min(Math.Max(0, finalSize.Width - x), columns[i].ActualWidth);
            InternalChildren[i].Arrange(new(x, 0, width, finalSize.Height));
            x += columns[i].ActualWidth;
        }

        return finalSize;
    }

    /// <summary>Measures every cell and grows auto-sized columns.</summary>
    /// <param name="columns">The columns.</param>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The desired size of the row.</returns>
    private Size MeasureCells(GridViewColumnCollection columns, Size availableSize)
    {
        var accumulated = 0.0;
        var height = 0.0;
        for (var i = 0; i < columns.Count && i < InternalChildren.Count; i++)
        {
            var column = columns[i];
            var child = InternalChildren[i];
            var auto = double.IsNaN(column.Width);
            child.Measure(new(auto ? Math.Max(0, availableSize.Width - accumulated) : column.Width, availableSize.Height));
            if (auto)
            {
                _ = column.EnsureWidth(child.DesiredSize.Width);
            }

            accumulated += column.ActualWidth;
            height = Math.Max(height, child.DesiredSize.Height);
        }

        return new(accumulated + TrailingWidth, height);
    }

    /// <summary>Creates the cell of a column.</summary>
    /// <param name="column">The column.</param>
    /// <returns>The cell element.</returns>
    private FrameworkElement CreateCell(GridViewColumn column)
    {
        var margin = new Thickness(CellMargin, 0, CellMargin, 0);
        if (column.DisplayMemberBinding is { } binding)
        {
            var text = new TextBlock { DataContext = Content, Margin = margin };
            _ = text.SetBinding(TextBlock.TextProperty, binding);
            return text;
        }

        return new ContentPresenter
        {
            Content = Content,
            ContentTemplate = column.CellTemplate,
            ContentTemplateSelector = column.CellTemplateSelector,
            Margin = margin,
        };
    }

    /// <summary>Forwards a new data item to the cells.</summary>
    /// <param name="content">The new data item.</param>
    private void OnContentChanged(object? content)
    {
        foreach (UIElement child in InternalChildren)
        {
            if (child is TextBlock text)
            {
                text.DataContext = content;
            }
            else if (child is ContentPresenter presenter)
            {
                presenter.Content = content;
            }
        }
    }
}
