// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BenchmarkDotNet.Attributes;
using RPF.Wpf.Skia;

namespace RPF.Tiff.Benchmarks;

/// <summary>Exercises TIFF subdirectory writing and the public numeric metadata query.</summary>
public class TiffMetadataBenchmarks
{
    /// <summary>Resolution of the generated frame.</summary>
    private const double Dpi = 96;

    /// <summary>One BGRA pixel occupies four bytes.</summary>
    private const int PixelSize = 4;

    /// <summary>Gets or sets the side length of the square image.</summary>
    [Params(2, 64)]
    public int Side { get; set; }

    /// <summary>Registers the managed decoder in the benchmark process.</summary>
    [GlobalSetup]
    public void Setup() => ImageServices.Decoder = new SkiaImageDecoder();

    /// <summary>Encodes the frame with a named block and reads back the subdirectory by TIFF tag.</summary>
    /// <returns>The metadata block at tag 330.</returns>
    [Benchmark]
    public object? RoundTrip()
    {
        var stride = Side * PixelSize;
        var image = BitmapSource.Create(Side, Side, Dpi, Dpi, PixelFormats.Bgra32, null, new byte[stride * Side], stride);
        var child = new BitmapMetadata("ifd");
        child.SetQuery("/{ushort=270}", "small");
        var metadata = new BitmapMetadata("tiff");
        metadata.SetQuery("/ifd/thumb", child);
        var encoder = new TiffBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image, image, metadata, null));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        stream.Position = 0;
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        return ((BitmapMetadata)frame.Metadata!).GetQuery("/ifd/{ushort=330}");
    }
}
