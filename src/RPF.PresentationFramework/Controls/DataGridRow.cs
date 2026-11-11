// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Represents a row of a <see cref="DataGrid"/>: an optional header, a presenter of the cells and optional details.</summary>
/// <remarks>
/// RPF has no XAML default theme, so the row composes its parts in code.
/// <see cref="ItemsPanel"/> and <see cref="ValidationErrorTemplate"/> are stored but not applied.
/// </remarks>
[SuppressMessage("Design", "SST2304", Justification = "WPF 10.0 declares the selection events with RoutedEventHandler.")]
public class DataGridRow : Control
{
    /// <summary>Identifies the <see cref="AlternationIndex"/> property.</summary>
    public static readonly DependencyProperty AlternationIndexProperty;

    /// <summary>Identifies the <see cref="DetailsTemplate"/> property.</summary>
    public static readonly DependencyProperty DetailsTemplateProperty =
        DependencyProperty.Register(nameof(DetailsTemplate), typeof(DataTemplate), typeof(DataGridRow), new(null, OnDetailsChanged));

    /// <summary>Identifies the <see cref="DetailsTemplateSelector"/> property.</summary>
    public static readonly DependencyProperty DetailsTemplateSelectorProperty =
        DependencyProperty.Register(nameof(DetailsTemplateSelector), typeof(DataTemplateSelector), typeof(DataGridRow), new(null, OnDetailsChanged));

    /// <summary>Identifies the <see cref="DetailsVisibility"/> property.</summary>
    public static readonly DependencyProperty DetailsVisibilityProperty =
        DependencyProperty.Register(nameof(DetailsVisibility), typeof(Visibility), typeof(DataGridRow), new(Visibility.Collapsed, OnDetailsChanged));

    /// <summary>Identifies the <see cref="Header"/> property.</summary>
    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(nameof(Header), typeof(object), typeof(DataGridRow), new(null, OnHeaderChanged));

    /// <summary>Identifies the <see cref="HeaderStyle"/> property.</summary>
    public static readonly DependencyProperty HeaderStyleProperty =
        DependencyProperty.Register(nameof(HeaderStyle), typeof(Style), typeof(DataGridRow), new(null, OnHeaderPartChanged));

    /// <summary>Identifies the <see cref="HeaderTemplate"/> property.</summary>
    public static readonly DependencyProperty HeaderTemplateProperty =
        DependencyProperty.Register(nameof(HeaderTemplate), typeof(DataTemplate), typeof(DataGridRow), new(null, OnHeaderPartChanged));

    /// <summary>Identifies the <see cref="HeaderTemplateSelector"/> property.</summary>
    public static readonly DependencyProperty HeaderTemplateSelectorProperty =
        DependencyProperty.Register(nameof(HeaderTemplateSelector), typeof(DataTemplateSelector), typeof(DataGridRow), new(null, OnHeaderPartChanged));

    /// <summary>Identifies the <see cref="IsEditing"/> property.</summary>
    public static readonly DependencyProperty IsEditingProperty;

    /// <summary>Identifies the <see cref="IsNewItem"/> property.</summary>
    public static readonly DependencyProperty IsNewItemProperty;

    /// <summary>Identifies the <see cref="IsSelected"/> property.</summary>
    public static readonly DependencyProperty IsSelectedProperty =
        Selector.IsSelectedProperty.AddOwner(typeof(DataGridRow), new FrameworkPropertyMetadata(false, OnIsSelectedChanged));

    /// <summary>Identifies the <see cref="Item"/> property.</summary>
    public static readonly DependencyProperty ItemProperty =
        DependencyProperty.Register(nameof(Item), typeof(object), typeof(DataGridRow), new(null, OnItemChanged));

    /// <summary>Identifies the <see cref="ItemsPanel"/> property.</summary>
    public static readonly DependencyProperty ItemsPanelProperty =
        DependencyProperty.Register(nameof(ItemsPanel), typeof(ItemsPanelTemplate), typeof(DataGridRow), new(null));

