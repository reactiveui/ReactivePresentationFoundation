// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Attributes;
using RPF.Wpf.Skia;

namespace RPF.Tiff.Benchmarks;

/// <summary>
/// Decodes a TIFF file through the managed TIFF decoder of <see cref="SkiaImageDecoder"/> and copies the pixels into a buffer the caller owns.
/// The files are read from the folder named by the <c>RPF_TIFF_BENCH_DIR</c> environment variable; the README says how they are made.
/// </summary>
public class TiffDecodeBenchmarks
{
    /// <summary>The environment variable that names the folder of the input files.</summary>
    private const string FolderVariable = "RPF_TIFF_BENCH_DIR";

    /// <summary>The number of bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The decoder.</summary>
    private readonly SkiaImageDecoder _decoder = new();

    /// <summary>The encoded file.</summary>
    private byte[] _encoded = [];

    /// <summary>The buffer the pixels are copied into.</summary>
    private byte[] _pixels = [];

    /// <summary>The stride of the pixel buffer.</summary>
    private int _stride;

    /// <summary>Gets or sets the name of the input file without its extension.</summary>
    [Params("rgb8-lzw", "rgb8-deflate", "rgb8-lzw-tiled", "gray16-deflate", "bilevel-g4", "bilevel-g3", "jpeg-ycbcr")]
    public string Image { get; set; } = "rgb8-lzw";

    /// <summary>Reads the file and sizes the pixel buffer from a first decode.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var folder = Environment.GetEnvironmentVariable(FolderVariable) ??
            throw new InvalidOperationException($"Set {FolderVariable} to the folder of the encoded benchmark images.");
        _encoded = File.ReadAllBytes(Path.Combine(folder, $"{Image}.tiff"));
        var bitmap = _decoder.Decode(_encoded);
        _stride = ((bitmap.PixelWidth * bitmap.Format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte;
        _pixels = new byte[_stride * bitmap.PixelHeight];
    }

    /// <summary>Decodes the file and copies its pixels into the buffer.</summary>
    /// <returns>The width of the decoded image.</returns>
    [Benchmark]
    public int Decode()
    {
        var bitmap = _decoder.Decode(_encoded);
        bitmap.CopyPixels(_pixels, _stride, 0);
        return bitmap.PixelWidth;
    }
}
