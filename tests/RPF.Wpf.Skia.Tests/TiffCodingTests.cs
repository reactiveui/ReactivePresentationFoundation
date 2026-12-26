// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Decodes TIFF codings and sample layouts beyond 8-bit strips: CCITT, JPEG, tiles, 16-bit, CMYK, YCbCr and floating-point samples.</summary>
/// <remarks>
/// The fixtures were written by LibTiff.NET from the patterns that the tests recompute, except the two big-endian 16-bit fixtures with the
/// horizontal predictor: LibTiff.NET differences those in the wrong byte order, so a small script wrote them as TIFF 6.0 specifies.
/// </remarks>
[NotInParallel]
public sealed class TiffCodingTests
{
    /// <summary>The width of the bilevel fixtures, wide enough for the extended make-up codes.</summary>
    private const int BilevelWidth = 1850;

    /// <summary>The height of the bilevel fixtures.</summary>
    private const int BilevelHeight = 23;

    /// <summary>The width of the 16-bit grayscale fixtures.</summary>
    private const int GrayWidth = 37;

    /// <summary>The height of the 16-bit grayscale fixtures.</summary>
    private const int GrayHeight = 23;

    /// <summary>The width of the 16-bit color fixtures.</summary>
    private const int ColorWidth = 29;

    /// <summary>The height of the 16-bit color fixtures.</summary>
    private const int ColorHeight = 17;

    /// <summary>The width of the JPEG fixtures.</summary>
    private const int JpegWidth = 40;

    /// <summary>The height of the JPEG fixtures.</summary>
    private const int JpegHeight = 36;

    /// <summary>The largest difference allowed between a JPEG-decoded channel and its source.</summary>
    private const int JpegTolerance = 12;

    /// <summary>The bytes of a BGRA pixel.</summary>
    private const int Bgra = 4;

    /// <summary>The red offset in a BGRA pixel.</summary>
    private const int Red = 2;

    /// <summary>The alpha offset in a BGRA pixel.</summary>
    private const int Alpha = 3;

    /// <summary>The bits of a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The bytes of a 16-bit sample.</summary>
    private const int WordSize = 2;

    /// <summary>The bytes of a 32-bit sample.</summary>
    private const int FloatSize = 4;

    /// <summary>The largest 16-bit sample.</summary>
    private const uint WordMaximum = 65_535;

    /// <summary>Public TIFF decoding rejects raw YCbCr during creation, as WPF does.</summary>
    /// <param name="options">The pixel format policy.</param>
    /// <param name="cacheOption">The caching policy.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BitmapCreateOptions.None, BitmapCacheOption.Default)]
    [Arguments(BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.Default)]
    [Arguments(BitmapCreateOptions.None, BitmapCacheOption.OnLoad)]
    [Arguments(BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad)]
    public async Task PublicDecoderRejectsRawYCbCr(BitmapCreateOptions options, BitmapCacheOption cacheOption)
    {
        ImageServices.Decoder = new SkiaImageDecoder();
        await using var stream = new MemoryStream(Fixture("ycbcr-raw.tiff"));
        await Assert.That(() => BitmapDecoder.Create(stream, options, cacheOption)).Throws<FileFormatException>();
    }

    /// <summary>Public TIFF decoding continues to accept JPEG YCbCr.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicDecoderAcceptsJpegYCbCr()
    {
        ImageServices.Decoder = new SkiaImageDecoder();
        await using var stream = new MemoryStream(Fixture("jpeg-ycbcr.tiff"));
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        await Assert.That(decoder.Frames.Count).IsEqualTo(1);
    }

    /// <summary>A CCITT, LZW or uncompressed bilevel image decodes as <c>BlackWhite</c> with one bit per pixel, one meaning white.</summary>
    /// <param name="name">The fixture.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("ccitt-rle.tiff")]
    [Arguments("ccitt-g3-1d.tiff")]
    [Arguments("ccitt-g3-2d.tiff")]
    [Arguments("ccitt-g4.tiff")]
    [Arguments("ccitt-g4-lsb-blackiszero.tiff")]
    [Arguments("bilevel-lzw.tiff")]
    public async Task BilevelDecodesAsBlackWhite(string name)
    {
        var frame = Decode(name);
        await Assert.That(frame.Format == PixelFormats.BlackWhite).IsTrue();
        await Assert.That(frame.PixelWidth).IsEqualTo(BilevelWidth);
        await Assert.That(frame.PixelHeight).IsEqualTo(BilevelHeight);
        const int RowBytes = (BilevelWidth + ByteBits - 1) / ByteBits;
        var pixels = new byte[RowBytes * BilevelHeight];
        frame.CopyPixels(pixels, RowBytes, 0);
        int mismatches = 0;
        for (int y = 0; y < BilevelHeight; y++)
        {
            for (int x = 0; x < BilevelWidth; x++)
            {
                bool white = (pixels[(y * RowBytes) + (x / ByteBits)] & (0x80 >> (x % ByteBits))) != 0;
                mismatches += white == Black(x, y) ? 1 : 0;
            }
        }

        await Assert.That(mismatches).IsEqualTo(0);
    }

