// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BenchmarkDotNet.Attributes;

namespace RPF.JpegXr.Benchmarks;

/// <summary>Measures JPEG XR display loading, including unsupported extended RGB rejection.</summary>
public class JpegXrDisplayBenchmarks
{
    /// <summary>The encoded image.</summary>
    private byte[] _encoded = [];

    /// <summary>Gets or sets the fixture name.</summary>
    [Params("fmt0", "fmt8", "fmt16", "fmt44")]
    public string Image { get; set; } = "fmt0";

    /// <summary>Loads the reference fixture and registers a host which must never decode JPEG XR.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var folder = Environment.GetEnvironmentVariable("RPF_JPEGXR_BENCH_DIR") ?? throw new InvalidOperationException("Set RPF_JPEGXR_BENCH_DIR to the JPEG XR fixtures folder.");
        _encoded = File.ReadAllBytes(Path.Combine(folder, $"{Image}.jxr"));
        ImageServices.Decoder = new UnusedDecoder();
    }

    /// <summary>Loads through the public display entry point and observes either image width or rejection.</summary>
    /// <returns>The width, or zero for the unsupported format.</returns>
    [Benchmark]
    public int Load()
    {
        using var stream = new MemoryStream(_encoded, false);
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        try
        {
            image.EndInit();
            return image.PixelWidth;
        }
        catch (ArgumentException)
        {
            return 0;
        }
    }

    /// <summary>A host that detects accidental routing of JPEG XR to the host decoder.</summary>
    internal sealed class UnusedDecoder : IImageDecoder
    {
        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes) => throw new InvalidOperationException("JPEG XR must use its managed decoder.");
    }
}
