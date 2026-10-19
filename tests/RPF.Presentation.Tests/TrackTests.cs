// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies track part ordering and the arrangement of the decrease, thumb and increase parts along the range.</summary>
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

    /// <summary>The value used by the layout probe, one quarter of the range.</summary>
    private const double QuarterValue = 25;

    /// <summary>The value used by the middle probe.</summary>
    private const double HalfValue = 50;

    /// <summary>The viewport size used by the thumb length probe.</summary>
    private const double ViewportSize = 25;

    /// <summary>The thumb length the viewport share should produce.</summary>
    private const double ExpectedThumbLength = 20;

    /// <summary>The track is horizontal and has no parts by default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IsHorizontalWithoutPartsByDefault()
    {
        var track = new Track();
        await Assert.That(track.Orientation).IsEqualTo(Orientation.Horizontal);
        await Assert.That(track.Thumb).IsNull();
        await Assert.That(track.DecreaseRepeatButton).IsNull();
        await Assert.That(track.IncreaseRepeatButton).IsNull();
        await Assert.That(track.VisualChildren.Count).IsEqualTo(0);
    }

    /// <summary>Parts are exposed as visual children in decrease, thumb, increase order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExposesPartsInLayoutOrder()
    {
        var decrease = new RepeatButton();
        var thumb = new Thumb();
        var increase = new RepeatButton();
        var track = new Track { DecreaseRepeatButton = decrease, Thumb = thumb, IncreaseRepeatButton = increase };
        await Assert.That(track.VisualChildren.Count).IsEqualTo(PartCount);
        await Assert.That(track.VisualChildren[0]).IsSameReferenceAs(decrease);
        await Assert.That(track.VisualChildren[1]).IsSameReferenceAs(thumb);
        await Assert.That(track.VisualChildren[2]).IsSameReferenceAs(increase);
    }

    /// <summary>The thumb splits the track before and after the value position.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PositionsThumbByValueWithinRange()
    {
        var decrease = new RepeatButton();
        var thumb = new Thumb();
        var increase = new RepeatButton();
        var track = CreateTrack(decrease, thumb, increase);
        track.Value = QuarterValue;
        track.Measure(new(TrackLength, CrossSize));
        track.Arrange(new(0, 0, TrackLength, CrossSize));
        await Assert.That(decrease.RenderSize.Width).IsEqualTo(QuarterValue / RangeMaximum * TrackLength);
        await Assert.That(increase.RenderSize.Width).IsEqualTo(TrackLength - (QuarterValue / RangeMaximum * TrackLength) - thumb.RenderSize.Width);
    }

    /// <summary>A reversed track places the thumb from the opposite end.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReversedDirectionMirrorsThumbPosition()
    {
        var decrease = new RepeatButton();
        var thumb = new Thumb();
        var increase = new RepeatButton();
        var track = CreateTrack(decrease, thumb, increase);
        track.IsDirectionReversed = true;
        track.Value = QuarterValue;
        track.Measure(new(TrackLength, CrossSize));
        track.Arrange(new(0, 0, TrackLength, CrossSize));
        await Assert.That(decrease.RenderSize.Width).IsEqualTo((RangeMaximum - QuarterValue) / RangeMaximum * TrackLength);
    }

    /// <summary>The viewport size sets the thumb length as its share of the total range.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ViewportSizeSetsThumbLength()
    {
        var decrease = new RepeatButton();
        var thumb = new Thumb();
        var increase = new RepeatButton();
        var track = CreateTrack(decrease, thumb, increase);
        track.ViewportSize = ViewportSize;
        track.Measure(new(TrackLength, CrossSize));
        track.Arrange(new(0, 0, TrackLength, CrossSize));
        await Assert.That(thumb.RenderSize.Width).IsEqualTo(ExpectedThumbLength);
    }

    /// <summary>A vertical track lays its parts out along the height.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task VerticalTrackArrangesAlongHeight()
    {
        var decrease = new RepeatButton();
        var thumb = new Thumb();
        var increase = new RepeatButton();
        var track = CreateTrack(decrease, thumb, increase);
        track.Orientation = Orientation.Vertical;
        track.Value = HalfValue;
        track.Measure(new(CrossSize, TrackLength));
        track.Arrange(new(0, 0, CrossSize, TrackLength));
        await Assert.That(decrease.RenderSize.Height).IsEqualTo(HalfValue / RangeMaximum * TrackLength);
    }

    /// <summary>Creates a track with the three parts set and the default range.</summary>
    /// <param name="decrease">The decrease repeat button.</param>
    /// <param name="thumb">The thumb.</param>
    /// <param name="increase">The increase repeat button.</param>
    /// <returns>The configured track.</returns>
    private static Track CreateTrack(RepeatButton decrease, Thumb thumb, RepeatButton increase) => new()
    {
        Maximum = RangeMaximum,
        DecreaseRepeatButton = decrease,
        Thumb = thumb,
        IncreaseRepeatButton = increase,
    };
}
