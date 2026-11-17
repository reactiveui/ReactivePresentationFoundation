// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies keyboard, pointer, layout, and two-way slider bindings.</summary>
public sealed class SliderTests
{
    /// <summary>The horizontal track length.</summary>
    private const double TrackLength = 100;

    /// <summary>The slider cross-axis extent.</summary>
    private const double CrossExtent = 20;

    /// <summary>The starting thumb center.</summary>
    private const double StartCenter = 6;

    /// <summary>The ending thumb center.</summary>
    private const double EndCenter = 94;

    /// <summary>The cross-axis center and default maximum.</summary>
    private const double CrossCenter = 10;

    /// <summary>The binding's initial value.</summary>
    private const double InitialValue = 4;

    /// <summary>The value after one Right key: the initial value plus the small change of 0.1 a slider takes from RangeBase.</summary>
    private const double EditedValue = InitialValue + 0.1;

    /// <summary>The later source value.</summary>
    private const double LaterValue = 7;

    /// <summary>The page increment used by a track click.</summary>
    private const double PageIncrement = 3;

    /// <summary>The track click coordinate.</summary>
    private const double TrackClick = 90;

    /// <summary>The name of the track of the template.</summary>
    private const string TrackName = "PART_Track";

    /// <summary>Where the tests grab the thumb.</summary>
    private const double ThumbGrab = 5;

    /// <summary>The distance the thumb travels from one end of the track to the other.</summary>
    private const double FullTravel = 89;

    /// <summary>The divisor that halves a distance.</summary>
    private const double HalfDivisor = 2;

    /// <summary>The position along the track of the center of the thumb at the start.</summary>
    private const double FirstThumbCenter = 5.5;

    /// <summary>The position along the track of the center of the thumb at the end.</summary>
    private const double LastThumbCenter = 94.5;

    /// <summary>The extent of the border behind the track along the track: its borders and its margins.</summary>
    private const double TrackBackgroundExtent = 12;

    /// <summary>The extent of the thumb across the track.</summary>
    private const double ThumbLong = 18;

    /// <summary>The layout constraint.</summary>
    private const double AvailableExtent = 200;

    /// <summary>The template width.</summary>
    private const double TemplateWidth = 35;

    /// <summary>The template height.</summary>
    private const double TemplateHeight = 25;

    /// <summary>Applies directional, page, endpoint, and unrecognized keyboard input.</summary>
    /// <param name="key">The key identity.</param>
    /// <param name="reversed">Whether the increasing direction is reversed.</param>
    /// <param name="expected">The resulting bounded value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Right", false, 5.0)]
    [Arguments("Left", false, 1.0)]
    [Arguments("Up", false, 5.0)]
    [Arguments("Down", false, 1.0)]
    [Arguments("PageUp", false, 7.0)]
    [Arguments("PageDown", false, 0.0)]
    [Arguments("Home", false, 0.0)]
    [Arguments("End", false, 10.0)]
    [Arguments("Space", false, 3.0)]
    [Arguments("Right", true, 1.0)]
    [Arguments("Left", true, 5.0)]
    public async Task KeyboardInputAppliesBoundedIncrement(string key, bool reversed, double expected)
    {
        const double Initial = 3;
        const double Small = 2;
        const double Large = 4;
        var slider = new Slider { Value = Initial, SmallChange = Small, LargeChange = Large, IsDirectionReversed = reversed };
        var input = new System.Windows.Input.KeyEventArgs(Enum.Parse<System.Windows.Input.Key>(key)) { RoutedEvent = UIElement.KeyDownEvent };
        slider.RaiseEvent(input);
        var value = slider.Value;
        var handled = input.Handled;
        await Assert.That(value).IsEqualTo(expected);
        await Assert.That(handled).IsEqualTo(key != "Space");
    }

