// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using System.Windows.Media.Imaging;
using BenchmarkDotNet.Attributes;

namespace RPF.JpegXr.Benchmarks;

/// <summary>Measures a quarter-turn decode of a non-square image with asymmetric DPI.</summary>
public class JpegXrOrientationBenchmarks
{
    /// <summary>The encoded contents including the orientation tag.</summary>
    private byte[] _file = [];

    /// <summary>Gets or sets the source width in pixels.</summary>
    [Params(64, 512)]
    public int Width { get; set; }

    /// <summary>Prepares the file outside the measured decode.</summary>
    [GlobalSetup]
    public void Setup()
    {
        const int Channels = 3;
        const int DpiX = 120;
        const int DpiY = 72;
        const int ColumnStep = 37;
        const int AspectRatio = 2;
        var height = Width / AspectRatio;
        var stride = Width * Channels;
        var pixels = new byte[stride * height];
        for (var index = 0; index < pixels.Length; index++)
        {
            pixels[index] = (byte)((index * ColumnStep) + (index / stride));
        }

        var source = BitmapSource.Create(Width, height, DpiX, DpiY, PixelFormats.Bgr24, null, pixels, stride);
        var encoder = new WmpBitmapEncoder { Lossless = true, Rotation = Rotation.Rotate90 };
        encoder.Frames.Add(BitmapFrame.Create(source));
        using var buffer = new MemoryStream();
        encoder.Save(buffer);
        _file = buffer.ToArray();
    }

    /// <summary>Decodes pixels and reads the horizontal resolution of the turned frame.</summary>
    /// <returns>The displayed horizontal resolution.</returns>
    [Benchmark]
    public double Decode()
    {
        using var stream = new MemoryStream(_file, false);
        var decoder = new WmpBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        return decoder.Frames[0].DpiX;
    }
}