    /// <summary>The host's BGRA path expands a bilevel frame to opaque black and white.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BilevelDecodesToBgra()
    {
        byte[] pixels = new SkiaImageDecoder().DecodeBgra32(Fixture("ccitt-g4.tiff"), out int width, out int height);
        await Assert.That(width).IsEqualTo(BilevelWidth);
        await Assert.That(height).IsEqualTo(BilevelHeight);
        int mismatches = 0;
        for (int y = 0; y < BilevelHeight; y++)
        {
            for (int x = 0; x < BilevelWidth; x++)
            {
                int offset = ((y * BilevelWidth) + x) * Bgra;
                byte expected = Black(x, y) ? (byte)0 : byte.MaxValue;
                mismatches += pixels[offset] == expected && pixels[offset + Red] == expected && pixels[offset + Alpha] == byte.MaxValue ? 0 : 1;
            }
        }

        await Assert.That(mismatches).IsEqualTo(0);
    }

    /// <summary>16-bit grayscale decodes as <c>Gray16</c> from strips, tiles, either byte order and the 16-bit horizontal predictor.</summary>
    /// <param name="name">The fixture.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("gray16-raw.tiff")]
    [Arguments("gray16-lzw-predictor.tiff")]
    [Arguments("gray16-be-deflate-predictor.tiff")]
    [Arguments("gray16-tiled-raw.tiff")]
    public async Task Gray16Decodes(string name)
    {
        var frame = Decode(name);
        await Assert.That(frame.Format == PixelFormats.Gray16).IsTrue();
        ushort[] values = Words(frame, GrayWidth, GrayHeight, 1);
        int mismatches = 0;
        for (int y = 0; y < GrayHeight; y++)
        {
            for (int x = 0; x < GrayWidth; x++)
            {
                mismatches += values[(y * GrayWidth) + x] == Gray16(x, y) ? 0 : 1;
            }
        }

        await Assert.That(mismatches).IsEqualTo(0);
    }

    /// <summary>16-bit RGB decodes as <c>Rgb48</c>, chunky or planar, with the 16-bit predictor.</summary>
    /// <param name="name">The fixture.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("rgb16-deflate.tiff")]
    [Arguments("rgb16-planar-deflate.tiff")]
    public async Task Rgb16DecodesAsRgb48(string name)
    {
        const int Channels = 3;
        var frame = Decode(name);
        await Assert.That(frame.Format == PixelFormats.Rgb48).IsTrue();
        ushort[] values = Words(frame, ColorWidth, ColorHeight, Channels);
        int mismatches = 0;
        for (int index = 0; index < values.Length; index++)
        {
            int pixel = index / Channels;
            mismatches += values[index] == Rgb16(pixel % ColorWidth, pixel / ColorWidth, index % Channels) ? 0 : 1;
        }

        await Assert.That(mismatches).IsEqualTo(0);
    }

    /// <summary>16-bit RGBA decodes as <c>Rgba64</c> for unassociated and <c>Prgba64</c> for associated alpha, keeping the stored samples.</summary>
    /// <param name="name">The fixture.</param>
    /// <param name="associated">Whether the alpha is associated.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("rgba16-deflate.tiff", false)]
    [Arguments("rgba16-assoc-deflate.tiff", true)]
    public async Task Rgba16Decodes(string name, bool associated)
    {
        const int Channels = 4;
        var frame = Decode(name);
        await Assert.That(frame.Format == (associated ? PixelFormats.Prgba64 : PixelFormats.Rgba64)).IsTrue();
        ushort[] values = Words(frame, ColorWidth, ColorHeight, Channels);
        int mismatches = 0;
        for (int index = 0; index < values.Length; index++)
        {
            int pixel = index / Channels;
            int x = pixel % ColorWidth;
            int y = pixel / ColorWidth;
            int channel = index % Channels;
            ushort alpha = Alpha16(x, y);
            ushort expected = channel == Alpha ? alpha : Rgb16(x, y, channel);
            if (associated && channel != Alpha)
            {
                expected = (ushort)(expected * (uint)alpha / WordMaximum);
            }

            mismatches += values[index] == expected ? 0 : 1;
        }

        await Assert.That(mismatches).IsEqualTo(0);
    }