    /// <summary>Identifies the <see cref="ValidationErrorTemplate"/> property.</summary>
    public static readonly DependencyProperty ValidationErrorTemplateProperty =
        DependencyProperty.Register(nameof(ValidationErrorTemplate), typeof(ControlTemplate), typeof(DataGridRow), new(null));

    /// <summary>Identifies the <see cref="Selected"/> event.</summary>
    public static readonly RoutedEvent SelectedEvent = Selector.SelectedEvent;

    /// <summary>Identifies the <see cref="Unselected"/> event.</summary>
    public static readonly RoutedEvent UnselectedEvent = Selector.UnselectedEvent;

    /// <summary>Stores the key of the <see cref="AlternationIndex"/> property.</summary>
    private static readonly DependencyPropertyKey AlternationIndexPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(AlternationIndex), typeof(int), typeof(DataGridRow), new FrameworkPropertyMetadata(0));

    /// <summary>Stores the key of the <see cref="IsEditing"/> property.</summary>
    private static readonly DependencyPropertyKey IsEditingPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsEditing), typeof(bool), typeof(DataGridRow), new FrameworkPropertyMetadata(false));

    /// <summary>Stores the key of the <see cref="IsNewItem"/> property.</summary>
    private static readonly DependencyPropertyKey IsNewItemPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsNewItem), typeof(bool), typeof(DataGridRow), new FrameworkPropertyMetadata(false));

    /// <summary>Stores the background of selected rows.</summary>
    private static readonly Brush SelectionBackground = RPF.Presentation.FrozenBrushes.Create(Color.FromRgb(207, 226, 250));

    /// <summary>Stores the presenter of the cells.</summary>
    private readonly DataGridCellsPresenter _cells = new();

    /// <summary>Stores the row header once created.</summary>
    private DataGridRowHeader? _rowHeader;

    /// <summary>Stores the details presenter once created.</summary>
    private DataGridDetailsPresenter? _details;

    /// <summary>Initializes static members of the <see cref="DataGridRow"/> class.</summary>
    static DataGridRow()
    {
        AlternationIndexProperty = AlternationIndexPropertyKey.DependencyProperty;
        IsEditingProperty = IsEditingPropertyKey.DependencyProperty;
        IsNewItemProperty = IsNewItemPropertyKey.DependencyProperty;
    }

    /// <summary>Initializes a new instance of the <see cref="DataGridRow"/> class.</summary>
    public DataGridRow() => AddChildVisual(_cells);

    /// <summary>Occurs when the row becomes selected.</summary>
    public event RoutedEventHandler Selected
    {
        add => AddHandler(SelectedEvent, value);
        remove => RemoveHandler(SelectedEvent, value);
    }

    /// <summary>Occurs when the row becomes unselected.</summary>
    public event RoutedEventHandler Unselected
    {
        add => AddHandler(UnselectedEvent, value);
        remove => RemoveHandler(UnselectedEvent, value);
    }

    /// <summary>Gets the alternation index of the row.</summary>
    public int AlternationIndex => (int)GetValue(AlternationIndexProperty)!;

    /// <summary>Gets or sets the template of the row details.</summary>
    public DataTemplate? DetailsTemplate { get => (DataTemplate?)GetValue(DetailsTemplateProperty); set => SetValue(DetailsTemplateProperty, value); }

    /// <summary>Gets or sets the selector of the row details template.</summary>
    public DataTemplateSelector? DetailsTemplateSelector { get => (DataTemplateSelector?)GetValue(DetailsTemplateSelectorProperty); set => SetValue(DetailsTemplateSelectorProperty, value); }

    /// <summary>Gets or sets the visibility of the row details.</summary>
    public Visibility DetailsVisibility { get => (Visibility)GetValue(DetailsVisibilityProperty)!; set => SetValue(DetailsVisibilityProperty, value); }

    /// <summary>Gets or sets the content of the row header.</summary>
    public object? Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }

    /// <summary>Gets or sets the style of the row header.</summary>
    public Style? HeaderStyle { get => (Style?)GetValue(HeaderStyleProperty); set => SetValue(HeaderStyleProperty, value); }

    /// <summary>Gets or sets the template of the row header.</summary>
    public DataTemplate? HeaderTemplate { get => (DataTemplate?)GetValue(HeaderTemplateProperty); set => SetValue(HeaderTemplateProperty, value); }

    /// <summary>Gets or sets the selector of the row header template.</summary>
    public DataTemplateSelector? HeaderTemplateSelector { get => (DataTemplateSelector?)GetValue(HeaderTemplateSelectorProperty); set => SetValue(HeaderTemplateSelectorProperty, value); }

    /// <summary>Gets a value indicating whether the row is being edited.</summary>
    public bool IsEditing { get => (bool)GetValue(IsEditingProperty)!; protected set => SetValue(IsEditingPropertyKey, value); }

    /// <summary>Gets a value indicating whether the row is the placeholder for a new item.</summary>
    public bool IsNewItem { get => (bool)GetValue(IsNewItemProperty)!; protected set => SetValue(IsNewItemPropertyKey, value); }

    /// <summary>Gets or sets a value indicating whether the row is selected.</summary>
    public bool IsSelected { get => (bool)GetValue(IsSelectedProperty)!; set => SetValue(IsSelectedProperty, value); }

    /// <summary>Gets or sets the data item of the row.</summary>
    public object? Item { get => GetValue(ItemProperty); set => SetValue(ItemProperty, value); }

    /// <summary>Gets or sets the panel template of the cells presenter; stored but not applied in RPF.</summary>
    public ItemsPanelTemplate? ItemsPanel { get => (ItemsPanelTemplate?)GetValue(ItemsPanelProperty); set => SetValue(ItemsPanelProperty, value); }

    /// <summary>Gets or sets the template that shows validation errors; stored but not applied in RPF.</summary>
    public ControlTemplate? ValidationErrorTemplate { get => (ControlTemplate?)GetValue(ValidationErrorTemplateProperty); set => SetValue(ValidationErrorTemplateProperty, value); }

    /// <summary>Gets or sets the grid that owns the row.</summary>
    internal DataGrid? Owner { get; set; }

    /// <summary>Gets the presenter of the cells.</summary>
    internal DataGridCellsPresenter CellsPresenter => _cells;

    /// <summary>Gets the header element, or null when row headers are hidden.</summary>
    internal DataGridRowHeader? RowHeaderElement => _rowHeader;

    /// <summary>Gets the details element, or null when the details are hidden.</summary>
    internal DataGridDetailsPresenter? DetailsElement => _details;

    /// <summary>Gets the row that contains an element.</summary>
    /// <param name="element">The element to start from.</param>
    /// <returns>The containing row, or null.</returns>
    public static DataGridRow? GetRowContainingElement(FrameworkElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        DependencyObject? current = element;
        while (current is not null and not DataGridRow)
        {
            current = VisualTreeHelper.GetParent(current);
        }

        return current as DataGridRow;
    }

    /// <summary>Gets the index of the row in the grid.</summary>
    /// <returns>The index, or -1 when the row is not generated by a grid.</returns>
    public int GetIndex() => Owner?.ItemContainerGenerator.IndexFromContainer(this) ?? -1;

    /// <summary>Binds the row to a grid and a data item.</summary>
    /// <param name="owner">The grid.</param>
    /// <param name="item">The data item.</param>
    internal void PrepareRow(DataGrid owner, object? item)
    {
        Owner = owner;
        Item = item;
        DataContext = item;
        _cells.SetColumns(owner.VisibleColumns);
        RefreshHeader();
    }

    /// <summary>Releases the grid and the item.</summary>
    internal void ClearRow()
    {
        Owner = null;
        Item = null;
        ClearValue(DataContextProperty);
    }

    /// <summary>Gets the realized cell of a column.</summary>
    /// <param name="column">The column.</param>
    /// <returns>The cell, or null when not realized.</returns>
    internal DataGridCell? TryGetCell(DataGridColumn column) => _cells.TryGetCell(column);

    /// <summary>Gets the element that hosts the row details, or the row when no details are shown.</summary>
    /// <returns>The details element.</returns>
    internal FrameworkElement GetDetailsElement() => (FrameworkElement?)_details ?? this;

    /// <summary>Sets whether the row is being edited.</summary>
    /// <param name="isEditing">True while the row is being edited.</param>
    internal void SetEditing(bool isEditing) => IsEditing = isEditing;

    /// <summary>Selects this row only, as a click on its header does.</summary>
    internal void SelectFromHeader() => Owner?.SelectRowFromHeader(this);

    /// <summary>Updates the columns after the grid changed them.</summary>
    /// <param name="columns">The columns of the grid.</param>
    /// <param name="e">The change description.</param>
    internal void NotifyColumnsChanged(ObservableCollection<DataGridColumn> columns, NotifyCollectionChangedEventArgs e) => OnColumnsChanged(columns, e);

    /// <summary>Creates, updates or removes the row header and the details to match the row state.</summary>
    internal void RefreshHeader()
    {
        var showHeader = Owner?.RowHeaderVisible ?? false;
        if (showHeader && _rowHeader is null)
        {
            _rowHeader = new();
            AddChildVisual(_rowHeader);
        }
        else if (!showHeader && _rowHeader is not null)
        {
            RemoveChildVisual(_rowHeader);
            _rowHeader = null;
        }

        ApplyHeaderParts();
        RefreshDetails();
        InvalidateMeasure();
    }

    /// <summary>Creates or removes the details presenter.</summary>
    internal void RefreshDetails()
    {
        var template = DetailsTemplate ?? Owner?.RowDetailsTemplate;
        var visible = DetailsVisibility == Visibility.Visible && HasDetailsTemplate(template);
        if (visible && _details is null)
        {
            _details = new();
            AddChildVisual(_details);
        }
        else if (!visible && _details is not null)
        {
            RemoveChildVisual(_details);
            _details = null;
        }

        ApplyDetailsParts(template);
        InvalidateMeasure();
    }

    /// <inheritdoc/>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.DataGridRowAutomationPeer(this);

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size constraint)
    {
        if (Template is not null)
        {
            return base.MeasureOverride(constraint);
        }

        _rowHeader?.Measure(new(double.PositiveInfinity, constraint.Height));
        var headerWidth = _rowHeader?.DesiredSize.Width ?? 0;
        _cells.Measure(new(Math.Max(0, constraint.Width - headerWidth), constraint.Height));
        var cellsSize = _cells.DesiredSize;
        _details?.Measure(new(Math.Max(0, constraint.Width - headerWidth), double.PositiveInfinity));
        var detailsHeight = _details?.DesiredSize.Height ?? 0;
        return new(headerWidth + cellsSize.Width, Math.Max(cellsSize.Height, _rowHeader?.DesiredSize.Height ?? 0) + detailsHeight);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        if (Template is not null)
        {
            return base.ArrangeOverride(arrangeBounds);
        }

        var headerWidth = _rowHeader?.DesiredSize.Width ?? 0;
        var detailsHeight = _details?.DesiredSize.Height ?? 0;
        var cellsHeight = Math.Max(0, arrangeBounds.Height - detailsHeight);
        _rowHeader?.Arrange(new(0, 0, headerWidth, cellsHeight));
        _cells.Arrange(new(headerWidth, 0, Math.Max(0, arrangeBounds.Width - headerWidth), cellsHeight));
        _details?.Arrange(new(headerWidth, cellsHeight, Math.Max(0, arrangeBounds.Width - headerWidth), detailsHeight));
        return arrangeBounds;
    }

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        if (Template is null)
        {
            var selected = IsSelected && Owner?.PaintsRowSelection == true;
            drawingContext.DrawRectangle(selected ? SelectionBackground : Background, null, new(0, 0, RenderSize.Width, RenderSize.Height));
        }

        base.OnRender(drawingContext);
    }

    /// <summary>Called when the columns of the grid change.</summary>
    /// <param name="columns">The columns of the grid.</param>
    /// <param name="e">The change description.</param>
    protected virtual void OnColumnsChanged(ObservableCollection<DataGridColumn> columns, NotifyCollectionChangedEventArgs e)
    {
        if (Owner is not { } owner)
        {
            return;
        }

        _cells.SetColumns(owner.VisibleColumns);
    }

    /// <summary>Called when <see cref="Header"/> changes.</summary>
    /// <param name="oldHeader">The previous header.</param>
    /// <param name="newHeader">The new header.</param>
    protected virtual void OnHeaderChanged(object? oldHeader, object? newHeader) => RefreshHeader();

    /// <summary>Called when <see cref="Item"/> changes.</summary>
    /// <param name="oldItem">The previous item.</param>
    /// <param name="newItem">The new item.</param>
    protected virtual void OnItemChanged(object? oldItem, object? newItem) => _cells.SetRowItem(newItem);

    /// <summary>Called when the control template changes.</summary>
    /// <param name="oldTemplate">The previous template.</param>
    /// <param name="newTemplate">The new template.</param>
    protected virtual void OnTemplateChanged(ControlTemplate? oldTemplate, ControlTemplate? newTemplate) => InvalidateMeasure();

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property != TemplateProperty)
        {
            return;
        }

        OnTemplateChanged((ControlTemplate?)e.OldValue, (ControlTemplate?)e.NewValue);
    }

    /// <summary>Raises <see cref="Selected"/>.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnSelected(RoutedEventArgs e)
    {
        e.RoutedEvent = SelectedEvent;
        RaiseEvent(e);
    }

    /// <summary>Raises <see cref="Unselected"/>.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnUnselected(RoutedEventArgs e)
    {
        e.RoutedEvent = UnselectedEvent;
        RaiseEvent(e);
    }

    /// <summary>Forwards an item change.</summary>
    /// <param name="d">The row.</param>
    /// <param name="e">The change.</param>
    private static void OnItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((DataGridRow)d).OnItemChanged(e.OldValue, e.NewValue);

    /// <summary>Forwards a header change.</summary>
    /// <param name="d">The row.</param>
    /// <param name="e">The change.</param>
    private static void OnHeaderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((DataGridRow)d).OnHeaderChanged(e.OldValue, e.NewValue);

    /// <summary>Refreshes the header after one of its parts changed.</summary>
    /// <param name="d">The row.</param>
    /// <param name="e">The change.</param>
    private static void OnHeaderPartChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((DataGridRow)d).RefreshHeader();

    /// <summary>Refreshes the details after they changed.</summary>
    /// <param name="d">The row.</param>
    /// <param name="e">The change.</param>
    private static void OnDetailsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((DataGridRow)d).RefreshDetails();

    /// <summary>Raises the selection events and informs the grid.</summary>
    /// <param name="d">The row.</param>
    /// <param name="e">The change.</param>
    private static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var row = (DataGridRow)d;
        var selected = (bool)e.NewValue!;
        row._rowHeader?.SetRowSelected(selected);
        row.InvalidateVisual();
        row.Owner?.RowSelectionChanged(row, selected);
        if (selected)
        {
            row.OnSelected(new(SelectedEvent) { Source = row });
        }
        else
        {
            row.OnUnselected(new(UnselectedEvent) { Source = row });
        }
    }

    /// <summary>Copies the row header settings to the header element.</summary>
    private void ApplyHeaderParts()
    {
        if (_rowHeader is not { } header)
        {
            return;
        }

        header.Content = Header;
        header.ContentTemplate = HeaderTemplate ?? Owner?.RowHeaderTemplate;
        header.ContentTemplateSelector = HeaderTemplateSelector;
        header.SetRowSelected(IsSelected);
        if ((HeaderStyle ?? Owner?.RowHeaderStyle) is not { } style)
        {
            return;
        }

        header.Style = style;
    }

    /// <summary>Gets whether any details template is available.</summary>
    /// <param name="template">The resolved details template.</param>
    /// <returns>True when details can be shown.</returns>
    private bool HasDetailsTemplate(DataTemplate? template) =>
        template is not null || DetailsTemplateSelector is not null || Owner?.RowDetailsTemplateSelector is not null;

    /// <summary>Copies the details settings to the details presenter.</summary>
    /// <param name="template">The details template.</param>
    private void ApplyDetailsParts(DataTemplate? template)
    {
        if (_details is not { } details)
        {
            return;
        }

        details.Content = Item;
        details.ContentTemplate = template;
        details.ContentTemplateSelector = DetailsTemplateSelector ?? Owner?.RowDetailsTemplateSelector;
    }
}
