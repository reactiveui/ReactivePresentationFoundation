// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Dependency properties of <see cref="DataGrid"/>.</summary>
public partial class DataGrid
{
    /// <summary>Identifies the <see cref="AlternatingRowBackground"/> property.</summary>
    public static readonly DependencyProperty AlternatingRowBackgroundProperty = Register<Brush?>(nameof(AlternatingRowBackground), null, OnRowsChanged);

    /// <summary>Identifies the <see cref="AreRowDetailsFrozen"/> property.</summary>
    public static readonly DependencyProperty AreRowDetailsFrozenProperty = Register(nameof(AreRowDetailsFrozen), false);

    /// <summary>Identifies the <see cref="AutoGenerateColumns"/> property.</summary>
    public static readonly DependencyProperty AutoGenerateColumnsProperty = Register(nameof(AutoGenerateColumns), true, OnAutoGenerateColumnsChanged);

    /// <summary>Identifies the <see cref="CanUserAddRows"/> property.</summary>
    public static readonly DependencyProperty CanUserAddRowsProperty =
        DependencyProperty.Register(nameof(CanUserAddRows), typeof(bool), typeof(DataGrid), new FrameworkPropertyMetadata(true, OnCanUserAddRowsChanged, CoerceCanUserAddRows));

    /// <summary>Identifies the <see cref="CanUserDeleteRows"/> property.</summary>
    public static readonly DependencyProperty CanUserDeleteRowsProperty = Register(nameof(CanUserDeleteRows), true);

    /// <summary>Identifies the <see cref="CanUserReorderColumns"/> property.</summary>
    public static readonly DependencyProperty CanUserReorderColumnsProperty = Register(nameof(CanUserReorderColumns), true);

    /// <summary>Identifies the <see cref="CanUserResizeColumns"/> property.</summary>
    public static readonly DependencyProperty CanUserResizeColumnsProperty = Register(nameof(CanUserResizeColumns), true, OnHeadersChanged);

    /// <summary>Identifies the <see cref="CanUserResizeRows"/> property.</summary>
    public static readonly DependencyProperty CanUserResizeRowsProperty = Register(nameof(CanUserResizeRows), true, OnRowsChanged);

    /// <summary>Identifies the <see cref="CanUserSortColumns"/> property.</summary>
    public static readonly DependencyProperty CanUserSortColumnsProperty = Register(nameof(CanUserSortColumns), true);

    /// <summary>Identifies the <see cref="CellStyle"/> property.</summary>
    public static readonly DependencyProperty CellStyleProperty = Register<Style?>(nameof(CellStyle), null, OnRowsChanged);

    /// <summary>Identifies the <see cref="ClipboardCopyMode"/> property.</summary>
    public static readonly DependencyProperty ClipboardCopyModeProperty = Register(nameof(ClipboardCopyMode), DataGridClipboardCopyMode.ExcludeHeader);

    /// <summary>Identifies the <see cref="ColumnHeaderHeight"/> property.</summary>
    public static readonly DependencyProperty ColumnHeaderHeightProperty = Register(nameof(ColumnHeaderHeight), double.NaN, OnHeadersChanged);

    /// <summary>Identifies the <see cref="ColumnHeaderStyle"/> property.</summary>
    public static readonly DependencyProperty ColumnHeaderStyleProperty = Register<Style?>(nameof(ColumnHeaderStyle), null, OnHeadersChanged);

    /// <summary>Identifies the <see cref="ColumnWidth"/> property.</summary>
    public static readonly DependencyProperty ColumnWidthProperty = Register(nameof(ColumnWidth), DataGridLength.SizeToHeader);

    /// <summary>Identifies the <see cref="DragIndicatorStyle"/> property.</summary>
    public static readonly DependencyProperty DragIndicatorStyleProperty = Register<Style?>(nameof(DragIndicatorStyle), null);

