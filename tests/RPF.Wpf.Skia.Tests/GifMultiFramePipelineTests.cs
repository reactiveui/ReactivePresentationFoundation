// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks the host's multi-frame bitmap snapshot contract.</summary>
public sealed class GifMultiFramePipelineTests
{
    /// <summary>Three independent 1x1 GIF image rectangles.</summary>
    private const string Gif = "R0lGODlhAgABAIAAAP8AAAAA/yH5BAQAAAAALAAAAAABAAEAAAICRAEAIfkECQAAAAAsAQAAAAEAAQAAAgJMAQAh+QQBAAAAACwAAAAAAQABAAACAkQBADs=";

    /// <summary>Each frame exports its own pixels rather than replaying frame zero.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EncodedSnapshotsRetainTheirOwnFrame()
    {
        var decoder = new SkiaImageDecoder();
        var frames = decoder.DecodeFrames(Convert.FromBase64String(Gif), BitmapCreateOptions.None);
        using var first = SKBitmap.Decode(frames[0].GetEncodedBytes());
        using var second = SKBitmap.Decode(frames[1].GetEncodedBytes());
        await Assert.That(first.GetPixel(0, 0)).IsEqualTo(SKColors.Red);
        await Assert.That(second.GetPixel(0, 0)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Both first-frame and complete-container paths accept a missing trailer after complete images.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IncompleteContainerDoesNotChangeFirstFrameDecoding()
    {
        byte[] truncated = Convert.FromBase64String(Gif)[..^1];
        var decoder = new SkiaImageDecoder();
        BitmapSource first = decoder.Decode(truncated);
        await Assert.That(first.PixelWidth).IsEqualTo(1);
        var frames = decoder.DecodeFrames(truncated, BitmapCreateOptions.None);
        const int ExpectedCount = 3;
        await Assert.That(frames.Count).IsEqualTo(ExpectedCount);
        await Assert.That(frames[0].PixelWidth).IsEqualTo(first.PixelWidth);
    }

    /// <summary>A supported single-image container produces one frozen snapshot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SingleImageContainerProducesOneFrozenFrame()
    {
        const int Width = 2;
        const string Bmp = "Qk0+AAAAAAAAADYAAAAoAAAAAgAAAAEAAAABABgAAAAAAAgAAADEDgAAxA4AAAAAAAAAAAAAAAD/AAD/AAA=";
        var frames = new SkiaImageDecoder().DecodeFrames(Convert.FromBase64String(Bmp), BitmapCreateOptions.None);
        await Assert.That(frames.Count).IsEqualTo(1);
        await Assert.That(frames[0].PixelWidth).IsEqualTo(Width);
        await Assert.That(frames[0].IsFrozen).IsTrue();
    }
}
