// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks encoder behavior observed with the Windows WPF codec.</summary>
#if WPF_ORACLE
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class JpegXrEncoderNativeTests
{
    /// <summary>Thumbnail data, color context and title share a single full-size JPEG XR frame.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameDataRoundTrips()
    {
        const int Side = 64;
        const int Small = 4;
        const int Channels = 3;
        const int Dpi = 96;
        var source = BitmapSource.Create(Side, Side, Dpi, Dpi, PixelFormats.Bgr24, null, new byte[Side * Side * Channels], Side * Channels);
        var preview = BitmapSource.Create(Small, Small, Dpi, Dpi, PixelFormats.Bgr24, null, new byte[Small * Small * Channels], Small * Channels);
        var contexts = new ReadOnlyCollection<ColorContext>([new ColorContext(PixelFormats.Bgr24)]);
        var metadata = new BitmapMetadata("wmphoto") { Title = "Frame title" };
        var encoder = new WmpBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(source, preview, metadata, contexts));
        await using var stream = new MemoryStream();
        encoder.Save(stream);
        stream.Position = 0;
        var decoder = new WmpBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0];
        var title = ((BitmapMetadata)frame.Metadata!).Title;
        int? profileCount = frame.ColorContexts?.Count;
        int? thumbnailWidth = frame.Thumbnail?.PixelWidth;
        await Assert.That(decoder.Frames.Count).IsEqualTo(1);
        await Assert.That(frame.PixelWidth).IsEqualTo(Side);
        await Assert.That(title).IsEqualTo("Frame title");
        await Assert.That(profileCount).IsEqualTo(1);
        await Assert.That(thumbnailWidth).IsEqualTo(Small);
    }

    /// <summary>An empty WMP metadata object has no directory to serialize.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyFrameMetadataThrows()
    {
        const int Dpi = 96;
        const int Stride = 3;
        var source = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgr24, null, new byte[Stride], Stride);
        var encoder = new WmpBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(source, null, new("wmphoto"), null));
        await using var stream = new MemoryStream();
        await Assert.That(() => encoder.Save(stream)).Throws<ArgumentException>();
    }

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
