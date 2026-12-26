// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BenchmarkDotNet.Attributes;
using RPF.Wpf.Skia;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Exercises public TIFF display conversion and JPEG XR auxiliary encoding.</summary>
public class FrameConversionBenchmarks
{
    /// <summary>The preloaded image.</summary>
    private byte[] _encoded = [];

    /// <summary>The input for color conversion and encoding.</summary>
    private BitmapFrame? _source;

    /// <summary>Gets or sets the TIFF fixture or transformation.</summary>
    [Params("cmyk-lzw.tiff", "grayfloat-deflate-predictor3.tiff", "rgba16-assoc-deflate.tiff", "jpeg-ycbcr.tiff", "jpeg-xr", "cmyk-output")]
    public string Fixture { get; set; } = "cmyk-lzw.tiff";

    /// <summary>Creates a source with an image description, thumbnail and color profile or reads a TIFF fixture.</summary>
    [GlobalSetup]
    public void Setup()
    {
        ImageServices.Decoder = new SkiaImageDecoder();
        if (Fixture is "jpeg-xr" or "cmyk-output")
        {
            const int Side = 128;
            const int Dpi = 96;
            const int Stride = Side * 4;
            const int Small = 16;
            const int PreviewStride = Small * 3;
            var source = BitmapSource.Create(Side, Side, Dpi, Dpi, PixelFormats.Bgra32, null, new byte[Stride * Side], Stride);
            var thumbnail = BitmapSource.Create(Small, Small, Dpi, Dpi, PixelFormats.Bgr24, null, new byte[PreviewStride * Small], PreviewStride);
            var contexts = new ReadOnlyCollection<ColorContext>([new ColorContext(PixelFormats.Bgra32)]);
            var metadata = new BitmapMetadata("wmphoto");
            metadata.SetQuery("/ifd/{ushort=270}", "Sample");
            _source = BitmapFrame.Create(source, thumbnail, metadata, contexts);
            return;
        }

        var folder = Environment.GetEnvironmentVariable("RPF_CODEC_FIXTURES") ?? throw new InvalidOperationException("Set RPF_CODEC_FIXTURES to the Skia test output directory.");
        _encoded = File.ReadAllBytes(Path.Combine(folder, "TiffFixtures", Fixture));
    }

    /// <summary>Opens a TIFF, converts to CMYK or saves an image with auxiliary data.</summary>
    /// <returns>The pixel width.</returns>
    [Benchmark]
    public int ProcessFrame()
    {
        if (_source is null)
        {
            using var stream = new MemoryStream(_encoded, writable: false);
            return BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0].PixelWidth;
        }

        if (Fixture == "cmyk-output")
        {
            return new FormatConvertedBitmap(_source, PixelFormats.Cmyk32, null, 0).PixelWidth;
        }

        var encoder = new WmpBitmapEncoder();
        encoder.Frames.Add(_source);
        encoder.Save(Stream.Null);
        return _source.PixelWidth;
    }
}
