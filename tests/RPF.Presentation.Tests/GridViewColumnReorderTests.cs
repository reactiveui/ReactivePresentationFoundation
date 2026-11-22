// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that dragging a column header reorders the columns, with the floating header and the indicator, and that the rows follow.</summary>
[NotInParallel]
public sealed class GridViewColumnReorderTests
{
    /// <summary>A distance that is more than the threshold of a drag and less than a column.</summary>
    private const double Threshold = 8;

    /// <summary>A distance to the right of the middle of a column.</summary>
    private const double PastMiddle = 30;

    /// <summary>The middle of a length.</summary>
    private const double Half = 0.5;

    /// <summary>The number of columns of the probes.</summary>
    private const int ColumnCount = 2;

    /// <summary>The number of the indicator and the floating header, which come with the column headers and the padding header.</summary>
    private const int HiddenHeaders = 2;

    /// <summary>The text measurer restored after each test.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs a deterministic text measurer.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the preceding text measurer and the mouse.</summary>
    [After(Test)]
    public void AfterTest()
    {
        TextServices.Measurer = _previousMeasurer;
        _ = Mouse.Capture(null);
    }

    /// <summary>Dragging the first header past the middle of the second moves the column behind it, and the cells of the rows follow.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DraggingAHeaderMovesTheColumnAndTheCells()
    {
        var listView = GridViewTestHost.Create();
        var view = (GridView)listView.View!;
        var presenter = GridViewTestHost.Presenter(listView);
        var first = GridViewTestHost.Headers(listView)[0];
        var target = GridViewTestHost.CenterIn(GridViewTestHost.Headers(listView)[1], presenter);

        Drag(presenter, first, GridViewTestHost.CenterIn(first, presenter), new(target.X + PastMiddle, target.Y));
        GridViewTestHost.Layout(listView);

        await Assert.That(view.Columns[0].Header).IsEqualTo("B");
        await Assert.That(view.Columns[1].Header).IsEqualTo("A");
        var leftX = GridViewTestHost.HeaderOf(listView, view.Columns[0]).TranslatePoint(default, presenter).X;
        await Assert.That(leftX).IsLessThan(GridViewTestHost.HeaderOf(listView, view.Columns[1]).TranslatePoint(default, presenter).X);
        await Assert.That(GridViewTestHost.FirstRowTexts(listView)[0]).IsEqualTo("item0");
        await Assert.That(GridViewTestHost.FirstRowTexts(listView)[1]).IsEqualTo("5");
    }

    /// <summary>Dragging the second header to the left of the first moves the column in front of it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DraggingASecondHeaderToTheLeftMovesItInFront()
    {
        var listView = GridViewTestHost.Create();
        var view = (GridView)listView.View!;
        var presenter = GridViewTestHost.Presenter(listView);
        var second = GridViewTestHost.Headers(listView)[1];
        var start = GridViewTestHost.CenterIn(second, presenter);

        Drag(presenter, second, start, new(Threshold, start.Y));

        await Assert.That(view.Columns[0].Header).IsEqualTo("B");
        await Assert.That(view.Columns[1].Header).IsEqualTo("A");
    }

    /// <summary>While a header is dragged the floating header shows it and the indicator marks the drop position; both are hidden again afterwards.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FloatingHeaderAndIndicatorShowWhileDragging()
    {
        var listView = GridViewTestHost.Create();
        var presenter = GridViewTestHost.Presenter(listView);
        var first = GridViewTestHost.Headers(listView)[0];
        var start = GridViewTestHost.CenterIn(first, presenter);

        Press(presenter, first, start);
        MoveTo(presenter, first, new(start.X + Threshold, start.Y));
        MoveTo(presenter, first, new(start.X + Threshold + 1, start.Y));
        GridViewTestHost.Layout(listView);
        var floating = GridViewTestHost.RoleHeader(listView, GridViewColumnHeaderRole.Floating);
        var indicator = GridViewTestHost.First<Separator>(presenter)!;
        var shown = (FloatingVisibility: floating.Visibility, IndicatorVisibility: indicator.Visibility, floating.Width);
        Release(presenter, first, new(start.X + Threshold, start.Y));
        GridViewTestHost.Layout(listView);

        await Assert.That(shown.FloatingVisibility).IsEqualTo(Visibility.Visible);
        await Assert.That(shown.IndicatorVisibility).IsEqualTo(Visibility.Visible);
        await Assert.That(shown.Width).IsEqualTo(first.ActualWidth);
        await Assert.That(GridViewTestHost.RoleHeader(listView, GridViewColumnHeaderRole.Floating).Visibility).IsEqualTo(Visibility.Hidden);
        await Assert.That(indicator.Visibility).IsEqualTo(Visibility.Hidden);
    }

