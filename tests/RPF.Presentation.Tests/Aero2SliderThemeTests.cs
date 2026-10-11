// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace RPF.Presentation.Tests;

/// <summary>Checks the theme style of <see cref="Slider"/> from the Aero2 theme dictionary and the template parts the control uses: the trees, the values, the triggers and the drawing.</summary>
[NotInParallel]
public sealed class Aero2SliderThemeTests
{
    /// <summary>The length of the hosted slider.</summary>
    private const double SliderLength = 100;

    /// <summary>The thickness of the hosted slider.</summary>
    private const double SliderThickness = 20;

    /// <summary>The number of children of the grid of the template.</summary>
    private const int GridChildren = 4;

    /// <summary>The number of parts of the track.</summary>
    private const int TrackParts = 3;

    /// <summary>The index of the border behind the track among the children of the grid.</summary>
    private const int BackgroundIndex = 2;

    /// <summary>The index of the track among the children of the grid.</summary>
    private const int TrackIndex = 3;

    /// <summary>The index of the second tick bar among the children of the grid.</summary>
    private const int SecondTickIndex = 1;

    /// <summary>The thumb of the slider is this long along the track.</summary>
    private const double ThumbShort = 11;

    /// <summary>The thumb of the slider is this long across the track.</summary>
    private const double ThumbLong = 18;

    /// <summary>The length of the tick bars across the slider, and the thickness of the track.</summary>
    private const double Four = 4;

    /// <summary>The upper bound the tests give the slider.</summary>
    private const double SliderMaximum = 10;

    /// <summary>The start of the selection range the tests give the slider.</summary>
    private const double SelectionFirst = 2;

    /// <summary>The end of the selection range the tests give the slider.</summary>
    private const double SelectionLast = 6;

    /// <summary>The length of the range the thumb does not cover, per unit of the range, for the hosted slider with the selection range.</summary>
    private const double UnitLength = 8.9;

    /// <summary>The distance of the first unit of the track from the start of the slider: half of the thumb.</summary>
    private const double ThumbHalf = 5.5;

    /// <summary>The row or column of the tick bar after the track.</summary>
    private const int AfterTrack = 2;

    /// <summary>The digits the lengths of the selection range are compared in.</summary>
    private const int Digits = 6;

    /// <summary>The color of the face of the thumb.</summary>
    private const string FaceColor = "#FFF0F0F0";

    /// <summary>The name of the track.</summary>
    private const string TrackName = "PART_Track";

    /// <summary>The name of the thumb.</summary>
    private const string ThumbName = "Thumb";

    /// <summary>The name of the first tick bar.</summary>
    private const string TopTick = "TopTick";

    /// <summary>The name of the second tick bar.</summary>
    private const string BottomTick = "BottomTick";

    /// <summary>The name of the element that shows the selection range.</summary>
    private const string RangeName = "PART_SelectionRange";

    /// <summary>The name of the grip of the thumb.</summary>
    private const string GripName = "grip";

    /// <summary>The name of the border behind the track.</summary>
    private const string BackgroundName = "TrackBackground";

    /// <summary>The thickness of the border behind the track.</summary>
    private static readonly Thickness UnitBorder = new(1);

