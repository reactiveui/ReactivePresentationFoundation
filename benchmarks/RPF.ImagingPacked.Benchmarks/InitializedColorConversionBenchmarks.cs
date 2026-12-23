// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BenchmarkDotNet.Attributes;

namespace RPF.ImagingPacked.Benchmarks;

/// <summary>Measures public bitmap conversion and pixel copy operations.</summary>
public class InitializedColorConversionBenchmarks
{
    /// <summary>Corpus parameter.</summary>
    private const int ChannelCount = 256;

    /// <summary>Corpus parameter.</summary>
    private const int ChannelMaximum = 255;

    /// <summary>Corpus parameter.</summary>
    private const int RedMultiplier = 73;

    /// <summary>Corpus parameter.</summary>
    private const int SourceBytes = 4;

    /// <summary>Corpus parameter.</summary>
    private const int AlphaMultiplier = 17;

    /// <summary>Corpus parameter.</summary>
    private const int Dpi = 96;

    /// <summary>Corpus parameter.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The red channel byte offset.</summary>
    private const int RedOffset = 2;

    /// <summary>The source bitmap.</summary>
    private BitmapSource _source = null!;

    /// <summary>The system standard color context.</summary>
    private ColorContext _context = null!;

    /// <summary>The copy destination.</summary>
    private byte[] _output = null!;

    /// <summary>Gets or sets the source width.</summary>
    [Params(32, 1024)]
    public int Width { get; set; }

    /// <summary>Creates a representative mixed channel source outside timing.</summary>
    [GlobalSetup]
    public void Setup()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException();
        }

        const uint MultiThreadedApartment = 0;
        int initialized = NativeMethods.Initialize(0, MultiThreadedApartment);
        System.Runtime.InteropServices.Marshal.ThrowExceptionForHR(initialized);
        byte[] pixels = new byte[Width * SourceBytes];
        for (int i = 0; i < Width; i++)
        {
            pixels[i * SourceBytes] = (byte)i;
            pixels[(i * SourceBytes) + 1] = (byte)(ChannelMaximum - (i % ChannelCount));
            pixels[(i * SourceBytes) + RedOffset] = (byte)(i * RedMultiplier);
            pixels[(i * SourceBytes) + AlphaOffset] = (byte)(i * AlphaMultiplier);
        }

        _source = BitmapSource.Create(Width, 1, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Width * SourceBytes);
        _output = new byte[Width * SourceBytes];
        _context = new(PixelFormats.Bgra32);
    }

    /// <summary>Balances apartment initialization on the benchmark thread.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        if (OperatingSystem.IsWindows())
        {
            NativeMethods.Uninitialize();
        }
    }

    /// <summary>Converts the actual bitmap and copies all output pixels.</summary>
    /// <returns>The converted bitmap.</returns>
    [Benchmark]
    public BitmapSource Convert()
    {
        var converted = new ColorConvertedBitmap(_source, _context, _context, PixelFormats.Pbgra32);
        converted.CopyPixels(_output, Width * SourceBytes, 0);
        return converted;
    }
}