    /// <summary>The floating header follows the pointer horizontally.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FloatingHeaderFollowsThePointer()
    {
        var listView = GridViewTestHost.Create();
        var presenter = GridViewTestHost.Presenter(listView);
        var first = GridViewTestHost.Headers(listView)[0];
        var start = GridViewTestHost.CenterIn(first, presenter);

        Press(presenter, first, start);
        MoveTo(presenter, first, new(start.X + Threshold, start.Y));
        MoveTo(presenter, first, new(start.X + PastMiddle, start.Y));
        GridViewTestHost.Layout(listView);
        var floating = GridViewTestHost.RoleHeader(listView, GridViewColumnHeaderRole.Floating);
        var left = floating.TranslatePoint(default, presenter).X;
        Release(presenter, first, new(start.X + PastMiddle, start.Y));

        await Assert.That(left).IsEqualTo(start.X + PastMiddle - (first.ActualWidth * Half));
    }

    /// <summary>A drag does not raise the click event of the header, and a click without a drag does.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DragSuppressesClickAndClickRaisesIt()
    {
        var listView = GridViewTestHost.Create();
        var presenter = GridViewTestHost.Presenter(listView);
        var first = GridViewTestHost.Headers(listView)[0];
        var clicks = 0;
        first.Click += (_, _) => clicks++;
        var start = GridViewTestHost.CenterIn(first, presenter);

        Drag(presenter, first, start, new(start.X + PastMiddle + first.ActualWidth, start.Y));
        var afterDrag = clicks;
        GridViewTestHost.Layout(listView);
        var moved = GridViewTestHost.CenterIn(first, presenter);
        Press(presenter, first, moved);
        Release(presenter, first, moved);

        await Assert.That(afterDrag).IsEqualTo(0);
        await Assert.That(clicks).IsEqualTo(1);
    }

    /// <summary>Escape cancels a header drag: nothing moves, and the floating header and the indicator are hidden.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EscapeCancelsAHeaderDrag()
    {
        var listView = GridViewTestHost.Create();
        var view = (GridView)listView.View!;
        var presenter = GridViewTestHost.Presenter(listView);
        var first = GridViewTestHost.Headers(listView)[0];
        var start = GridViewTestHost.CenterIn(first, presenter);
        var target = GridViewTestHost.CenterIn(GridViewTestHost.Headers(listView)[1], presenter);

        Press(presenter, first, start);
        MoveTo(presenter, first, new(start.X + Threshold, start.Y));
        MoveTo(presenter, first, new(target.X + PastMiddle, start.Y));
        listView.RaiseEvent(new KeyEventArgs(Key.Escape) { RoutedEvent = UIElement.KeyDownEvent });
        Release(presenter, first, new(target.X + PastMiddle, start.Y));
        GridViewTestHost.Layout(listView);

        await Assert.That(view.Columns[0].Header).IsEqualTo("A");
        await Assert.That(GridViewTestHost.RoleHeader(listView, GridViewColumnHeaderRole.Floating).Visibility).IsEqualTo(Visibility.Hidden);
        await Assert.That(GridViewTestHost.First<Separator>(presenter)!.Visibility).IsEqualTo(Visibility.Hidden);
    }

    /// <summary>When the grid view does not allow reordering, pressing a header and moving does not start a drag.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NoDragStartsWhenReorderingIsNotAllowed()
    {
        var listView = GridViewTestHost.Create();
        var view = (GridView)listView.View!;
        view.AllowsColumnReorder = false;
        var presenter = GridViewTestHost.Presenter(listView);
        var first = GridViewTestHost.Headers(listView)[0];
        var start = GridViewTestHost.CenterIn(first, presenter);
        var target = GridViewTestHost.CenterIn(GridViewTestHost.Headers(listView)[1], presenter);

        Press(presenter, first, start);
        MoveTo(presenter, first, new(start.X + Threshold, start.Y));
        MoveTo(presenter, first, new(target.X + PastMiddle, start.Y));
        GridViewTestHost.Layout(listView);
        var floating = GridViewTestHost.RoleHeader(listView, GridViewColumnHeaderRole.Floating).Visibility;
        Release(presenter, first, new(target.X + PastMiddle, start.Y));

        await Assert.That(view.Columns[0].Header).IsEqualTo("A");
        await Assert.That(floating).IsEqualTo(Visibility.Hidden);
    }

