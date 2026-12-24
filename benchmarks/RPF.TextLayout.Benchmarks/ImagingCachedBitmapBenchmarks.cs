// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures construction, freeze and copy through public bitmap entry points.</summary>
public class ImagingCachedBitmapBenchmarks
{
    /// <summary>The prepared field value.</summary>
    private const int Dpi = 96;

    /// <summary>BGR bytes per pixel.</summary>
    private const int BgrBytes = 3;

    /// <summary>BGRA bytes per pixel.</summary>
    private const int BgraBytes = 4;

    /// <summary>Stores prepared workload state.</summary>
    private BitmapSource _source = null!;

    /// <summary>Stores prepared workload state.</summary>
    private byte[] _output = null!;

    /// <summary>Stores prepared workload state.</summary>
    private int _stride;

    /// <summary>Gets or sets square image size.</summary>
    [Params(16, 256)]
    public int Size { get; set; }

    /// <summary>Gets or sets caching policy.</summary>
    [Params(BitmapCacheOption.OnDemand, BitmapCacheOption.OnLoad)]
    public BitmapCacheOption Policy { get; set; }

    /// <summary>Gets or sets source kind.</summary>
    [Params(false, true)]
    public bool ColorFrame { get; set; }

    /// <summary>Repeats representative public operations for independent traces.</summary>
    /// <returns>A completion marker.</returns>
    public static int Profile()
    {
        const int repetitions = 5_000;
        const int smallSize = 16;
        const int largeSize = 256;
        var metadata = new ImagingMetadataBenchmarks();
        metadata.Setup();
        foreach (var size in new[] { smallSize, largeSize })
        {
            foreach (var color in new[] { false, true })
            {
                foreach (var policy in new[] { BitmapCacheOption.OnDemand, BitmapCacheOption.OnLoad })
                {
                    var workload = new ImagingCachedBitmapBenchmarks { Size = size, ColorFrame = color, Policy = policy };
                    workload.Setup();
                    for (var index = 0; index < repetitions; index++)
                    {
                        GC.KeepAlive(metadata.Delay());
                        GC.KeepAlive(metadata.Width());
                        _ = workload.FreezeCopy();
                    }
                }
            }
        }

        return 0;
    }

    /// <summary>Prepares source pixels and caller-owned destination.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _stride = Size * BgraBytes;
        _output = new byte[_stride * Size];
        if (ColorFrame)
        {
            var source = BitmapSource.Create(Size, Size, Dpi, Dpi, PixelFormats.Bgr24, null, new byte[Size * BgrBytes * Size], Size * BgrBytes);
            _source = BitmapFrame.Create(source, null, null, new([new(PixelFormats.Bgra32)]));
        }
        else
        {
            _source = new WriteableBitmap(Size, Size, Dpi, Dpi, PixelFormats.Bgra32, null);
        }
    }

    /// <summary>Constructs and freezes the cache before copying pixels.</summary>
    /// <returns>The first pixel byte.</returns>
    [Benchmark]
    public byte FreezeCopy()
    {
        var cached = new CachedBitmap(_source, ColorFrame ? BitmapCreateOptions.PreservePixelFormat : BitmapCreateOptions.None, Policy);
        cached.Freeze();
        cached.CopyPixels(_output, _stride, 0);
        return _output[0];
    }
}