    /// <summary>Does not edit a disabled control or input already handled by a child.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisabledAndHandledInputPreserveValue()
    {
        var slider = new Slider { Value = InitialValue, IsEnabled = false };
        slider.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Right) { RoutedEvent = UIElement.KeyDownEvent });
        var disabled = slider.Value;
        slider.IsEnabled = true;
        slider.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Right) { RoutedEvent = UIElement.KeyDownEvent, Handled = true });
        var handled = slider.Value;
        await Assert.That(disabled).IsEqualTo(InitialValue);
        await Assert.That(handled).IsEqualTo(InitialValue);
    }

    /// <summary>Dragging the thumb of the template moves the value, and the value stops following the pointer after the release.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThumbDragStopsAfterRelease()
    {
        var slider = HostSlider(new());
        var thumb = Aero2ButtonThemeTests.Part<Track>(slider, TrackName).Thumb!;
        thumb.DispatchPointerPressed(new(ThumbGrab, CrossCenter));
        thumb.DispatchPointerMoved(new(ThumbGrab + FullTravel, CrossCenter));
        var dragged = slider.Value;
        thumb.DispatchPointerReleased(new(ThumbGrab + FullTravel, CrossCenter));
        thumb.DispatchPointerMoved(new(ThumbGrab, CrossCenter));
        var released = slider.Value;
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(dragged).IsEqualTo(CrossCenter);
        await Assert.That(released).IsEqualTo(CrossCenter);
    }

    /// <summary>A drag moves the value by the part of the range that the distance of the thumb is of the track, wherever the thumb was grabbed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThumbDragMovesTheValueByTheDistance()
    {
        var slider = HostSlider(new());
        var thumb = Aero2ButtonThemeTests.Part<Track>(slider, TrackName).Thumb!;
        thumb.DispatchPointerPressed(new(ThumbGrab, CrossCenter));
        thumb.DispatchPointerMoved(new(ThumbGrab, CrossCenter));
        var stationary = slider.Value;
        thumb.DispatchPointerMoved(new(ThumbGrab + (FullTravel / HalfDivisor), CrossCenter));
        var dragged = slider.Value;
        thumb.DispatchPointerReleased(new(ThumbGrab + (FullTravel / HalfDivisor), CrossCenter));
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(stationary).IsEqualTo(0);
        await Assert.That(dragged).IsEqualTo(CrossCenter / HalfDivisor);
    }

    /// <summary>Keyboard edits preserve a default two-way binding.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeyboardEditUpdatesSourceAndPreservesBinding()
    {
        var source = new Slider { Value = InitialValue };
        var target = new Slider();
        using var expression = target.SetBinding(RangeBase.ValueProperty, new Binding(nameof(Slider.Value)) { Source = source });
        target.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Right) { RoutedEvent = UIElement.KeyDownEvent });
        var edited = source.Value;
        source.Value = LaterValue;
        var refreshed = target.Value;
        await Assert.That(edited).IsEqualTo(EditedValue);
        await Assert.That(refreshed).IsEqualTo(LaterValue);
    }

    /// <summary>With move to point enabled, a click moves the thumb to the point along the track, for both orientations and for a reversed direction, and a disabled slider ignores it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MoveToPointFollowsTheClickedPoint()
    {
        var slider = HostSlider(new() { IsMoveToPointEnabled = true });
        slider.DispatchPointerPressed(new(LastThumbCenter, CrossCenter));
        var horizontal = slider.Value;
        slider.IsDirectionReversed = true;
        LayOut(slider, TrackLength, CrossExtent);
        slider.DispatchPointerPressed(new(LastThumbCenter, CrossCenter));
        var reversed = slider.Value;
        slider.IsDirectionReversed = false;
        slider.Orientation = Orientation.Vertical;
        LayOut(slider, CrossExtent, TrackLength);
        slider.DispatchPointerPressed(new(CrossCenter, FirstThumbCenter));
        var vertical = slider.Value;
        slider.IsEnabled = false;
        slider.DispatchPointerPressed(new(CrossCenter, LastThumbCenter));
        var disabled = slider.Value;
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(horizontal).IsEqualTo(CrossCenter);
        await Assert.That(reversed).IsEqualTo(0);
        await Assert.That(vertical).IsEqualTo(CrossCenter);
        await Assert.That(disabled).IsEqualTo(CrossCenter);
    }

    /// <summary>A click on the page button of the track runs the large change command, unless move to point is enabled.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TrackClickUsesLargeChange()
    {
        var slider = HostSlider(new() { LargeChange = PageIncrement });
        var increase = Aero2ButtonThemeTests.Part<Track>(slider, TrackName).IncreaseRepeatButton!;
        increase.DispatchPointerPressed(new(1, 1));
        increase.DispatchPointerReleased(new(1, 1));
        var value = slider.Value;
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(value).IsEqualTo(PageIncrement);
    }

    /// <summary>The slider measures what its template needs: the border behind the track along the main axis and the thumb across it, for each orientation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MeasureUsesTheThumbOfTheTemplate()
    {
        var slider = Aero2ButtonThemeTests.Host(new Slider());
        slider.Measure(new(AvailableExtent, AvailableExtent));
        var horizontal = slider.DesiredSize;
        slider.Orientation = Orientation.Vertical;
        _ = slider.ApplyTemplate();
        slider.Measure(new(AvailableExtent, AvailableExtent));
        var vertical = slider.DesiredSize;
        slider.Template = new ControlTemplate { Factory = static _ => new Border { Width = TemplateWidth, Height = TemplateHeight } };
        slider.Measure(new(AvailableExtent, AvailableExtent));
        var templateSize = slider.DesiredSize;
        await Assert.That(horizontal).IsEqualTo(new(TrackBackgroundExtent, ThumbLong));
        await Assert.That(vertical).IsEqualTo(new(ThumbLong, TrackBackgroundExtent));
        await Assert.That(templateSize.Width).IsEqualTo(TemplateWidth);
        await Assert.That(templateSize.Height).IsEqualTo(TemplateHeight);
    }

    /// <summary>Hosts a slider of the size of the tests, which applies its theme template and lays it out.</summary>
    /// <param name="slider">The slider.</param>
    /// <returns>The same slider, laid out.</returns>
    private static Slider HostSlider(Slider slider)
    {
        _ = Aero2ButtonThemeTests.Host(slider);
        LayOut(slider, TrackLength, CrossExtent);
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
