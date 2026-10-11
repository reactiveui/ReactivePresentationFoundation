// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the track: its defaults, part order, the slider and scroll bar layouts, and the value conversions of WPF's track.</summary>
public sealed class TrackTests
{
    /// <summary>The number of parts in a track.</summary>
    private const int PartCount = 3;

    /// <summary>The track length used by the layout probes.</summary>
    private const double TrackLength = 100;

    /// <summary>The cross-axis size used by the layout probes.</summary>
    private const double CrossSize = 10;

    /// <summary>The range maximum used by the layout probes.</summary>
    private const double RangeMaximum = 100;

    /// <summary>The value and viewport size of the scroll bar probes, a quarter of the range.</summary>
    private const double Quarter = 25;

    /// <summary>The thumb length the viewport share gives: 100 * 25 / (100 + 25).</summary>
    private const double ScrollThumbLength = 20;

    /// <summary>The length of the thumb of the slider probes.</summary>
    private const double SliderThumbLength = 10;

    /// <summary>The value of the slider probes, half of the range.</summary>
    private const double Half = 50;

    /// <summary>The index of the last part.</summary>
    private const int LastIndex = 2;

    /// <summary>The divisor that halves a length.</summary>
    private const double Halving = 2;

    /// <summary>The length of the decrease button of the scroll bar probes: a quarter of the 80 pixels the thumb leaves.</summary>
    private const double ButtonLength = 20;

    /// <summary>The length of the increase button of the scroll bar probes.</summary>
    private const double IncreaseLength = 60;

    /// <summary>A range far larger than the track.</summary>
    private const double LargeRange = 1000;

    /// <summary>A distance along the track.</summary>
    private const double Distance = 8;

    /// <summary>The value change the distance makes, at 1.25 of the range per pixel.</summary>
    private const double DistanceValue = 10;

    /// <summary>A point 40 pixels below the center of the thumb.</summary>
    private const double PointBelow = 70;

    /// <summary>The value whose thumb is centered on that point.</summary>
    private const double PointValue = 75;

    /// <summary>The maximum of the templated scroll bar.</summary>
    private const double BarMaximum = 10;

    /// <summary>The value of the templated scroll bar.</summary>
    private const double BarValue = 4;

    /// <summary>The viewport size of the templated scroll bar.</summary>
    private const double BarViewport = 2;

    /// <summary>The value the templated scroll bar moves to.</summary>
    private const double BarNewValue = 6;

    /// <summary>The track has WPF's defaults: horizontal, range 0 to 1, no viewport size, not reversed, and no parts.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultsMatchWpf()
    {
        var track = new Track();
        await Assert.That(track.Orientation).IsEqualTo(Orientation.Horizontal);
        await Assert.That(track.Maximum).IsEqualTo(1.0);
        await Assert.That(track.Minimum).IsEqualTo(0.0);
        await Assert.That(double.IsNaN(track.ViewportSize)).IsTrue();
        await Assert.That(track.IsDirectionReversed).IsFalse();
        await Assert.That(VisualTreeHelper.GetChildrenCount(track)).IsEqualTo(0);
        await Assert.That(Track.MinimumProperty).IsSameReferenceAs(RangeBase.MinimumProperty);
        await Assert.That(Track.ValueProperty).IsSameReferenceAs(RangeBase.ValueProperty);
    }

    /// <summary>Parts are visual children in the order they were set, and a replaced part keeps the order of the others.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PartsAreVisualChildrenInTheOrderTheyWereSet()
    {
        var decrease = new RepeatButton();
        var thumb = new Thumb();
        var increase = new RepeatButton();
        var track = new Track { Thumb = thumb, DecreaseRepeatButton = decrease, IncreaseRepeatButton = increase };
        var initial = (VisualTreeHelper.GetChild(track, 0), VisualTreeHelper.GetChild(track, 1), VisualTreeHelper.GetChild(track, LastIndex));
        var replacement = new Thumb();
        track.Thumb = replacement;

        await Assert.That(VisualTreeHelper.GetChildrenCount(track)).IsEqualTo(PartCount);
        await Assert.That(initial).IsEqualTo(((DependencyObject)thumb, (DependencyObject)decrease, (DependencyObject)increase));
        await Assert.That(VisualTreeHelper.GetChild(track, 0)).IsSameReferenceAs(decrease);
        await Assert.That(VisualTreeHelper.GetChild(track, 1)).IsSameReferenceAs(increase);
        await Assert.That(VisualTreeHelper.GetChild(track, LastIndex)).IsSameReferenceAs(replacement);
        await Assert.That(VisualTreeHelper.GetParent(thumb)).IsNull();
    }