    /// <summary>The horizontal template is a border around a grid of two tick bars, the track background with the selection range, and the track with its three parts.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HorizontalTemplateHasTheTicksTheBackgroundAndTheTrack()
    {
        var slider = HostSlider(new());
        await Assert.That(DependencyPropertyHelper.GetValueSource(slider, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        var border = (Border)VisualTreeHelper.GetChild(slider, 0);
        var grid = (Grid)border.Child;
        await Assert.That(border.SnapsToDevicePixels).IsTrue();
        await Assert.That(VisualTreeHelper.GetChildrenCount(grid)).IsEqualTo(GridChildren);
        var top = (TickBar)VisualTreeHelper.GetChild(grid, 0);
        var bottom = (TickBar)VisualTreeHelper.GetChild(grid, SecondTickIndex);
        var background = (Border)VisualTreeHelper.GetChild(grid, BackgroundIndex);
        var track = (Track)VisualTreeHelper.GetChild(grid, TrackIndex);
        await Assert.That(top.Name).IsEqualTo(TopTick);
        await Assert.That(top.Placement).IsEqualTo(TickBarPlacement.Top);
        await Assert.That(top.Height).IsEqualTo(Four);
        await Assert.That(top.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(bottom.Name).IsEqualTo(BottomTick);
        await Assert.That(bottom.Placement).IsEqualTo(TickBarPlacement.Bottom);
        await Assert.That(Grid.GetRow(bottom)).IsEqualTo(AfterTrack);
        await Assert.That(background.Name).IsEqualTo(BackgroundName);
        await Assert.That(background.Height).IsEqualTo(Four);
        await Assert.That(background.BorderThickness).IsEqualTo(UnitBorder);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(background.Background)).IsEqualTo("#FFE7EAEA");
        await Assert.That(Aero2ButtonThemeTests.ColorOf(background.BorderBrush)).IsEqualTo("#FFD6D6D6");
        var range = (Rectangle)((Canvas)background.Child).Children[0];
        await Assert.That(range.Name).IsEqualTo(RangeName);
        await Assert.That(range.Visibility).IsEqualTo(Visibility.Hidden);
        await Assert.That(track.Name).IsEqualTo(TrackName);
        await Assert.That(VisualTreeHelper.GetChildrenCount(track)).IsEqualTo(TrackParts);
        await Assert.That(track.DecreaseRepeatButton!.Command).IsSameReferenceAs(Slider.DecreaseLarge);
        await Assert.That(track.IncreaseRepeatButton!.Command).IsSameReferenceAs(Slider.IncreaseLarge);
        await Assert.That(track.Thumb!.Name).IsEqualTo(ThumbName);
        await Assert.That(track.Thumb.Width).IsEqualTo(ThumbShort);
        await Assert.That(track.Thumb.Height).IsEqualTo(ThumbLong);
    }

    /// <summary>A vertical slider takes the vertical template: ticks left and right, a column for the track, and a thumb that is long across it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task VerticalTemplateHasTheTicksTheBackgroundAndTheTrack()
    {
        var slider = HostSlider(new() { Orientation = Orientation.Vertical });
        var grid = (Grid)((Border)VisualTreeHelper.GetChild(slider, 0)).Child;
        var top = (TickBar)VisualTreeHelper.GetChild(grid, 0);
        var bottom = (TickBar)VisualTreeHelper.GetChild(grid, SecondTickIndex);
        var track = (Track)VisualTreeHelper.GetChild(grid, TrackIndex);
        await Assert.That(top.Placement).IsEqualTo(TickBarPlacement.Left);
        await Assert.That(top.Width).IsEqualTo(Four);
        await Assert.That(bottom.Placement).IsEqualTo(TickBarPlacement.Right);
        await Assert.That(Grid.GetColumn(bottom)).IsEqualTo(AfterTrack);
        await Assert.That(Grid.GetColumn(track)).IsEqualTo(1);
        await Assert.That(track.Thumb!.Width).IsEqualTo(ThumbLong);
        await Assert.That(track.Thumb.Height).IsEqualTo(ThumbShort);
        await Assert.That(track.Thumb.VerticalAlignment).IsEqualTo(VerticalAlignment.Top);
    }

    /// <summary>The style gives the slider its transparent background and border, and the tick color.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StyleSetsTheThemeValues()
    {
        var slider = HostSlider(new());
        await Assert.That(slider.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(slider.BorderBrush).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(slider.Foreground)).IsEqualTo("#FFE5E5E5");
        await Assert.That(slider.Maximum).IsEqualTo(SliderMaximum);
        await Assert.That(slider.Focusable).IsTrue();
    }

    /// <summary>The tick placement shows the tick bar of its side, gives the thumb the grip that points to it and moves the track background away from it.</summary>
    /// <param name="placement">The placement.</param>
    /// <param name="topVisible">Whether the first tick bar is shown.</param>
    /// <param name="bottomVisible">Whether the second tick bar is shown.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(TickPlacement.None, false, false)]
    [Arguments(TickPlacement.TopLeft, true, false)]
    [Arguments(TickPlacement.BottomRight, false, true)]
    [Arguments(TickPlacement.Both, true, true)]
    public async Task TickPlacementShowsTheTickBars(TickPlacement placement, bool topVisible, bool bottomVisible)
    {
        var slider = HostSlider(new() { TickPlacement = placement });
        var top = Aero2ButtonThemeTests.Part<TickBar>(slider, TopTick);
        var bottom = Aero2ButtonThemeTests.Part<TickBar>(slider, BottomTick);
        await Assert.That(top.Visibility == Visibility.Visible).IsEqualTo(topVisible);
        await Assert.That(bottom.Visibility == Visibility.Visible).IsEqualTo(bottomVisible);
    }

    /// <summary>A thumb that points to the ticks has its own grip, and the track background leaves room for them.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TickPlacementChangesTheThumbAndTheBackgroundMargin()
    {
        var slider = HostSlider(new());
        var plain = GripData(slider);
        var plainMargin = Aero2ButtonThemeTests.Part<Border>(slider, BackgroundName).Margin;
        slider.TickPlacement = TickPlacement.TopLeft;
        var up = GripData(slider);
        var upMargin = Aero2ButtonThemeTests.Part<Border>(slider, BackgroundName).Margin;
        slider.TickPlacement = TickPlacement.BottomRight;
        var down = GripData(slider);
        var downMargin = Aero2ButtonThemeTests.Part<Border>(slider, BackgroundName).Margin;
        await Assert.That(up).IsNotEqualTo(plain);
        await Assert.That(down).IsNotEqualTo(plain);
        await Assert.That(down).IsNotEqualTo(up);
        await Assert.That(plainMargin).IsEqualTo(ThemeMargin("5,0"));
        await Assert.That(upMargin).IsEqualTo(ThemeMargin("5,2,5,0"));
        await Assert.That(downMargin).IsEqualTo(ThemeMargin("5,0,5,2"));
    }

    /// <summary>The selection range is shown while it is enabled, and is as long as the selection, from where the selection starts, along the track.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelectionRangeElementFollowsTheSelection()
    {
        var slider = HostSlider(new() { SelectionStart = SelectionFirst, SelectionEnd = SelectionLast });
        var range = Aero2ButtonThemeTests.Part<Rectangle>(slider, RangeName);
        var hidden = range.Visibility;
        slider.IsSelectionRangeEnabled = true;
        LayOut(slider, SliderLength, SliderThickness);
        await Assert.That(hidden).IsEqualTo(Visibility.Hidden);
        await Assert.That(range.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(Math.Round(range.Width, Digits)).IsEqualTo(Math.Round((SelectionLast - SelectionFirst) * UnitLength, Digits));
        await Assert.That(Math.Round(Canvas.GetLeft(range), Digits)).IsEqualTo(Math.Round(ThumbHalf + (SelectionFirst * UnitLength), Digits));
        slider.IsDirectionReversed = true;
        LayOut(slider, SliderLength, SliderThickness);
        await Assert.That(Math.Round(Canvas.GetLeft(range), Digits)).IsEqualTo(Math.Round(ThumbHalf + ((SliderMaximum - SelectionLast) * UnitLength), Digits));
    }

    /// <summary>The track takes the range, the value and the direction of the slider, and the tick bars take the range, the ticks and the room of the thumb.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TrackAndTickBarsFollowTheSlider()
    {
        var slider = HostSlider(new() { Maximum = SliderMaximum, Value = SelectionLast, TickFrequency = SelectionFirst, IsDirectionReversed = true });
        LayOut(slider, SliderLength, SliderThickness);
        var track = Aero2ButtonThemeTests.Part<Track>(slider, TrackName);
        var tickBar = Aero2ButtonThemeTests.Part<TickBar>(slider, TopTick);
        await Assert.That(track.Value).IsEqualTo(SelectionLast);
        await Assert.That(track.Maximum).IsEqualTo(SliderMaximum);
        await Assert.That(track.IsDirectionReversed).IsTrue();
        await Assert.That(tickBar.Maximum).IsEqualTo(SliderMaximum);
        await Assert.That(tickBar.TickFrequency).IsEqualTo(SelectionFirst);
        await Assert.That(tickBar.IsDirectionReversed).IsTrue();
        await Assert.That(tickBar.ReservedSpace).IsEqualTo(ThumbShort);
        slider.Value = SelectionFirst;
        await Assert.That(track.Value).IsEqualTo(SelectionFirst);
    }

    /// <summary>A disabled slider gives the grip of its thumb the disabled brushes.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisabledSliderGivesTheGripTheDisabledBrushes()
    {
        var slider = HostSlider(new());
        var grip = Aero2ButtonThemeTests.Part<ShapePath>(Aero2ButtonThemeTests.Part<Track>(slider, TrackName).Thumb!, GripName);
        var normal = (Aero2ButtonThemeTests.ColorOf(grip.Fill), Aero2ButtonThemeTests.ColorOf(grip.Stroke));
        slider.IsEnabled = false;
        var disabled = (Aero2ButtonThemeTests.ColorOf(grip.Fill), Aero2ButtonThemeTests.ColorOf(grip.Stroke));
        await Assert.That(normal).IsEqualTo((FaceColor, "#FFACACAC"));
        await Assert.That(disabled).IsEqualTo((FaceColor, "#FFD9D9D9"));
    }

    /// <summary>The slider draws the background of the track and the grip of the thumb, with the brushes of the theme, and nothing itself.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SliderRendersTheTrackAndTheGrip()
    {
        var slider = HostSlider(new());
        using var own = new DrawingRecorder();
        slider.RenderDrawing(own);
        var background = Aero2ButtonThemeTests.Record(Aero2ButtonThemeTests.Part<Border>(slider, BackgroundName));
        using var grip = new DrawingRecorder();
        Aero2ButtonThemeTests.Part<ShapePath>(Aero2ButtonThemeTests.Part<Track>(slider, TrackName).Thumb!, GripName).RenderDrawing(grip);
        var command = (GeometryDrawCommand)grip.Commands[0];
        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That(background.Background).IsEqualTo("#FFE7EAEA");
        await Assert.That(background.Pen).IsEqualTo("#FFD6D6D6");
        await Assert.That(Aero2ButtonThemeTests.ColorOf(command.Brush)).IsEqualTo(FaceColor);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(command.Pen?.Brush)).IsEqualTo("#FFACACAC");
    }

    /// <summary>The thumb is blue while the slider has the keyboard focus.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FocusedSliderGivesTheThumbABlueForeground()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            GC.KeepAlive(factory);
            var slider = new Slider { Width = SliderLength, Height = SliderThickness };
            var window = new Window { Content = slider };
            window.Show();
            _ = slider.ApplyTemplate();
            var thumb = Aero2ButtonThemeTests.Part<Track>(slider, TrackName).Thumb!;
            var before = thumb.Foreground;
            _ = slider.Focus();
            var focused = thumb.Foreground;
            window.Close();
            return (before, focused);
        });
        await Assert.That(result.focused).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(result.before).IsNotSameReferenceAs(Brushes.Blue);
    }

    /// <summary>While the thumb is dragged, the automatic tool tip shows the value in the precision of the slider, and the thumb gets its own tool tip back afterwards.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutomaticToolTipShowsTheValueWhileTheThumbIsDragged()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            GC.KeepAlive(factory);
            TextServices.Measurer ??= new BrowserTestTextMeasurer();
            var slider = new Slider { Width = SliderLength, Height = SliderThickness, AutoToolTipPlacement = AutoToolTipPlacement.TopLeft, AutoToolTipPrecision = 1 };
            var window = new Window { Content = slider };
            window.Show();
            LayOut(slider, SliderLength, SliderThickness);
            var thumb = Aero2ButtonThemeTests.Part<Track>(slider, TrackName).Thumb!;
            thumb.ToolTip = "own";
            thumb.DispatchPointerPressed(new(ThumbHalf, ThumbHalf));
            thumb.DispatchPointerMoved(new(ThumbHalf + 1, ThumbHalf));
            var during = thumb.ToolTip as ToolTip;
            var text = during?.Content;
            thumb.DispatchPointerReleased(new(ThumbHalf + 1, ThumbHalf));
            var after = thumb.ToolTip;
            window.Close();
            return (text, during?.IsOpen, after);
        });
        await Assert.That(result.text).IsNotNull();
        await Assert.That(result.after).IsEqualTo("own");
    }

    /// <summary>The templated slider uses its template parts for the keys: Home and End go to the ends, and a snapping slider moves to the next tick.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task KeysMoveToTheNextTick()
    {
        var slider = HostSlider(new() { IsSnapToTickEnabled = true, TickFrequency = SelectionFirst, LargeChange = SelectionFirst });
        slider.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.PageUp) { RoutedEvent = UIElement.KeyDownEvent });
        var afterPage = slider.Value;
        slider.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.End) { RoutedEvent = UIElement.KeyDownEvent });
        var atEnd = slider.Value;
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(afterPage).IsEqualTo(SelectionFirst);
        await Assert.That(atEnd).IsEqualTo(SliderMaximum);
    }

    /// <summary>Gets the geometry of the grip of the thumb.</summary>
    /// <param name="slider">The slider.</param>
    /// <returns>The path markup of the grip.</returns>
    private static string GripData(Slider slider)
    {
        var thumb = Aero2ButtonThemeTests.Part<Track>(slider, TrackName).Thumb!;
        _ = thumb.ApplyTemplate();
        return Aero2ButtonThemeTests.Part<ShapePath>(thumb, GripName).Data!.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Converts a margin from its XAML notation.</summary>
    /// <param name="margin">The margin.</param>
    /// <returns>The thickness.</returns>
    private static Thickness ThemeMargin(string margin) => (Thickness)new ThicknessConverter().ConvertFromInvariantString(margin)!;

    /// <summary>Hosts a slider of the size of the tests, which applies its theme template and lays it out.</summary>
    /// <param name="slider">The slider.</param>
    /// <returns>The same slider, laid out.</returns>
    private static Slider HostSlider(Slider slider)
    {
        _ = Aero2ButtonThemeTests.Host(slider);
        LayOut(slider, slider.Orientation == Orientation.Horizontal ? SliderLength : SliderThickness, slider.Orientation == Orientation.Horizontal ? SliderThickness : SliderLength);
        return slider;
    }

    /// <summary>Lays a slider out in a size.</summary>
    /// <param name="slider">The slider.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    private static void LayOut(Slider slider, double width, double height)
    {
        _ = slider.ApplyTemplate();
        slider.Measure(new(width, height));
        slider.Arrange(new(0, 0, width, height));
        slider.UpdateLayout();
    }
}
#endif
