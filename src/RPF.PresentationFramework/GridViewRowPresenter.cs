// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/GridViewRowPresenter.cs.
using System.Collections.Specialized;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Presents the cells of one row of a <see cref="GridView"/>.</summary>
/// <remarks>
/// Cells are generated from the <see cref="GridViewColumn.DisplayMemberBinding"/> or the cell template of each column, once per column in the order in which the columns
/// were added. The presenter arranges them in the display order of the columns, so a column that moves keeps its cell. The columns measure their width from the headers and
/// from the cells of the rows that are on the visible page, as WPF does.
/// </remarks>
public class GridViewRowPresenter : GridViewRowPresenterBase
{
    /// <summary>Identifies the <see cref="Content"/> dependency property.</summary>
    public static readonly DependencyProperty ContentProperty = ContentControl.ContentProperty.AddOwner(
        typeof(GridViewRowPresenter),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure, static (d, e) => ((GridViewRowPresenter)d).OnContentChanged(e.OldValue, e.NewValue)));

    /// <summary>Stores the horizontal margin applied to every cell.</summary>
    private const double CellMargin = 6;

    /// <summary>Stores the number of device independent pixels that the row may be outside the visible page and still count as visible.</summary>
    private const double PageTolerance = 2.0;

    /// <summary>Stores the type of the data item before it was disconnected.</summary>
    private Type? _oldContentType;

    /// <summary>Stores the element that shows the visible page of the rows.</summary>
    private FrameworkElement? _viewPort;

    /// <summary>Stores the item container that shows this row.</summary>
    private FrameworkElement? _viewItem;

    /// <summary>Stores whether the view port was looked up since the last template pass.</summary>
    private bool _viewPortValid;

    /// <summary>Stores whether the row is on the visible page.</summary>
    private bool _isOnCurrentPage;

    /// <summary>Stores whether the answer of <see cref="_isOnCurrentPage"/> is valid for this measure pass.</summary>
    private bool _isOnCurrentPageValid;

    /// <summary>Stores whether the handler of the layout update is attached.</summary>
    private bool _layoutUpdatedHooked;

    /// <summary>Gets or sets the data item presented by the row.</summary>
    public object? Content { get => GetValue(ContentProperty); set => SetValue(ContentProperty, value); }

    /// <summary>Gets the generated cells in the display order of the columns.</summary>
    internal List<UIElement> ActualCells
    {
        get
        {
            OnPreApplyTemplate();
            return CollectActualCells();
        }
    }

    /// <summary>Gets a value indicating whether the row is on the visible page, so that its cells size the automatic columns.</summary>
    /// <remarks>
    /// A row counts when it and its item container are visible by their <see cref="UIElement.Visibility"/> and, where the list scrolls by items, when it lies in the viewport.
    /// <see cref="UIElement.IsVisible"/> is not used because the first layout of a window runs before the window marks its content visible.
    /// </remarks>
    private bool IsOnCurrentPage
    {
        get
        {
            if (!_isOnCurrentPageValid)
            {
                _isOnCurrentPage = Visibility == Visibility.Visible && CheckVisibleOnCurrentPage();
                _isOnCurrentPageValid = true;
            }

            return _isOnCurrentPage;
        }
    }

    /// <inheritdoc/>
    public override string ToString() => $"{GetType()} Content:{Content} Columns.Count:{Columns?.Count ?? 0}";

    /// <inheritdoc/>
    internal override void OnPreApplyTemplate()
    {
        if (NeedUpdateVisualTree)
        {
            InternalChildren.ClearInternal();
            if (Columns is { } columns)
            {
                foreach (var column in columns.ColumnCollection)
                {
                    _ = InternalChildren.AddInternal(CreateCell(column));
                }
            }

            NeedUpdateVisualTree = false;
        }

        _viewPortValid = false;
    }

    /// <inheritdoc/>
    internal override void OnColumnPropertyChanged(GridViewColumn column, string? propertyName)
    {
        var index = column.ActualIndex;
        if (propertyName == nameof(GridViewColumn.ActualWidth) || index < 0 || index >= InternalChildren.Count)
        {
            return;
        }

        if (propertyName == nameof(GridViewColumn.Width))
        {
            InvalidateMeasure();
            return;
        }

        if (propertyName == nameof(GridViewColumn.DisplayMemberBinding))
        {
            UpdateDisplayMemberBinding(index, column);
            return;
        }

        if (InternalChildren[index] is not ContentPresenter presenter)
        {
            return;
        }

        UpdateCellTemplate(presenter, column, propertyName);
    }

    /// <inheritdoc/>
    internal override void OnColumnCollectionChanged(GridViewColumnCollectionChangedEventArgs e)
    {
        base.OnColumnCollectionChanged(e);
        if (e.Action == NotifyCollectionChangedAction.Move)
        {
            InvalidateArrange();
            return;
        }

        ApplyCollectionChange(e);

        InvalidateMeasure();
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        OnPreApplyTemplate();
        if (Columns is not { } columns)
        {
            return default;
        }

        var maxHeight = 0.0;
        var accumulatedWidth = 0.0;
        var desiredWidthListEnsured = false;
        foreach (var column in columns)
        {
            var child = InternalChildren[column.ActualIndex];
            var childConstraintWidth = Math.Max(0.0, availableSize.Width - accumulatedWidth);
            if (column.State is ColumnMeasureState.Init or ColumnMeasureState.Headered)
            {
                if (!desiredWidthListEnsured)
                {
                    EnsureDesiredWidthList();
                    HookLayoutUpdated();
                    desiredWidthListEnsured = true;
                }

                child.Measure(new(childConstraintWidth, availableSize.Height));
                if (IsOnCurrentPage)
                {
                    _ = column.EnsureWidth(child.DesiredSize.Width);
                }

                DesiredWidthList![column.ActualIndex] = column.DesiredWidth;
                accumulatedWidth += column.DesiredWidth;
            }
            else
            {
                var width = column.State == ColumnMeasureState.Data ? column.DesiredWidth : column.Width;
                child.Measure(new(Math.Min(childConstraintWidth, width), availableSize.Height));
                accumulatedWidth += width;
            }

            maxHeight = Math.Max(maxHeight, child.DesiredSize.Height);
        }

        _isOnCurrentPageValid = false;
        return new(accumulatedWidth + PaddingHeaderMinWidth, maxHeight);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Columns is not { } columns)
        {
            return finalSize;
        }

        var accumulatedWidth = 0.0;
        var remainingWidth = finalSize.Width;
        foreach (var column in columns)
        {
            var width = column.State == ColumnMeasureState.SpecificWidth ? column.Width : column.DesiredWidth;
            var childArrangeWidth = Math.Min(remainingWidth, width);
            InternalChildren[column.ActualIndex].Arrange(new(accumulatedWidth, 0, childArrangeWidth, finalSize.Height));
            remainingWidth -= childArrangeWidth;
            accumulatedWidth += childArrangeWidth;
        }

        return finalSize;
    }

    /// <summary>Determines whether a position lies within a span, with the tolerance of a layout.</summary>
    /// <param name="start">The start of the span.</param>
    /// <param name="end">The end of the span.</param>
    /// <param name="position">The position.</param>
    /// <returns>True when the position is within the span.</returns>
    private static bool IsBetween(double start, double end, double position) => start <= position + double.Epsilon && position <= end + double.Epsilon;

    /// <summary>Updates the template or selector of a cell after the one of its column changed.</summary>
    /// <param name="presenter">The cell.</param>
    /// <param name="column">The column.</param>
    /// <param name="propertyName">The name of the property of the column that changed.</param>
    private static void UpdateCellTemplate(ContentPresenter presenter, GridViewColumn column, string? propertyName)
    {
        if (propertyName == nameof(GridViewColumn.CellTemplate))
        {
            if (column.CellTemplate is { } template)
            {
                presenter.ContentTemplate = template;
                return;
            }

            presenter.ClearValue(ContentControl.ContentTemplateProperty);
            return;
        }

        if (propertyName != nameof(GridViewColumn.CellTemplateSelector))
        {
            return;
        }

        if (column.CellTemplateSelector is { } selector)
        {
            presenter.ContentTemplateSelector = selector;
            return;
        }

        presenter.ClearValue(ContentControl.ContentTemplateSelectorProperty);
    }

    /// <summary>Attaches the handler that settles the column widths after the layout pass.</summary>
    private void HookLayoutUpdated()
    {
        if (_layoutUpdatedHooked)
        {
            return;
        }

        _layoutUpdatedHooked = true;
        LayoutUpdated += OnLayoutUpdated;
    }

    /// <summary>Settles the automatic column widths once the cells have been measured, and measures again when a width changed.</summary>
    /// <param name="sender">The presenter.</param>
    /// <param name="e">The event data.</param>
    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        if (SettleWidths(ColumnMeasureState.Data, false))
        {
            InvalidateMeasure();
        }

        LayoutUpdated -= OnLayoutUpdated;
        _layoutUpdatedHooked = false;
    }

    /// <summary>Finds the element that shows the visible page of the rows.</summary>
    private void FindViewPort()
    {
        _viewPortValid = true;
        _viewPort = null;
        _viewItem = TemplatedParent as FrameworkElement;
        if (_viewItem is null || VisualTreeHelper.GetParent(_viewItem) is not VirtualizingPanel)
        {
            return;
        }

        for (var current = VisualTreeHelper.GetParent(_viewItem); current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (current is ScrollContentPresenter { TemplatedParent: ScrollViewer { CanContentScroll: true } } presenter)
            {
                _viewPort = presenter;
                return;
            }
        }
    }

    /// <summary>Determines whether the row is on the visible page of its items control.</summary>
    /// <returns>True when the row is on the page, or when it cannot be told.</returns>
    private bool CheckVisibleOnCurrentPage()
    {
        if (!_viewPortValid)
        {
            FindViewPort();
        }

        if (_viewItem is { Visibility: not Visibility.Visible })
        {
            return false;
        }

        if (_viewItem is null || _viewPort is null)
        {
            return true;
        }

        var top = _viewItem.TranslatePoint(default, _viewPort).Y;
        var bottom = top + _viewItem.RenderSize.Height;
        var portHeight = _viewPort.RenderSize.Height;
        return (IsBetween(0, portHeight, top) && IsBetween(0, portHeight, bottom))
            || IsBetween(top, bottom, PageTolerance)
            || IsBetween(top, bottom, portHeight - PageTolerance);
    }

    /// <summary>Updates what a cell shows after the display member binding of its column changed.</summary>
    /// <param name="index">The index of the cell.</param>
    /// <param name="column">The column.</param>
    private void UpdateDisplayMemberBinding(int index, GridViewColumn column)
    {
        if (InternalChildren[index] is not FrameworkElement cell)
        {
            return;
        }

        if (column.DisplayMemberBinding is { } binding && cell is TextBlock)
        {
            _ = cell.SetBinding(TextBlock.TextProperty, binding);
            return;
        }

        InternalChildren.RemoveAtInternal(index);
        InternalChildren.InsertInternal(index, CreateCell(column));
    }

    /// <summary>Adds, removes or replaces the cells that a change of the columns concerns.</summary>
    /// <param name="e">The change data.</param>
    private void ApplyCollectionChange(GridViewColumnCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            InternalChildren.ClearInternal();
            return;
        }

        if (e.Action is NotifyCollectionChangedAction.Remove or NotifyCollectionChangedAction.Replace)
        {
            InternalChildren.RemoveAtInternal(e.ActualIndex);
        }

        if (e.Action is not (NotifyCollectionChangedAction.Add or NotifyCollectionChangedAction.Replace))
        {
            return;
        }

        AddCell(e);
    }

    /// <summary>Adds the cell of the column that an add or replace notification describes.</summary>
    /// <param name="e">The change data.</param>
    private void AddCell(GridViewColumnCollectionChangedEventArgs e) => _ = InternalChildren.AddInternal(CreateCell((GridViewColumn)e.NewItems![0]!));

    /// <summary>Collects the cells in the display order of the columns.</summary>
    /// <returns>The cells, or an empty list while the cells do not match the columns.</returns>
    private List<UIElement> CollectActualCells()
    {
        var list = new List<UIElement>();
        if (Columns is not { } columns || InternalChildren.Count != columns.Count)
        {
            return list;
        }

        var indexList = columns.IndexList;
        for (var i = 0; i < columns.Count; i++)
        {
            list.Add(InternalChildren[indexList[i]]);
        }

        return list;
    }

    /// <summary>Creates the cell of a column.</summary>
    /// <param name="column">The column.</param>
    /// <returns>The cell element.</returns>
    private FrameworkElement CreateCell(GridViewColumn column)
    {
        FrameworkElement cell;
        if (column.DisplayMemberBinding is { } binding)
        {
            var text = new TextBlock { DataContext = Content };
            _ = text.SetBinding(TextBlock.TextProperty, binding);
            cell = text;
        }
        else
        {
            var presenter = new ContentPresenter { Content = Content };
            if (column.CellTemplate is { } template)
            {
                presenter.ContentTemplate = template;
            }

            if (column.CellTemplateSelector is { } selector)
            {
                presenter.ContentTemplateSelector = selector;
            }

            cell = presenter;
        }

        if (TemplatedParent is ContentControl parent)
        {
            cell.VerticalAlignment = parent.VerticalContentAlignment;
            cell.HorizontalAlignment = parent.HorizontalContentAlignment;
        }

        cell.Margin = new(CellMargin, 0, CellMargin, 0);
        return cell;
    }

    /// <summary>Gives the cells a new data item, or rebuilds them when the type of the data item changed.</summary>
    /// <param name="oldContent">The previous data item.</param>
    /// <param name="newContent">The new data item.</param>
    private void OnContentChanged(object? oldContent, object? newContent)
    {
        var oldType = oldContent?.GetType();
        var newType = newContent?.GetType();
        if (ReferenceEquals(newContent, ContentControl.DisconnectedItem))
        {
            _oldContentType = oldType;
            newType = oldType;
        }
        else if (ReferenceEquals(oldContent, ContentControl.DisconnectedItem))
        {
            oldType = _oldContentType;
        }

        if (oldType != newType)
        {
            NeedUpdateVisualTree = true;
            return;
        }

        UpdateCells();
    }

    /// <summary>Gives every cell the current data item and the alignment of the item container.</summary>
    private void UpdateCells()
    {
        var parent = TemplatedParent as ContentControl;
        foreach (var child in InternalChildren)
        {
            var cell = (FrameworkElement)child;
            if (cell is ContentPresenter presenter)
            {
                presenter.Content = Content;
            }
            else
            {
                cell.DataContext = Content;
            }

            if (parent is null)
            {
                continue;
            }

            cell.VerticalAlignment = parent.VerticalContentAlignment;
            cell.HorizontalAlignment = parent.HorizontalContentAlignment;
        }
    }
}