    /// <summary>8-bit CMYK (separated, ink set CMYK) decodes as <c>Cmyk32</c> with the stored inks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CmykDecodesAsCmyk32()
    {
        const int Width = 21;
        const int Height = 13;
        const int Channels = 4;
        const int RowStep = 7;
        const int ColumnStep = 13;
        const int InkStep = 50;
        var frame = Decode("cmyk-lzw.tiff");
        await Assert.That(frame.Format == PixelFormats.Cmyk32).IsTrue();
        var pixels = new byte[Width * Height * Channels];
        frame.CopyPixels(pixels, Width * Channels, 0);
        int mismatches = 0;
        for (int index = 0; index < pixels.Length; index++)
        {
            int pixel = index / Channels;
            byte expected = unchecked((byte)(((pixel % Width) * ColumnStep) + ((pixel / Width) * RowStep) + ((index % Channels) * InkStep)));
            mismatches += pixels[index] == expected ? 0 : 1;
        }

        await Assert.That(mismatches).IsEqualTo(0);
    }

    /// <summary>LZW tiles with the horizontal predictor and clipped edge tiles decode to BGRA.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TiledRgbDecodes()
    {
        const int Width = 37;
        const int Height = 23;
        const int Base = 5;
        const int RowBase = 9;
        const int ChannelStep = 40;
        var frame = Decode("rgb8-tiled-lzw.tiff");
        await Assert.That(frame.Format == PixelFormats.Bgr32).IsTrue();
        var pixels = new byte[Width * Height * Bgra];
        frame.CopyPixels(pixels, Width * Bgra, 0);
        int mismatches = 0;
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                int offset = ((y * Width) + x) * Bgra;
                for (int channel = 0; channel < Red + 1; channel++)
                {
                    byte expected = unchecked((byte)((x * (Base + channel)) + (y * (RowBase - channel)) + (channel * ChannelStep)));
                    mismatches += pixels[offset + Red - channel] == expected ? 0 : 1;
                }

                mismatches += pixels[offset + Alpha] == byte.MaxValue ? 0 : 1;
            }
        }

        await Assert.That(mismatches).IsEqualTo(0);
    }

    /// <summary>JPEG-compressed strips and tiles (YCbCr with 2 x 2 subsampling, and grayscale) with shared JPEG tables decode close to their source.</summary>
    /// <param name="name">The fixture.</param>
    /// <param name="gray">Whether the fixture is grayscale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("jpeg-ycbcr.tiff", false)]
    [Arguments("jpeg-ycbcr-tiled.tiff", false)]
    [Arguments("jpeg-gray.tiff", true)]
    public async Task JpegDecodes(string name, bool gray)
    {
        var frame = Decode(name);
        await Assert.That(frame.Format).IsEqualTo(gray ? PixelFormats.Gray8 : PixelFormats.Bgr32);
        await Assert.That(frame.PixelWidth).IsEqualTo(JpegWidth);
        await Assert.That(frame.PixelHeight).IsEqualTo(JpegHeight);
        var pixels = new byte[JpegWidth * JpegHeight * Bgra];
        new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0).CopyPixels(pixels, JpegWidth * Bgra, 0);
        int worst = 0;
        for (int y = 0; y < JpegHeight; y++)
        {
            for (int x = 0; x < JpegWidth; x++)
            {
                int offset = ((y * JpegWidth) + x) * Bgra;
                for (int channel = 0; channel < Red + 1; channel++)
                {
                    int expected = JpegChannel(x, y, gray ? 0 : channel);
                    worst = Math.Max(worst, Math.Abs(pixels[offset + Red - channel] - expected));
                }

                worst = Math.Max(worst, byte.MaxValue - pixels[offset + Alpha]);
            }
        }

        await Assert.That(worst).IsLessThanOrEqualTo(JpegTolerance);
    }

    /// <summary>Uncompressed YCbCr with the default 2 x 2 subsampling converts to RGB with the default coefficients and reference range.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task YCbCrDecodes()
    {
        const int Width = 6;
        const int Height = 4;
        const int Block = 2;
        const int LumaBase = 30;
        const int LumaColumn = 35;
        const int LumaRow = 11;
        const int BlueBase = 100;
        const int BlueStep = 30;
        const int RedBase = 160;
        const int RedRowStep = 50;
        const int RedColumnStep = 7;
        var frame = Decode("ycbcr-raw.tiff");
        await Assert.That(frame.Format == PixelFormats.Bgra32).IsTrue();
        var pixels = new byte[Width * Height * Bgra];
        frame.CopyPixels(pixels, Width * Bgra, 0);
        int worst = 0;
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                int luma = LumaBase + (x * LumaColumn) + (y * LumaRow);
                int blue = BlueBase + ((x / Block) * BlueStep);
                int red = RedBase - ((y / Block) * RedRowStep) + ((x / Block) * RedColumnStep);
                var (r, g, b) = ToRgb(luma, blue, red);
                int offset = ((y * Width) + x) * Bgra;
                worst = Math.Max(worst, Math.Abs(pixels[offset + Red] - r));
                worst = Math.Max(worst, Math.Abs(pixels[offset + 1] - g));
                worst = Math.Max(worst, Math.Abs(pixels[offset] - b));
            }
        }

        await Assert.That(worst).IsLessThanOrEqualTo(1);
    }

    /// <summary>2- and 4-bit grayscale decode as <c>Gray4</c>; white-is-zero samples are inverted.</summary>
    /// <param name="name">The fixture.</param>
    /// <param name="bits">The stored bits per sample.</param>
    /// <param name="whiteIsZero">Whether zero is white.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("gray4-packbits.tiff", 4, false)]
    [Arguments("gray4-whiteiszero-packbits.tiff", 4, true)]
    [Arguments("gray2-packbits.tiff", 2, false)]
    public async Task PackedGrayDecodesAsGray4(string name, int bits, bool whiteIsZero)
    {
        const int Width = 13;
        const int Height = 5;
        const int Nibble = 4;
        const int NibbleMaximum = 15;
        const int PixelsPerByte = 2;
        const int ColumnStep = 3;
        var frame = Decode(name);
        await Assert.That(frame.Format == PixelFormats.Gray4).IsTrue();
        const int RowBytes = ((Width * Nibble) + ByteBits - 1) / ByteBits;
        var pixels = new byte[RowBytes * Height];
        frame.CopyPixels(pixels, RowBytes, 0);
        int maximum = (1 << bits) - 1;
        int mismatches = 0;
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                int stored = ((x * ColumnStep) + y) % (maximum + 1);
                int level = stored * NibbleMaximum / maximum;
                int expected = whiteIsZero ? NibbleMaximum - level : level;
                int actual = (pixels[(y * RowBytes) + (x / PixelsPerByte)] >> ((x & 1) == 0 ? Nibble : 0)) & NibbleMaximum;
                mismatches += actual == expected ? 0 : 1;
            }
        }

        await Assert.That(mismatches).IsEqualTo(0);
    }

    /// <summary>32-bit floating-point grayscale with the floating-point predictor decodes as <c>Gray32Float</c> with the stored values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FloatGrayWithFloatingPointPredictorDecodes()
    {
        const int Width = 19;
        const int Height = 7;
        const float Column = 0.031F;
        const float Row = 0.017F;
        const float Offset = 0.25F;
        var frame = Decode("grayfloat-deflate-predictor3.tiff");
        await Assert.That(frame.Format == PixelFormats.Gray32Float).IsTrue();
        var pixels = new byte[Width * Height * FloatSize];
        frame.CopyPixels(pixels, Width * FloatSize, 0);
        int mismatches = 0;
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                float expected = (x * Column) - (y * Row) + Offset;
                float actual = BinaryPrimitives.ReadSingleLittleEndian(pixels.AsSpan(((y * Width) + x) * FloatSize));
                mismatches += BitConverter.SingleToInt32Bits(actual) == BitConverter.SingleToInt32Bits(expected) ? 0 : 1;
            }
        }

        await Assert.That(mismatches).IsEqualTo(0);
    }

    /// <summary>A truncated CCITT strip is malformed data.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TruncatedCcittIsRejected()
    {
        byte[] encoded = Fixture("ccitt-g4.tiff");
        int directory = (int)BinaryPrimitives.ReadUInt32LittleEndian(encoded.AsSpan(FloatSize));
        byte[] damaged = (byte[])encoded.Clone();
        damaged.AsSpan(ByteBits, directory - ByteBits).Clear();
        await Assert.That(() => new SkiaImageDecoder().DecodeFrames(damaged, BitmapCreateOptions.None)).Throws<FormatException>();
    }

    /// <summary>Gets whether a pixel of the bilevel fixtures is black.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>Whether the pixel is black.</returns>
    private static bool Black(int x, int y)
    {
        const int Period = 5;
        const int Stripes = 3;
        const int Prime = 17;
        const int BandStart = 900;
        const int BandEnd = 1700;
        const int BandRows = 4;
        const int BandRow = 2;
        return y switch
        {
            0 => false,
            1 => true,
            _ => (((x / (1 + (y % Period))) + y) % Stripes == 0) || (((x * x) + y) % Prime == 0) || (x is > BandStart and < BandEnd && (y & (BandRows - 1)) == BandRow),
        };
    }

    /// <summary>Gets a sample of the 16-bit grayscale fixtures.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The sample.</returns>
    private static ushort Gray16(int x, int y)
    {
        const int ColumnStep = 2311;
        const int RowStep = 4093;
        const int CrossStep = 17;
        return unchecked((ushort)((x * ColumnStep) + (y * RowStep) + (x * y * CrossStep)));
    }

    /// <summary>Gets a color sample of the 16-bit color fixtures.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="channel">The channel: red, green or blue.</param>
    /// <returns>The sample.</returns>
    private static ushort Rgb16(int x, int y, int channel)
    {
        const int ColumnStep = 1013;
        const int RowStep = 523;
        const int ChannelStep = 7777;
        return unchecked((ushort)((x * ColumnStep * (channel + 1)) + (y * RowStep) + (channel * ChannelStep)));
    }

    /// <summary>Gets the alpha sample of the 16-bit color fixtures.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The sample.</returns>
    private static ushort Alpha16(int x, int y)
    {
        const int Step = 997;
        return unchecked((ushort)((x + y) * Step));
    }

    /// <summary>Gets a channel of the JPEG fixtures' source.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="channel">The channel: red, green or blue; red for gray.</param>
    /// <returns>The source sample.</returns>
    private static int JpegChannel(int x, int y, int channel)
    {
        const int Middle = 128;
        const int Slope = 4;
        return channel switch
        {
            0 => x * byte.MaxValue / (JpegWidth - 1),
            1 => y * byte.MaxValue / (JpegHeight - 1),
            _ => Middle + ((x - y) / Slope),
        };
    }

    /// <summary>Converts a TIFF YCbCr sample with the default coefficients (0.299, 0.587, 0.114) and reference range.</summary>
    /// <param name="luma">The luma.</param>
    /// <param name="blue">The blue difference.</param>
    /// <param name="red">The red difference.</param>
    /// <returns>The rounded and clamped RGB.</returns>
    private static (int R, int G, int B) ToRgb(int luma, int blue, int red)
    {
        const double LumaRed = 0.299;
        const double LumaGreen = 0.587;
        const double LumaBlue = 0.114;
        const double Middle = 128;
        const double Two = 2;
        double r = luma + ((red - Middle) * (Two - (Two * LumaRed)));
        double b = luma + ((blue - Middle) * (Two - (Two * LumaBlue)));
        double g = (luma - (LumaBlue * b) - (LumaRed * r)) / LumaGreen;
        return (Clamp(r), Clamp(g), Clamp(b));
    }

    /// <summary>Rounds and clamps a channel.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The channel.</returns>
    private static int Clamp(double value) => (int)Math.Clamp(Math.Round(value, MidpointRounding.AwayFromZero), 0, byte.MaxValue);

    /// <summary>Copies a frame of 16-bit samples.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="channels">The samples per pixel.</param>
    /// <returns>The samples.</returns>
    private static ushort[] Words(BitmapSource frame, int width, int height, int channels)
    {
        int stride = width * channels * WordSize;
        var bytes = new byte[stride * height];
        frame.CopyPixels(bytes, stride, 0);
        var values = new ushort[width * height * channels];
        for (int index = 0; index < values.Length; index++)
        {
            values[index] = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(index * WordSize));
        }

        return values;
    }

    /// <summary>Decodes the first frame of a fixture.</summary>
    /// <param name="name">The fixture.</param>
    /// <returns>The frame.</returns>
    private static BitmapSource Decode(string name) => new SkiaImageDecoder().DecodeFrames(Fixture(name), BitmapCreateOptions.None)[0];

    /// <summary>Reads a fixture.</summary>
    /// <param name="name">The fixture.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Fixture(string name) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TiffFixtures", name));
}
