// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;
using RPF.Platform.MacOS;

namespace RPF.Platform.Tests;

/// <summary>Checks the rules that decide what the dock tile shows for a taskbar item, which need no Cocoa APIs.</summary>
public sealed class MacDockTileTests
{
    /// <summary>The side of the tile that the geometry checks use.</summary>
    private const double TileSide = 128;

    /// <summary>The precision of floating point comparisons.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>The value that the progress checks use.</summary>
    private const double Half = 0.5;

    /// <summary>A value above the largest that a progress value can have.</summary>
    private const double TooLarge = 2;

    /// <summary>The number of margins that the track loses on its width: one on each end.</summary>
    private const double MarginCount = 2;

    /// <summary>The number of whole pixels in the pixel check.</summary>
    private const int WholePixels = 2;

    /// <summary>The largest value of a colour component.</summary>
    private const byte Full = 255;

    /// <summary>A colour component of about half the largest value.</summary>
    private const byte HalfByte = 128;

    /// <summary>The bytes of a pixel that is not changed by premultiplying.</summary>
    private static readonly byte[] OpaquePixel = [Full, Full, Full, Full];

    /// <summary>A normal and a paused progress show the value; the colour tells them apart.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NormalAndPausedShowTheValue()
    {
        var normal = MacDockProgress.From(TaskbarItemProgressState.Normal, Half);
        var paused = MacDockProgress.From(TaskbarItemProgressState.Paused, Half);
        MacDockProgress expectedNormal = new(true, Half, false, MacDockBarColor.Normal, false);
        MacDockProgress expectedPaused = new(true, Half, false, MacDockBarColor.Paused, false);

        using (Assert.Multiple())
        {
            await Assert.That(normal).IsEqualTo(expectedNormal);
            await Assert.That(paused).IsEqualTo(expectedPaused);
        }
    }

    /// <summary>An error shows the value in red and asks for the attention of the user.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ErrorIsRedAndRequestsAttention()
    {
        MacDockProgress expected = new(true, Half, false, MacDockBarColor.Error, true);

        await Assert.That(MacDockProgress.From(TaskbarItemProgressState.Error, Half)).IsEqualTo(expected);
    }

    /// <summary>An indeterminate progress fills the track with stripes and ignores the value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IndeterminateFillsTheTrackWithStripes()
    {
        MacDockProgress expected = new(true, 1, true, MacDockBarColor.Normal, false);

        await Assert.That(MacDockProgress.From(TaskbarItemProgressState.Indeterminate, Half)).IsEqualTo(expected);
    }

    /// <summary>No progress and an undefined state draw no bar.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoneAndUndefinedStatesDrawNoBar()
    {
        using (Assert.Multiple())
        {
            await Assert.That(MacDockProgress.From(TaskbarItemProgressState.None, 1).Visible).IsFalse();
            await Assert.That(MacDockProgress.From((TaskbarItemProgressState)(-1), 1).Visible).IsFalse();
        }
    }

    /// <summary>A value outside 0 to 1 is limited and NaN counts as 0.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValueIsLimited()
    {
        using (Assert.Multiple())
        {
            await Assert.That(MacDockProgress.From(TaskbarItemProgressState.Normal, double.NaN).Fraction).IsEqualTo(0);
            await Assert.That(MacDockProgress.From(TaskbarItemProgressState.Normal, -1).Fraction).IsEqualTo(0);
            await Assert.That(MacDockProgress.From(TaskbarItemProgressState.Normal, TooLarge).Fraction).IsEqualTo(1);
        }
    }

    /// <summary>The track lies along the bottom of the tile inside its margin, and the fill is the completed part of it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TrackAndFillLieInsideTheTile()
    {
        var track = MacDockGeometry.Track(TileSide);
        var fill = MacDockGeometry.Fill(track, Half);
        var empty = MacDockGeometry.Fill(track, double.NaN);

        using (Assert.Multiple())
        {
            await Assert.That(track.X).IsGreaterThan(0);
            await Assert.That(track.Y).IsGreaterThan(0);
            await Assert.That(track.Right).IsLessThan(TileSide);
            await Assert.That(track.Top).IsLessThan(TileSide);
            await Assert.That(Math.Abs((track.X * MarginCount) + track.Width - TileSide)).IsLessThan(Tolerance);
            await Assert.That(fill.X).IsEqualTo(track.X);
            await Assert.That(Math.Abs(fill.Width - (track.Width * Half))).IsLessThan(Tolerance);
            await Assert.That(empty.Width).IsEqualTo(0);
            await Assert.That(MacDockGeometry.Fill(track, TooLarge).Width).IsEqualTo(track.Width);
        }
    }

