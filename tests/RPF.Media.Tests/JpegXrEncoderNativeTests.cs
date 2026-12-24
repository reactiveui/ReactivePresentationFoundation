// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks encoder behavior observed with the Windows WPF codec.</summary>
public sealed class JpegXrEncoderNativeTests
{
    /// <summary>WPF saves the first frame and ignores additional frames.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AdditionalFramesDoNotChangeEncodedImage()
    {
        const int Side = 4;
        const int Dpi = 96;
        const int Stride = Side * 3;
        var first = BitmapSource.Create(Side, Side, Dpi, Dpi, PixelFormats.Bgr24, null, new byte[Stride * Side], Stride);
        var secondPixels = new byte[Stride * Side];
        Array.Fill(secondPixels, byte.MaxValue);
        var second = BitmapSource.Create(Side, Side, Dpi, Dpi, PixelFormats.Bgr24, null, secondPixels, Stride);
        var single = new WmpBitmapEncoder();
        single.Frames.Add(BitmapFrame.Create(first));
        await using var expected = new MemoryStream();
        single.Save(expected);
        var multiple = new WmpBitmapEncoder();
        multiple.Frames.Add(BitmapFrame.Create(first));
        multiple.Frames.Add(BitmapFrame.Create(second));
        await using var actual = new MemoryStream();
        multiple.Save(actual);
        await Assert.That(actual.ToArray().AsSpan().SequenceEqual(expected.ToArray())).IsTrue();
    }
}
