// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BenchmarkDotNet.Attributes;

namespace RPF.Tiff.Benchmarks;

/// <summary>Encodes one frame through <see cref="TiffBitmapEncoder"/> into a reused stream.</summary>
public class TiffEncodeBenchmarks
{
    /// <summary>The bytes per BGRA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The resolution of the source.</summary>
    private const double Dpi = 96;

    /// <summary>The width of the colour image.</summary>
    private const int ColorWidth = 1024;

    /// <summary>The height of the colour image.</summary>
    private const int ColorHeight = 768;

    /// <summary>The width of the bilevel image, a fax page at 204 dots per inch.</summary>
    private const int PageWidth = 1728;

    /// <summary>The height of the bilevel image.</summary>
    private const int PageHeight = 2200;

    /// <summary>The capacity of the destination, larger than any encoding of the sources.</summary>
    private const int OutputCapacity = 8 << 20;

    /// <summary>The reused destination buffer.</summary>
    private readonly byte[] _output = new byte[OutputCapacity];

    /// <summary>The colour source.</summary>
    private BitmapSource _color = null!;

    /// <summary>The bilevel source.</summary>
    private BitmapSource _bilevel = null!;

    /// <summary>Gets or sets the compression.</summary>
    [Params(TiffCompressOption.None, TiffCompressOption.Lzw, TiffCompressOption.Zip, TiffCompressOption.Ccitt4)]
    public TiffCompressOption Compression { get; set; }

    /// <summary>Builds the colour and bilevel sources.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _color = CreateColor();
        _bilevel = CreateBilevel();
    }

    /// <summary>Encodes the colour image, or the bilevel image for CCITT.</summary>
    /// <returns>The encoded length.</returns>
    [Benchmark]
    public long Encode()
    {
        TiffBitmapEncoder encoder = new() { Compression = Compression };
        encoder.Frames.Add(BitmapFrame.Create(Compression == TiffCompressOption.Ccitt4 ? _bilevel : _color));
        using MemoryStream output = new(_output);
        encoder.Save(output);
        return output.Position;
    }

    /// <summary>Creates an opaque colour image of smooth gradients.</summary>
    /// <returns>The image.</returns>
    private static BitmapSource CreateColor()
    {
        const int BlueStep = 4;
        const int GreenStep = 3;
        const int RedStep = 7;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        var pixels = new byte[ColorWidth * ColorHeight * BytesPerPixel];
        for (var y = 0; y < ColorHeight; y++)
        {
            for (var x = 0; x < ColorWidth; x++)
            {
                var i = ((y * ColorWidth) + x) * BytesPerPixel;
                pixels[i] = (byte)(x / BlueStep);
                pixels[i + 1] = (byte)(y / GreenStep);
                pixels[i + RedOffset] = (byte)((x + y) / RedStep);
                pixels[i + AlphaOffset] = byte.MaxValue;
            }
        }

        return BitmapSource.Create(ColorWidth, ColorHeight, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, ColorWidth * BytesPerPixel);
    }

    /// <summary>Creates a bilevel page of dashed text-like lines on white.</summary>
    /// <returns>The image.</returns>
    private static BitmapSource CreateBilevel()
    {
        const int LinePitch = 40;
        const int LineTop = 2;
        const int LineBottom = 12;
        const int Margin = 100;
        const int GlyphWidth = 9;
        const int GlyphPeriod = 3;
        const int SpeckleStep = 7;
        const int SpecklePeriod = 11;
        const int LowBits = 7;
        const int HighBit = 0x80;
        const int ByteShift = 3;
        const int Stride = (PageWidth + BitsPerByte - 1) / BitsPerByte;
        var bits = new byte[Stride * PageHeight];
        Array.Fill(bits, byte.MaxValue);
        for (var y = 0; y < PageHeight; y++)
        {
            var line = (uint)y % LinePitch;
            if (line is < LineTop or >= LineBottom)
            {
                continue;
            }

            for (var x = Margin; x < PageWidth - Margin; x++)
            {
                if ((x / GlyphWidth) % GlyphPeriod != 0 && ((x * SpeckleStep) + y) % SpecklePeriod != 0)
                {
                    bits[(y * Stride) + (x >> ByteShift)] &= (byte)~(HighBit >> (x & LowBits));
                }
            }
        }

        return BitmapSource.Create(PageWidth, PageHeight, Dpi, Dpi, PixelFormats.BlackWhite, null, bits, Stride);
    }
}
