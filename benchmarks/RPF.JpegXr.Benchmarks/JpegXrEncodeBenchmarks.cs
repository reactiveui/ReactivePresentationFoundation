// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BenchmarkDotNet.Attributes;

namespace RPF.JpegXr.Benchmarks;

/// <summary>Measures <see cref="BitmapEncoder.Save(Stream)"/> of a <see cref="WmpBitmapEncoder"/> on synthetic 8-bit and 16-bit images.</summary>
public class JpegXrEncodeBenchmarks
{
    /// <summary>The resolution of the source.</summary>
    private const double Dpi = 96;

    /// <summary>The width of the large image.</summary>
    private const int LargeWidth = 1024;

    /// <summary>The height of the large image.</summary>
    private const int LargeHeight = 768;

    /// <summary>The width of the small image.</summary>
    private const int SmallWidth = 64;

    /// <summary>The height of the small image.</summary>
    private const int SmallHeight = 48;

    /// <summary>The horizontal step of the synthetic pattern.</summary>
    private const int ColumnStep = 7;

    /// <summary>The vertical step of the synthetic pattern.</summary>
    private const int RowStep = 13;

    /// <summary>The shift of the product term of the synthetic pattern.</summary>
    private const int ProductShift = 5;

    /// <summary>The source bitmap.</summary>
    private BitmapSource? _source;

    /// <summary>Gets or sets the image size: small is 64x48, large is 1024x768.</summary>
    [Params("small", "large")]
    public string Size { get; set; } = "small";

    /// <summary>Gets or sets a value indicating whether the image is encoded without loss.</summary>
    [Params(true, false)]
    public bool Lossless { get; set; }

    /// <summary>Gets or sets the input pixel layout.</summary>
    [Params("Bgr24", "Gray16", "Rgb48")]
    public string Layout { get; set; } = "Bgr24";

    /// <summary>Creates the source bitmap.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var (width, height) = Size == "large" ? (LargeWidth, LargeHeight) : (SmallWidth, SmallHeight);
        var format = Layout switch
        {
            "Gray16" => PixelFormats.Gray16,
            "Rgb48" => PixelFormats.Rgb48,
            _ => PixelFormats.Bgr24,
        };
        const int BitsPerByte = 8;
        var stride = width * format.BitsPerPixel / BitsPerByte;
        var pixels = new byte[stride * height];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < stride; x++)
            {
                pixels[(y * stride) + x] = (byte)((x * ColumnStep) + (y * RowStep) + ((x * y) >> ProductShift));
            }
        }

        _source = BitmapSource.Create(width, height, Dpi, Dpi, format, null, pixels, stride);
    }

    /// <summary>Encodes the source; the file is written to <see cref="Stream.Null"/>, so the measurement holds the encoder and its single write.</summary>
    [Benchmark]
    public void Encode()
    {
        var encoder = new WmpBitmapEncoder { Lossless = Lossless };
        encoder.Frames.Add(BitmapFrame.Create(_source!));
        encoder.Save(Stream.Null);
    }
}