    /// <summary>The columns cannot be changed while a header is dragged.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ColumnsAreReadOnlyWhileAHeaderIsDragged()
    {
        var listView = GridViewTestHost.Create();
        var view = (GridView)listView.View!;
        var presenter = GridViewTestHost.Presenter(listView);
        var first = GridViewTestHost.Headers(listView)[0];
        var start = GridViewTestHost.CenterIn(first, presenter);

        Press(presenter, first, start);
        MoveTo(presenter, first, new(start.X + Threshold, start.Y));
        Exception? failure = null;
        try
        {
            view.Columns.Add(new());
        }
        catch (InvalidOperationException exception)
        {
            failure = exception;
        }

        Release(presenter, first, new(start.X + Threshold, start.Y));
        view.Columns.Add(new GridViewColumn { Header = "C" });

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(view.Columns.Count).IsEqualTo(ColumnCount + 1);
    }

    /// <summary>The padding header fills the rest of the row after the last column.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PaddingHeaderFillsTheRestOfTheRow()
    {
        var listView = GridViewTestHost.Create();
        var presenter = GridViewTestHost.Presenter(listView);
        var padding = GridViewTestHost.RoleHeader(listView, GridViewColumnHeaderRole.Padding);
        var columns = GridViewTestHost.Headers(listView);

        await Assert.That(padding.TranslatePoint(default, presenter).X).IsEqualTo(columns[0].ActualWidth + columns[1].ActualWidth);
        await Assert.That(padding.TranslatePoint(default, presenter).X + padding.ActualWidth).IsEqualTo(presenter.RenderSize.Width);
    }

    /// <summary>Moving a column in code moves its header and its cells, and the padding header stays last.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MovingAColumnInCodeMovesHeaderAndCells()
    {
        var listView = GridViewTestHost.Create();
        var view = (GridView)listView.View!;
        var presenter = GridViewTestHost.Presenter(listView);

        view.Columns.Move(0, 1);
        GridViewTestHost.Layout(listView);
        var padding = GridViewTestHost.RoleHeader(listView, GridViewColumnHeaderRole.Padding);

        await Assert.That(GridViewTestHost.FirstRowTexts(listView)[0]).IsEqualTo("item0");
        await Assert.That(GridViewTestHost.HeaderOf(listView, view.Columns[0]).TranslatePoint(default, presenter).X).IsEqualTo(0);
        await Assert.That(padding.TranslatePoint(default, presenter).X).IsGreaterThan(GridViewTestHost.HeaderOf(listView, view.Columns[1]).TranslatePoint(default, presenter).X);
        await Assert.That(VisualTreeHelper.GetChildrenCount(presenter)).IsEqualTo(ColumnCount + HiddenHeaders + 1);
    }

    /// <summary>Presses the left button on a header.</summary>
    /// <param name="presenter">The presenter that contains the header.</param>
    /// <param name="header">The header that receives the pointer.</param>
    /// <param name="point">The point in the coordinates of the presenter.</param>
    private static void Press(UIElement presenter, GridViewColumnHeader header, Point point)
    {
        header.DispatchPointerMoved(GridViewTestHost.Local(header, presenter, point));
        header.DispatchPointerPressed(GridViewTestHost.Local(header, presenter, point));
    }

    /// <summary>Moves the pointer while the button is down on a header.</summary>
    /// <param name="presenter">The presenter that contains the header.</param>
    /// <param name="header">The header that received the press.</param>
    /// <param name="point">The point in the coordinates of the presenter.</param>
    private static void MoveTo(UIElement presenter, GridViewColumnHeader header, Point point) =>
        header.DispatchPointerMoved(GridViewTestHost.Local(header, presenter, point));

    /// <summary>Releases the left button after it was pressed on a header.</summary>
    /// <param name="presenter">The presenter that contains the header.</param>
    /// <param name="header">The header that received the press.</param>
    /// <param name="point">The point in the coordinates of the presenter.</param>
    private static void Release(UIElement presenter, GridViewColumnHeader header, Point point) =>
        header.DispatchPointerReleased(GridViewTestHost.Local(header, presenter, point));

    /// <summary>Presses at a point, moves in two steps and releases.</summary>
    /// <param name="presenter">The presenter that contains the header.</param>
    /// <param name="header">The header that is pressed.</param>
    /// <param name="start">The point where the button is pressed.</param>
    /// <param name="end">The point where the button is released.</param>
    private static void Drag(UIElement presenter, GridViewColumnHeader header, Point start, Point end)
    {
        Press(presenter, header, start);
        MoveTo(presenter, header, new(start.X + Threshold, start.Y));
        MoveTo(presenter, header, end);
        Release(presenter, header, end);
    }
}