    /// <summary>Identifies the <see cref="DropLocationIndicatorStyle"/> property.</summary>
    public static readonly DependencyProperty DropLocationIndicatorStyleProperty = Register<Style?>(nameof(DropLocationIndicatorStyle), null);

    /// <summary>Identifies the <see cref="EnableColumnVirtualization"/> property.</summary>
    public static readonly DependencyProperty EnableColumnVirtualizationProperty = Register(nameof(EnableColumnVirtualization), false, OnEnableColumnVirtualizationChanged);

    /// <summary>Identifies the <see cref="EnableRowVirtualization"/> property.</summary>
    public static readonly DependencyProperty EnableRowVirtualizationProperty = Register(nameof(EnableRowVirtualization), true, OnEnableRowVirtualizationChanged);

    /// <summary>Identifies the <see cref="FrozenColumnCount"/> property.</summary>
    public static readonly DependencyProperty FrozenColumnCountProperty = DependencyProperty.Register(
        nameof(FrozenColumnCount),
        typeof(int),
        typeof(DataGrid),
        new FrameworkPropertyMetadata(0, OnFrozenColumnCountChanged, static (d, baseValue) => CoerceFrozenColumnCount(d, (int)baseValue!)),
        ValidateFrozenColumnCount);

    /// <summary>Identifies the <see cref="GridLinesVisibility"/> property.</summary>
    public static readonly DependencyProperty GridLinesVisibilityProperty = Register(nameof(GridLinesVisibility), DataGridGridLinesVisibility.All, OnRowsChanged);

    /// <summary>Identifies the <see cref="HeadersVisibility"/> property.</summary>
    public static readonly DependencyProperty HeadersVisibilityProperty = Register(nameof(HeadersVisibility), DataGridHeadersVisibility.All, OnHeadersVisibilityChanged);

    /// <summary>Identifies the <see cref="HorizontalGridLinesBrush"/> property.</summary>
    public static readonly DependencyProperty HorizontalGridLinesBrushProperty = Register<Brush?>(nameof(HorizontalGridLinesBrush), Brushes.Black, OnRowsChanged);

    /// <summary>Identifies the <see cref="HorizontalScrollBarVisibility"/> property.</summary>
    public static readonly DependencyProperty HorizontalScrollBarVisibilityProperty =
        ScrollViewer.HorizontalScrollBarVisibilityProperty.AddOwner(typeof(DataGrid), new FrameworkPropertyMetadata(ScrollBarVisibility.Auto));

    /// <summary>Identifies the <see cref="IsReadOnly"/> property.</summary>
    public static readonly DependencyProperty IsReadOnlyProperty = Register(nameof(IsReadOnly), false, OnIsReadOnlyChanged);

    /// <summary>Identifies the <see cref="MaxColumnWidth"/> property.</summary>
    public static readonly DependencyProperty MaxColumnWidthProperty = Register(nameof(MaxColumnWidth), double.PositiveInfinity);

    /// <summary>Identifies the <see cref="MinColumnWidth"/> property.</summary>
    public static readonly DependencyProperty MinColumnWidthProperty = Register(nameof(MinColumnWidth), DefaultMinColumnWidth);

    /// <summary>Identifies the <see cref="MinRowHeight"/> property.</summary>
    public static readonly DependencyProperty MinRowHeightProperty = Register(nameof(MinRowHeight), 0.0, OnRowsChanged);

    /// <summary>Identifies the <see cref="RowBackground"/> property.</summary>
    public static readonly DependencyProperty RowBackgroundProperty = Register<Brush?>(nameof(RowBackground), null, OnRowsChanged);

    /// <summary>Identifies the <see cref="RowDetailsTemplate"/> property.</summary>
    public static readonly DependencyProperty RowDetailsTemplateProperty = Register<DataTemplate?>(nameof(RowDetailsTemplate), null, OnRowsChanged);

    /// <summary>Identifies the <see cref="RowDetailsTemplateSelector"/> property.</summary>
    public static readonly DependencyProperty RowDetailsTemplateSelectorProperty = Register<DataTemplateSelector?>(nameof(RowDetailsTemplateSelector), null, OnRowsChanged);

