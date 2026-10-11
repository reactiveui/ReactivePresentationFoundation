// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Represents a column of a <see cref="DataGrid"/>.</summary>
/// <remarks>
/// RPF sizes an auto-width column to the widest header or cell it has measured; the width never shrinks while the column stays in use.
/// Star widths share the width that remains after the other columns were sized.
/// </remarks>
public abstract class DataGridColumn : DependencyObject
{
    /// <summary>Identifies the <see cref="Header"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(nameof(Header), typeof(object), typeof(DataGridColumn), new(null, OnVisualPropertyChanged));

    /// <summary>Identifies the <see cref="HeaderStyle"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderStyleProperty = DependencyProperty.Register(nameof(HeaderStyle), typeof(Style), typeof(DataGridColumn), new(null, OnVisualPropertyChanged));

    /// <summary>Identifies the <see cref="HeaderStringFormat"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderStringFormatProperty =
        DependencyProperty.Register(nameof(HeaderStringFormat), typeof(string), typeof(DataGridColumn), new(null, OnVisualPropertyChanged));

    /// <summary>Identifies the <see cref="HeaderTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderTemplateProperty =
        DependencyProperty.Register(nameof(HeaderTemplate), typeof(DataTemplate), typeof(DataGridColumn), new(null, OnVisualPropertyChanged));

    /// <summary>Identifies the <see cref="HeaderTemplateSelector"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderTemplateSelectorProperty =
        DependencyProperty.Register(nameof(HeaderTemplateSelector), typeof(DataTemplateSelector), typeof(DataGridColumn), new(null, OnVisualPropertyChanged));

    /// <summary>Identifies the <see cref="CellStyle"/> dependency property.</summary>
    public static readonly DependencyProperty CellStyleProperty = DependencyProperty.Register(nameof(CellStyle), typeof(Style), typeof(DataGridColumn), new(null, OnVisualPropertyChanged));

    /// <summary>Identifies the <see cref="IsReadOnly"/> dependency property.</summary>
    public static readonly DependencyProperty IsReadOnlyProperty = DependencyProperty.Register(
        nameof(IsReadOnly),
        typeof(bool),
        typeof(DataGridColumn),
        new(false, OnVisualPropertyChanged, static (d, baseValue) => ((DataGridColumn)d).OnCoerceIsReadOnly((bool)baseValue!)));

    /// <summary>Identifies the <see cref="Width"/> dependency property.</summary>
    public static readonly DependencyProperty WidthProperty =
        DependencyProperty.Register(nameof(Width), typeof(DataGridLength), typeof(DataGridColumn), new(DataGridLength.Auto, OnWidthPropertyChanged));

    /// <summary>Identifies the <see cref="MinWidth"/> dependency property.</summary>
    public static readonly DependencyProperty MinWidthProperty = DependencyProperty.Register(nameof(MinWidth), typeof(double), typeof(DataGridColumn), new(20.0, OnWidthPropertyChanged));

    /// <summary>Identifies the <see cref="MaxWidth"/> dependency property.</summary>
    public static readonly DependencyProperty MaxWidthProperty =
        DependencyProperty.Register(nameof(MaxWidth), typeof(double), typeof(DataGridColumn), new(double.PositiveInfinity, OnWidthPropertyChanged));

    /// <summary>Identifies the <see cref="ActualWidth"/> dependency property.</summary>
    public static readonly DependencyProperty ActualWidthProperty = DependencyProperty.Register(nameof(ActualWidth), typeof(double), typeof(DataGridColumn), new(0.0));

    /// <summary>Identifies the <see cref="Visibility"/> dependency property.</summary>
    public static readonly DependencyProperty VisibilityProperty =
        DependencyProperty.Register(nameof(Visibility), typeof(Visibility), typeof(DataGridColumn), new(Visibility.Visible, OnColumnLayoutChanged));

