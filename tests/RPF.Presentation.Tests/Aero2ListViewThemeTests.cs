// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the theme styles of a <see cref="ListView"/> that shows a <see cref="GridView"/>, of its scroll viewer, of
/// <see cref="GridViewColumnHeader"/> and of <see cref="ListViewItem"/> from the Aero2 theme dictionary, and the parts of the templates that the
/// controls use: the template trees, the values, the triggers, the gripper that resizes a column and the drawing.
/// </summary>
[NotInParallel]
public sealed class Aero2ListViewThemeTests
{
    /// <summary>The width of the columns of the probes.</summary>
    private const double ColumnWidth = 80;

    /// <summary>The size of the probes.</summary>
    private const double Extent = 300;

    /// <summary>The change of the width that a drag of the gripper makes.</summary>
    private const double Drag = 20;

    /// <summary>The number of columns of the probes.</summary>
    private const int ColumnCount = 2;

    /// <summary>The number of headers that come with the headers of the columns: the padding header and the floating header.</summary>
    private const int FloatingAndPadding = 2;

    /// <summary>The number of items of the probes.</summary>
    private const int ItemCount = 3;

    /// <summary>The name of the thumb that resizes the column.</summary>
    private const string GripperName = "PART_HeaderGripper";

    /// <summary>The name of the border of the template of a column header.</summary>
    private const string HeaderBorderName = "HeaderBorder";

    /// <summary>The color of the border of an item under the mouse.</summary>
    private const string HoverBorder = "#FFCCF0FF";

    /// <summary>The color of the border of a selected item.</summary>
    private const string SelectedBorder = "#FF98DDFB";

    /// <summary>The color of the border of a selected item while the selection is inactive.</summary>
    private const string InactiveBorder = "#FFCFCFCF";

    /// <summary>The number of rows that the content of a column header spans.</summary>
    private const int HeaderRows = 2;

    /// <summary>The minimum height of a column header.</summary>
    private const double HeaderMinHeight = 20;