    /// <summary>Identifies the <see cref="RowDetailsVisibilityMode"/> property.</summary>
    public static readonly DependencyProperty RowDetailsVisibilityModeProperty = Register(nameof(RowDetailsVisibilityMode), DataGridRowDetailsVisibilityMode.VisibleWhenSelected, OnRowsChanged);

    /// <summary>Identifies the <see cref="RowHeaderStyle"/> property.</summary>
    public static readonly DependencyProperty RowHeaderStyleProperty = Register<Style?>(nameof(RowHeaderStyle), null, OnRowsChanged);

    /// <summary>Identifies the <see cref="RowHeaderTemplate"/> property.</summary>
    public static readonly DependencyProperty RowHeaderTemplateProperty = Register<DataTemplate?>(nameof(RowHeaderTemplate), null, OnRowsChanged);

    /// <summary>Identifies the <see cref="RowHeaderTemplateSelector"/> property.</summary>
    public static readonly DependencyProperty RowHeaderTemplateSelectorProperty = Register<DataTemplateSelector?>(nameof(RowHeaderTemplateSelector), null, OnRowsChanged);

    /// <summary>Identifies the <see cref="RowHeaderWidth"/> property.</summary>
    public static readonly DependencyProperty RowHeaderWidthProperty = Register(nameof(RowHeaderWidth), double.NaN, OnRowsChanged);

    /// <summary>Identifies the <see cref="RowHeight"/> property.</summary>
    public static readonly DependencyProperty RowHeightProperty = Register(nameof(RowHeight), double.NaN, OnRowsChanged);

    /// <summary>Identifies the <see cref="RowStyle"/> property.</summary>
    public static readonly DependencyProperty RowStyleProperty = Register<Style?>(nameof(RowStyle), null, OnRowsChanged);

    /// <summary>Identifies the <see cref="RowStyleSelector"/> property.</summary>
    public static readonly DependencyProperty RowStyleSelectorProperty = Register<StyleSelector?>(nameof(RowStyleSelector), null, OnRowsChanged);

    /// <summary>Identifies the <see cref="RowValidationErrorTemplate"/> property.</summary>
    public static readonly DependencyProperty RowValidationErrorTemplateProperty = Register<ControlTemplate?>(nameof(RowValidationErrorTemplate), null, OnRowValidationErrorTemplateChanged);

    /// <summary>Identifies the <see cref="SelectionMode"/> property.</summary>
    public static readonly DependencyProperty SelectionModeProperty = Register(nameof(SelectionMode), DataGridSelectionMode.Extended, OnSelectionModeChanged);

    /// <summary>Identifies the <see cref="SelectionUnit"/> property.</summary>
    public static readonly DependencyProperty SelectionUnitProperty = Register(nameof(SelectionUnit), DataGridSelectionUnit.FullRow, OnSelectionUnitChanged);

    /// <summary>Identifies the <see cref="VerticalGridLinesBrush"/> property.</summary>
    public static readonly DependencyProperty VerticalGridLinesBrushProperty = Register<Brush?>(nameof(VerticalGridLinesBrush), Brushes.Black, OnRowsChanged);

    /// <summary>Identifies the <see cref="VerticalScrollBarVisibility"/> property.</summary>
    public static readonly DependencyProperty VerticalScrollBarVisibilityProperty =
        ScrollViewer.VerticalScrollBarVisibilityProperty.AddOwner(typeof(DataGrid), new FrameworkPropertyMetadata(ScrollBarVisibility.Auto));

    /// <summary>Identifies the <see cref="CellsPanelHorizontalOffset"/> property.</summary>
    public static readonly DependencyProperty CellsPanelHorizontalOffsetProperty;

    /// <summary>Identifies the <see cref="NewItemMargin"/> property.</summary>
    public static readonly DependencyProperty NewItemMarginProperty;

