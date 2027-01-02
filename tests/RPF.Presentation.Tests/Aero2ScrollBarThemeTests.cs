// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the theme styles of <see cref="ScrollBar"/>, <see cref="ScrollViewer"/> and <see cref="Thumb"/> from the Aero2 theme dictionary:
/// the template trees, the values of the styles and the colors the triggers give the arrows, line buttons and thumbs.
/// </summary>
public sealed class Aero2ScrollBarThemeTests
{
    /// <summary>The length of the scroll bars of the tests.</summary>
    private const double Length = 200;

    /// <summary>The background of a scroll bar and its line buttons.</summary>
    private const string StaticBackground = "#FFF0F0F0";

    /// <summary>The color of the arrows.</summary>
    private const string StaticGlyph = "#FF606060";

    /// <summary>The color of an arrow under the mouse.</summary>
    private const string MouseOverGlyph = "#FF000000";

    /// <summary>The color of the arrow of a pressed button.</summary>
    private const string PressedGlyph = "#FFFFFFFF";

    /// <summary>The color of the arrows of a disabled scroll bar.</summary>
    private const string DisabledGlyph = "#FFBFBFBF";

    /// <summary>The background of a line button under the mouse.</summary>
    private const string MouseOverButton = "#FFDADADA";

    /// <summary>The background of a pressed line button, and the color of a pressed thumb.</summary>
    private const string Pressed = "#FF606060";

    /// <summary>The color of the thumb.</summary>
    private const string StaticThumb = "#FFCDCDCD";

    /// <summary>The color of the thumb under the mouse.</summary>
    private const string MouseOverThumb = "#FFA6A6A6";

    /// <summary>The star height of the middle row.</summary>
    private const double TrackStar = 0.00001;

    /// <summary>The index of the track in the grid of the template.</summary>
    private const int TrackIndex = 2;

    /// <summary>The index of the second line button in the grid of the template.</summary>
    private const int SecondButtonIndex = 3;

    /// <summary>The thickness of a scroll bar and the length of its buttons on a desktop that reports neither.</summary>
    private const double PortableBar = 17;

    /// <summary>The name of the line up button.</summary>
    private const string LineUpName = "PART_LineUpButton";

    /// <summary>The name of the line down button.</summary>
    private const string LineDownName = "PART_LineDownButton";

    /// <summary>The range maximum of the scroll bars of the tests.</summary>
    private const double Maximum = 100;

