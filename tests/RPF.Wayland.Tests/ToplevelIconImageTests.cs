// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland.Tests;

/// <summary>Checks how an icon image becomes the square premultiplied buffers that the xdg-toplevel-icon-v1 protocol accepts.</summary>
public sealed class ToplevelIconImageTests
{
    /// <summary>The bytes in one pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The side of the square buffer that the rendering checks fill.</summary>
    private const int Side = 4;

    /// <summary>The largest side of an icon buffer.</summary>
    private const int MaximumSide = 512;

    /// <summary>A size larger than any buffer the client sends.</summary>
    private const int HugeSide = 4096;

    /// <summary>An announced side.</summary>
    private const int SmallAnnounced = 48;

    /// <summary>Another announced side.</summary>
    private const int LargeAnnounced = 64;

    /// <summary>The value of an opaque alpha or a full color byte.</summary>
    private const byte Full = 255;

    /// <summary>The alpha of the half transparent pixel.</summary>
    private const byte Half = 128;

    /// <summary>The width of the wide image.</summary>
    private const int WideWidth = 2;

    /// <summary>The number of announced sizes that one icon carries at most.</summary>
    private const int ManySizes = 20;

    /// <summary>The offset of the blue byte.</summary>
    private const int Blue = 0;

    /// <summary>The offset of the red byte.</summary>
    private const int Red = 2;

    /// <summary>The offset of the alpha byte.</summary>
    private const int Alpha = 3;

    /// <summary>The announced sizes are used, without duplicates and without unusable values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AnnouncedSizesAreUsedWithoutDuplicatesOrUnusableValues()
    {
        var sides = WaylandIconImage.ChooseSides([SmallAnnounced, 0, SmallAnnounced, -1, LargeAnnounced], 1, 1);

        await Assert.That(sides).IsEquivalentTo([SmallAnnounced, LargeAnnounced]);
    }

    /// <summary>An icon carries at most the supported number of sizes, each no larger than the supported side.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SizesAreLimitedInCountAndSide()
    {
        var announced = new List<int>();
        for (var index = 1; index <= ManySizes; index++)
        {
            announced.Add(index);
        }

        var many = WaylandIconImage.ChooseSides(announced, 1, 1);
        var huge = WaylandIconImage.ChooseSides([HugeSide], 1, 1);

        await Assert.That(many.Count).IsEqualTo(WaylandIconImage.MaximumSizes);
        await Assert.That(huge).IsEquivalentTo([MaximumSide]);
    }

    /// <summary>Without announced sizes the icon has one buffer of the side of the image.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WithoutAnnouncedSizesTheImageSideIsUsed()
    {
        var sides = WaylandIconImage.ChooseSides([], SmallAnnounced, LargeAnnounced);
        var capped = WaylandIconImage.ChooseSides([], HugeSide, 1);

        await Assert.That(sides).IsEquivalentTo([LargeAnnounced]);
        await Assert.That(capped).IsEquivalentTo([MaximumSide]);
    }

    /// <summary>A wide image is centered in the square with transparent bars, and its pixels are premultiplied.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WideImageIsCenteredAndPremultiplied()
    {
        byte[] bgra = [0, 0, Full, Full, Full, 0, 0, Half];
        var square = new byte[Side * Side * BytesPerPixel];

        WaylandIconImage.RenderSquare(WideWidth, 1, bgra, Side, square);

        await Assert.That(square.AsSpan(0, Side * BytesPerPixel).ToArray()).IsEquivalentTo(new byte[Side * BytesPerPixel]);
        await Assert.That(square.AsSpan((Side * Side * BytesPerPixel) - (Side * BytesPerPixel)).ToArray()).IsEquivalentTo(new byte[Side * BytesPerPixel]);
        const int Row = Side * BytesPerPixel;
        await Assert.That(square[Row + Red]).IsEqualTo(Full);
        await Assert.That(square[Row + Alpha]).IsEqualTo(Full);
        const int Right = Row + ((Side - 1) * BytesPerPixel);
        await Assert.That(square[Right + Blue]).IsEqualTo(Half);
        await Assert.That(square[Right + Alpha]).IsEqualTo(Half);
    }

    /// <summary>Scaling down averages the covered pixels instead of dropping them.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ScalingDownAveragesTheCoveredPixels()
    {
        byte[] bgra = [Full, Full, Full, Full, 0, 0, 0, Full];
        var square = new byte[BytesPerPixel];

        WaylandIconImage.RenderSquare(WideWidth, 1, bgra, 1, square);

        await Assert.That(square[Blue]).IsEqualTo(Half);
        await Assert.That(square[Alpha]).IsEqualTo(Full);
    }
}
