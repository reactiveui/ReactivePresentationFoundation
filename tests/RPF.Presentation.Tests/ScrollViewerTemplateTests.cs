// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using System.Windows.Shapes;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies the scroll viewer ported from WPF: its default template, the measure passes of its scroll bars, the queued scroll commands
/// that run after layout, the scroll-changed notification, deferred scrolling and its keyboard and wheel input.
/// </summary>
public sealed class ScrollViewerTemplateTests
{
    /// <summary>The side of the viewer.</summary>
    private const double Viewport = 100;

    /// <summary>The thickness the test style gives the scroll bars.</summary>
    private const double Bar = 10;

    /// <summary>The height of tall content.</summary>
    private const double Tall = 400;

    /// <summary>The distance of one line.</summary>
    private const double Line = 16;

    /// <summary>The wheel delta of one notch.</summary>
    private const int WheelNotch = 120;

    /// <summary>Half of the side of the viewer.</summary>
    private const double HalfViewport = Viewport / 2;

    /// <summary>Half of the thickness of a scroll bar.</summary>
    private const double HalfBar = Bar / 2;

    /// <summary>The index of the vertical scroll bar in the grid of the template.</summary>
    private const int VerticalBarIndex = 2;

    /// <summary>The index of the horizontal scroll bar in the grid of the template.</summary>
    private const int HorizontalBarIndex = 3;

    /// <summary>An offset the tests scroll to.</summary>
    private const double Offset = 50;

