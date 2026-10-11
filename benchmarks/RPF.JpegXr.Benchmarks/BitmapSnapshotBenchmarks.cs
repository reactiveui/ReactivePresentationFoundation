// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BenchmarkDotNet.Attributes;

namespace RPF.JpegXr.Benchmarks;

/// <summary>Measures the pixel copies of bitmap snapshots: <see cref="BitmapSource.Create(int, int, double, double, PixelFormat, BitmapPalette, Array, int)"/>,
/// <see cref="BitmapFrame.Create(BitmapSource)"/> of a frozen bitmap and <see cref="BitmapSource.Clone"/>, and the BGRA pixels a renderer reads.</summary>
public class BitmapSnapshotBenchmarks
{
    /// <summary>The bytes per BGR24 pixel.</summary>
    private const int BytesPerPixel = 3;

    /// <summary>The bytes per BGRA pixel.</summary>
    private const int BgraBytesPerPixel = 4;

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

    /// <summary>The one pixel that the frame benchmark reads, which realizes its snapshot.</summary>
    private static readonly Int32Rect FirstPixel = new(0, 0, 1, 1);

    /// <summary>The receiving buffer of the one pixel read.</summary>
    private readonly byte[] _pixel = new byte[BytesPerPixel];

    /// <summary>The receiving buffer of the BGRA pixels.</summary>
    private byte[] _bgra = [];

    /// <summary>The caller pixels.</summary>
    private byte[] _pixels = [];

    /// <summary>The frozen source bitmap.</summary>
    private BitmapSource? _source;

    /// <summary>The width of the image.</summary>
    private int _width;

    /// <summary>The height of the image.</summary>
    private int _height;

    /// <summary>Gets or sets the image size: small is 64x48, large is 1024x768.</summary>
    [Params("small", "large")]
    public string Size { get; set; } = "small";

    /// <summary>Creates the source pixels and the frozen bitmap.</summary>
    [GlobalSetup]
    public void Setup()
    {
        (_width, _height) = Size == "large" ? (LargeWidth, LargeHeight) : (SmallWidth, SmallHeight);
        var stride = _width * BytesPerPixel;
        _pixels = new byte[stride * _height];
        for (var y = 0; y < _height; y++)
        {
            for (var x = 0; x < stride; x++)
            {
                _pixels[(y * stride) + x] = (byte)((x * ColumnStep) + (y * RowStep));
            }
        }

        _bgra = new byte[_width * _height * BgraBytesPerPixel];
        _source = BitmapSource.Create(_width, _height, Dpi, Dpi, PixelFormats.Bgr24, null, _pixels, stride);
        _source.Freeze();
    }

    /// <summary>Creates a bitmap from the caller pixels.</summary>
    /// <returns>The bitmap.</returns>
    [Benchmark]
    public BitmapSource Create() => BitmapSource.Create(_width, _height, Dpi, Dpi, PixelFormats.Bgr24, null, _pixels, _width * BytesPerPixel);

    /// <summary>Creates a bitmap from the caller pixels and copies its BGRA pixels, as a renderer uploads them.</summary>
    /// <returns>The bitmap.</returns>
    [Benchmark]
    public BitmapSource CreateAndCopyBgra()
    {
        var bitmap = BitmapSource.Create(_width, _height, Dpi, Dpi, PixelFormats.Bgr24, null, _pixels, _width * BytesPerPixel);
        ((RPF.Presentation.IBgraBitmapPixels)bitmap).CopyBgra32Pixels(_bgra);
        return bitmap;
    }

    /// <summary>Creates a frame of the frozen bitmap and reads one pixel, which realizes the snapshot of the frame.</summary>
    /// <returns>The frame.</returns>
    [Benchmark]
    public BitmapFrame FrameCreate()
    {
        var frame = BitmapFrame.Create(_source!);
        frame.CopyPixels(FirstPixel, _pixel, BytesPerPixel, 0);
        return frame;
    }

    /// <summary>Clones the frozen bitmap.</summary>
    /// <returns>The clone.</returns>
    [Benchmark]
    public BitmapSource Clone() => _source!.Clone();
}
