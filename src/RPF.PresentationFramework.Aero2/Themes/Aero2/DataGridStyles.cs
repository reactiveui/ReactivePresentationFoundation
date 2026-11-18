// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Microsoft.Windows.Themes;

/// <summary>
/// The styles of the Aero2 theme dictionary for <see cref="DataGrid"/> and its parts: the select all button, the column headers presenter, the rows and cells
/// presenters, the rows, cells and headers with their grippers, and the styles of the floating header and the drop separator.
/// </summary>
internal static class DataGridStyles
{
    /// <summary>The name of the scroll viewer of the data grid template.</summary>
    internal const string ScrollViewerName = "DG_ScrollViewer";

    /// <summary>The name of the presenter of the column headers.</summary>
    internal const string ColumnHeadersPresenterName = "PART_ColumnHeadersPresenter";

    /// <summary>The name of the presenter of the content of the scroll viewer.</summary>
    internal const string ScrollContentPresenterName = "PART_ScrollContentPresenter";

    /// <summary>The name of the vertical scroll bar.</summary>
    internal const string VerticalScrollBarName = "PART_VerticalScrollBar";

    /// <summary>The name of the horizontal scroll bar.</summary>
    internal const string HorizontalScrollBarName = "PART_HorizontalScrollBar";

    /// <summary>The name of the filler header of the column headers presenter.</summary>
    internal const string FillerColumnHeaderName = "PART_FillerColumnHeader";

    /// <summary>The name of the border of a row.</summary>
    internal const string RowBorderName = "DGR_Border";

    /// <summary>The name of the border of a cell.</summary>
    internal const string CellBorderName = "Bd";

    /// <summary>The name of the gripper at the left edge of a column header.</summary>
    internal const string LeftGripperName = "PART_LeftHeaderGripper";

    /// <summary>The name of the gripper at the right edge of a column header.</summary>
    internal const string RightGripperName = "PART_RightHeaderGripper";

    /// <summary>The name of the gripper at the top edge of a row header.</summary>
    internal const string TopGripperName = "PART_TopHeaderGripper";

    /// <summary>The name of the gripper at the bottom edge of a row header.</summary>
    internal const string BottomGripperName = "PART_BottomHeaderGripper";

    /// <summary>The name of the canvas of the floating header that shows the dragged header.</summary>
    internal const string VisualBrushCanvasName = "PART_VisualBrushCanvas";

    /// <summary>The name of the border of the select all button.</summary>
    internal const string SelectAllBorderName = "Border";

    /// <summary>The name of the arrow of the select all button.</summary>
    internal const string SelectAllArrowName = "Arrow";

    /// <summary>The key of the style of the focus visual of a cell in high contrast (U+011D).</summary>
    internal const string FocusVisualKey = "ĝ";

    /// <summary>The key of the converter from a Boolean to a visibility (U+011E).</summary>
    internal const string BooleanToVisibilityKey = "Ğ";

    /// <summary>The key of the style of the gripper of a column header (U+011F).</summary>
    internal const string ColumnGripperKey = "ğ";

    /// <summary>The key of the style of the gripper of a row header (U+0120).</summary>
    internal const string RowGripperKey = "Ġ";

    /// <summary>The key of the thickness of the focused cell border in high contrast (U+0121).</summary>
    internal const string FocusedBorderThicknessKey = "ġ";

    /// <summary>The color of the border of the data grid and of its floating header.</summary>
    private const string GridBorderColor = "#FF688CAF";

    /// <summary>The first row index of the row template.</summary>
    private const int DetailsRow = 1;

    /// <summary>The column of the cells of a row, after the row header.</summary>
    private const int CellsColumn = 1;

    /// <summary>The number of rows and columns of the scroll viewer template.</summary>
    private const int ScrollGridSize = 3;

    /// <summary>The opacity of the arrow of the select all button.</summary>
    private const double ArrowOpacity = 0.15;

    /// <summary>The width of a column gripper and the height of a row gripper.</summary>
    private const double GripperSize = 8;

    /// <summary>The opacity of the floating header.</summary>
    private const double FloatingOpacity = 0.6;

    /// <summary>The thickness of the border of a focused cell in high contrast.</summary>
    private const double FocusedBorder = 1.5;

    /// <summary>The thickness of a focus rectangle.</summary>
    private const double One = 1;

