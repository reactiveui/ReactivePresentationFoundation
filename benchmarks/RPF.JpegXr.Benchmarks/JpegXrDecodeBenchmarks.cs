// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;
using BenchmarkDotNet.Attributes;

namespace RPF.JpegXr.Benchmarks;

/// <summary>
/// Decodes a JPEG XR file through <see cref="BitmapSource.Decode(ReadOnlySpan{byte})"/> and copies the pixels into a buffer the caller owns. The files are
/// read from the folder named by the <c>RPF_JPEGXR_BENCH_DIR</c> environment variable; the README says how to encode them with jxrlib.
/// </summary>
public class JpegXrDecodeBenchmarks
{
    /// <summary>The environment variable that names the folder of the input files.</summary>
    private const string FolderVariable = "RPF_JPEGXR_BENCH_DIR";

    /// <summary>The number of bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The encoded file.</summary>
    private byte[] _encoded = [];

    /// <summary>The buffer the pixels are copied into.</summary>
    private byte[] _pixels = [];

    /// <summary>The stride of the pixel buffer.</summary>
    private int _stride;

    /// <summary>Gets or sets the name of the input file without its extension.</summary>
    [Params("small-lossless", "small-lossy", "large-lossless", "large-lossy", "yuv420", "hardtiles_ol2_420")]
    public string Image { get; set; } = "small-lossless";

    /// <summary>Reads the file and sizes the pixel buffer from a first decode.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var folder = Environment.GetEnvironmentVariable(FolderVariable) ??
            throw new InvalidOperationException($"Set {FolderVariable} to the folder of the encoded benchmark images.");
        _encoded = File.ReadAllBytes(Path.Combine(folder, $"{Image}.jxr"));
        var bitmap = BitmapSource.Decode(_encoded);
        _stride = ((bitmap.PixelWidth * bitmap.Format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte;
        _pixels = new byte[_stride * bitmap.PixelHeight];
    }

    /// <summary>Decodes the file and copies its pixels into the buffer.</summary>
    /// <returns>The width of the decoded image.</returns>
    [Benchmark]
    public int Decode()
    {
        var bitmap = BitmapSource.Decode(_encoded);
        bitmap.CopyPixels(_pixels, _stride, 0);
        return bitmap.PixelWidth;
    }
}