    /// <summary>Identifies the <see cref="NonFrozenColumnsViewportHorizontalOffset"/> property.</summary>
    public static readonly DependencyProperty NonFrozenColumnsViewportHorizontalOffsetProperty;

    /// <summary>Identifies the <see cref="RowHeaderActualWidth"/> property.</summary>
    public static readonly DependencyProperty RowHeaderActualWidthProperty;

    /// <summary>Stores the key of the <see cref="CellsPanelHorizontalOffset"/> property.</summary>
    private static readonly DependencyPropertyKey CellsPanelHorizontalOffsetPropertyKey = RegisterReadOnly(nameof(CellsPanelHorizontalOffset), 0.0);

    /// <summary>Stores the key of the <see cref="NewItemMargin"/> property.</summary>
    private static readonly DependencyPropertyKey NewItemMarginPropertyKey = RegisterReadOnly(nameof(NewItemMargin), default(Thickness));

    /// <summary>Stores the key of the <see cref="NonFrozenColumnsViewportHorizontalOffset"/> property.</summary>
    private static readonly DependencyPropertyKey NonFrozenColumnsViewportHorizontalOffsetPropertyKey = RegisterReadOnly(nameof(NonFrozenColumnsViewportHorizontalOffset), 0.0);

    /// <summary>Stores the key of the <see cref="RowHeaderActualWidth"/> property.</summary>
    private static readonly DependencyPropertyKey RowHeaderActualWidthPropertyKey = RegisterReadOnly(nameof(RowHeaderActualWidth), 0.0);

    /// <summary>Gets or sets the background of alternate rows.</summary>
    public Brush? AlternatingRowBackground { get => (Brush?)GetValue(AlternatingRowBackgroundProperty); set => SetValue(AlternatingRowBackgroundProperty, value); }

    /// <summary>Gets or sets a value indicating whether the row details stay fixed while scrolling.</summary>
    public bool AreRowDetailsFrozen { get => (bool)GetValue(AreRowDetailsFrozenProperty)!; set => SetValue(AreRowDetailsFrozenProperty, value); }

    /// <summary>Gets or sets a value indicating whether columns are generated from the item properties.</summary>
    public bool AutoGenerateColumns { get => (bool)GetValue(AutoGenerateColumnsProperty)!; set => SetValue(AutoGenerateColumnsProperty, value); }

    /// <summary>Gets or sets a value indicating whether the user can add rows.</summary>
    public bool CanUserAddRows { get => (bool)GetValue(CanUserAddRowsProperty)!; set => SetValue(CanUserAddRowsProperty, value); }

    /// <summary>Gets or sets a value indicating whether the user can delete rows.</summary>
    public bool CanUserDeleteRows { get => (bool)GetValue(CanUserDeleteRowsProperty)!; set => SetValue(CanUserDeleteRowsProperty, value); }

    /// <summary>Gets or sets a value indicating whether the user can reorder columns.</summary>
    public bool CanUserReorderColumns { get => (bool)GetValue(CanUserReorderColumnsProperty)!; set => SetValue(CanUserReorderColumnsProperty, value); }

    /// <summary>Gets or sets a value indicating whether the user can resize columns.</summary>
    public bool CanUserResizeColumns { get => (bool)GetValue(CanUserResizeColumnsProperty)!; set => SetValue(CanUserResizeColumnsProperty, value); }

    /// <summary>Gets or sets a value indicating whether the user can resize rows.</summary>
    public bool CanUserResizeRows { get => (bool)GetValue(CanUserResizeRowsProperty)!; set => SetValue(CanUserResizeRowsProperty, value); }

    /// <summary>Gets or sets a value indicating whether the user can sort columns.</summary>
    public bool CanUserSortColumns { get => (bool)GetValue(CanUserSortColumnsProperty)!; set => SetValue(CanUserSortColumnsProperty, value); }

    /// <summary>Gets the horizontal offset of the cells panel.</summary>
    public double CellsPanelHorizontalOffset { get => (double)GetValue(CellsPanelHorizontalOffsetProperty)!; protected set => SetValue(CellsPanelHorizontalOffsetPropertyKey, value); }

