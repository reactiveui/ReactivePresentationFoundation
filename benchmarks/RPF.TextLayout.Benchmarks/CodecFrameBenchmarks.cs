// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BenchmarkDotNet.Attributes;
using RPF.Wpf.Skia;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures decoder frame creation and single-image JPEG XR encoding.</summary>
public class CodecFrameBenchmarks
{
    /// <summary>The encoded fixture.</summary>
    private byte[] _bytes = [];

    /// <summary>The local URI used to measure synchronous request routing.</summary>
    private Uri? _uri;

    /// <summary>The source for JPEG XR encoding.</summary>
    private BitmapFrame? _frame;

    /// <summary>Gets or sets the fixture from the Skia test output or the JPEG XR workload.</summary>
    [Params("exif-primary.jpg", "lzw-rgb-predictor.tiff", "palette4-lzw.tiff", "gray8-low-deflate.tiff", "TiffFixtures/gray16-lzw-predictor.tiff", "uri", "encode")]
    public string Fixture { get; set; } = "exif-primary.jpg";

    /// <summary>Prepares the source outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        ImageServices.Decoder = new SkiaImageDecoder();
        if (Fixture == "encode")
        {
            const int Side = 128;
            const int Dpi = 96;
            const int Stride = Side * 3;
            _frame = BitmapFrame.Create(BitmapSource.Create(Side, Side, Dpi, Dpi, PixelFormats.Bgr24, null, new byte[Stride * Side], Stride));
            return;
        }

        var folder = Environment.GetEnvironmentVariable("RPF_CODEC_FIXTURES") ?? throw new InvalidOperationException("Set RPF_CODEC_FIXTURES to the Skia test output directory.");
        if (Fixture == "uri")
        {
            _uri = new(Path.Combine(folder, "exif-primary.jpg"));
            return;
        }

        _bytes = File.ReadAllBytes(Path.Combine(folder, Fixture));
    }

    /// <summary>Opens a frame or saves one JPEG XR image.</summary>
    /// <returns>The pixel width.</returns>
    [Benchmark]
    public int ProcessFrame()
    {
        if (_frame is not null)
        {
            var encoder = new WmpBitmapEncoder();
            encoder.Frames.Add(_frame);
            encoder.Save(Stream.Null);
            return _frame.PixelWidth;
        }

        if (_uri is not null)
        {
            return BitmapDecoder.Create(_uri, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0].PixelWidth;
        }

        using var stream = new MemoryStream(_bytes, writable: false);
        return BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0].PixelWidth;
    }
}