    /// <summary>Identifies the <see cref="CanUserSort"/> dependency property.</summary>
    public static readonly DependencyProperty CanUserSortProperty = DependencyProperty.Register(nameof(CanUserSort), typeof(bool), typeof(DataGridColumn), new(true, OnVisualPropertyChanged));

    /// <summary>Identifies the <see cref="SortMemberPath"/> dependency property.</summary>
    public static readonly DependencyProperty SortMemberPathProperty = DependencyProperty.Register(nameof(SortMemberPath), typeof(string), typeof(DataGridColumn), new(string.Empty));

    /// <summary>Identifies the <see cref="SortDirection"/> dependency property.</summary>
    public static readonly DependencyProperty SortDirectionProperty =
        DependencyProperty.Register(nameof(SortDirection), typeof(ListSortDirection?), typeof(DataGridColumn), new(null, OnVisualPropertyChanged));

    /// <summary>Identifies the <see cref="IsFrozen"/> dependency property.</summary>
    public static readonly DependencyProperty IsFrozenProperty = DependencyProperty.Register(nameof(IsFrozen), typeof(bool), typeof(DataGridColumn), new(false));

    /// <summary>Identifies the <see cref="CanUserReorder"/> dependency property.</summary>
    public static readonly DependencyProperty CanUserReorderProperty = DependencyProperty.Register(nameof(CanUserReorder), typeof(bool), typeof(DataGridColumn), new(true, OnVisualPropertyChanged));

    /// <summary>Identifies the <see cref="CanUserResize"/> dependency property.</summary>
    public static readonly DependencyProperty CanUserResizeProperty = DependencyProperty.Register(nameof(CanUserResize), typeof(bool), typeof(DataGridColumn), new(true, OnVisualPropertyChanged));

    /// <summary>Identifies the <see cref="DisplayIndex"/> dependency property.</summary>
    public static readonly DependencyProperty DisplayIndexProperty =
        DependencyProperty.Register(nameof(DisplayIndex), typeof(int), typeof(DataGridColumn), new(-1, OnDisplayIndexChanged, CoerceDisplayIndex));

    /// <summary>Identifies the <see cref="DragIndicatorStyle"/> dependency property.</summary>
    public static readonly DependencyProperty DragIndicatorStyleProperty = DependencyProperty.Register(nameof(DragIndicatorStyle), typeof(Style), typeof(DataGridColumn), new(null));

    /// <summary>Identifies the <see cref="IsAutoGenerated"/> dependency property.</summary>
    public static readonly DependencyProperty IsAutoGeneratedProperty = DependencyProperty.Register(nameof(IsAutoGenerated), typeof(bool), typeof(DataGridColumn), new(false));

    /// <summary>Stores the binding used to produce clipboard content.</summary>
    private BindingBase? _clipboardContentBinding;

    /// <summary>Initializes a new instance of the <see cref="DataGridColumn"/> class.</summary>
    protected DataGridColumn()
    {
    }

    /// <summary>Occurs when the clipboard content of a cell of this column is copied.</summary>
    public event EventHandler<DataGridCellClipboardEventArgs>? CopyingCellClipboardContent;

    /// <summary>Occurs when the clipboard content of a cell of this column is pasted.</summary>
    public event EventHandler<DataGridCellClipboardEventArgs>? PastingCellClipboardContent;

    /// <summary>Gets the width that the column is currently rendered with.</summary>
    public double ActualWidth { get => (double)GetValue(ActualWidthProperty); protected set => SetValue(ActualWidthProperty, value); }

    /// <summary>Gets or sets a value indicating whether the user can reorder the column.</summary>
    public bool CanUserReorder { get => (bool)GetValue(CanUserReorderProperty); set => SetValue(CanUserReorderProperty, value); }

    /// <summary>Gets or sets a value indicating whether the user can resize the column.</summary>
    public bool CanUserResize { get => (bool)GetValue(CanUserResizeProperty); set => SetValue(CanUserResizeProperty, value); }