    /// <summary>The star length of the middle row and column of the scroll viewer template.</summary>
    private static readonly GridLength StarLength = new(1, GridUnitType.Star);

    /// <summary>The converter from a Boolean to a visibility, which the row header takes as a dynamic resource of the dictionary.</summary>
    private static readonly BooleanToVisibilityConverter ErrorVisibility = new();

    /// <summary>Adds the styles to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        var focusVisual = CreateFocusVisualStyle();
        var columnGripper = CreateGripperStyle(true);
        var rowGripper = CreateGripperStyle(false);
        dictionary.Add(FocusVisualKey, focusVisual);
        dictionary.Add(BooleanToVisibilityKey, ErrorVisibility);
        dictionary.Add(new ComponentResourceKey(typeof(DataGrid), "DataGridSelectAllButtonStyle"), CreateSelectAllStyle());
        dictionary.Add(typeof(DataGrid), CreateGridStyle());
        dictionary.Add(typeof(DataGridColumnHeadersPresenter), CreateHeadersPresenterStyle());
        dictionary.Add(ColumnGripperKey, columnGripper);
        dictionary.Add(RowGripperKey, rowGripper);
        dictionary.Add(DataGridColumnHeader.ColumnFloatingHeaderStyleKey, CreateFloatingHeaderStyle());
        dictionary.Add(DataGridColumnHeader.ColumnHeaderDropSeparatorStyleKey, CreateDropSeparatorStyle());
        dictionary.Add(typeof(DataGridRow), CreateRowStyle());
        dictionary.Add(typeof(DataGridCellsPresenter), CreateCellsPresenterStyle());
        dictionary.Add(DataGrid.FocusBorderBrushKey, ThemeParts.CreateBrush("#FF000000"));
        dictionary.Add(FocusedBorderThicknessKey, new Thickness(FocusedBorder));
        dictionary.Add(typeof(DataGridCell), CreateCellStyle(focusVisual));
        dictionary.Add(DataGridComboBoxColumn.TextBlockComboBoxStyleKey, CreateTextBlockComboBoxStyle());
        dictionary.Add(typeof(DataGridColumnHeader), CreateColumnHeaderStyle(columnGripper));
        dictionary.Add(typeof(DataGridRowHeader), CreateRowHeaderStyle(rowGripper));
    }

    /// <summary>Creates a reference to a brush of the system that the template of the select all button and of the cell take as a dynamic resource.</summary>
    /// <param name="key">The key of the brush.</param>
    /// <returns>The reference.</returns>
    private static DynamicResourceExtension System(ResourceKey key) => new(key);

    /// <summary>Creates a binding to a property of the data grid that holds a part of its template.</summary>
    /// <param name="property">The property of the data grid.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateGridBinding(DependencyProperty property) => ThemeParts.CreateAncestorBinding(typeof(DataGrid), property);

    /// <summary>Creates a binding of a visibility to the headers of the data grid that are shown, converted to the visibility of a part.</summary>
    /// <param name="parameter">The headers that show the part.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateHeadersVisibilityBinding(DataGridHeadersVisibility parameter)
    {
        var binding = CreateGridBinding(DataGrid.HeadersVisibilityProperty);
        binding.Converter = DataGrid.HeadersVisibilityConverter;
        binding.ConverterParameter = parameter;
        return binding;
    }

    /// <summary>Creates the style of the focus visual of a cell in high contrast: a solid and a dashed rectangle in the colors of the system.</summary>
    /// <returns>The style.</returns>
    private static Style CreateFocusVisualStyle()
    {
        var solid = CreateFocusRectangle(SystemColors.HighlightTextBrushKey, false);
        var dashed = CreateFocusRectangle(SystemColors.WindowTextBrushKey, true);
        var root = new FrameworkElementFactory(typeof(Grid));
        root.AppendChild(solid);
        root.AppendChild(dashed);
        var style = new Style();
        var template = new ControlTemplate { VisualTree = root };
        template.Seal();
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        style.Seal();
        return style;
    }

    /// <summary>Creates a rectangle of the focus visual of a cell.</summary>
    /// <param name="stroke">The key of the brush of the stroke.</param>
    /// <param name="dashed">Whether the stroke is dashed.</param>
    /// <returns>The factory of the rectangle.</returns>
    private static FrameworkElementFactory CreateFocusRectangle(ResourceKey stroke, bool dashed)
    {
        var rectangle = new FrameworkElementFactory(typeof(Rectangle));
        rectangle.SetValue(FrameworkElement.MarginProperty, new Thickness(One));
        rectangle.SetValue(Shape.StrokeThicknessProperty, One);
        rectangle.SetValue(Shape.StrokeProperty, System(stroke));
        rectangle.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        if (dashed)
        {
            var dashes = DoubleCollection.Parse("2 2");
            dashes.Freeze();
            rectangle.SetValue(Shape.StrokeDashArrayProperty, dashes);
        }

        return rectangle;
    }

    /// <summary>Creates the points of the arrow of the select all button, which every thread can share.</summary>
    /// <returns>The frozen points.</returns>
    private static PointCollection CreatePoints()
    {
        var points = PointCollection.Parse("0,10 10,10 10,0");
        points.Freeze();
        return points;
    }

    /// <summary>Creates the style of the select all button in the corner of the headers: a rectangle with a small arrow that darkens under the mouse and while pressed.</summary>
    /// <returns>The style.</returns>
    private static Style CreateSelectAllStyle()
    {
        var border = new FrameworkElementFactory(typeof(Rectangle), SelectAllBorderName);
        border.SetValue(Shape.FillProperty, System(SystemColors.ControlBrushKey));
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var arrow = new FrameworkElementFactory(typeof(Polygon), SelectAllArrowName);
        arrow.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        arrow.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        arrow.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("8,8,3,3"));
        arrow.SetValue(UIElement.OpacityProperty, ArrowOpacity);
        arrow.SetValue(Shape.FillProperty, Brushes.Black);
        arrow.SetValue(Shape.StretchProperty, Stretch.Uniform);
        arrow.SetValue(Polygon.PointsProperty, CreatePoints());
        var root = new FrameworkElementFactory(typeof(Grid));
        root.AppendChild(border);
        root.AppendChild(arrow);
        var template = new ControlTemplate(typeof(Button)) { VisualTree = root };
        template.Triggers.Add(ThemeParts.CreateTrigger(UIElement.IsMouseOverProperty, true, new Setter(Shape.StrokeProperty, System(SystemColors.ControlDarkBrushKey), SelectAllBorderName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(ButtonBase.IsPressedProperty, true, new Setter(Shape.FillProperty, System(SystemColors.ControlDarkBrushKey), SelectAllBorderName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(UIElement.IsEnabledProperty, false, new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, SelectAllArrowName)));
        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    /// <summary>Creates the style of the data grid: its system colors and scrolling defaults and the template of the border around the scroll viewer.</summary>
    /// <returns>The style.</returns>
    private static Style CreateGridStyle()
    {
        var items = new FrameworkElementFactory(typeof(ItemsPresenter));
        ThemeParts.TemplateBind(items, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        var viewer = new FrameworkElementFactory(typeof(ScrollViewer), ScrollViewerName);
        viewer.SetValue(UIElement.FocusableProperty, false);
        viewer.SetValue(Control.TemplateProperty, CreateScrollViewerTemplate());
        viewer.AppendChild(items);
        var border = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        ThemeParts.TemplateBind(border, Border.PaddingProperty, Control.PaddingProperty);
        border.AppendChild(viewer);
        var style = new Style(typeof(DataGrid));
        style.Setters.Add(new Setter(Control.BackgroundProperty, System(SystemColors.ControlBrushKey)));
        style.Setters.Add(new Setter(Control.ForegroundProperty, System(SystemColors.ControlTextBrushKey)));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeParts.CreateBrush(GridBorderColor)));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(One)));

        // WPF sets this to give the data grid a value that is not the default, so that a row can still have the visible when selected mode of its details.
        style.Setters.Add(new Setter(DataGrid.RowDetailsVisibilityModeProperty, DataGridRowDetailsVisibilityMode.VisibleWhenSelected));
        style.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(DataGrid)) { VisualTree = border }));
        style.Triggers.Add(ThemeParts.CreateMultiTrigger(
            [new(ItemsControl.IsGroupingProperty, true), new(VirtualizingPanel.IsVirtualizingWhenGroupingProperty, false)],
            new Setter(ScrollViewer.CanContentScrollProperty, false)));
        return style;
    }

    /// <summary>Creates the template of the scroll viewer of the data grid: the select all button above the row headers, the column headers, the content and the scroll bars.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateScrollViewerTemplate()
    {
        var root = new FrameworkElementFactory(typeof(Grid));
        var rows = new[] { GridLength.Auto, StarLength, GridLength.Auto };
        for (var index = 0; index < ScrollGridSize; index++)
        {
            var row = new FrameworkElementFactory(typeof(RowDefinition));
            row.SetValue(RowDefinition.HeightProperty, rows[index]);
            root.AppendChild(row);
        }

        for (var index = 0; index < ScrollGridSize; index++)
        {
            var column = new FrameworkElementFactory(typeof(ColumnDefinition));
            column.SetValue(ColumnDefinition.WidthProperty, rows[index]);
            root.AppendChild(column);
        }

        var corner = new FrameworkElementFactory(typeof(Button));
        corner.SetValue(ButtonBase.CommandProperty, DataGrid.SelectAllCommand);
        corner.SetBinding(FrameworkElement.WidthProperty, CreateGridBinding(DataGrid.CellsPanelHorizontalOffsetProperty));
        corner.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(DataGrid), "DataGridSelectAllButtonStyle"));
        corner.SetValue(UIElement.FocusableProperty, false);
        corner.SetBinding(UIElement.VisibilityProperty, CreateHeadersVisibilityBinding(DataGridHeadersVisibility.All));
        root.AppendChild(corner);
        var headers = new FrameworkElementFactory(typeof(DataGridColumnHeadersPresenter), ColumnHeadersPresenterName);
        headers.SetValue(Grid.ColumnProperty, CellsColumn);
        headers.SetBinding(UIElement.VisibilityProperty, CreateHeadersVisibilityBinding(DataGridHeadersVisibility.Column));
        root.AppendChild(headers);
        var content = new FrameworkElementFactory(typeof(ScrollContentPresenter), ScrollContentPresenterName);
        content.SetValue(Grid.RowProperty, DetailsRow);
        content.SetValue(Grid.ColumnSpanProperty, ScrollGridSize - 1);
        ThemeParts.TemplateBind(content, ScrollViewer.CanContentScrollProperty, ScrollViewer.CanContentScrollProperty);
        root.AppendChild(content);
        root.AppendChild(CreateScrollBar(false));

        // WPF gives this grid a first column that is as wide as the frozen columns. A column definition is no visual, and RPF does not evaluate bindings
        // of an ancestor for one, so a spacer of that width at the left edge of a dock panel does the same.
        var horizontal = new FrameworkElementFactory(typeof(DockPanel));
        horizontal.SetValue(Grid.RowProperty, ScrollGridSize - 1);
        horizontal.SetValue(Grid.ColumnProperty, CellsColumn);
        var spacer = new FrameworkElementFactory(typeof(Border));
        spacer.SetValue(DockPanel.DockProperty, Dock.Left);
        spacer.SetBinding(FrameworkElement.WidthProperty, CreateGridBinding(DataGrid.NonFrozenColumnsViewportHorizontalOffsetProperty));
        horizontal.AppendChild(spacer);
        horizontal.AppendChild(CreateScrollBar(true));
        root.AppendChild(horizontal);
        return new(typeof(ScrollViewer)) { VisualTree = root };
    }

    /// <summary>Creates a scroll bar of the template of the scroll viewer, which follows the offset of the viewer.</summary>
    /// <param name="horizontal">Whether the scroll bar is the horizontal one.</param>
    /// <returns>The factory of the scroll bar.</returns>
    private static FrameworkElementFactory CreateScrollBar(bool horizontal)
    {
        var bar = new FrameworkElementFactory(typeof(ScrollBar), horizontal ? HorizontalScrollBarName : VerticalScrollBarName);
        if (!horizontal)
        {
            bar.SetValue(Grid.RowProperty, DetailsRow);
            bar.SetValue(Grid.ColumnProperty, ScrollGridSize - 1);
        }

        bar.SetValue(ScrollBar.OrientationProperty, horizontal ? Orientation.Horizontal : Orientation.Vertical);
        ThemeParts.TemplateBind(bar, RangeBase.MaximumProperty, horizontal ? ScrollViewer.ScrollableWidthProperty : ScrollViewer.ScrollableHeightProperty);
        ThemeParts.TemplateBind(bar, ScrollBar.ViewportSizeProperty, horizontal ? ScrollViewer.ViewportWidthProperty : ScrollViewer.ViewportHeightProperty);
        bar.SetBinding(
            RangeBase.ValueProperty,
            ThemeParts.CreateTemplatedParentBinding(horizontal ? ScrollViewer.HorizontalOffsetProperty : ScrollViewer.VerticalOffsetProperty, BindingMode.OneWay));
        ThemeParts.TemplateBind(
            bar,
            UIElement.VisibilityProperty,
            horizontal ? ScrollViewer.ComputedHorizontalScrollBarVisibilityProperty : ScrollViewer.ComputedVerticalScrollBarVisibilityProperty);
        return bar;
    }

    /// <summary>Creates the style of the column headers presenter: a filler header, which fills the space after the last column header, below the headers.</summary>
    /// <returns>The style.</returns>
    private static Style CreateHeadersPresenterStyle()
    {
        var filler = new FrameworkElementFactory(typeof(DataGridColumnHeader), FillerColumnHeaderName);
        filler.SetValue(UIElement.IsHitTestVisibleProperty, false);
        var root = new FrameworkElementFactory(typeof(Grid));
        root.AppendChild(filler);
        root.AppendChild(new(typeof(ItemsPresenter)));
        var style = new Style(typeof(DataGridColumnHeadersPresenter));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(DataGridColumnHeadersPresenter)) { VisualTree = root }));
        return style;
    }

    /// <summary>Creates the style of a gripper of a header: a transparent thumb with a resize cursor, which is a column gripper or a row gripper.</summary>
    /// <param name="column">Whether the gripper is at the edge of a column header.</param>
    /// <returns>The style.</returns>
    private static Style CreateGripperStyle(bool column)
    {
        var border = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(border, Border.PaddingProperty, Control.PaddingProperty);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        var style = new Style(typeof(Thumb));
        style.Setters.Add(new Setter(column ? FrameworkElement.WidthProperty : FrameworkElement.HeightProperty, GripperSize));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(FrameworkElement.CursorProperty, column ? Cursors.SizeWE : Cursors.SizeNS));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(Thumb)) { VisualTree = border }));
        return style;
    }

    /// <summary>Creates the style of the floating header, which shows the column header that is dragged to another position.</summary>
    /// <returns>The style.</returns>
    private static Style CreateFloatingHeaderStyle()
    {
        var canvas = new FrameworkElementFactory(typeof(Canvas), VisualBrushCanvasName);
        ThemeParts.TemplateBind(canvas, FrameworkElement.MarginProperty, FrameworkElement.MarginProperty);
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.AppendChild(canvas);
        var border = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.PaddingProperty, Control.PaddingProperty);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        border.AppendChild(grid);
        var style = new Style(typeof(Control));
        style.Setters.Add(new Setter(UIElement.OpacityProperty, FloatingOpacity));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeParts.CreateBrush(GridBorderColor)));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(One)));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(Control)) { VisualTree = border }));
        return style;
    }

    /// <summary>Creates the style of the separator that shows where a dragged column header would be dropped: a dark blue bar.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDropSeparatorStyle()
    {
        var border = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var style = new Style(typeof(Separator));
        style.Setters.Add(new Setter(Control.BackgroundProperty, ThemeParts.CreateBrush("#FF000080")));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(Separator)) { VisualTree = border }));
        return style;
    }

    /// <summary>Creates the style of a row: the window background, the template of the border around the cells, the details and the row header, and the margin of a new item.</summary>
    /// <returns>The style.</returns>
    private static Style CreateRowStyle()
    {
        var mark = new FrameworkElementFactory(typeof(TextBlock));
        mark.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("2,0,0,0"));
        mark.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        mark.SetValue(TextBlock.ForegroundProperty, Brushes.Red);
        mark.SetValue(TextBlock.TextProperty, "!");
        var errorTemplate = new ControlTemplate { VisualTree = mark };
        errorTemplate.Seal();
        var style = new Style(typeof(DataGridRow));
        style.Setters.Add(new Setter(Control.BackgroundProperty, System(SystemColors.WindowBrushKey)));
        style.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style.Setters.Add(new Setter(Validation.ErrorTemplateProperty, null));
        style.Setters.Add(new Setter(DataGridRow.ValidationErrorTemplateProperty, errorTemplate));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateRowTemplate()));
        style.Triggers.Add(ThemeParts.CreateTrigger(DataGridRow.IsNewItemProperty, true, new Setter(FrameworkElement.MarginProperty, CreateGridBinding(DataGrid.NewItemMarginProperty))));
        return style;
    }

    /// <summary>Creates the template of a row: a border around a grid of the cells, the details below them and the row header before them.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateRowTemplate()
    {
        var grid = new FrameworkElementFactory(typeof(SelectiveScrollingGrid));
        var headerColumn = new FrameworkElementFactory(typeof(ColumnDefinition));
        headerColumn.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        grid.AppendChild(headerColumn);
        var cellsColumn = new FrameworkElementFactory(typeof(ColumnDefinition));
        cellsColumn.SetValue(ColumnDefinition.WidthProperty, StarLength);
        grid.AppendChild(cellsColumn);
        var cellsRow = new FrameworkElementFactory(typeof(RowDefinition));
        cellsRow.SetValue(RowDefinition.HeightProperty, StarLength);
        grid.AppendChild(cellsRow);
        var detailsRow = new FrameworkElementFactory(typeof(RowDefinition));
        detailsRow.SetValue(RowDefinition.HeightProperty, GridLength.Auto);
        grid.AppendChild(detailsRow);
        var cells = new FrameworkElementFactory(typeof(DataGridCellsPresenter));
        cells.SetValue(Grid.ColumnProperty, CellsColumn);
        ThemeParts.TemplateBind(cells, ItemsControl.ItemsPanelProperty, DataGridRow.ItemsPanelProperty);
        ThemeParts.TemplateBind(cells, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        grid.AppendChild(cells);
        var details = new FrameworkElementFactory(typeof(DataGridDetailsPresenter));
        var scrolling = CreateGridBinding(DataGrid.AreRowDetailsFrozenProperty);
        scrolling.Converter = DataGrid.RowDetailsScrollingConverter;
        scrolling.ConverterParameter = SelectiveScrollingOrientation.Vertical;
        details.SetBinding(SelectiveScrollingGrid.SelectiveScrollingOrientationProperty, scrolling);
        details.SetValue(Grid.ColumnProperty, CellsColumn);
        details.SetValue(Grid.RowProperty, DetailsRow);
        ThemeParts.TemplateBind(details, UIElement.VisibilityProperty, DataGridRow.DetailsVisibilityProperty);
        grid.AppendChild(details);
        var header = new FrameworkElementFactory(typeof(DataGridRowHeader));
        header.SetValue(SelectiveScrollingGrid.SelectiveScrollingOrientationProperty, SelectiveScrollingOrientation.Vertical);
        header.SetValue(Grid.RowSpanProperty, ScrollGridSize - 1);
        header.SetBinding(UIElement.VisibilityProperty, CreateHeadersVisibilityBinding(DataGridHeadersVisibility.Row));
        grid.AppendChild(header);
        var border = new FrameworkElementFactory(typeof(Border), RowBorderName);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border.AppendChild(grid);
        return new(typeof(DataGridRow)) { VisualTree = border };
    }

    /// <summary>Creates the style of the cells presenter of a row: its items.</summary>
    /// <returns>The style.</returns>
    private static Style CreateCellsPresenterStyle()
    {
        var style = new Style(typeof(DataGridCellsPresenter));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(DataGridCellsPresenter)) { VisualTree = new(typeof(ItemsPresenter)) }));
        return style;
    }

    /// <summary>Creates the style of a cell: transparent with a transparent border, with the system colors of a selected cell and the border of a focused one.</summary>
    /// <param name="focusVisual">The style of the focus visual in high contrast.</param>
    /// <returns>The style.</returns>
    private static Style CreateCellStyle(Style focusVisual)
    {
        var content = new FrameworkElementFactory(typeof(ContentPresenter));
        ThemeParts.TemplateBind(content, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        var border = new FrameworkElementFactory(typeof(Border), CellBorderName);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border.AppendChild(content);
        var template = new ControlTemplate(typeof(DataGridCell)) { VisualTree = border };

        // The sources also require that the accessibility switch of .NET Framework 4.7.2 is off, which is its default and does not exist here.
        var focused = new MultiDataTrigger();
        focused.Conditions.Add(new(SystemParametersProxy.CreateHighContrastBinding(), true));
        focused.Conditions.Add(new(ThemeParts.CreateSelfBinding(UIElement.IsKeyboardFocusedProperty), true));
        focused.Setters.Add(new Setter(Border.BorderBrushProperty, System(SystemColors.HighlightTextBrushKey), CellBorderName));
        focused.Setters.Add(new Setter(Border.BorderThicknessProperty, new DynamicResourceExtension(FocusedBorderThicknessKey), CellBorderName));
        template.Triggers.Add(focused);
        var style = new Style(typeof(DataGridCell));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(One)));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        style.Triggers.Add(ThemeParts.CreateTrigger(
            DataGridCell.IsSelectedProperty,
            true,
            new Setter(Control.BackgroundProperty, System(SystemColors.HighlightBrushKey)),
            new Setter(Control.ForegroundProperty, System(SystemColors.HighlightTextBrushKey)),
            new Setter(Control.BorderBrushProperty, System(SystemColors.HighlightBrushKey))));
        style.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsKeyboardFocusWithinProperty,
            true,
            new Setter(Control.BorderBrushProperty, System(DataGrid.FocusBorderBrushKey))));
        style.Triggers.Add(ThemeParts.CreateMultiTrigger(
            [new(DataGridCell.IsSelectedProperty, true), new(Selector.IsSelectionActiveProperty, false)],
            new Setter(Control.BackgroundProperty, System(SystemColors.InactiveSelectionHighlightBrushKey)),
            new Setter(Control.BorderBrushProperty, System(SystemColors.InactiveSelectionHighlightBrushKey)),
            new Setter(Control.ForegroundProperty, System(SystemColors.InactiveSelectionHighlightTextBrushKey))));
        style.Triggers.Add(ThemeParts.CreateTrigger(UIElement.IsEnabledProperty, false, new Setter(Control.ForegroundProperty, System(SystemColors.GrayTextBrushKey))));
        var highContrast = new DataTrigger { Binding = SystemParametersProxy.CreateHighContrastBinding(), Value = true };
        highContrast.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, focusVisual));
        style.Triggers.Add(highContrast);
        return style;
    }

    /// <summary>Creates the style of the combo box of a combo box column that shows no drop down: the selected item, in a presenter.</summary>
    /// <returns>The style.</returns>
    private static Style CreateTextBlockComboBoxStyle()
    {
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(FrameworkElement.MarginProperty, new Thickness(One));
        ThemeParts.TemplateBind(presenter, ContentPresenter.ContentProperty, ComboBox.SelectionBoxItemProperty);
        ThemeParts.TemplateBind(presenter, ContentPresenter.ContentTemplateProperty, ComboBox.SelectionBoxItemTemplateProperty);
        ThemeParts.TemplateBind(presenter, ContentPresenter.ContentTemplateSelectorProperty, ItemsControl.ItemTemplateSelectorProperty);
        ThemeParts.TemplateBind(presenter, ContentPresenter.ContentStringFormatProperty, ComboBox.SelectionBoxItemStringFormatProperty);
        ThemeParts.TemplateBind(presenter, FrameworkElement.VerticalAlignmentProperty, Control.VerticalContentAlignmentProperty);
        ThemeParts.TemplateBind(presenter, FrameworkElement.HorizontalAlignmentProperty, Control.HorizontalContentAlignmentProperty);
        ThemeParts.TemplateBind(presenter, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        presenter.SetValue(UIElement.IsHitTestVisibleProperty, false);
        var style = new Style(typeof(ComboBox));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(ComboBox)) { VisualTree = presenter }));
        return style;
    }

    /// <summary>Creates a gripper of a header.</summary>
    /// <param name="name">The name of the part.</param>
    /// <param name="style">The style of the gripper.</param>
    /// <returns>The factory of the thumb.</returns>
    private static FrameworkElementFactory CreateGripper(string name, Style style)
    {
        var gripper = new FrameworkElementFactory(typeof(Thumb), name);
        gripper.SetValue(FrameworkElement.StyleProperty, style);
        return gripper;
    }

    /// <summary>Creates the presenter of the content of a header.</summary>
    /// <param name="column">Whether the header is a column header, whose content takes the alignments of the header.</param>
    /// <returns>The factory of the presenter.</returns>
    private static FrameworkElementFactory CreateHeaderContent(bool column)
    {
        var content = new FrameworkElementFactory(typeof(ContentPresenter));
        ThemeParts.TemplateBind(content, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        if (column)
        {
            ThemeParts.TemplateBind(content, FrameworkElement.VerticalAlignmentProperty, Control.VerticalContentAlignmentProperty);
            ThemeParts.TemplateBind(content, FrameworkElement.HorizontalAlignmentProperty, Control.HorizontalContentAlignmentProperty);
        }
        else
        {
            content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        }

        content.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        return content;
    }

    /// <summary>Creates the border of the face of a header, which takes the looks of the header.</summary>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateHeaderBorder()
    {
        var border = new FrameworkElementFactory(typeof(DataGridHeaderBorder));
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(border, Border.PaddingProperty, Control.PaddingProperty);
        ThemeParts.TemplateBind(border, DataGridHeaderBorder.IsHoveredProperty, UIElement.IsMouseOverProperty);
        ThemeParts.TemplateBind(border, DataGridHeaderBorder.IsPressedProperty, ButtonBase.IsPressedProperty);
        return border;
    }

    /// <summary>Creates the style of a column header: its border with the sort arrow, its content and the grippers at both of its edges.</summary>
    /// <param name="gripper">The style of the grippers of a column.</param>
    /// <returns>The style.</returns>
    private static Style CreateColumnHeaderStyle(Style gripper)
    {
        var border = CreateHeaderBorder();
        ThemeParts.TemplateBind(border, DataGridHeaderBorder.SortDirectionProperty, DataGridColumnHeader.SortDirectionProperty);
        ThemeParts.TemplateBind(border, DataGridHeaderBorder.IsClickableProperty, DataGridColumnHeader.CanUserSortProperty);
        ThemeParts.TemplateBind(border, DataGridHeaderBorder.SeparatorVisibilityProperty, DataGridColumnHeader.SeparatorVisibilityProperty);
        ThemeParts.TemplateBind(border, DataGridHeaderBorder.SeparatorBrushProperty, DataGridColumnHeader.SeparatorBrushProperty);
        border.AppendChild(CreateHeaderContent(true));
        var left = CreateGripper(LeftGripperName, gripper);
        left.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        var right = CreateGripper(RightGripperName, gripper);
        right.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        var root = new FrameworkElementFactory(typeof(Grid));
        root.AppendChild(border);
        root.AppendChild(left);
        root.AppendChild(right);
        var style = new Style(typeof(DataGridColumnHeader));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(DataGridColumnHeader)) { VisualTree = root }));
        return style;
    }

    /// <summary>Creates the style of a row header: its border with the selection, its content with the error mark of its row and the grippers at its top and bottom edges.</summary>
    /// <param name="gripper">The style of the grippers of a row.</param>
    /// <returns>The style.</returns>
    private static Style CreateRowHeaderStyle(Style gripper)
    {
        var border = CreateHeaderBorder();
        ThemeParts.TemplateBind(border, DataGridHeaderBorder.IsSelectedProperty, DataGridRowHeader.IsRowSelectedProperty);
        border.SetValue(DataGridHeaderBorder.OrientationProperty, Orientation.Horizontal);
        ThemeParts.TemplateBind(border, DataGridHeaderBorder.SeparatorVisibilityProperty, DataGridRowHeader.SeparatorVisibilityProperty);
        ThemeParts.TemplateBind(border, DataGridHeaderBorder.SeparatorBrushProperty, DataGridRowHeader.SeparatorBrushProperty);
        var mark = new FrameworkElementFactory(typeof(Control));
        mark.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        var visibility = ThemeParts.CreateAncestorBinding(typeof(DataGridRow), Validation.HasErrorProperty);
        visibility.Converter = ErrorVisibility;
        mark.SetBinding(UIElement.VisibilityProperty, visibility);
        mark.SetBinding(Control.TemplateProperty, ThemeParts.CreateAncestorBinding(typeof(DataGridRow), DataGridRow.ValidationErrorTemplateProperty));
        var panel = new FrameworkElementFactory(typeof(StackPanel));
        panel.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        panel.AppendChild(CreateHeaderContent(false));
        panel.AppendChild(mark);
        border.AppendChild(panel);
        var top = CreateGripper(TopGripperName, gripper);
        top.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var bottom = CreateGripper(BottomGripperName, gripper);
        bottom.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        var root = new FrameworkElementFactory(typeof(Grid));
        root.AppendChild(border);
        root.AppendChild(top);
        root.AppendChild(bottom);
        var style = new Style(typeof(DataGridRowHeader));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(DataGridRowHeader)) { VisualTree = root }));
        return style;
    }
}