    /// <summary>Gets or sets the style applied to every cell.</summary>
    public Style? CellStyle { get => (Style?)GetValue(CellStyleProperty); set => SetValue(CellStyleProperty, value); }

    /// <summary>Gets or sets how the selection is copied to the clipboard.</summary>
    public DataGridClipboardCopyMode ClipboardCopyMode { get => (DataGridClipboardCopyMode)GetValue(ClipboardCopyModeProperty)!; set => SetValue(ClipboardCopyModeProperty, value); }

    /// <summary>Gets or sets the height of the column headers.</summary>
    public double ColumnHeaderHeight { get => (double)GetValue(ColumnHeaderHeightProperty)!; set => SetValue(ColumnHeaderHeightProperty, value); }

    /// <summary>Gets or sets the style applied to every column header.</summary>
    public Style? ColumnHeaderStyle { get => (Style?)GetValue(ColumnHeaderStyleProperty); set => SetValue(ColumnHeaderStyleProperty, value); }

    /// <summary>Gets or sets the default width of the columns.</summary>
    public DataGridLength ColumnWidth { get => (DataGridLength)GetValue(ColumnWidthProperty)!; set => SetValue(ColumnWidthProperty, value); }

    /// <summary>Gets or sets the style of the drag indicator of a column header.</summary>
    public Style? DragIndicatorStyle { get => (Style?)GetValue(DragIndicatorStyleProperty); set => SetValue(DragIndicatorStyleProperty, value); }

    /// <summary>Gets or sets the style of the drop location indicator.</summary>
    public Style? DropLocationIndicatorStyle { get => (Style?)GetValue(DropLocationIndicatorStyleProperty); set => SetValue(DropLocationIndicatorStyleProperty, value); }

    /// <summary>Gets or sets a value indicating whether columns are virtualized; RPF always realizes all columns.</summary>
    public bool EnableColumnVirtualization { get => (bool)GetValue(EnableColumnVirtualizationProperty)!; set => SetValue(EnableColumnVirtualizationProperty, value); }

    /// <summary>Gets or sets a value indicating whether rows are virtualized; RPF always realizes all rows.</summary>
    public bool EnableRowVirtualization { get => (bool)GetValue(EnableRowVirtualizationProperty)!; set => SetValue(EnableRowVirtualizationProperty, value); }

    /// <summary>Gets or sets the number of columns kept fixed while scrolling.</summary>
    public int FrozenColumnCount { get => (int)GetValue(FrozenColumnCountProperty)!; set => SetValue(FrozenColumnCountProperty, value); }

    /// <summary>Gets or sets which grid lines are shown.</summary>
    public DataGridGridLinesVisibility GridLinesVisibility { get => (DataGridGridLinesVisibility)GetValue(GridLinesVisibilityProperty)!; set => SetValue(GridLinesVisibilityProperty, value); }

    /// <summary>Gets or sets which headers are shown.</summary>
    public DataGridHeadersVisibility HeadersVisibility { get => (DataGridHeadersVisibility)GetValue(HeadersVisibilityProperty)!; set => SetValue(HeadersVisibilityProperty, value); }

    /// <summary>Gets or sets the brush of the horizontal grid lines.</summary>
    public Brush? HorizontalGridLinesBrush { get => (Brush?)GetValue(HorizontalGridLinesBrushProperty); set => SetValue(HorizontalGridLinesBrushProperty, value); }

