// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures a writable source update followed by the cache's first pixel read.</summary>
public class CachedBitmapWriteableBenchmarks
{
    /// <summary>Bytes in each BGRA pixel.</summary>
    private const int Channels = 4;

    /// <summary>Resolution of the source image.</summary>
    private const int Dpi = 96;

    /// <summary>Bitmap updated before each first read.</summary>
    private WriteableBitmap _source = null!;

    /// <summary>Next row to write.</summary>
    private byte[] _pixels = [];

    /// <summary>Storage for the copied pixels.</summary>
    private byte[] _destination = [];

    /// <summary>Gets or sets the row width.</summary>
    [Params(1, 64)]
    public int Width { get; set; }

    /// <summary>Gets or sets the cache policy.</summary>
    [Params(BitmapCacheOption.OnDemand, BitmapCacheOption.None)]
    public BitmapCacheOption Policy { get; set; }

    /// <summary>Allocates reusable source and destination storage.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _pixels = new byte[Width * Channels];
        _destination = new byte[Width * Channels];
        _source = new WriteableBitmap(Width, 1, Dpi, Dpi, PixelFormats.Bgra32, null);
    }

    /// <summary>Creates the cache, updates its writable source, and performs its first read.</summary>
    /// <returns>The first copied channel, allowing standalone semantic checks.</returns>
    [Benchmark]
    public byte UpdateAndFirstRead()
    {
        var cache = new CachedBitmap(_source, BitmapCreateOptions.None, Policy);
        _pixels[0]++;
        _source.WritePixels(new Int32Rect(0, 0, Width, 1), _pixels, Width * Channels, 0);
        cache.CopyPixels(_destination, Width * Channels, 0);
        return _destination[0];
    }
}