    /// <summary>The text measurer restored after each test.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs a deterministic text measurer.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the preceding text measurer.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A list view with a grid view gets the grid view style: a chrome around a scroll viewer with the style of the grid view around the items.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ListViewTemplateIsAChromeAroundTheGridViewScrollViewer()
    {
        var listView = CreateListView();
        var chrome = Aero2ButtonThemeTests.Part<Decorator>(listView, "Bd");
        var viewer = (ScrollViewer)chrome.Child;
        await Assert.That(DependencyPropertyHelper.GetValueSource(listView, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(chrome.SnapsToDevicePixels).IsTrue();
        await Assert.That(viewer.Style).IsSameReferenceAs(listView.FindResource(GridView.GridViewScrollViewerStyleKey));
        await Assert.That(viewer.Content).IsTypeOf<ItemsPresenter>();
        await Assert.That(Aero2ButtonThemeTests.ColorOf(listView.BorderBrush)).IsEqualTo("#FF828790");
        await Assert.That(Aero2ButtonThemeTests.ColorOf(listView.Foreground)).IsEqualTo("#FF042271");
        await Assert.That(listView.BorderThickness).IsEqualTo(new(1));
        await Assert.That(listView.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Center);
        await Assert.That(ScrollViewer.GetCanContentScroll(listView)).IsTrue();
        await Assert.That(listView.SelectionMode).IsEqualTo(SelectionMode.Extended);
    }

    /// <summary>Removing the view returns the list view to the style of a list box, and a view brings the grid view style back.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ViewSwitchesTheStyleOfTheListView()
    {
        var listView = CreateListView();
        var view = (GridView)listView.View!;
        listView.View = null;
        _ = listView.ApplyTemplate();
        await Assert.That(listView.Template!.TargetType).IsEqualTo(typeof(ListBox));
        await Assert.That(listView.Template.FindName("Bd", listView)).IsTypeOf<Border>();
        listView.View = new GridView();
        _ = listView.ApplyTemplate();
        await Assert.That(listView.Template!.TargetType).IsEqualTo(typeof(ListView));
        await Assert.That(listView.Template.FindName("Bd", listView)!.GetType().Name).IsEqualTo("ListBoxChrome");
        await Assert.That(view.Columns.Count).IsEqualTo(ColumnCount);
    }

    /// <summary>The header row presenter of the scroll viewer takes the columns and the header properties of the grid view of the list view.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HeaderRowPresenterFollowsTheGridView()
    {
        var listView = CreateListView();
        var view = (GridView)listView.View!;
        var presenter = FindFirst<GridViewHeaderRowPresenter>(listView)!;
        await Assert.That(presenter.Columns).IsSameReferenceAs(view.Columns);
        await Assert.That(presenter.AllowsColumnReorder).IsTrue();
        await Assert.That(presenter.Margin).IsEqualTo(T("2,0,2,0"));
        view.AllowsColumnReorder = false;
        view.ColumnHeaderToolTip = "tip";
        view.ColumnHeaderStringFormat = "{0}!";
        await Assert.That(presenter.AllowsColumnReorder).IsFalse();
        await Assert.That(presenter.ColumnHeaderToolTip).IsEqualTo("tip");
        await Assert.That(presenter.ColumnHeaderStringFormat).IsEqualTo("{0}!");
        var headers = new List<GridViewColumnHeader>();
        CollectAll(presenter, headers);
        await Assert.That(headers.Count).IsEqualTo(ColumnCount + FloatingAndPadding);
        await Assert.That(headers[0].ToolTip).IsEqualTo("tip");
    }

    /// <summary>The scroll viewer of the grid view has the scroll bars, the corner and a scroll viewer without scroll bars for the headers.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ScrollViewerHasTheHeaderViewerAndTheScrollBars()
    {
        var listView = CreateListView();
        var viewer = (ScrollViewer)Aero2ButtonThemeTests.Part<Decorator>(listView, "Bd").Child;
        var headerViewer = FindFirst<ScrollViewer>(viewer)!;
        await Assert.That(viewer.Focusable).IsFalse();
        await Assert.That(headerViewer.HorizontalScrollBarVisibility).IsEqualTo(ScrollBarVisibility.Hidden);
        await Assert.That(headerViewer.VerticalScrollBarVisibility).IsEqualTo(ScrollBarVisibility.Hidden);
        await Assert.That(headerViewer.Content).IsTypeOf<GridViewHeaderRowPresenter>();
        await Assert.That(Aero2ButtonThemeTests.Part<ScrollContentPresenter>(viewer, "PART_ScrollContentPresenter")).IsNotNull();
        await Assert.That(Aero2ButtonThemeTests.Part<ScrollBar>(viewer, "PART_HorizontalScrollBar").Orientation).IsEqualTo(Orientation.Horizontal);
        await Assert.That(Aero2ButtonThemeTests.Part<ScrollBar>(viewer, "PART_VerticalScrollBar").Orientation).IsEqualTo(Orientation.Vertical);
    }

    /// <summary>A normal column header has the border, the content, the borders of the states and the gripper of its template; the padding header has only a border.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HeaderTemplatesFollowTheRoles()
    {
        var listView = CreateListView();
        var presenter = FindFirst<GridViewHeaderRowPresenter>(listView)!;
        var headers = new List<GridViewColumnHeader>();
        CollectAll(presenter, headers);
        var normal = FirstNormalHeader(presenter);
        var padding = headers.Find(static header => header.Role == GridViewColumnHeaderRole.Padding)!;
        await Assert.That(headers.Count).IsEqualTo(ColumnCount + FloatingAndPadding);
        await Assert.That(normal.Role).IsEqualTo(GridViewColumnHeaderRole.Normal);
        await Assert.That(padding.Role).IsEqualTo(GridViewColumnHeaderRole.Padding);
        await Assert.That(Aero2ButtonThemeTests.Part<Thumb>(normal, GripperName)).IsNotNull();
        await Assert.That(normal.Template!.FindName("HeaderContent", normal)).IsTypeOf<ContentPresenter>();
        await Assert.That(Aero2ButtonThemeTests.Part<Border>(normal, HeaderBorderName).BorderThickness).IsEqualTo(T("0,1,0,1"));
        await Assert.That(padding.Template!.FindName(GripperName, padding)).IsNull();
        await Assert.That(Aero2ButtonThemeTests.Part<Border>(padding, HeaderBorderName).Child).IsNull();
        await Assert.That(normal.MinHeight).IsEqualTo(HeaderMinHeight);
        await Assert.That(padding.MinHeight).IsEqualTo(HeaderMinHeight);
        await Assert.That(normal.Padding).IsEqualTo(T("2,0,2,0"));
    }

    /// <summary>The gripper of a column header resizes its column, and a canceled drag restores the width.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GripperResizesTheColumn()
    {
        var listView = CreateListView();
        var presenter = FindFirst<GridViewHeaderRowPresenter>(listView)!;
        var header = FirstNormalHeader(presenter);
        var gripper = Aero2ButtonThemeTests.Part<Thumb>(header, GripperName);
        var column = header.Column!;
        gripper.RaiseEvent(new DragStartedEventArgs(0, 0) { RoutedEvent = Thumb.DragStartedEvent });
        gripper.RaiseEvent(new DragDeltaEventArgs(Drag, 0) { RoutedEvent = Thumb.DragDeltaEvent });
        var resized = column.Width;
        gripper.RaiseEvent(new DragCompletedEventArgs(Drag, 0, true) { RoutedEvent = Thumb.DragCompletedEvent });
        var canceled = column.Width;
        await Assert.That(resized).IsEqualTo(ColumnWidth + Drag);
        await Assert.That(canceled).IsEqualTo(ColumnWidth);
    }

    /// <summary>A column header lights up under the mouse and when pressed, with the brushes and borders of its template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HeaderStatesSetTheBrushes()
    {
        var listView = CreateListView();
        var header = FirstNormalHeader(FindFirst<GridViewHeaderRowPresenter>(listView)!);
        var border = Aero2ButtonThemeTests.Part<Border>(header, HeaderBorderName);
        var highlight = Aero2ButtonThemeTests.Part<System.Windows.Shapes.Rectangle>(header, "UpperHighlight");
        var normal = (border.Background, highlight.Visibility);
        header.DispatchPointerMoved(new(1, 1));
        var hover = (border.Background, highlight.Visibility);
        header.IsEnabled = false;
        await Assert.That(highlight.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(normal.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(hover.Background).IsNotSameReferenceAs(normal.Background);
        await Assert.That(header.Foreground).IsSameReferenceAs(SystemColors.GrayTextBrush);
    }

    /// <summary>An item has a border with a row presenter that takes the content and the columns of the item, and its cells show the item.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ItemTemplateHasARowPresenterWithTheCells()
    {
        var listView = CreateListView();
        var item = (ListViewItem)listView.ItemContainerGenerator.ContainerFromIndex(0)!;
        var row = FindFirst<GridViewRowPresenter>(item)!;
        await Assert.That(DependencyPropertyHelper.GetValueSource(item, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(row.Content).IsSameReferenceAs(item.Content);
        await Assert.That(row.Columns).IsSameReferenceAs(((GridView)listView.View!).Columns);
        await Assert.That(Grid.GetRowSpan(row)).IsEqualTo(HeaderRows);
        await Assert.That(item.Padding).IsEqualTo(T("5,2,5,2"));
        await Assert.That(item.Margin).IsEqualTo(T("0,0,0,1"));
        await Assert.That(item.BorderThickness).IsEqualTo(new(1));
        await Assert.That(Aero2ButtonThemeTests.Part<Border>(item, "InnerBorder").CornerRadius).IsEqualTo(new(1));
        await Assert.That(row.VerticalAlignment).IsEqualTo(VerticalAlignment.Center);
        await Assert.That(VisualTreeHelper.GetChildrenCount(row)).IsEqualTo(ColumnCount);
    }

    /// <summary>An item takes the brushes of the mouse, of the active and of the inactive selection from the triggers of its template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ItemStatesSetTheBrushes()
    {
        var listView = CreateListView();
        var item = (ListViewItem)listView.ItemContainerGenerator.ContainerFromIndex(0)!;
        var highlight = Aero2ButtonThemeTests.Part<System.Windows.Shapes.Rectangle>(item, "UpperHighlight");
        var normal = Aero2ButtonThemeTests.ColorOf(item.BorderBrush);
        item.DispatchPointerMoved(new(1, 1));
        var hover = (Aero2ButtonThemeTests.ColorOf(item.BorderBrush), highlight.Visibility);
        item.IsSelected = true;
        var selectedUnderMouse = Aero2ButtonThemeTests.ColorOf(item.BorderBrush);
        item.DispatchPointerExited(new(-1, -1));
        new StackPanel().DispatchPointerMoved(new(1, 1));
        var inactive = Aero2ButtonThemeTests.ColorOf(item.BorderBrush);
        await Assert.That(normal).IsEqualTo("#00FFFFFF");
        await Assert.That(hover).IsEqualTo((HoverBorder, Visibility.Visible));
        await Assert.That(selectedUnderMouse).IsEqualTo(SelectedBorder);
        await Assert.That(Selector.GetIsSelectionActive(item)).IsFalse();
        await Assert.That(inactive).IsEqualTo(InactiveBorder);
    }

    /// <summary>A list view draws the chrome of its template and the items draw the borders of theirs, not their own.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ListViewAndItemsDrawTheirTemplates()
    {
        var listView = CreateListView();
        var item = (ListViewItem)listView.ItemContainerGenerator.ContainerFromIndex(0)!;
        using var own = new DrawingRecorder();
        listView.RenderDrawing(own);
        using var itemOwn = new DrawingRecorder();
        item.RenderDrawing(itemOwn);
        item.IsSelected = true;
        var border = (Border)VisualTreeHelper.GetChild(item, 0);
        var selected = Aero2ButtonThemeTests.Record(border);
        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That(itemOwn.Commands.Count).IsEqualTo(0);
        await Assert.That(selected.Pen).IsEqualTo(InactiveBorder);
    }

    /// <summary>Finds the header of the first column in the children of a header row presenter, which come after the padding header.</summary>
    /// <param name="presenter">The presenter.</param>
    /// <returns>The header whose role is normal and whose column is the first of the grid view.</returns>
    private static GridViewColumnHeader FirstNormalHeader(GridViewHeaderRowPresenter presenter)
    {
        var headers = new List<GridViewColumnHeader>();
        CollectAll(presenter, headers);
        return headers.Find(static header => header is { Role: GridViewColumnHeaderRole.Normal, Column: { } column } && column.Header is "Name")!;
    }

    /// <summary>Converts a thickness from its XAML notation.</summary>
    /// <param name="value">The thickness, such as 2,0,2,0.</param>
    /// <returns>The thickness.</returns>
    private static Thickness T(string value) => (Thickness)new ThicknessConverter().ConvertFromInvariantString(value)!;

    /// <summary>Creates a list view with a grid view of two columns and three items, laid out.</summary>
    /// <returns>The list view.</returns>
    private static ListView CreateListView()
    {
        var view = new GridView();
        view.Columns.Add(new GridViewColumn { Header = "Name", Width = ColumnWidth, DisplayMemberBinding = new Binding("Length") });
        view.Columns.Add(new GridViewColumn { Header = "Other", Width = ColumnWidth, DisplayMemberBinding = new Binding("Length") });
        var listView = new ListView { View = view, Width = Extent, Height = Extent };
        for (var index = 0; index < ItemCount; index++)
        {
            _ = listView.Items.Add("item");
        }

        var host = new StackPanel();
        _ = host.Children.Add(listView);
        _ = listView.ApplyTemplate();
        listView.Measure(new(Extent, Extent));
        listView.Arrange(new(0, 0, Extent, Extent));
        listView.UpdateLayout();
        return listView;
    }

    /// <summary>Finds the first element of a type below an element, in the visual tree.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="root">The element to search below.</param>
    /// <returns>The element, or null.</returns>
    private static T? FindFirst<T>(DependencyObject root)
        where T : class
    {
        var skipped = true;
        return Find<T>(root, ref skipped);
    }

    /// <summary>Searches the visual tree depth first.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="root">The element to search below.</param>
    /// <param name="skipped">Whether the elements to skip were skipped.</param>
    /// <returns>The element, or null.</returns>
    private static T? Find<T>(DependencyObject root, ref bool skipped)
        where T : class
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is T found)
            {
                if (skipped)
                {
                    return found;
                }

                skipped = true;
            }

            if (Find<T>(child, ref skipped) is { } deeper)
            {
                return deeper;
            }
        }

        return null;
    }

    /// <summary>Collects the column headers that are children of a header row presenter.</summary>
    /// <param name="presenter">The presenter.</param>
    /// <param name="headers">The list that receives the headers.</param>
    private static void CollectAll(GridViewHeaderRowPresenter presenter, List<GridViewColumnHeader> headers)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(presenter); index++)
        {
            if (VisualTreeHelper.GetChild(presenter, index) is GridViewColumnHeader header)
            {
                headers.Add(header);
            }
        }
    }
}
#endif