    /// <summary>The same repeat button cannot be both the decrease and the increase button.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SameButtonOnBothSidesThrows()
    {
        var button = new RepeatButton();
        var track = new Track { DecreaseRepeatButton = button };
        await Assert.That(() => track.IncreaseRepeatButton = button).Throws<NotSupportedException>();
    }

    /// <summary>Without a viewport size the thumb keeps its desired length and splits the rest of the track by the value, as a slider.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SliderLayoutKeepsTheThumbLength()
    {
        var (track, decrease, thumb, increase) = Create();
        track.Value = Half;
        thumb.Width = SliderThumbLength;
        Layout(track, TrackLength + SliderThumbLength, CrossSize);

        await Assert.That(Slot(decrease)).IsEqualTo(new(0, 0, Half, CrossSize));
        await Assert.That(Slot(thumb)).IsEqualTo(new(Half, 0, SliderThumbLength, CrossSize));
        await Assert.That(Slot(increase)).IsEqualTo(new(Half + SliderThumbLength, 0, Half, CrossSize));
        await Assert.That(track.DesiredSize).IsEqualTo(new(SliderThumbLength, 0));
    }

    /// <summary>With a viewport size the thumb shows the viewport's share of the extent, and the track wants no length.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ScrollBarLayoutSizesTheThumbByTheViewport()
    {
        var (track, decrease, thumb, increase) = Create();
        track.Value = Quarter;
        track.ViewportSize = Quarter;
        Layout(track, TrackLength, CrossSize);

        await Assert.That(Slot(decrease)).IsEqualTo(new(0, 0, ButtonLength, CrossSize));
        await Assert.That(Slot(thumb)).IsEqualTo(new(ButtonLength, 0, ScrollThumbLength, CrossSize));
        await Assert.That(Slot(increase)).IsEqualTo(new(ButtonLength + ScrollThumbLength, 0, IncreaseLength, CrossSize));
        await Assert.That(track.DesiredSize.Width).IsEqualTo(0.0);
    }

    /// <summary>A vertical track puts the increase button on top; reversed, as in a scroll bar, the decrease button is on top.</summary>
    /// <param name="reversed">Whether the direction is reversed.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task VerticalTrackPutsTheIncreaseButtonOnTopUnlessReversed(bool reversed)
    {
        var (track, decrease, thumb, increase) = Create();
        track.Orientation = Orientation.Vertical;
        track.IsDirectionReversed = reversed;
        track.Value = Quarter;
        track.ViewportSize = Quarter;
        Layout(track, CrossSize, TrackLength);

        // 80 pixels remain for the buttons; the value is a quarter of the range, so the decrease button gets 20 of them.
        var expected = reversed
            ? (new Rect(0, 0, CrossSize, ButtonLength), new Rect(0, ButtonLength, CrossSize, ScrollThumbLength), new Rect(0, ButtonLength + ScrollThumbLength, CrossSize, IncreaseLength))
            : (new Rect(0, TrackLength - ButtonLength, CrossSize, ButtonLength), new Rect(0, IncreaseLength, CrossSize, ScrollThumbLength), new Rect(0, 0, CrossSize, IncreaseLength));
        await Assert.That((Slot(decrease), Slot(thumb), Slot(increase))).IsEqualTo(expected);
    }

    /// <summary>The thumb is never shorter than half a scroll bar button, rounded down: 8 for the 17 pixel button.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ScrollBarThumbHasAMinimumLength()
    {
        var (track, _, thumb, _) = Create();
        track.Maximum = LargeRange;
        track.ViewportSize = 1;
        Layout(track, TrackLength, CrossSize);

        await Assert.That(thumb.RenderSize.Width).IsEqualTo(Math.Floor(SystemParameters.HorizontalScrollBarButtonWidth / Halving));
    }

