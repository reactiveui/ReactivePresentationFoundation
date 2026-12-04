// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.MacOS;

namespace RPF.Platform.Tests;

/// <summary>Checks the conversion of child view rectangles from device pixels to Cocoa points.</summary>
public sealed class MacChildGeometryTests
{
    /// <summary>The height of the parent view in points.</summary>
    private const double ParentHeight = 400;

    /// <summary>The scale of a retina display.</summary>
    private const double Retina = 2;

    /// <summary>The left edge of the child in device pixels.</summary>
    private const int Left = 20;

    /// <summary>The top edge of the child in device pixels.</summary>
    private const int Top = 40;

    /// <summary>The width of the child in device pixels.</summary>
    private const int Width = 100;

    /// <summary>The height of the child in device pixels.</summary>
    private const int Height = 60;

    /// <summary>The expected left edge in points.</summary>
    private const double ExpectedLeft = 10;

    /// <summary>The expected bottom edge in points: the parent height minus the bottom of the child.</summary>
    private const double ExpectedBottom = 350;

    /// <summary>The expected width in points.</summary>
    private const double ExpectedWidth = 50;

    /// <summary>The expected height in points.</summary>
    private const double ExpectedHeight = 30;

    /// <summary>The height of a child that sits at the top left at scale one.</summary>
    private const int SmallHeight = 50;

    /// <summary>The left edge of the mask in device pixels.</summary>
    private const int MaskLeft = 10;

    /// <summary>The top edge of the mask in device pixels.</summary>
    private const int MaskTop = 20;

    /// <summary>The width of the mask in device pixels.</summary>
    private const int MaskWidth = 30;

    /// <summary>The height of the mask in device pixels.</summary>
    private const int MaskHeight = 40;

    /// <summary>The height of the child view in points.</summary>
    private const double ChildHeight = 100;

    /// <summary>The bottom edge of the mask in an unflipped child view: the height minus the bottom of the mask.</summary>
    private const double UnflippedBottom = ChildHeight - MaskTop - MaskHeight;

    /// <summary>A length in points that falls half way between two pixels at scale two.</summary>
    private const double HalfPixelPoints = 2.25;

    /// <summary>The pixels that <see cref="HalfPixelPoints"/> round to.</summary>
    private const int RoundedPixels = 5;

    /// <summary>The frame of a child flips the vertical axis and divides by the scale.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FrameFlipsTheVerticalAxisAndDividesByTheScale()
    {
        var frame = MacChildGeometry.Frame(Left, Top, Width, Height, Retina, ParentHeight);
        MacFrame expected = new(ExpectedLeft, ExpectedBottom, ExpectedWidth, ExpectedHeight);

        await Assert.That(frame).IsEqualTo(expected);
    }

    /// <summary>At scale one a child at the top left keeps its size and sits at the top of the parent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FrameAtScaleOneSitsAtTheTop()
    {
        var frame = MacChildGeometry.Frame(0, 0, Width, SmallHeight, 1, ParentHeight);
        MacFrame expected = new(0, ParentHeight - SmallHeight, Width, SmallHeight);

        await Assert.That(frame).IsEqualTo(expected);
    }

    /// <summary>The mask of a flipped view keeps y, and the mask of an unflipped view measures from the bottom.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MaskFollowsTheFlippedStateOfTheView()
    {
        var flipped = MacChildGeometry.Mask(MaskLeft, MaskTop, MaskWidth, MaskHeight, 1, ChildHeight, true);
        var unflipped = MacChildGeometry.Mask(MaskLeft, MaskTop, MaskWidth, MaskHeight, 1, ChildHeight, false);
        MacFrame expectedFlipped = new(MaskLeft, MaskTop, MaskWidth, MaskHeight);
        MacFrame expectedUnflipped = new(MaskLeft, UnflippedBottom, MaskWidth, MaskHeight);

        await Assert.That(flipped).IsEqualTo(expectedFlipped);
        await Assert.That(unflipped).IsEqualTo(expectedUnflipped);
    }

    /// <summary>Pixels round half away from zero.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PixelsRoundHalfAwayFromZero()
    {
        await Assert.That(MacChildGeometry.Pixels(HalfPixelPoints, Retina)).IsEqualTo(RoundedPixels);
        await Assert.That(MacChildGeometry.Pixels(-HalfPixelPoints, Retina)).IsEqualTo(-RoundedPixels);
    }
}