    /// <summary>The overlay is in the bottom right corner of the tile above the bar and does not leave the tile.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OverlayIsAboveTheBarAtTheRight()
    {
        var overlay = MacDockGeometry.Overlay(TileSide);
        var track = MacDockGeometry.Track(TileSide);

        using (Assert.Multiple())
        {
            await Assert.That(overlay.Y).IsGreaterThan(track.Top);
            await Assert.That(overlay.Right).IsLessThanOrEqualTo(TileSide);
            await Assert.That(overlay.Top).IsLessThanOrEqualTo(TileSide);
            await Assert.That(overlay.X).IsGreaterThan(TileSide * Half);
            await Assert.That(overlay.Width).IsEqualTo(overlay.Height);
        }
    }

    /// <summary>The stripes move by less than a period and start before the bar, so the whole bar is covered.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StripesCoverTheBarForEveryPhase()
    {
        var track = MacDockGeometry.Track(TileSide);
        var period = MacStripes.Period(track.Height);

        using (Assert.Multiple())
        {
            await Assert.That(MacStripes.Phase(0, period)).IsEqualTo(0);
            await Assert.That(MacStripes.Phase(Half, period)).IsEqualTo(period * Half);
            await Assert.That(MacStripes.Phase(1, period)).IsEqualTo(0);
            await Assert.That(MacStripes.Phase(1, 0)).IsEqualTo(0);
            foreach (var phase in new[] { 0, period * Half, period - Tolerance })
            {
                var first = MacStripes.First(track, phase);

                // The stripe before the first one ends left of the bar, and the stripe after the last one starts right of it.
                await Assert.That(first - period + (period * Half) + track.Height).IsLessThanOrEqualTo(track.X);
                await Assert.That(first + (MacStripes.Count(track) * period)).IsGreaterThanOrEqualTo(track.Right);
            }
        }
    }

    /// <summary>A count and a short text are the badge; an empty text and a sentence are not.</summary>
    /// <param name="description">The description.</param>
    /// <param name="expected">The badge, or null for none.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("3", "3")]
    [Arguments("  12  ", "12")]
    [Arguments("999999", "999999")]
    [Arguments("Done", "Done")]
    [Arguments("", null)]
    [Arguments("   ", null)]
    [Arguments("1000000", null)]
    [Arguments("Downloading file 3 of 5", null)]
    public async Task BadgeTakesCountsAndShortText(string description, string? expected) =>
        await Assert.That(MacBadgeText.From(description)).IsEqualTo(expected);

    /// <summary>The length of the badge is counted in text elements, so a combined emoji counts once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BadgeCountsTextElements()
    {
        const string family = "\U0001F468‍\U0001F469‍\U0001F467";
        var text = string.Concat(family, family, family, family, family, family);

        await Assert.That(MacBadgeText.From(text)).IsEqualTo(text);
        await Assert.That(MacBadgeText.From(text + family)).IsNull();
    }

    /// <summary>Premultiplying scales the colour by the alpha and keeps the alpha.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PremultiplyScalesTheColourByTheAlpha()
    {
        byte[] pixels = [Full, HalfByte, 0, HalfByte, Full, Full, Full, Full, 1, 1, 1];

        var result = MacPixels.Premultiply(pixels);

        using (Assert.Multiple())
        {
            await Assert.That(result.Length).IsEqualTo(MacPixels.BytesPerPixel * WholePixels);
            await Assert.That(result[0]).IsEqualTo(HalfByte);
            await Assert.That(result[1]).IsEqualTo((byte)(HalfByte * HalfByte / Full));
            await Assert.That(result[2]).IsEqualTo((byte)0);
            await Assert.That(result[3]).IsEqualTo(HalfByte);
            await Assert.That(result.AsSpan(MacPixels.BytesPerPixel, MacPixels.BytesPerPixel).ToArray()).IsEquivalentTo(OpaquePixel);
        }
    }
}