    /// <summary>A track with nothing to scroll hides itself and leaves its parts unarranged; content to scroll shows it again.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ScrollBarTrackHidesWhenThereIsNothingToScroll()
    {
        var (track, _, _, _) = Create();
        track.Maximum = 0;
        track.ViewportSize = Quarter;
        Layout(track, TrackLength, CrossSize);
        var hidden = track.Visibility;
        track.Maximum = RangeMaximum;
        Layout(track, TrackLength, CrossSize);

        await Assert.That(hidden).IsEqualTo(Visibility.Hidden);
        await Assert.That(track.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(double.IsNaN(new Track().ValueFromDistance(1, 1))).IsTrue();
    }

    /// <summary>A distance converts to a value change by the range per pixel; vertical distances count upwards unless reversed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValueFromDistanceUsesTheRangePerPixel()
    {
        var (horizontal, _, _, _) = Create();
        horizontal.ViewportSize = Quarter;
        Layout(horizontal, TrackLength, CrossSize);
        var (vertical, _, _, _) = Create();
        vertical.Orientation = Orientation.Vertical;
        vertical.ViewportSize = Quarter;
        Layout(vertical, CrossSize, TrackLength);
        var normal = vertical.ValueFromDistance(0, Distance);
        vertical.IsDirectionReversed = true;

        // The range of 100 maps to the 80 pixels the thumb can move: 1.25 per pixel.
        await Assert.That(horizontal.ValueFromDistance(Distance, TrackLength)).IsEqualTo(DistanceValue);
        await Assert.That(normal).IsEqualTo(-DistanceValue);
        await Assert.That(vertical.ValueFromDistance(TrackLength, Distance)).IsEqualTo(DistanceValue);
    }

    /// <summary>A point converts to the value whose thumb is centered on it, limited to the range.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValueFromPointCentersTheThumbOnThePoint()
    {
        var (track, _, _, _) = Create();
        track.Orientation = Orientation.Vertical;
        track.IsDirectionReversed = true;
        track.Value = Quarter;
        track.ViewportSize = Quarter;
        Layout(track, CrossSize, TrackLength);

        // The thumb is centered at 30; 40 pixels below it is 50 more of the value.
        await Assert.That(track.ValueFromPoint(new(CrossSize / Halving, PointBelow))).IsEqualTo(PointValue);
        await Assert.That(track.ValueFromPoint(new(CrossSize / Halving, LargeRange))).IsEqualTo(RangeMaximum);
        await Assert.That(track.ValueFromPoint(new(CrossSize / Halving, -LargeRange))).IsEqualTo(0.0);
    }

    /// <summary>A track in the template of a scroll bar takes its range, value, viewport size and orientation from the scroll bar.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TrackInAScrollBarTemplateFollowsTheScrollBar()
    {
        var scrollBar = new ScrollBar
        {
            Orientation = Orientation.Horizontal,
            Maximum = BarMaximum,
            Value = BarValue,
            ViewportSize = BarViewport,
            Template = new(typeof(ScrollBar)) { Factory = CreateTrackPart },
        };
        _ = scrollBar.ApplyTemplate();
        scrollBar.Measure(new(TrackLength, CrossSize));
        var track = scrollBar.Track!;
        var bound = (track.Maximum, track.Value, track.ViewportSize, track.Orientation, track.IsDirectionReversed);
        scrollBar.Value = BarNewValue;

        await Assert.That(bound).IsEqualTo((BarMaximum, BarValue, BarViewport, Orientation.Horizontal, true));
        await Assert.That(track.Value).IsEqualTo(BarNewValue);
    }

    /// <summary>Builds the tree of a scroll bar template: a reversed track named as the track part.</summary>
    /// <param name="owner">The scroll bar.</param>
    /// <returns>The track.</returns>
    private static Track CreateTrackPart(Control owner)
    {
        var track = new Track { Name = "PART_Track", IsDirectionReversed = true };
        var names = new NameScope();
        NameScope.SetNameScope(track, names);
        names.RegisterName(track.Name, track);
        return track;
    }

    /// <summary>Creates a track with its three parts and a range of 0 to 100.</summary>
    /// <returns>The track and its parts.</returns>
    private static (Track Track, RepeatButton Decrease, Thumb Thumb, RepeatButton Increase) Create()
    {
        var decrease = new RepeatButton();
        var thumb = new Thumb { OverridesDefaultStyle = true };
        var increase = new RepeatButton();
        var track = new Track { Maximum = RangeMaximum, DecreaseRepeatButton = decrease, Thumb = thumb, IncreaseRepeatButton = increase };
        return (track, decrease, thumb, increase);
    }

    /// <summary>Measures and arranges a track.</summary>
    /// <param name="track">The track.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    private static void Layout(Track track, double width, double height)
    {
        track.Measure(new(width, height));
        track.Arrange(new(0, 0, width, height));
    }

    /// <summary>Gets the rectangle a part was arranged in, in the coordinates of the track.</summary>
    /// <param name="part">The part.</param>
    /// <returns>The rectangle.</returns>
    private static Rect Slot(UIElement part)
    {
        var offset = VisualTreeHelper.GetOffset(part);
        return new(offset.X, offset.Y, part.RenderSize.Width, part.RenderSize.Height);
    }
}
