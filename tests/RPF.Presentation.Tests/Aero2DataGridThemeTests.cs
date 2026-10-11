// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the theme styles of <see cref="DataGrid"/> and its parts from the Aero2 theme dictionary and the template parts the controls use: the trees,
/// the values, the triggers, the grippers and the drawing.
/// </summary>
[NotInParallel]
public sealed class Aero2DataGridThemeTests
{
    /// <summary>The width that the first column of the grids has.</summary>
    private const double FirstWidth = 60;

    /// <summary>The width that the test grids are laid out in.</summary>
    private const double GridWidth = 400;

    /// <summary>The width of the border of the data grid, on each side.</summary>
    private const double BorderWidth = 1;

    /// <summary>The width of the row headers, which is the default of the grid.</summary>
    private const double RowHeaderWidth = 16;

    /// <summary>The distance that the tests drag a gripper.</summary>
    private const double Drag = 12;

    /// <summary>The height of the test rows.</summary>
    private const double RowHeight = 20;

    /// <summary>The number of columns of the test grids.</summary>
    private const int ColumnCount = 2;

    /// <summary>The number of rows of the test grids.</summary>
    private const int RowCount = 2;

    /// <summary>The size of the gripper of a header.</summary>
    private const double GripperSize = 8;

    /// <summary>The opacity of the arrow of the select all button.</summary>
    private const double ArrowOpacity = 0.15;

    /// <summary>The opacity of the floating header.</summary>
    private const double FloatingOpacity = 0.6;

    /// <summary>The name of the scroll viewer of the template.</summary>
    private const string ViewerName = "DG_ScrollViewer";

    /// <summary>The type name of the border of a header.</summary>
    private const string HeaderBorderType = "DataGridHeaderBorder";

    /// <summary>The number of rows and columns of the grid of the scroll viewer template.</summary>
    private const int ScrollGridSize = 3;

    /// <summary>The index of the row header among the children of the grid of a row.</summary>
    private const int HeaderIndex = 2;

    /// <summary>The distance that the tests drag a gripper far up.</summary>
    private const double TallDrag = 48;

    /// <summary>The width of the star column of the test grids.</summary>
    private const double StarWidth = 322;

    /// <summary>The name of the select all button style key.</summary>
    private const string SelectAllKey = "DataGridSelectAllButtonStyle";

    /// <summary>The name of the part that presents the column headers.</summary>
    private const string HeadersName = "PART_ColumnHeadersPresenter";

    /// <summary>The name of the gripper at the left edge of a column header.</summary>
    private const string LeftGripper = "PART_LeftHeaderGripper";

    /// <summary>The name of the gripper at the right edge of a column header.</summary>
    private const string RightGripper = "PART_RightHeaderGripper";

    /// <summary>The name of the gripper at the top edge of a row header.</summary>
    private const string TopGripper = "PART_TopHeaderGripper";

    /// <summary>The name of the gripper at the bottom edge of a row header.</summary>
    private const string BottomGripper = "PART_BottomHeaderGripper";

    /// <summary>The name of the border of a cell.</summary>
    private const string CellBorder = "Bd";

    /// <summary>The star length of a row or a column.</summary>
    private static readonly GridLength StarLength = new(1, GridUnitType.Star);

    /// <summary>The thickness of a border of one.</summary>
    private static readonly Thickness UnitThickness = new(1);