    /// <summary>Gets or sets a value indicating whether the user can sort by the column.</summary>
    public bool CanUserSort { get => (bool)GetValue(CanUserSortProperty); set => SetValue(CanUserSortProperty, value); }

    /// <summary>Gets or sets the style applied to the cells of the column.</summary>
    public Style? CellStyle { get => (Style?)GetValue(CellStyleProperty); set => SetValue(CellStyleProperty, value); }

    /// <summary>Gets or sets the binding that produces the clipboard content of the cells.</summary>
    public virtual BindingBase? ClipboardContentBinding
    {
        get => _clipboardContentBinding;
        set => _clipboardContentBinding = value;
    }

    /// <summary>Gets or sets the position of the column among the displayed columns.</summary>
    public int DisplayIndex { get => (int)GetValue(DisplayIndexProperty); set => SetValue(DisplayIndexProperty, value); }

    /// <summary>Gets or sets the style applied to the control that is shown while the column is dragged.</summary>
    public Style? DragIndicatorStyle { get => (Style?)GetValue(DragIndicatorStyleProperty); set => SetValue(DragIndicatorStyleProperty, value); }

    /// <summary>Gets or sets the header content.</summary>
    public object? Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }

    /// <summary>Gets or sets the format applied to a string header.</summary>
    public string? HeaderStringFormat { get => (string?)GetValue(HeaderStringFormatProperty); set => SetValue(HeaderStringFormatProperty, value); }

    /// <summary>Gets or sets the style applied to the column header.</summary>
    public Style? HeaderStyle { get => (Style?)GetValue(HeaderStyleProperty); set => SetValue(HeaderStyleProperty, value); }

    /// <summary>Gets or sets the template used to display the header content.</summary>
    public DataTemplate? HeaderTemplate { get => (DataTemplate?)GetValue(HeaderTemplateProperty); set => SetValue(HeaderTemplateProperty, value); }

    /// <summary>Gets or sets the selector that chooses the header template.</summary>
    public DataTemplateSelector? HeaderTemplateSelector { get => (DataTemplateSelector?)GetValue(HeaderTemplateSelectorProperty); set => SetValue(HeaderTemplateSelectorProperty, value); }

    /// <summary>Gets a value indicating whether the column was generated by the grid.</summary>
    public bool IsAutoGenerated { get => (bool)GetValue(IsAutoGeneratedProperty); protected set => SetValue(IsAutoGeneratedProperty, value); }

    /// <summary>Gets a value indicating whether the column is frozen.</summary>
    public bool IsFrozen { get => (bool)GetValue(IsFrozenProperty); protected set => SetValue(IsFrozenProperty, value); }

    /// <summary>Gets or sets a value indicating whether the cells of the column cannot be edited.</summary>
    public bool IsReadOnly { get => (bool)GetValue(IsReadOnlyProperty); set => SetValue(IsReadOnlyProperty, value); }

    /// <summary>Gets or sets the maximum width of the column.</summary>
    public double MaxWidth { get => (double)GetValue(MaxWidthProperty); set => SetValue(MaxWidthProperty, value); }

    /// <summary>Gets or sets the minimum width of the column.</summary>
    public double MinWidth { get => (double)GetValue(MinWidthProperty); set => SetValue(MinWidthProperty, value); }

    /// <summary>Gets or sets the direction the column is sorted in, or null when it is not sorted.</summary>
    public ListSortDirection? SortDirection { get => (ListSortDirection?)GetValue(SortDirectionProperty); set => SetValue(SortDirectionProperty, value); }

    /// <summary>Gets or sets the path of the property that the column sorts by.</summary>
    public string SortMemberPath { get => (string)GetValue(SortMemberPathProperty); set => SetValue(SortMemberPathProperty, value); }

    /// <summary>Gets or sets whether the column is displayed.</summary>
    public Visibility Visibility { get => (Visibility)GetValue(VisibilityProperty); set => SetValue(VisibilityProperty, value); }

    /// <summary>Gets or sets the width of the column.</summary>
    public DataGridLength Width { get => (DataGridLength)GetValue(WidthProperty); set => SetValue(WidthProperty, value); }

    /// <summary>Gets or sets the grid that owns the column.</summary>
    internal DataGrid? Owner { get; set; }

    /// <summary>Gets or sets the grid that owns the column.</summary>
    protected DataGrid? DataGridOwner { get => Owner; set => Owner = value; }

    /// <summary>Gets the element that displays the cell of the column in a row.</summary>
    /// <param name="dataGridRow">The row.</param>
    /// <returns>The cell content, or null when the cell is not realized.</returns>
    public FrameworkElement? GetCellContent(DataGridRow dataGridRow)
    {
        ArgumentNullException.ThrowIfNull(dataGridRow);
        return dataGridRow.TryGetCell(this)?.Content as FrameworkElement;
    }

    /// <summary>Gets the element that displays the cell of the column for a data item.</summary>
    /// <param name="dataItem">The data item.</param>
    /// <returns>The cell content, or null when the cell is not realized.</returns>
    public FrameworkElement? GetCellContent(object dataItem)
    {
        ArgumentNullException.ThrowIfNull(dataItem);
        var row = Owner?.ItemContainerGenerator.ContainerFromItem(dataItem) as DataGridRow;
        return row is null ? null : GetCellContent(row);
    }

    /// <summary>Gets the clipboard content of the cell of the column for an item.</summary>
    /// <param name="item">The data item.</param>
    /// <returns>The clipboard content.</returns>
    public virtual object? OnCopyingCellClipboardContent(object item)
    {
        var content = _clipboardContentBinding is null ? null : DataGridBindingProbe.Read(_clipboardContentBinding, item);
        var args = new DataGridCellClipboardEventArgs(item, this, content);
        CopyingCellClipboardContent?.Invoke(this, args);
        return args.Content;
    }

    /// <summary>Applies pasted clipboard content to the cell of the column for an item.</summary>
    /// <param name="item">The data item.</param>
    /// <param name="cellContent">The pasted content.</param>
    public virtual void OnPastingCellClipboardContent(object item, object? cellContent)
    {
        var args = new DataGridCellClipboardEventArgs(item, this, cellContent);
        PastingCellClipboardContent?.Invoke(this, args);
        if (_clipboardContentBinding is null)
        {
            return;
        }

        DataGridBindingProbe.Write(_clipboardContentBinding, item, args.Content);
    }

    /// <summary>
    /// Commits the binding of an editing element. A binding in the binding group of the row only validates what the editing element proposes, and the row writes the source when it is committed;
    /// a binding without a group, such as an editing element that is not in a row, writes its source.
    /// </summary>
    /// <param name="expression">The binding of the editing element, or null.</param>
    /// <returns>True when the binding has no error.</returns>
    internal static bool CommitBindingExpression(BindingExpression? expression)
    {
        if (expression is null)
        {
            return true;
        }

        if (expression.BindingGroup is not null)
        {
            return expression.ValidateWithoutUpdate();
        }

        expression.UpdateSource();
        return !expression.HasError;
    }

    /// <summary>Builds the element that displays or edits a cell.</summary>
    /// <param name="isEditing">Whether the editing element is required.</param>
    /// <param name="dataItem">The data item of the row.</param>
    /// <param name="cell">The cell that hosts the element.</param>
    /// <returns>The generated element.</returns>
    internal FrameworkElement BuildVisualTree(bool isEditing, object dataItem, DataGridCell cell) =>
        isEditing ? GenerateEditingElement(cell, dataItem) : GenerateElement(cell, dataItem);

    /// <summary>Prepares an editing element.</summary>
    /// <param name="editingElement">The editing element.</param>
    /// <param name="editingEventArgs">The event that began the edit.</param>
    /// <returns>The unedited value.</returns>
    internal object? InvokePrepareCellForEdit(FrameworkElement editingElement, RoutedEventArgs editingEventArgs) =>
        PrepareCellForEdit(editingElement, editingEventArgs);

    /// <summary>Commits an editing element.</summary>
    /// <param name="editingElement">The editing element.</param>
    /// <returns>Whether the edit is valid.</returns>
    internal bool InvokeCommitCellEdit(FrameworkElement editingElement) => CommitCellEdit(editingElement);

    /// <summary>Cancels an editing element.</summary>
    /// <param name="editingElement">The editing element.</param>
    /// <param name="uneditedValue">The unedited value.</param>
    internal void InvokeCancelCellEdit(FrameworkElement editingElement, object? uneditedValue) => CancelCellEdit(editingElement, uneditedValue);

    /// <summary>Refreshes the content of a cell after a property changed.</summary>
    /// <param name="cell">The cell containing the visual.</param>
    /// <param name="propertyName">The name of the changed property.</param>
    internal virtual void InvokeRefreshCellContent(DataGridCell cell, string propertyName)
    {
        if (cell.Content is not FrameworkElement element)
        {
            return;
        }

        RefreshCellContent(element, propertyName);
    }

    /// <summary>Records the desired width of a measured cell or header.</summary>
    /// <param name="desiredWidth">The desired width.</param>
    internal void ReportDesiredWidth(double desiredWidth)
    {
        var width = Width;
        if (width.IsAbsolute || width.IsStar)
        {
            return;
        }

        var clamped = Math.Min(MaxWidth, Math.Max(MinWidth, desiredWidth));
        if (clamped <= ActualWidth)
        {
            return;
        }

        ActualWidth = clamped;
        Owner?.InvalidateColumnWidths();
    }

    /// <summary>Flags the column as generated by the grid from the item properties.</summary>
    internal void MarkAutoGenerated() => IsAutoGenerated = true;

    /// <summary>Sets <see cref="IsFrozen"/>, which the grid derives from its frozen column count.</summary>
    /// <param name="isFrozen">True when the column is frozen.</param>
    internal void SetFrozen(bool isFrozen) => IsFrozen = isFrozen;

    /// <summary>Updates the actual width from an explicit width.</summary>
    /// <param name="width">The width to apply.</param>
    internal void SetActualWidth(double width)
    {
        var clamped = Math.Min(MaxWidth, Math.Max(MinWidth, width));
        if (Math.Abs(clamped - ActualWidth) <= double.Epsilon)
        {
            return;
        }

        ActualWidth = clamped;
        Owner?.InvalidateColumnWidths();
    }

    /// <summary>Raises a change notification for the grid to refresh dependent visuals.</summary>
    /// <param name="propertyName">The name of the changed property.</param>
    protected void NotifyPropertyChanged(string propertyName) => Owner?.NotifyColumnPropertyChanged(this, propertyName);

    /// <summary>Generates the element that edits a cell.</summary>
    /// <param name="cell">The cell that hosts the element.</param>
    /// <param name="dataItem">The data item of the row.</param>
    /// <returns>The editing element.</returns>
    protected abstract FrameworkElement GenerateEditingElement(DataGridCell cell, object dataItem);

    /// <summary>Generates the element that displays a cell.</summary>
    /// <param name="cell">The cell that hosts the element.</param>
    /// <param name="dataItem">The data item of the row.</param>
    /// <returns>The display element.</returns>
    protected abstract FrameworkElement GenerateElement(DataGridCell cell, object dataItem);

    /// <summary>Prepares an editing element for editing.</summary>
    /// <param name="editingElement">The editing element.</param>
    /// <param name="editingEventArgs">The event that began the edit.</param>
    /// <returns>The unedited value.</returns>
    protected virtual object? PrepareCellForEdit(FrameworkElement editingElement, RoutedEventArgs editingEventArgs) => null;

    /// <summary>Cancels an edit and restores the unedited value.</summary>
    /// <param name="editingElement">The editing element.</param>
    /// <param name="uneditedValue">The unedited value.</param>
    protected virtual void CancelCellEdit(FrameworkElement editingElement, object? uneditedValue)
    {
        if (editingElement.BindingGroup is not { } group || editingElement.Parent is not DataGridCell cell)
        {
            return;
        }

        var expressions = new BindingExpressionBase[group.BindingExpressions.Count];
        group.BindingExpressions.CopyTo(expressions, 0);
        foreach (var expression in expressions)
        {
            if (!expression.IsDetached && IsInCell(cell, expression.Target))
            {
                expression.UpdateTarget();
            }
        }
    }

    /// <summary>Commits an edit.</summary>
    /// <param name="editingElement">The editing element.</param>
    /// <returns><see langword="true"/> when the edit is valid.</returns>
    protected virtual bool CommitCellEdit(FrameworkElement editingElement) => true;

    /// <summary>Refreshes the content of a cell after a property changed.</summary>
    /// <param name="element">The cell content.</param>
    /// <param name="propertyName">The name of the changed property.</param>
    protected virtual void RefreshCellContent(FrameworkElement element, string propertyName)
    {
    }

    /// <summary>Coerces the read-only state of the column.</summary>
    /// <param name="baseValue">The value to coerce.</param>
    /// <returns>The coerced value.</returns>
    protected virtual bool OnCoerceIsReadOnly(bool baseValue) => baseValue;

    /// <summary>Forwards property changes of the column to its owner.</summary>
    /// <param name="e">The change description.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == ActualWidthProperty || e.Property == DisplayIndexProperty)
        {
            return;
        }

        NotifyPropertyChanged(e.Property.Name);
    }

    /// <summary>Checks whether a visual belongs to this cell without crossing another cell.</summary>
    /// <param name="cell">The cell whose bindings are being restored.</param>
    /// <param name="target">The binding target.</param>
    /// <returns>Whether the target is in the cell's visual tree.</returns>
    private static bool IsInCell(DataGridCell cell, DependencyObject target)
    {
        for (DependencyObject? current = target; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (ReferenceEquals(current, cell))
            {
                return true;
            }

            if (current is DataGridCell)
            {
                return false;
            }
        }

        return false;
    }

    /// <summary>Refreshes the visuals when a visual property changed.</summary>
    /// <param name="d">The column.</param>
    /// <param name="e">The change description.</param>
    private static void OnVisualPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((DataGridColumn)d).Owner?.RefreshVisuals();

    /// <summary>Recomputes widths when a width property changed.</summary>
    /// <param name="d">The column.</param>
    /// <param name="e">The change description.</param>
    private static void OnWidthPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var column = (DataGridColumn)d;
        if (column.Width.IsAbsolute)
        {
            column.SetActualWidth(column.Width.Value);
        }

        column.Owner?.InvalidateColumnWidths();
    }

    /// <summary>Checks that the display index of a column that belongs to a grid is a position of its columns.</summary>
    /// <param name="d">The column.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>The value.</returns>
    private static object CoerceDisplayIndex(DependencyObject d, object? baseValue)
    {
        var column = (DataGridColumn)d;
        column.Owner?.ValidateColumnDisplayIndex(column, (int)baseValue!);
        return baseValue!;
    }

    /// <summary>Moves the other columns of the grid when the display index of a column changed.</summary>
    /// <param name="d">The column.</param>
    /// <param name="e">The change description.</param>
    private static void OnDisplayIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((DataGridColumn)d).Owner?.ApplyColumnDisplayIndexChange((DataGridColumn)d, (int)e.OldValue!, (int)e.NewValue!);

    /// <summary>Rebuilds the visuals when visibility or display index changed.</summary>
    /// <param name="d">The column.</param>
    /// <param name="e">The change description.</param>
    private static void OnColumnLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((DataGridColumn)d).Owner?.RefreshColumns();
}
