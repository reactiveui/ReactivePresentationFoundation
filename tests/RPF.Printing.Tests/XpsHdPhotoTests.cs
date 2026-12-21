// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Printing.Tests;

/// <summary>Exercises HD Photo re-encoding through the public serialization entry point.</summary>
public sealed class XpsHdPhotoTests
{
    /// <summary>A stream-backed frame has no source file to copy.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StreamFrameRemainsHdPhoto()
    {
        const int Edge = 8;
        const int Channels = 3;
        const int Dpi = 96;
        const int Stride = Edge * Channels;
        const byte Gray = 127;
        var pixels = new byte[Edge * Edge * Channels];
        Array.Fill(pixels, Gray);
        var source = BitmapSource.Create(Edge, Edge, Dpi, Dpi, PixelFormats.Bgr24, null, pixels, Stride);
        await using var encoded = new MemoryStream();
        var encoder = new WmpBitmapEncoder { Lossless = true };
        encoder.Frames.Add(BitmapFrame.Create(source));
        encoder.Save(encoded);
        encoded.Position = 0;
        var decoder = new WmpBitmapDecoder(encoded, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawImage(decoder.Frames[0], new(0, 0, Edge, Edge));
        }

        await using var output = new MemoryStream();
        XpsSavedPackage.Save(output, visual);
        using var package = Package.Open(output, FileMode.Open, FileAccess.Read);
        var count = 0;
        foreach (var part in package.GetParts())
        {
            if (part.ContentType != "image/vnd.ms-photo")
            {
                continue;
            }

            count++;
            await using var data = part.GetStream();
            var decoded = new WmpBitmapDecoder(data, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
            await Assert.That(decoded.PixelWidth).IsEqualTo(Edge);
            await Assert.That(decoded.PixelHeight).IsEqualTo(Edge);
            var actual = new byte[pixels.Length];
            decoded.CopyPixels(actual, Stride, 0);
            await Assert.That(actual).IsEquivalentTo(pixels);
        }

        await Assert.That(count).IsEqualTo(1);
    }
}
