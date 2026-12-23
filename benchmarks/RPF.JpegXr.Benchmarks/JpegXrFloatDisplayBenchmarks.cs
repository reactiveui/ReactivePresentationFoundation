// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BenchmarkDotNet.Attributes;

namespace RPF.JpegXr.Benchmarks;

/// <summary>Measures cached float display conversion through BitmapImage at two representative image sizes.</summary>
public class JpegXrFloatDisplayBenchmarks
{
    /// <summary>The encoded source.</summary>
    private byte[] _encoded = [];

    /// <summary>Gets or sets the width; the height is three quarters of it.</summary>
    [Params(64, 512)]
    public int Width { get; set; }

    /// <summary>Gets or sets whether the source has three color lanes instead of gray.</summary>
    [Params(false, true)]
    public bool Color { get; set; }

    /// <summary>Encodes a bounded, spatially varying float pattern outside the measurement.</summary>
    [GlobalSetup]
    public void Setup()
    {
        const int colorLanes = 4;
        const int heightNumerator = 3;
        const int heightDenominator = 4;
        const int levels = 256;
        const double resolution = 96;
        int height = Width * heightNumerator / heightDenominator;
        int lanes = Color ? colorLanes : 1;
        var pixels = new float[Width * height * lanes];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = (float)(i % levels) / (levels - 1);
        }

        var format = Color ? PixelFormats.Rgb128Float : PixelFormats.Gray32Float;
        var source = BitmapSource.Create(Width, height, resolution, resolution, format, null, pixels, Width * lanes * sizeof(float));
        var encoder = new WmpBitmapEncoder { ImageQualityLevel = 1 };
        encoder.Frames.Add(BitmapFrame.Create(source));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        _encoded = stream.ToArray();
        ImageServices.Decoder = new UnusedDecoder();
    }

    /// <summary>Loads and converts all pixels through the public OnLoad entry point.</summary>
    /// <returns>The decoded width.</returns>
    [Benchmark]
    public int Load()
    {
        using var stream = new MemoryStream(_encoded, false);
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        image.EndInit();
        return image.PixelWidth;
    }

    /// <summary>Detects accidental host decoding.</summary>
    private sealed class UnusedDecoder : IImageDecoder
    {
        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes) => throw new InvalidOperationException("JPEG XR must use its managed decoder.");
    }
}