    /// <summary>The default template is WPF's: a grid with the corner, the scroll content presenter and the two scroll bars.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultTemplateHasTheWpfParts()
    {
        var viewer = Create(Viewport, Tall, ScrollBarVisibility.Disabled, ScrollBarVisibility.Visible);
        var grid = (Grid)VisualTreeHelper.GetChild(viewer, 0);
        var corner = (Rectangle)VisualTreeHelper.GetChild(grid, 0);
        var presenter = (ScrollContentPresenter)VisualTreeHelper.GetChild(grid, 1);
        var vertical = (ScrollBar)VisualTreeHelper.GetChild(grid, VerticalBarIndex);
        var horizontal = (ScrollBar)VisualTreeHelper.GetChild(grid, HorizontalBarIndex);

        await Assert.That(DependencyPropertyHelper.GetValueSource(viewer, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.Default);
        await Assert.That(grid.Name).IsEqualTo("Grid");
        await Assert.That((grid.ColumnDefinitions[0].Width, grid.ColumnDefinitions[1].Width)).IsEqualTo((new GridLength(1, GridUnitType.Star), GridLength.Auto));
        await Assert.That((grid.RowDefinitions[0].Height, grid.RowDefinitions[1].Height)).IsEqualTo((new GridLength(1, GridUnitType.Star), GridLength.Auto));
        await Assert.That((corner.Name, Grid.GetColumn(corner), Grid.GetRow(corner))).IsEqualTo(("Corner", 1, 1));
        await Assert.That(presenter.Name).IsEqualTo("PART_ScrollContentPresenter");
        await Assert.That(presenter.Content).IsSameReferenceAs(viewer.Content);
        await Assert.That((vertical.Name, vertical.Orientation, Grid.GetColumn(vertical))).IsEqualTo(("PART_VerticalScrollBar", Orientation.Vertical, 1));
        await Assert.That((horizontal.Name, horizontal.Orientation, Grid.GetRow(horizontal))).IsEqualTo(("PART_HorizontalScrollBar", Orientation.Horizontal, 1));
        await Assert.That((vertical.Maximum, vertical.ViewportSize, vertical.Visibility)).IsEqualTo((Tall - Viewport, Viewport, Visibility.Visible));
        await Assert.That(horizontal.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(System.Windows.Automation.AutomationProperties.GetAutomationId(vertical)).IsEqualTo("VerticalScrollBar");
    }

    /// <summary>The metrics come from the scroll content presenter after layout, and an automatic scroll bar shows only for overflowing content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MetricsArriveAfterLayout()
    {
        var viewer = Create(HalfViewport, Tall, ScrollBarVisibility.Auto, ScrollBarVisibility.Auto);

        await Assert.That((viewer.ExtentWidth, viewer.ExtentHeight)).IsEqualTo((HalfViewport, Tall));
        await Assert.That((viewer.ViewportWidth, viewer.ViewportHeight)).IsEqualTo((Viewport - Bar, Viewport));
        await Assert.That((viewer.ScrollableWidth, viewer.ScrollableHeight)).IsEqualTo((0.0, Tall - Viewport));
        await Assert.That((viewer.ComputedHorizontalScrollBarVisibility, viewer.ComputedVerticalScrollBarVisibility)).IsEqualTo((Visibility.Collapsed, Visibility.Visible));
        await Assert.That(viewer.GetValue(ScrollViewer.ScrollableHeightProperty)).IsEqualTo(Tall - Viewport);
    }

    /// <summary>A vertical scroll bar that appears leaves too little width for the content, so the horizontal one appears too in the same measure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AutomaticScrollBarsReactToEachOther()
    {
        var viewer = Create(Viewport - HalfBar, Viewport + HalfBar, ScrollBarVisibility.Auto, ScrollBarVisibility.Auto);

        await Assert.That((viewer.ComputedHorizontalScrollBarVisibility, viewer.ComputedVerticalScrollBarVisibility)).IsEqualTo((Visibility.Visible, Visibility.Visible));
        await Assert.That((viewer.ViewportWidth, viewer.ViewportHeight)).IsEqualTo((Viewport - Bar, Viewport - Bar));
    }

    /// <summary>A scroll method queues its command: the offset changes after the next layout, which moves the content and raises ScrollChanged.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ScrollingRunsAfterLayoutAndReportsTheChange()
    {
        var viewer = Create(Viewport, Tall, ScrollBarVisibility.Disabled, ScrollBarVisibility.Visible);
        var content = (FrameworkElement)viewer.Content!;
        List<ScrollChangedEventArgs> changes = [];
        viewer.ScrollChanged += (_, e) => changes.Add(e);

        viewer.ScrollToVerticalOffset(Line);
        viewer.ScrollToVerticalOffset(Offset);
        var queued = viewer.VerticalOffset;
        viewer.UpdateLayout();

        await Assert.That(queued).IsEqualTo(0.0);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(Offset);
        await Assert.That(viewer.ContentVerticalOffset).IsEqualTo(Offset);
        await Assert.That(VisualTreeHelper.GetOffset(content).Y).IsEqualTo(-Offset);
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That((changes[0].VerticalOffset, changes[0].VerticalChange, changes[0].ExtentHeight, changes[0].ViewportHeightChange)).IsEqualTo((Offset, Offset, Tall, 0.0));
        await Assert.That(changes[0].Source).IsSameReferenceAs(viewer);
    }

    /// <summary>The line, page and edge methods scroll by a line, by the viewport, and to the ends; offsets stay within the scrollable range.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LinePageAndEdgeMethodsScroll()
    {
        var viewer = Create(Viewport, Tall, ScrollBarVisibility.Disabled, ScrollBarVisibility.Visible);
        var line = Scrolled(viewer, viewer.LineDown);
        var page = Scrolled(viewer, viewer.PageDown);
        var bottom = Scrolled(viewer, viewer.ScrollToBottom);
        var beyond = Scrolled(viewer, viewer.LineDown);
        var up = Scrolled(viewer, viewer.LineUp);
        var home = Scrolled(viewer, viewer.ScrollToHome);
        var negative = Scrolled(viewer, () => viewer.ScrollToVerticalOffset(-Offset));

        await Assert.That((line, page, bottom, beyond, up, home, negative)).IsEqualTo((Line, Line + Viewport, Tall - Viewport, Tall - Viewport, Tall - Viewport - Line, 0.0, 0.0));
        await Assert.That(() => viewer.ScrollToHorizontalOffset(double.NaN)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>An axis whose scroll bar is disabled gives the content the viewport and does not scroll.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisabledAxisDoesNotScroll()
    {
        var content = new Border { MinHeight = HalfViewport };
        var viewer = new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled };
        Layout(viewer);
        viewer.ScrollToVerticalOffset(Offset);
        viewer.UpdateLayout();

        await Assert.That(content.ActualHeight).IsEqualTo(Viewport);
        await Assert.That((viewer.VerticalOffset, viewer.ScrollableHeight)).IsEqualTo((0.0, 0.0));
        await Assert.That(viewer.ComputedVerticalScrollBarVisibility).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>The scroll bar commands of the template scroll the viewer instead of moving the scroll bars themselves.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ScrollBarsOfTheTemplateSendTheirCommandsToTheViewer()
    {
        var viewer = Create(Viewport, Tall, ScrollBarVisibility.Disabled, ScrollBarVisibility.Visible);
        var bar = (ScrollBar)viewer.Template!.FindName("PART_VerticalScrollBar", viewer)!;
        ScrollBar.LineDownCommand.Execute(null, bar);
        viewer.UpdateLayout();
        var line = (viewer.VerticalOffset, bar.Value);
        ScrollBar.ScrollToVerticalOffsetCommand.Execute(Offset, viewer);
        viewer.UpdateLayout();

        await Assert.That(line).IsEqualTo((Line, Line));
        await Assert.That((viewer.VerticalOffset, bar.Value)).IsEqualTo((Offset, Offset));
    }

    /// <summary>
    /// With deferred scrolling the deferred command moves the offset property, which the thumb follows, but not the content; without it the
    /// deferred command cannot run.
    /// </summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeferredScrollingMovesTheOffsetPropertyOnly()
    {
        var viewer = Create(Viewport, Tall, ScrollBarVisibility.Disabled, ScrollBarVisibility.Visible);
        var disabled = ScrollBar.DeferScrollToVerticalOffsetCommand.CanExecute(Offset, viewer);
        viewer.IsDeferredScrollingEnabled = true;
        ScrollBar.DeferScrollToVerticalOffsetCommand.Execute(Offset, viewer);
        viewer.UpdateLayout();
        var deferred = ((double)viewer.GetValue(ScrollViewer.VerticalOffsetProperty)!, viewer.VerticalOffset, viewer.ContentVerticalOffset);
        ScrollBar.ScrollToVerticalOffsetCommand.Execute(Offset, viewer);
        viewer.UpdateLayout();

        await Assert.That(disabled).IsFalse();
        await Assert.That(deferred).IsEqualTo((Offset, 0.0, 0.0));
        await Assert.That((viewer.VerticalOffset, viewer.ContentVerticalOffset)).IsEqualTo((Offset, Offset));
    }

    /// <summary>The wheel scrolls three lines a step through the scrolling component and is handled even when nothing more scrolls.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WheelScrollsAndIsHandled()
    {
        var viewer = Create(Viewport, Viewport + Line, ScrollBarVisibility.Disabled, ScrollBarVisibility.Visible);
        var parent = new ContentControl { Content = viewer };
        var bubbled = 0;
        parent.MouseWheel += (_, _) => bubbled++;
        viewer.DispatchMouseWheel(new(1, 1), -WheelNotch);
        viewer.UpdateLayout();
        var scrolled = viewer.VerticalOffset;
        viewer.DispatchMouseWheel(new(1, 1), -WheelNotch);

        await Assert.That(scrolled).IsEqualTo(Line);
        await Assert.That(bubbled).IsEqualTo(0);
    }

    /// <summary>The arrow, page, home and end keys scroll the viewer when it has the key event.</summary>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The modifiers.</param>
    /// <param name="expected">The vertical offset after the key, from the middle of the content.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(Key.Down, ModifierKeys.None, Offset + Line)]
    [Arguments(Key.Up, ModifierKeys.None, Offset - Line)]
    [Arguments(Key.PageDown, ModifierKeys.None, Offset + Viewport)]
    [Arguments(Key.End, ModifierKeys.Control, Tall - Viewport)]
    [Arguments(Key.Home, ModifierKeys.Control, 0)]
    [Arguments(Key.Down, ModifierKeys.Alt, Offset)]
    public async Task KeysScrollTheViewer(Key key, ModifierKeys modifiers, double expected)
    {
        var viewer = Create(Viewport, Tall, ScrollBarVisibility.Disabled, ScrollBarVisibility.Visible);
        _ = Scrolled(viewer, () => viewer.ScrollToVerticalOffset(Offset));
        var args = new KeyEventArgs(key, modifiers);
        args.RoutedEvent = UIElement.KeyDownEvent;
        viewer.RaiseEvent(args);
        viewer.UpdateLayout();

        await Assert.That(viewer.VerticalOffset).IsEqualTo(expected);
        await Assert.That(args.Handled).IsEqualTo(modifiers != ModifierKeys.Alt);
    }

    /// <summary>A descendant that asks to be brought into view is scrolled into the viewport with the least movement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BringIntoViewScrollsTheDescendantIntoTheViewport()
    {
        var target = new Border { Height = Offset };
        var panel = new StackPanel();
        _ = panel.Children.Add(new Border { Height = Tall });
        _ = panel.Children.Add(target);
        var viewer = new ScrollViewer { Content = panel };
        Layout(viewer);
        target.BringIntoView();
        viewer.UpdateLayout();
        var below = viewer.VerticalOffset;
        viewer.ScrollToHome();
        viewer.UpdateLayout();
        target.BringIntoView(new(0, 0, 1, 1));
        viewer.UpdateLayout();

        await Assert.That(below).IsEqualTo(Tall + Offset - Viewport);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(Tall + 1 - Viewport);
    }

    /// <summary>When the content grows, the scrolling component reports it and an automatic scroll bar appears.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GrowingContentShowsTheAutomaticScrollBar()
    {
        var viewer = Create(HalfViewport, HalfViewport, ScrollBarVisibility.Auto, ScrollBarVisibility.Auto);
        var before = viewer.ComputedVerticalScrollBarVisibility;
        ((FrameworkElement)viewer.Content!).Height = Tall;
        viewer.UpdateLayout();

        await Assert.That(before).IsEqualTo(Visibility.Collapsed);
        await Assert.That(viewer.ComputedVerticalScrollBarVisibility).IsEqualTo(Visibility.Visible);
        await Assert.That(viewer.ExtentHeight).IsEqualTo(Tall);
    }

    /// <summary>Creates a viewer with sized content and scroll bars of the test thickness, and lays it out.</summary>
    /// <param name="width">The width of the content.</param>
    /// <param name="height">The height of the content.</param>
    /// <param name="horizontal">The horizontal scroll bar visibility.</param>
    /// <param name="vertical">The vertical scroll bar visibility.</param>
    /// <returns>The viewer.</returns>
    internal static ScrollViewer Create(double width, double height, ScrollBarVisibility horizontal, ScrollBarVisibility vertical)
    {
        var barStyle = new Style(typeof(ScrollBar));
        barStyle.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        barStyle.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Bar));
        barStyle.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Bar));
        var viewer = new ScrollViewer
        {
            Content = new Border { Width = width, Height = height },
            HorizontalScrollBarVisibility = horizontal,
            VerticalScrollBarVisibility = vertical,
        };
        viewer.Resources.Add(typeof(ScrollBar), barStyle);
        Layout(viewer);
        return viewer;
    }

    /// <summary>Lays a viewer out in the test viewport and runs the layout that follows.</summary>
    /// <param name="viewer">The viewer.</param>
    internal static void Layout(ScrollViewer viewer)
    {
        viewer.Measure(new(Viewport, Viewport));
        viewer.Arrange(new(0, 0, Viewport, Viewport));
        viewer.UpdateLayout();
    }

    /// <summary>Scrolls a viewer and runs the layout that applies the scroll.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="scroll">The scroll.</param>
    /// <returns>The vertical offset afterwards.</returns>
    private static double Scrolled(ScrollViewer viewer, Action scroll)
    {
        scroll();
        viewer.UpdateLayout();
        return viewer.VerticalOffset;
    }
}
