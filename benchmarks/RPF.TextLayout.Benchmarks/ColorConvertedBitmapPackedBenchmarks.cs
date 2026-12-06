// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Converts a bitmap through its colour profiles to the packed RGB formats, which pack each pixel from a 16-bit intermediate.</summary>
[MemoryDiagnoser]
public class ColorConvertedBitmapPackedBenchmarks
{
    /// <summary>The resolution of the source bitmap.</summary>
    private const double Dpi = 96;

    /// <summary>The bytes of a straight BGRA pixel.</summary>
    private const int BgraBytes = 4;

    /// <summary>The step of the byte pattern that fills the source.</summary>
    private const int PatternStep = 37;

    /// <summary>The bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The source bitmap.</summary>
    private BitmapSource? _source;

    /// <summary>The colour context of the source.</summary>
    private ColorContext? _sourceContext;

    /// <summary>The colour context of the destination.</summary>
    private ColorContext? _destinationContext;

    /// <summary>The packed destination format.</summary>
    private PixelFormat _format;

    /// <summary>The buffer that receives the converted pixels.</summary>
    private byte[] _pixels = [];

    /// <summary>The distance between two rows of the converted pixels.</summary>
    private int _stride;

    /// <summary>Gets or sets the name of the packed destination format.</summary>
    [Params("Bgr555", "Bgr565", "Bgr101010")]
    public string Destination { get; set; } = string.Empty;

    /// <summary>Gets or sets the width and the height of the source in pixels.</summary>
    [Params(64, 512)]
    public int Side { get; set; }

    /// <summary>Creates a deterministic opaque source, the colour contexts and the buffer for the converted pixels.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _format = Destination switch
        {
            "Bgr555" => PixelFormats.Bgr555,
            "Bgr565" => PixelFormats.Bgr565,
            _ => PixelFormats.Bgr101010,
        };
        var stride = Side * BgraBytes;
        var pixels = new byte[stride * Side];
        for (var index = 0; index < pixels.Length; index++)
        {
            pixels[index] = (byte)(index * PatternStep);
        }

        for (var alpha = BgraBytes - 1; alpha < pixels.Length; alpha += BgraBytes)
        {
            pixels[alpha] = byte.MaxValue;
        }

        _source = BitmapSource.Create(Side, Side, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, stride);
        _sourceContext = new(PixelFormats.Bgra32);
        _destinationContext = new(PixelFormats.Bgra32);
        _stride = ((Side * _format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte;
        _pixels = new byte[_stride * Side];
    }

    /// <summary>Creates the converted bitmap, which converts the whole source when it is initialized.</summary>
    /// <returns>The width of the converted bitmap.</returns>
    [Benchmark]
    public int Convert() => new ColorConvertedBitmap(_source!, _sourceContext!, _destinationContext!, _format).PixelWidth;

    /// <summary>Converts the source and copies the packed pixels out.</summary>
    /// <returns>The first byte of the packed pixels.</returns>
    [Benchmark]
    public byte ConvertAndCopyPixels()
    {
        var converted = new ColorConvertedBitmap(_source!, _sourceContext!, _destinationContext!, _format);
        converted.CopyPixels(_pixels, _stride, 0);
        return _pixels[0];
    }
}
