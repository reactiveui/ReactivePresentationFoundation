// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Tests the order of cropping, scaling and rotation that <see cref="BitmapImage"/> applies to a decoded frame, which follows WPF.</summary>
public sealed class BitmapDecodeTransformTests
{
    /// <summary>The width of the wide source.</summary>
    private const int Wide = 4;

    /// <summary>The height of the wide source.</summary>
    private const int Short = 2;

    /// <summary>The decode width of the rotation test.</summary>
    private const int DecodeWidth = 8;

    /// <summary>The side of the cut in the cropping test.</summary>
    private const int Cut = 2;

    /// <summary>The offset of the cut.</summary>
    private const int CutX = 1;

    /// <summary>The width of the aspect ratio source.</summary>
    private const int SourceWidth = 7;

    /// <summary>The height of the aspect ratio source.</summary>
    private const int SourceHeight = 3;

    /// <summary>The decode height of the aspect ratio test.</summary>
    private const int DecodeHeight = 2;

    /// <summary>The width that truncation gives.</summary>
    private const int ExpectedWidth = 4;

    /// <summary>The pixels of the rotation test.</summary>
    private const string Pair = "1 1 1 255 2 2 2 255";

    /// <summary>The decode size applies before the rotation, so a rotated image swaps the scaled sides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecodeSizeApplesBeforeRotation()
    {
        BitmapSource result = BitmapDecodeTransform.Apply(Create(Wide, Short), Int32Rect.Empty, Rotation.Rotate90, DecodeWidth, 0);
        await Assert.That(result.PixelWidth).IsEqualTo(DecodeWidth / Short);
        await Assert.That(result.PixelHeight).IsEqualTo(DecodeWidth);
    }

    /// <summary>A missing side keeps the aspect ratio with integer truncation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingSideTruncatesTheAspectRatio()
    {
        BitmapSource result = BitmapDecodeTransform.Apply(Create(SourceWidth, SourceHeight), Int32Rect.Empty, Rotation.Rotate0, 0, DecodeHeight);
        await Assert.That(result.PixelWidth).IsEqualTo(ExpectedWidth);
        await Assert.That(result.PixelHeight).IsEqualTo(DecodeHeight);
    }

    /// <summary>The source rectangle is cut first and the decode size applies to the cut.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecodeSizeAppliesToTheSourceRectangle()
    {
        BitmapSource result = BitmapDecodeTransform.Apply(Create(Wide, Short), new(CutX, 0, Cut, Cut), Rotation.Rotate0, Wide, 0);
        await Assert.That(result.PixelWidth).IsEqualTo(Wide);
        await Assert.That(result.PixelHeight).IsEqualTo(Wide);
    }

    /// <summary>Rotating by ninety degrees turns the image clockwise.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RotationTurnsClockwise()
    {
        var source = PixelFormatTestData.Create(PixelFormats.Bgra32, (Short, 1), PixelFormatTestData.Bytes(Pair));
        BitmapSource result = BitmapDecodeTransform.Apply(source, Int32Rect.Empty, Rotation.Rotate90, 0, 0);
        await Assert.That(result.PixelWidth).IsEqualTo(1);
        await Assert.That(result.PixelHeight).IsEqualTo(Short);
        await Assert.That(PixelFormatTestData.Matches(PixelFormatTestData.Copy(result), Pair)).IsTrue();
    }

    /// <summary>Creates a BGRA bitmap whose pixels are all different.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>The bitmap.</returns>
    private static BitmapSource Create(int width, int height) =>
        PixelFormatTestData.Create(PixelFormats.Bgra32, (width, height), PixelFormatTestData.Pattern(width * height * sizeof(int), 0));
}