    /// <summary>The style gives a vertical scroll bar the system width and the theme colors; a horizontal one the system height.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StyleSetsTheThemeValues()
    {
        var vertical = Host(new ScrollBar { Maximum = Maximum });
        var horizontal = Host(new ScrollBar { Orientation = Orientation.Horizontal, Maximum = Maximum });
        var width = SystemParameters.VerticalScrollBarWidth;
        var height = SystemParameters.HorizontalScrollBarHeight;

        await Assert.That(DependencyPropertyHelper.GetValueSource(vertical, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That((vertical.Width, vertical.MinWidth, vertical.BorderThickness)).IsEqualTo((width, width, new Thickness(1, 0, 1, 0)));
        await Assert.That(Aero2ButtonThemeTests.ColorOf(vertical.Background)).IsEqualTo(StaticBackground);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(vertical.BorderBrush)).IsEqualTo(StaticBackground);
        await Assert.That(vertical.Foreground).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(Stylus.GetIsPressAndHoldEnabled(vertical)).IsFalse();
        await Assert.That(double.IsNaN(horizontal.Width)).IsTrue();
        await Assert.That((horizontal.Height, horizontal.MinHeight, horizontal.MinWidth, horizontal.BorderThickness)).IsEqualTo((height, height, 0.0, new Thickness(0, 1, 0, 1)));
    }

    /// <summary>A desktop that reports no scroll bar sizes gives the scroll bars, their buttons and the resize grip the Windows default of 17 units.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task PortableScrollBarsAreSeventeenUnitsThick()
    {
        var previous = PresentationRuntime.SystemMetricsSource;
        PresentationRuntime.SystemMetricsSource = new SilentMetricsSource();
        try
        {
            var vertical = Host(new ScrollBar { Maximum = Maximum });
            var horizontal = Host(new ScrollBar { Orientation = Orientation.Horizontal, Maximum = Maximum });
            var grip = Aero2ButtonThemeTests.Host(new ResizeGrip());
            var rows = ((Grid)VisualTreeHelper.GetChild(vertical, 0)).RowDefinitions;

            await Assert.That((vertical.Width, vertical.MinWidth)).IsEqualTo((PortableBar, PortableBar));
            await Assert.That((horizontal.Height, horizontal.MinHeight)).IsEqualTo((PortableBar, PortableBar));
            await Assert.That((rows[0].MaxHeight, rows[TrackIndex].MaxHeight)).IsEqualTo((PortableBar, PortableBar));
            await Assert.That((grip.MinWidth, grip.MinHeight)).IsEqualTo((PortableBar, PortableBar));
        }
        finally
        {
            PresentationRuntime.SystemMetricsSource = previous;
        }
    }

    /// <summary>The vertical template is a grid of the line up button, the reversed track with its page buttons and thumb, and the line down button.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task VerticalTemplateHasTheLineButtonsAndTheTrack()
    {
        var scrollBar = Host(new ScrollBar { Maximum = Maximum });
        var grid = (Grid)VisualTreeHelper.GetChild(scrollBar, 0);
        var up = (RepeatButton)VisualTreeHelper.GetChild(grid, 1);
        var track = (Track)VisualTreeHelper.GetChild(grid, TrackIndex);
        var down = (RepeatButton)VisualTreeHelper.GetChild(grid, SecondButtonIndex);

        await Assert.That((grid.Name, grid.SnapsToDevicePixels, grid.RowDefinitions.Count)).IsEqualTo(("Bg", true, SecondButtonIndex));
        await Assert.That((grid.RowDefinitions[0].MaxHeight, grid.RowDefinitions[1].Height, grid.RowDefinitions[TrackIndex].MaxHeight))
            .IsEqualTo((SystemParameters.VerticalScrollBarButtonHeight, new GridLength(TrackStar, GridUnitType.Star), SystemParameters.VerticalScrollBarButtonHeight));
        await Assert.That(VisualTreeHelper.GetChild(grid, 0)).IsTypeOf<Border>();
        await Assert.That((up.Name, up.Command, ((ShapePath)up.Content!).Name)).IsEqualTo((LineUpName, (ICommand)ScrollBar.LineUpCommand, "ArrowTop"));
        await Assert.That((down.Name, down.Command, Grid.GetRow(down))).IsEqualTo((LineDownName, (ICommand)ScrollBar.LineDownCommand, TrackIndex));
        await Assert.That(scrollBar.Track).IsSameReferenceAs(track);
        await Assert.That((track.Name, track.IsDirectionReversed, Grid.GetRow(track))).IsEqualTo(("PART_Track", true, 1));
        await Assert.That(track.DecreaseRepeatButton!.Command).IsSameReferenceAs(ScrollBar.PageUpCommand);
        await Assert.That(track.IncreaseRepeatButton!.Command).IsSameReferenceAs(ScrollBar.PageDownCommand);
        await Assert.That(track.DecreaseRepeatButton.Focusable).IsFalse();
        await Assert.That(track.Thumb).IsNotNull();
        await Assert.That((track.Maximum, track.Orientation)).IsEqualTo((Maximum, Orientation.Vertical));
    }

    /// <summary>The horizontal template has the left and right line buttons and a track that is not reversed.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HorizontalTemplateHasTheLeftAndRightButtons()
    {
        var scrollBar = Host(new ScrollBar { Orientation = Orientation.Horizontal, Maximum = Maximum });
        var grid = (Grid)VisualTreeHelper.GetChild(scrollBar, 0);
        var left = (RepeatButton)VisualTreeHelper.GetChild(grid, 1);
        var right = (RepeatButton)VisualTreeHelper.GetChild(grid, SecondButtonIndex);

        await Assert.That(grid.ColumnDefinitions.Count).IsEqualTo(SecondButtonIndex);
        await Assert.That((left.Name, left.Command)).IsEqualTo(("PART_LineLeftButton", (ICommand)ScrollBar.LineLeftCommand));
        await Assert.That((right.Name, right.Command, Grid.GetColumn(right))).IsEqualTo(("PART_LineRightButton", (ICommand)ScrollBar.LineRightCommand, TrackIndex));
        await Assert.That(scrollBar.Track!.IsDirectionReversed).IsFalse();
        await Assert.That(scrollBar.Track.DecreaseRepeatButton!.Command).IsSameReferenceAs(ScrollBar.PageLeftCommand);
    }

    /// <summary>The line buttons and the track are enabled only while the mouse is over the scroll bar.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PartsAreEnabledWhileTheMouseIsOver()
    {
        var scrollBar = Host(new ScrollBar { Maximum = Maximum });
        var up = Part<RepeatButton>(scrollBar, LineUpName);
        var away = (up.IsEnabled, scrollBar.Track!.IsEnabled);
        scrollBar.DispatchPointerMoved(new(1, SystemParameters.VerticalScrollBarButtonHeight + 1));
        var over = (up.IsEnabled, scrollBar.Track.IsEnabled);

        await Assert.That(away).IsEqualTo((false, false));
        await Assert.That(over).IsEqualTo((true, true));
    }

    /// <summary>The arrow of a line button turns black under the mouse and white while pressed, and the arrows gray on a disabled scroll bar.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ArrowTriggersColorTheArrows()
    {
        var scrollBar = Host(new ScrollBar { Maximum = Maximum });
        var down = Part<RepeatButton>(scrollBar, LineDownName);
        var arrow = Part<ShapePath>(scrollBar, "ArrowBottom");
        var normal = Aero2ButtonThemeTests.ColorOf(arrow.Fill);
        scrollBar.DispatchPointerMoved(new(1, 1));
        down.DispatchPointerMoved(new(1, 1));
        var hover = Aero2ButtonThemeTests.ColorOf(arrow.Fill);
        down.DispatchPointerPressed(new(1, 1));
        var pressed = Aero2ButtonThemeTests.ColorOf(arrow.Fill);
        down.DispatchPointerReleased(new(1, 1));
        scrollBar.IsEnabled = false;
        var disabled = Aero2ButtonThemeTests.ColorOf(arrow.Fill);

        await Assert.That((normal, hover, pressed, disabled)).IsEqualTo((StaticGlyph, MouseOverGlyph, PressedGlyph, DisabledGlyph));
    }

    /// <summary>A line button has the theme background, which hover and press change.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LineButtonBackgroundFollowsItsState()
    {
        var scrollBar = Host(new ScrollBar { Maximum = Maximum });
        var down = Part<RepeatButton>(scrollBar, LineDownName);
        scrollBar.DispatchPointerMoved(new(1, 1));
        var border = (Border)VisualTreeHelper.GetChild(down, 0);
        var normal = Aero2ButtonThemeTests.ColorOf(border.Background);
        down.DispatchPointerMoved(new(1, 1));
        var hover = Aero2ButtonThemeTests.ColorOf(border.Background);
        down.DispatchPointerPressed(new(1, 1));
        var pressed = Aero2ButtonThemeTests.ColorOf(border.Background);
        down.DispatchPointerReleased(new(1, 1));

        await Assert.That((border.Name, normal, hover, pressed)).IsEqualTo(("border", StaticBackground, MouseOverButton, Pressed));
        await Assert.That(down.Focusable).IsFalse();
    }

    /// <summary>The thumb of a scroll bar is a rectangle that darkens under the mouse and while dragged.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ScrollBarThumbFollowsItsState()
    {
        var scrollBar = Host(new ScrollBar { Maximum = Maximum, ViewportSize = Maximum });
        scrollBar.DispatchPointerMoved(new(1, 1));
        var thumb = scrollBar.Track!.Thumb!;
        var rectangle = (Rectangle)VisualTreeHelper.GetChild(thumb, 0);
        var normal = Aero2ButtonThemeTests.ColorOf(rectangle.Fill);
        thumb.DispatchPointerMoved(new(1, 1));
        var hover = Aero2ButtonThemeTests.ColorOf(rectangle.Fill);
        thumb.DispatchPointerPressed(new(1, 1));
        var dragging = Aero2ButtonThemeTests.ColorOf(rectangle.Fill);
        thumb.DispatchPointerReleased(new(1, 1));

        await Assert.That((rectangle.Name, normal, hover, dragging)).IsEqualTo(("rectangle", StaticThumb, MouseOverThumb, Pressed));
        await Assert.That(thumb.RenderSize.Height).IsGreaterThan(0.0);
    }

    /// <summary>A thumb outside a scroll bar has the raised edge template of the theme.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThumbHasTheRaisedEdgeTemplate()
    {
        var thumb = Aero2ButtonThemeTests.Host(new Thumb());
        var outer = (Border)VisualTreeHelper.GetChild(thumb, 0);
        var grid = (Grid)VisualTreeHelper.GetChild(outer, 0);

        await Assert.That(thumb.Background).IsSameReferenceAs(SystemColors.ControlBrush);
        await Assert.That(VisualTreeHelper.GetChildrenCount(grid)).IsEqualTo(SecondButtonIndex);
        await Assert.That(((Border)VisualTreeHelper.GetChild(grid, 0)).BorderBrush).IsSameReferenceAs(SystemColors.ControlDarkDarkBrush);
        await Assert.That(((Border)VisualTreeHelper.GetChild(grid, 1)).Margin).IsEqualTo(new(1));
    }

    /// <summary>A scroll viewer keeps its default template under the theme style, gets themed scroll bars, and grays its text when disabled.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ScrollViewerHasThemedScrollBars()
    {
        var viewer = new ScrollViewer { Content = new Border { Height = Length + Length } };
        var host = new StackPanel();
        _ = host.Children.Add(viewer);
        viewer.Measure(new(Length, Length));
        viewer.Arrange(new(0, 0, Length, Length));
        viewer.UpdateLayout();
        var bar = (ScrollBar)viewer.Template!.FindName("PART_VerticalScrollBar", viewer)!;
        viewer.IsEnabled = false;

        await Assert.That(DependencyPropertyHelper.GetValueSource(viewer, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.Default);
        await Assert.That(bar.ActualWidth).IsEqualTo(SystemParameters.VerticalScrollBarWidth);
        await Assert.That(viewer.ViewportWidth).IsEqualTo(Length - SystemParameters.VerticalScrollBarWidth);
        await Assert.That(viewer.Foreground).IsSameReferenceAs(SystemColors.GrayTextBrush);
    }

    /// <summary>A scroll bar draws only what its template draws: the face of the line buttons and the thumb.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ScrollBarRendersItsTemplate()
    {
        const double HalfBorder = 0.5;
        var scrollBar = Host(new ScrollBar { Maximum = Maximum, ViewportSize = Maximum });
        using var own = new DrawingRecorder();
        scrollBar.RenderDrawing(own);
        var face = Aero2ButtonThemeTests.Record((Border)VisualTreeHelper.GetChild(Part<RepeatButton>(scrollBar, LineUpName), 0));

        var faceSize = new Size(SystemParameters.VerticalScrollBarWidth - 1, SystemParameters.VerticalScrollBarButtonHeight - 1);
        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That(face).IsEqualTo((StaticBackground, StaticBackground, 1.0, new Rect(new(HalfBorder, HalfBorder), faceSize)));
    }

    /// <summary>Puts a scroll bar in a panel, which activates its theme template, and lays it out at its length.</summary>
    /// <param name="scrollBar">The scroll bar.</param>
    /// <returns>The same scroll bar.</returns>
    private static ScrollBar Host(ScrollBar scrollBar)
    {
        var host = new StackPanel();
        _ = host.Children.Add(scrollBar);
        _ = scrollBar.ApplyTemplate();
        var size = scrollBar.Orientation == Orientation.Vertical ? new Size(SystemParameters.VerticalScrollBarWidth, Length) : new Size(Length, SystemParameters.HorizontalScrollBarHeight);
        scrollBar.Measure(size);
        scrollBar.Arrange(new(size));
        return scrollBar;
    }

    /// <summary>Finds a named part of the template of a scroll bar.</summary>
    /// <typeparam name="T">The type of the part.</typeparam>
    /// <param name="scrollBar">The scroll bar.</param>
    /// <param name="name">The name.</param>
    /// <returns>The part.</returns>
    private static T Part<T>(ScrollBar scrollBar, string name)
        where T : class => Aero2ButtonThemeTests.Part<T>(scrollBar, name);

    /// <summary>A desktop that answers no metric, so that the portable defaults apply on every host.</summary>
    private sealed class SilentMetricsSource : ISystemMetricsSource
    {
        /// <inheritdoc/>
        public bool TryGetMetric(SystemMetric metric, out double value)
        {
            value = 0;
            return false;
        }

        /// <inheritdoc/>
        public bool TryGetFont(SystemFontRole role, out SystemFontDescription font)
        {
            font = default;
            return false;
        }
    }
}