    /// <summary>The data grid takes the system colors and the border of the theme, shows its rows through a scroll viewer, and has the defaults WPF gives it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GridHasTheThemeValuesAndTheTemplateOfAScrollViewer()
    {
        var grid = CreateGrid();
        var border = (Border)VisualTreeHelper.GetChild(grid, 0);
        var viewer = (ScrollViewer)border.Child;
        await Assert.That(DependencyPropertyHelper.GetValueSource(grid, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(grid.Background).IsSameReferenceAs(SystemColors.ControlBrush);
        await Assert.That(grid.Foreground).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(grid.BorderBrush)).IsEqualTo("#FF688CAF");
        await Assert.That(grid.BorderThickness).IsEqualTo(UnitThickness);
        await Assert.That(grid.RowDetailsVisibilityMode).IsEqualTo(DataGridRowDetailsVisibilityMode.VisibleWhenSelected);
        await Assert.That(ScrollViewer.GetCanContentScroll(grid)).IsTrue();
        await Assert.That(ScrollViewer.GetPanningMode(grid)).IsEqualTo(PanningMode.Both);
        await Assert.That(Stylus.GetIsFlicksEnabled(grid)).IsFalse();
        await Assert.That(border.Background).IsSameReferenceAs(grid.Background);
        await Assert.That(border.BorderBrush).IsSameReferenceAs(grid.BorderBrush);
        await Assert.That(border.BorderThickness).IsEqualTo(grid.BorderThickness);
        await Assert.That(border.SnapsToDevicePixels).IsTrue();
        await Assert.That(viewer.Name).IsEqualTo(ViewerName);
        await Assert.That(viewer.Focusable).IsFalse();
        await Assert.That(DependencyPropertyHelper.GetValueSource(viewer, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.ParentTemplate);
        await Assert.That(VisualTreeHelper.GetChildrenCount(viewer)).IsEqualTo(1);
        await Assert.That(grid.HorizontalScrollBarVisibility).IsEqualTo(ScrollBarVisibility.Auto);
        await Assert.That(grid.VerticalScrollBarVisibility).IsEqualTo(ScrollBarVisibility.Auto);
    }

    /// <summary>The template of the scroll viewer puts the select all button above the row headers, the column headers above the rows and the bars around them.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ScrollViewerTemplateHoldsTheHeadersTheContentAndTheBars()
    {
        var grid = CreateGrid();
        var viewer = Aero2ButtonThemeTests.Part<ScrollViewer>(grid, ViewerName);
        var root = (Grid)VisualTreeHelper.GetChild(viewer, 0);
        var headers = Aero2ButtonThemeTests.Part<DataGridColumnHeadersPresenter>(viewer, HeadersName);
        var content = Aero2ButtonThemeTests.Part<ScrollContentPresenter>(viewer, "PART_ScrollContentPresenter");
        var vertical = Aero2ButtonThemeTests.Part<ScrollBar>(viewer, "PART_VerticalScrollBar");
        var horizontal = Aero2ButtonThemeTests.Part<ScrollBar>(viewer, "PART_HorizontalScrollBar");
        var corner = (Button)VisualTreeHelper.GetChild(root, 0);
        await Assert.That(root.RowDefinitions.Count).IsEqualTo(ScrollGridSize);
        await Assert.That(root.ColumnDefinitions.Count).IsEqualTo(ScrollGridSize);
        await Assert.That(root.RowDefinitions[1].Height).IsEqualTo(StarLength);
        await Assert.That(corner.Command).IsSameReferenceAs(DataGrid.SelectAllCommand);
        await Assert.That(corner.Focusable).IsFalse();
        await Assert.That(corner.Width).IsEqualTo(RowHeaderWidth);
        await Assert.That(Grid.GetColumn(headers)).IsEqualTo(1);
        await Assert.That(Grid.GetRow(content)).IsEqualTo(1);
        await Assert.That(Grid.GetColumnSpan(content)).IsEqualTo(ColumnCount);
        await Assert.That(content.CanContentScroll).IsTrue();
        await Assert.That(vertical.Orientation).IsEqualTo(Orientation.Vertical);
        await Assert.That(Grid.GetColumn(vertical)).IsEqualTo(ColumnCount);
        await Assert.That(horizontal.Orientation).IsEqualTo(Orientation.Horizontal);
        await Assert.That(VisualTreeHelper.GetParent(horizontal)).IsTypeOf<DockPanel>();
        await Assert.That(HeadersOf(grid)).IsSameReferenceAs(headers);
        await Assert.That(headers.Visibility).IsEqualTo(Visibility.Visible);
    }

    /// <summary>The headers of the data grid decide which of the select all button, the column headers and the row headers are shown.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HeadersVisibilityShowsTheHeaderParts()
    {
        var grid = CreateGrid();
        var viewer = Aero2ButtonThemeTests.Part<ScrollViewer>(grid, ViewerName);
        var corner = (Button)VisualTreeHelper.GetChild(VisualTreeHelper.GetChild(viewer, 0), 0);
        var headers = Aero2ButtonThemeTests.Part<DataGridColumnHeadersPresenter>(viewer, HeadersName);
        var rowHeader = RowHeaderOf(grid, 0);
        var all = (corner.Visibility, headers.Visibility, rowHeader.Visibility);
        grid.HeadersVisibility = DataGridHeadersVisibility.Column;
        var columnOnly = (corner.Visibility, headers.Visibility, rowHeader.Visibility);
        grid.HeadersVisibility = DataGridHeadersVisibility.Row;
        var rowOnly = (corner.Visibility, headers.Visibility, rowHeader.Visibility);
        await Assert.That(all).IsEqualTo((Visibility.Visible, Visibility.Visible, Visibility.Visible));
        await Assert.That(columnOnly).IsEqualTo((Visibility.Collapsed, Visibility.Visible, Visibility.Collapsed));
        await Assert.That(rowOnly).IsEqualTo((Visibility.Collapsed, Visibility.Collapsed, Visibility.Visible));
    }

    /// <summary>The select all button style is in the dictionary under its component key, with an arrow that hides when the button is disabled.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelectAllButtonHasTheStyleOfTheTheme()
    {
        var grid = CreateGrid();
        var style = (Style)grid.FindResource(new ComponentResourceKey(typeof(DataGrid), SelectAllKey));
        var corner = (Button)VisualTreeHelper.GetChild(VisualTreeHelper.GetChild(Aero2ButtonThemeTests.Part<ScrollViewer>(grid, ViewerName), 0), 0);
        _ = corner.ApplyTemplate();
        var edge = Aero2ButtonThemeTests.Part<Rectangle>(corner, nameof(Border));
        var arrow = Aero2ButtonThemeTests.Part<Polygon>(corner, "Arrow");
        var enabled = arrow.Visibility;
        corner.IsEnabled = false;
        var disabled = arrow.Visibility;
        await Assert.That(corner.Style).IsSameReferenceAs(style);
        await Assert.That(style.TargetType).IsEqualTo(typeof(Button));
        await Assert.That(edge.Fill).IsSameReferenceAs(SystemColors.ControlBrush);
        await Assert.That(arrow.Opacity).IsEqualTo(ArrowOpacity);
        await Assert.That(arrow.Points.Count).IsEqualTo(ScrollGridSize);
        await Assert.That(arrow.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Right);
        await Assert.That(arrow.VerticalAlignment).IsEqualTo(VerticalAlignment.Bottom);
        await Assert.That(enabled).IsEqualTo(Visibility.Visible);
        await Assert.That(disabled).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>The column headers presenter shows a filler header behind its headers, and gives its panel the widths of the columns.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HeadersPresenterHasAFillerAndOneHeaderPerColumn()
    {
        var grid = CreateGrid();
        var headers = HeadersOf(grid);
        var root = (Grid)VisualTreeHelper.GetChild(headers, 0);
        var filler = Aero2ButtonThemeTests.Part<DataGridColumnHeader>(headers, "PART_FillerColumnHeader");
        var panel = (DataGridCellsPanel)VisualTreeHelper.GetChild(VisualTreeHelper.GetChild(root, 1), 0);
        await Assert.That(VisualTreeHelper.GetChild(root, 0)).IsSameReferenceAs(filler);
        await Assert.That(filler.IsHitTestVisible).IsFalse();
        await Assert.That(headers.Items.Count).IsEqualTo(ColumnCount);
        await Assert.That(panel.Children.Count).IsEqualTo(ColumnCount);
        await Assert.That(((DataGridColumnHeader)panel.Children[0]).ActualWidth).IsEqualTo(FirstWidth);
        await Assert.That(VisualTreeHelper.GetOffset(panel.Children[1]).X).IsEqualTo(FirstWidth);
        await Assert.That(((DataGridColumnHeader)panel.Children[1]).ActualWidth).IsEqualTo(StarWidth);
    }

    /// <summary>A column header is a grid of the header border with its content and the two grippers, which only a header that can resize a column shows.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ColumnHeaderHasTheBorderAndTheGrippers()
    {
        var grid = CreateGrid();
        var first = ColumnHeaderOf(grid, 0);
        var second = ColumnHeaderOf(grid, 1);
        var root = (Grid)VisualTreeHelper.GetChild(first, 0);
        var border = (Border)VisualTreeHelper.GetChild(root, 0);
        var left = Aero2ButtonThemeTests.Part<Thumb>(first, LeftGripper);
        var right = Aero2ButtonThemeTests.Part<Thumb>(first, RightGripper);
        await Assert.That(first.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Center);
        await Assert.That(border.GetType().Name).IsEqualTo(HeaderBorderType);
        await Assert.That(border.Child).IsTypeOf<ContentPresenter>();
        await Assert.That(left.Width).IsEqualTo(GripperSize);
        await Assert.That(left.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Left);
        await Assert.That(right.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Right);
        await Assert.That(left.Cursor).IsEqualTo(Cursors.SizeWE);
        await Assert.That(left.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(left.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(right.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(Aero2ButtonThemeTests.Part<Thumb>(second, LeftGripper).Visibility).IsEqualTo(Visibility.Visible);
        grid.CanUserResizeColumns = false;

        await Assert.That(right.Visibility).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>The right gripper of a header resizes its column, the left one the column before it, within the limits of the column, and a canceled drag restores the width.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GrippersResizeTheColumns()
    {
        var grid = CreateGrid();
        var first = ColumnHeaderOf(grid, 0);
        var second = ColumnHeaderOf(grid, 1);
        var right = Aero2ButtonThemeTests.Part<Thumb>(first, RightGripper);
        var left = Aero2ButtonThemeTests.Part<Thumb>(second, LeftGripper);
        right.RaiseEvent(new DragStartedEventArgs(0, 0) { RoutedEvent = Thumb.DragStartedEvent });
        right.RaiseEvent(new DragDeltaEventArgs(Drag, 0) { RoutedEvent = Thumb.DragDeltaEvent });
        var widened = grid.Columns[0].Width.Value;
        right.RaiseEvent(new DragCompletedEventArgs(Drag, 0, true) { RoutedEvent = Thumb.DragCompletedEvent });
        var canceled = grid.Columns[0].Width.Value;
        left.RaiseEvent(new DragDeltaEventArgs(-Drag, 0) { RoutedEvent = Thumb.DragDeltaEvent });
        var narrowed = grid.Columns[0].Width.Value;
        grid.Columns[0].MinWidth = narrowed;
        left.RaiseEvent(new DragDeltaEventArgs(-Drag, 0) { RoutedEvent = Thumb.DragDeltaEvent });
        await Assert.That(widened).IsEqualTo(FirstWidth + Drag);
        await Assert.That(canceled).IsEqualTo(FirstWidth);
        await Assert.That(narrowed).IsEqualTo(FirstWidth - Drag);
        await Assert.That(grid.Columns[0].Width.Value).IsEqualTo(narrowed);
    }

    /// <summary>A column that cannot be resized shows no gripper at its edges.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ColumnThatCannotBeResizedHasNoGrippers()
    {
        var grid = CreateGrid();
        grid.Columns[0].CanUserResize = false;
        var first = ColumnHeaderOf(grid, 0);

        var second = ColumnHeaderOf(grid, 1);

        await Assert.That(Aero2ButtonThemeTests.Part<Thumb>(first, RightGripper).Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(Aero2ButtonThemeTests.Part<Thumb>(second, LeftGripper).Visibility).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>A row is a border around a grid of the row header, the cells and the details, which hide the header and the details as the data grid says.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RowTemplateHoldsTheCellsTheDetailsAndTheHeader()
    {
        var grid = CreateGrid();
        var row = RowOf(grid, 0);
        var border = Aero2ButtonThemeTests.Part<Border>(row, "DGR_Border");
        var parts = (SelectiveScrollingGrid)border.Child;
        var cells = (DataGridCellsPresenter)VisualTreeHelper.GetChild(parts, 0);
        var details = (DataGridDetailsPresenter)VisualTreeHelper.GetChild(parts, 1);
        var header = (DataGridRowHeader)VisualTreeHelper.GetChild(parts, HeaderIndex);
        await Assert.That(DependencyPropertyHelper.GetValueSource(row, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(row.Background).IsSameReferenceAs(SystemColors.WindowBrush);
        await Assert.That(row.SnapsToDevicePixels).IsTrue();
        await Assert.That(row.ValidationErrorTemplate).IsNotNull();
        await Assert.That(border.Background).IsSameReferenceAs(row.Background);
        await Assert.That(border.SnapsToDevicePixels).IsTrue();
        await Assert.That(parts.ColumnDefinitions.Count).IsEqualTo(ColumnCount);
        await Assert.That(parts.RowDefinitions.Count).IsEqualTo(ColumnCount);
        await Assert.That(Grid.GetColumn(cells)).IsEqualTo(1);
        await Assert.That(cells.ItemsPanel).IsSameReferenceAs(row.ItemsPanel);
        await Assert.That(cells.Items.Count).IsEqualTo(ColumnCount);
        await Assert.That(Grid.GetColumn(details)).IsEqualTo(1);
        await Assert.That(Grid.GetRow(details)).IsEqualTo(1);
        await Assert.That(Grid.GetRowSpan(header)).IsEqualTo(ColumnCount);
        await Assert.That(SelectiveScrollingGrid.GetSelectiveScrollingOrientation(header)).IsEqualTo(SelectiveScrollingOrientation.Vertical);
        await Assert.That(SelectiveScrollingGrid.GetSelectiveScrollingOrientation(details)).IsEqualTo(SelectiveScrollingOrientation.Horizontal);
    }

    /// <summary>The details of a row show the details template of the grid while the row is selected, and are collapsed otherwise.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DetailsShowWhileTheRowIsSelected()
    {
        var grid = CreateGrid();
        var template = new DataTemplate { VisualTree = new(typeof(Border)) };
        grid.RowDetailsTemplate = template;
        var row = RowOf(grid, 0);
        var details = Find<DataGridDetailsPresenter>(row)!;
        var before = details.Visibility;
        _ = grid.SelectedItems.Add(row.Item);
        var selected = (details.Visibility, details.ContentTemplate);
        grid.SelectedItems.Clear();
        var cleared = details.Visibility;
        await Assert.That(before).IsEqualTo(Visibility.Collapsed);
        await Assert.That(selected.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(selected.ContentTemplate).IsSameReferenceAs(template);
        await Assert.That(cleared).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>A cell is a border around its content, transparent with a transparent border of one, and takes the system colors while it is selected.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CellHasTheStyleAndTheStatesOfTheTheme()
    {
        var grid = CreateGrid();
        var cell = CellOf(grid, 0, 0);
        var border = Aero2ButtonThemeTests.Part<Border>(cell, CellBorder);
        var normal = (cell.Background, cell.BorderBrush, cell.BorderThickness);
        _ = grid.SelectedItems.Add(RowOf(grid, 0).Item);
        cell.IsSelected = true;
        var selected = (cell.Background, cell.Foreground, cell.BorderBrush);
        await Assert.That(normal).IsEqualTo((Brushes.Transparent, Brushes.Transparent, UnitThickness));
        await Assert.That(border.Background).IsSameReferenceAs(cell.Background);
        await Assert.That(border.BorderBrush).IsSameReferenceAs(cell.BorderBrush);
        await Assert.That(border.BorderThickness).IsEqualTo(cell.BorderThickness);
        await Assert.That(border.Child).IsTypeOf<ContentPresenter>();
        await Assert.That(selected.Background).IsSameReferenceAs(SystemColors.InactiveSelectionHighlightBrush);
        await Assert.That(selected.BorderBrush).IsSameReferenceAs(SystemColors.InactiveSelectionHighlightBrush);
        await Assert.That(selected.Foreground).IsSameReferenceAs(SystemColors.InactiveSelectionHighlightTextBrush);
    }

    /// <summary>A disabled cell takes the gray text color of the system.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisabledCellHasGrayText()
    {
        var cell = CellOf(CreateGrid(), 0, 0);
        cell.IsEnabled = false;
        await Assert.That(cell.Foreground).IsSameReferenceAs(SystemColors.GrayTextBrush);
    }

    /// <summary>The cells draw the vertical and horizontal grid lines of the data grid along their right and bottom edges, in its brushes.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CellsDrawTheGridLines()
    {
        var grid = CreateGrid();
        grid.VerticalGridLinesBrush = Brushes.Red;
        grid.HorizontalGridLinesBrush = Brushes.Blue;
        ItemsLayout.Run(grid.Parent as UIElement ?? grid);
        var cell = CellOf(grid, 0, 0);
        using var all = new DrawingRecorder();
        cell.RenderDrawing(all);
        grid.GridLinesVisibility = DataGridGridLinesVisibility.Horizontal;
        using var horizontal = new DrawingRecorder();
        cell.RenderDrawing(horizontal);
        grid.GridLinesVisibility = DataGridGridLinesVisibility.None;
        using var none = new DrawingRecorder();
        cell.RenderDrawing(none);
        var vertical = (RectangleDrawCommand)all.Commands[0];
        var bottom = (RectangleDrawCommand)all.Commands[1];
        await Assert.That(all.Commands.Count).IsEqualTo(ColumnCount);
        await Assert.That(vertical.Brush).IsSameReferenceAs(Brushes.Red);
        await Assert.That(vertical.Rect).IsEqualTo(VerticalLine(cell));
        await Assert.That(bottom.Brush).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(bottom.Rect).IsEqualTo(HorizontalLine(cell));
        await Assert.That(horizontal.Commands.Count).IsEqualTo(1);
        await Assert.That(none.Commands.Count).IsEqualTo(0);
    }

    /// <summary>A row header has the header border with the selected state of its row, its content and the two grippers, which resize the rows when the data grid allows it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RowHeaderHasTheBorderAndTheGrippers()
    {
        var grid = CreateGrid();
        grid.CanUserResizeRows = true;
        var header = RowHeaderOf(grid, 1);
        _ = header.ApplyTemplate();
        var top = Aero2ButtonThemeTests.Part<Thumb>(header, TopGripper);
        var bottom = Aero2ButtonThemeTests.Part<Thumb>(header, BottomGripper);
        var border = (Border)VisualTreeHelper.GetChild(VisualTreeHelper.GetChild(header, 0), 0);
        var panel = (StackPanel)border.Child;
        await Assert.That(border.GetType().Name).IsEqualTo(HeaderBorderType);
        await Assert.That(panel.Orientation).IsEqualTo(Orientation.Horizontal);
        await Assert.That(panel.Children[0]).IsTypeOf<ContentPresenter>();
        await Assert.That(panel.Children[1]).IsTypeOf<Control>();
        await Assert.That(top.VerticalAlignment).IsEqualTo(VerticalAlignment.Top);
        await Assert.That(top.Height).IsEqualTo(GripperSize);
        await Assert.That(top.Cursor).IsEqualTo(Cursors.SizeNS);
        await Assert.That(bottom.VerticalAlignment).IsEqualTo(VerticalAlignment.Bottom);
        await Assert.That(top.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(bottom.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(Aero2ButtonThemeTests.Part<Thumb>(RowHeaderOf(grid, 0), TopGripper).Visibility).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>The bottom gripper of a row header makes its row taller, and the top gripper the row before it, but not below the minimum height.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RowGrippersResizeTheRows()
    {
        var grid = CreateGrid();
        grid.CanUserResizeRows = true;
        var row = RowOf(grid, 0);
        var second = RowHeaderOf(grid, 1);
        var bottom = Aero2ButtonThemeTests.Part<Thumb>(RowHeaderOf(grid, 0), BottomGripper);
        var top = Aero2ButtonThemeTests.Part<Thumb>(second, TopGripper);
        var height = row.ActualHeight;
        bottom.RaiseEvent(new DragDeltaEventArgs(0, Drag) { RoutedEvent = Thumb.DragDeltaEvent });
        var taller = row.Height;
        top.RaiseEvent(new DragDeltaEventArgs(0, -TallDrag) { RoutedEvent = Thumb.DragDeltaEvent });
        var shorter = row.Height;
        row.MinHeight = RowHeight;
        top.RaiseEvent(new DragDeltaEventArgs(0, -TallDrag) { RoutedEvent = Thumb.DragDeltaEvent });
        await Assert.That(taller).IsEqualTo(height + Drag);
        await Assert.That(shorter).IsEqualTo(Math.Max(0, height - TallDrag));
        await Assert.That(row.Height).IsEqualTo(RowHeight);
    }

    /// <summary>The row header shows the error template of its row through the control that follows its content.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RowHeaderShowsTheErrorTemplateOfItsRow()
    {
        var grid = CreateGrid();
        var header = RowHeaderOf(grid, 0);
        var mark = (Control)((StackPanel)((Border)VisualTreeHelper.GetChild(VisualTreeHelper.GetChild(header, 0), 0)).Child).Children[1];
        _ = mark.ApplyTemplate();
        await Assert.That(mark.Template).IsSameReferenceAs(RowOf(grid, 0).ValidationErrorTemplate);
        await Assert.That(mark.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(mark.SnapsToDevicePixels).IsFalse();
        await Assert.That(VisualTreeHelper.GetChild(mark, 0)).IsTypeOf<TextBlock>();
    }

    /// <summary>The floating header and the drop separator that a drag of a column header shows have the styles of the theme.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FloatingHeaderAndDropSeparatorHaveTheirStyles()
    {
        var grid = CreateGrid();
        var floating = (Style)grid.FindResource(DataGridColumnHeader.ColumnFloatingHeaderStyleKey);
        var separator = (Style)grid.FindResource(DataGridColumnHeader.ColumnHeaderDropSeparatorStyleKey);
        var floatingControl = Aero2ButtonThemeTests.Host(new Control { Style = floating });
        var separatorControl = Aero2ButtonThemeTests.Host(new Separator { Style = separator });
        await Assert.That(floating.TargetType).IsEqualTo(typeof(Control));
        await Assert.That(floatingControl.Opacity).IsEqualTo(FloatingOpacity);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(floatingControl.BorderBrush)).IsEqualTo("#FF688CAF");
        await Assert.That(floatingControl.BorderThickness).IsEqualTo(UnitThickness);
        await Assert.That(Aero2ButtonThemeTests.Part<Canvas>(floatingControl, "PART_VisualBrushCanvas")).IsNotNull();
        await Assert.That(separator.TargetType).IsEqualTo(typeof(Separator));
        await Assert.That(Aero2ButtonThemeTests.ColorOf(separatorControl.Background)).IsEqualTo("#FF000080");
        await Assert.That(VisualTreeHelper.GetChild(separatorControl, 0)).IsTypeOf<Border>();
    }

    /// <summary>The dictionary holds the border brush of a focused cell and the style of a combo box column that shows no drop down.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DictionaryHoldsTheFocusBrushAndTheComboBoxStyle()
    {
        var grid = CreateGrid();
        var brush = (Brush)grid.FindResource(DataGrid.FocusBorderBrushKey);
        var style = (Style)grid.FindResource(DataGridComboBoxColumn.TextBlockComboBoxStyleKey);
        var combo = Aero2ButtonThemeTests.Host(new ComboBox { Style = style, ItemsSource = new[] { "a", "b" }, SelectedIndex = 1 });
        var presenter = Find<ContentPresenter>(combo)!;
        await Assert.That(Aero2ButtonThemeTests.ColorOf(brush)).IsEqualTo("#FF000000");
        await Assert.That(style.TargetType).IsEqualTo(typeof(ComboBox));
        await Assert.That(presenter.Content).IsEqualTo("b");
        await Assert.That(presenter.IsHitTestVisible).IsFalse();
        await Assert.That(presenter.Margin).IsEqualTo(UnitThickness);
    }

    /// <summary>The star column takes the width that the fixed columns leave.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StarColumnFillsTheWidthThatTheOthersLeave()
    {
        var grid = CreateGrid();
        var before = grid.Columns[1].ActualWidth;
        await Assert.That(before).IsEqualTo(StarWidth);
    }

    /// <summary>The data grid draws nothing itself, and its rows draw only their template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GridAndRowsDrawOnlyTheirParts()
    {
        var grid = CreateGrid();
        using var own = new DrawingRecorder();
        grid.RenderDrawing(own);
        using var rowOwn = new DrawingRecorder();
        RowOf(grid, 0).RenderDrawing(rowOwn);
        var border = Aero2ButtonThemeTests.Record(Aero2ButtonThemeTests.Part<Border>(RowOf(grid, 0), "DGR_Border"));
        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That(rowOwn.Commands.Count).IsEqualTo(0);
        await Assert.That(border.Background).IsEqualTo(Aero2ButtonThemeTests.ColorOf(SystemColors.WindowBrush));
    }

    /// <summary>Creates a hosted grid of a fixed column and a star column with two rows, laid out, so that it has its template and its parts.</summary>
    /// <returns>The grid.</returns>
    private static DataGrid CreateGrid()
    {
        var grid = new DataGrid { AutoGenerateColumns = false, RowHeight = RowHeight, Width = GridWidth };
        grid.Columns.Add(CreateColumn("Name", new(FirstWidth)));
        grid.Columns.Add(CreateColumn("Other", new(1, DataGridLengthUnitType.Star)));
        grid.ItemsSource = new[] { new Person("Ada"), new Person("Bob") };
        var host = new StackPanel();
        _ = host.Children.Add(grid);
        ItemsLayout.Run(host);
        return grid;
    }

    /// <summary>Gets the presenter of the column headers of a grid, from the template of its scroll viewer.</summary>
    /// <param name="grid">The grid.</param>
    /// <returns>The presenter.</returns>
    private static DataGridColumnHeadersPresenter HeadersOf(DataGrid grid) =>
        Aero2ButtonThemeTests.Part<DataGridColumnHeadersPresenter>(Aero2ButtonThemeTests.Part<ScrollViewer>(grid, ViewerName), HeadersName);

    /// <summary>Finds the first element of a type in the visual tree below an element.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="root">The root of the search.</param>
    /// <returns>The element, or null.</returns>
    private static T? Find<T>(DependencyObject root)
        where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            var found = child as T ?? Find<T>(child);
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Gets the rectangle of the vertical grid line of a cell.</summary>
    /// <param name="cell">The cell.</param>
    /// <returns>The rectangle.</returns>
    private static Rect VerticalLine(DataGridCell cell) => new(cell.RenderSize.Width - 1, 0, 1, cell.RenderSize.Height);

    /// <summary>Gets the rectangle of the horizontal grid line of a cell.</summary>
    /// <param name="cell">The cell.</param>
    /// <returns>The rectangle.</returns>
    private static Rect HorizontalLine(DataGridCell cell) => new(0, cell.RenderSize.Height - 1, cell.RenderSize.Width, 1);

    /// <summary>Creates a text column that shows the name of the person.</summary>
    /// <param name="header">The header of the column.</param>
    /// <param name="width">The width of the column.</param>
    /// <returns>The column.</returns>
    private static DataGridTextColumn CreateColumn(string header, DataGridLength width) => new() { Header = header, Binding = new Binding("Name"), Width = width };

    /// <summary>Gets a realized row.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="index">The index of the row.</param>
    /// <returns>The row.</returns>
    private static DataGridRow RowOf(DataGrid grid, int index) => (DataGridRow)grid.ItemContainerGenerator.ContainerFromIndex(index)!;

    /// <summary>Gets a realized cell.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="row">The index of the row.</param>
    /// <param name="column">The index of the column.</param>
    /// <returns>The cell.</returns>
    private static DataGridCell CellOf(DataGrid grid, int row, int column) =>
        (DataGridCell)Find<DataGridCellsPresenter>(RowOf(grid, row))!.ItemContainerGenerator.ContainerFromIndex(column)!;

    /// <summary>Gets the row header of a realized row, with its template applied.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="index">The index of the row.</param>
    /// <returns>The row header.</returns>
    private static DataGridRowHeader RowHeaderOf(DataGrid grid, int index)
    {
        var header = Find<DataGridRowHeader>(RowOf(grid, index))!;
        _ = header.ApplyTemplate();
        return header;
    }

    /// <summary>Gets the realized header of a column, with its template applied.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="index">The index of the column.</param>
    /// <returns>The header.</returns>
    private static DataGridColumnHeader ColumnHeaderOf(DataGrid grid, int index)
    {
        var header = (DataGridColumnHeader)HeadersOf(grid).ItemContainerGenerator.ContainerFromIndex(index)!;
        _ = header.ApplyTemplate();
        return header;
    }

    /// <summary>The item of a row.</summary>
    /// <param name="Name">The name.</param>
    private sealed record Person(string Name);
}
#endif