    /// <summary>Gets or sets the visibility of the horizontal scroll bar.</summary>
    public ScrollBarVisibility HorizontalScrollBarVisibility
    {
        get => (ScrollBarVisibility)GetValue(HorizontalScrollBarVisibilityProperty)!;
        set => SetValue(HorizontalScrollBarVisibilityProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the cells cannot be edited.</summary>
    public bool IsReadOnly { get => (bool)GetValue(IsReadOnlyProperty)!; set => SetValue(IsReadOnlyProperty, value); }

    /// <summary>Gets or sets the maximum column width.</summary>
    public double MaxColumnWidth { get => (double)GetValue(MaxColumnWidthProperty)!; set => SetValue(MaxColumnWidthProperty, value); }

    /// <summary>Gets or sets the minimum column width.</summary>
    public double MinColumnWidth { get => (double)GetValue(MinColumnWidthProperty)!; set => SetValue(MinColumnWidthProperty, value); }

    /// <summary>Gets or sets the minimum row height.</summary>
    public double MinRowHeight { get => (double)GetValue(MinRowHeightProperty)!; set => SetValue(MinRowHeightProperty, value); }

    /// <summary>Gets the margin of the new item row.</summary>
    public Thickness NewItemMargin { get => (Thickness)GetValue(NewItemMarginProperty)!; protected set => SetValue(NewItemMarginPropertyKey, value); }

    /// <summary>Gets the horizontal offset of the non-frozen column viewport.</summary>
    public double NonFrozenColumnsViewportHorizontalOffset
    {
        get => (double)GetValue(NonFrozenColumnsViewportHorizontalOffsetProperty)!;
        protected set => SetValue(NonFrozenColumnsViewportHorizontalOffsetPropertyKey, value);
    }

    /// <summary>Gets or sets the background of the rows.</summary>
    public Brush? RowBackground { get => (Brush?)GetValue(RowBackgroundProperty); set => SetValue(RowBackgroundProperty, value); }

    /// <summary>Gets or sets the template of the row details.</summary>
    public DataTemplate? RowDetailsTemplate { get => (DataTemplate?)GetValue(RowDetailsTemplateProperty); set => SetValue(RowDetailsTemplateProperty, value); }

    /// <summary>Gets or sets the selector of the row details template.</summary>
    public DataTemplateSelector? RowDetailsTemplateSelector { get => (DataTemplateSelector?)GetValue(RowDetailsTemplateSelectorProperty); set => SetValue(RowDetailsTemplateSelectorProperty, value); }

    /// <summary>Gets or sets when the row details are shown.</summary>
    public DataGridRowDetailsVisibilityMode RowDetailsVisibilityMode
    {
        get => (DataGridRowDetailsVisibilityMode)GetValue(RowDetailsVisibilityModeProperty)!;
        set => SetValue(RowDetailsVisibilityModeProperty, value);
    }

    /// <summary>Gets the actual width of the row headers.</summary>
    public double RowHeaderActualWidth { get => (double)GetValue(RowHeaderActualWidthProperty)!; protected set => SetValue(RowHeaderActualWidthPropertyKey, value); }

    /// <summary>Gets or sets the style applied to every row header.</summary>
    public Style? RowHeaderStyle { get => (Style?)GetValue(RowHeaderStyleProperty); set => SetValue(RowHeaderStyleProperty, value); }

    /// <summary>Gets or sets the template applied to every row header.</summary>
    public DataTemplate? RowHeaderTemplate { get => (DataTemplate?)GetValue(RowHeaderTemplateProperty); set => SetValue(RowHeaderTemplateProperty, value); }

    /// <summary>Gets or sets the selector of the row header template.</summary>
    public DataTemplateSelector? RowHeaderTemplateSelector { get => (DataTemplateSelector?)GetValue(RowHeaderTemplateSelectorProperty); set => SetValue(RowHeaderTemplateSelectorProperty, value); }

    /// <summary>Gets or sets the width of the row headers.</summary>
    public double RowHeaderWidth { get => (double)GetValue(RowHeaderWidthProperty)!; set => SetValue(RowHeaderWidthProperty, value); }

    /// <summary>Gets or sets the height of the rows.</summary>
    public double RowHeight { get => (double)GetValue(RowHeightProperty)!; set => SetValue(RowHeightProperty, value); }

    /// <summary>Gets or sets the style applied to every row.</summary>
    public Style? RowStyle { get => (Style?)GetValue(RowStyleProperty); set => SetValue(RowStyleProperty, value); }

    /// <summary>Gets or sets the selector of the row style.</summary>
    public StyleSelector? RowStyleSelector { get => (StyleSelector?)GetValue(RowStyleSelectorProperty); set => SetValue(RowStyleSelectorProperty, value); }

    /// <summary>Gets or sets the template that shows row validation errors.</summary>
    public ControlTemplate? RowValidationErrorTemplate { get => (ControlTemplate?)GetValue(RowValidationErrorTemplateProperty); set => SetValue(RowValidationErrorTemplateProperty, value); }

    /// <summary>Gets or sets whether several rows or cells can be selected.</summary>
    public DataGridSelectionMode SelectionMode { get => (DataGridSelectionMode)GetValue(SelectionModeProperty)!; set => SetValue(SelectionModeProperty, value); }

    /// <summary>Gets or sets what a selection gesture selects.</summary>
    public DataGridSelectionUnit SelectionUnit { get => (DataGridSelectionUnit)GetValue(SelectionUnitProperty)!; set => SetValue(SelectionUnitProperty, value); }

    /// <summary>Gets or sets the brush of the vertical grid lines.</summary>
    public Brush? VerticalGridLinesBrush { get => (Brush?)GetValue(VerticalGridLinesBrushProperty); set => SetValue(VerticalGridLinesBrushProperty, value); }

    /// <summary>Gets or sets the visibility of the vertical scroll bar.</summary>
    public ScrollBarVisibility VerticalScrollBarVisibility { get => (ScrollBarVisibility)GetValue(VerticalScrollBarVisibilityProperty)!; set => SetValue(VerticalScrollBarVisibilityProperty, value); }

    /// <summary>Keeps <see cref="VirtualizingPanel.IsVirtualizingProperty"/> in sync with <see cref="EnableRowVirtualization"/>, as WPF does.</summary>
    /// <param name="d">The grid.</param>
    /// <param name="e">The change.</param>
    private static void OnEnableRowVirtualizationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        d.CoerceValue(VirtualizingPanel.IsVirtualizingProperty);
        ((DataGrid)d).ItemsHostPanel.InvalidateMeasure();
    }

    /// <summary>Gives <see cref="VirtualizingPanel.IsVirtualizingProperty"/> the value of <see cref="EnableRowVirtualization"/> once that is set.</summary>
    /// <param name="d">The grid.</param>
    /// <param name="baseValue">The value of the virtualizing property.</param>
    /// <returns>The effective value.</returns>
    private static object CoerceIsVirtualizing(DependencyObject d, object baseValue) =>
        DependencyPropertyHelper.GetValueSource(d, EnableRowVirtualizationProperty).BaseValueSource == BaseValueSource.Default
            ? baseValue
            : d.GetValue(EnableRowVirtualizationProperty)!;

    /// <summary>Registers a dependency property of the grid.</summary>
    /// <typeparam name="T">The property type.</typeparam>
    /// <param name="name">The property name.</param>
    /// <param name="defaultValue">The default value.</param>
    /// <param name="changed">The change callback, or null.</param>
    /// <returns>The registered property.</returns>
    private static DependencyProperty Register<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] T>(
        string name,
        T defaultValue,
        PropertyChangedCallback? changed = null) =>
        DependencyProperty.Register(name, typeof(T), typeof(DataGrid), new FrameworkPropertyMetadata(defaultValue, changed));

    /// <summary>Registers a read-only dependency property of the grid.</summary>
    /// <typeparam name="T">The property type.</typeparam>
    /// <param name="name">The property name.</param>
    /// <param name="defaultValue">The default value.</param>
    /// <returns>The key of the registered property.</returns>
    private static DependencyPropertyKey RegisterReadOnly<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] T>(
        string name,
        T defaultValue) =>
        DependencyProperty.RegisterReadOnly(name, typeof(T), typeof(DataGrid), new FrameworkPropertyMetadata(defaultValue));
}
