// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Exercises the portable host's uncompressed TIFF frame decoder.</summary>
[NotInParallel]
public sealed class TiffFrameDecoderTests
{
    /// <summary>The fixture width and height.</summary>
    private const int Side = 2;

    /// <summary>The opaque four-level grayscale fixture in BGRA order.</summary>
    private const string OpaqueGrayHex = "000000FF404040FF808080FFFFFFFFFF";

    /// <summary>The number of frames in the round-trip fixture.</summary>
    private const int TwoFrames = 2;

    /// <summary>The fixture stride.</summary>
    private const int Stride = 8;

    /// <summary>The fixture resolution.</summary>
    private const double Dpi = 96;

    /// <summary>The TIFF compression tag.</summary>
    private const ushort CompressionTag = 259;

    /// <summary>The photometric interpretation tag.</summary>
    private const ushort PhotometricTag = 262;

    /// <summary>The TIFF fill-order tag.</summary>
    private const ushort FillOrderTag = 266;

    /// <summary>The horizontal predictor tag.</summary>
    private const ushort PredictorTag = 317;

    /// <summary>The TIFF color-map tag.</summary>
    private const ushort ColorMapTag = 320;

    /// <summary>The PackBits compression identifier.</summary>
    private const ushort PackBitsCompression = 32_773;

    /// <summary>The Adobe Deflate compression identifier.</summary>
    private const ushort DeflateCompression = 8;

    /// <summary>The extra samples tag.</summary>
    private const ushort ExtraSamplesTag = 338;

    /// <summary>The TIFF image width tag.</summary>
    private const ushort WidthTag = 256;

    /// <summary>The TIFF strip offsets tag.</summary>
    private const ushort StripOffsetsTag = 273;

    /// <summary>The TIFF strip byte counts tag.</summary>
    private const ushort StripLengthsTag = 279;

    /// <summary>The TIFF horizontal resolution tag.</summary>
    private const ushort ResolutionXTag = 282;

    /// <summary>The TIFF resolution unit tag.</summary>
    private const ushort ResolutionUnitTag = 296;

    /// <summary>The TIFF centimetre resolution unit.</summary>
    private const ushort CentimetreUnit = 3;

    /// <summary>The number of centimetres per inch.</summary>
    private const double CentimetresPerInch = 2.54;

    /// <summary>The TIFF LONG offset in the header.</summary>
    private const int FirstDirectoryOffset = 4;

    /// <summary>The size of a directory entry.</summary>
    private const int EntrySize = 12;

    /// <summary>The size of the directory entry count.</summary>
    private const int CountSize = 2;

    /// <summary>The location of the entry's inline value.</summary>
    private const int ValueOffset = 8;

    /// <summary>An unsupported TIFF compression identifier.</summary>
    private const ushort UnsupportedCompression = 6;

    /// <summary>Opaque fixture pixels in BGRA order.</summary>
    private static readonly byte[] OpaquePixels = [0, 0, 255, 255, 0, 255, 0, 255, 255, 0, 0, 255, 16, 32, 64, 255];

    /// <summary>Unassociated-alpha fixture pixels in BGRA order.</summary>
    private static readonly byte[] AlphaPixels = [0, 0, 255, 128, 0, 255, 0, 255, 255, 0, 0, 64, 16, 32, 64, 0];

    /// <summary>An 8-bit grayscale TIFF with a single strip.</summary>
    private static readonly byte[] GrayTiff = Convert.FromHexString(
        "49492A00080000000900" +
        "000104000100000002000000" +
        "010104000100000002000000" +
        "020103000100000008000000" +
        "030103000100000001000000" +
        "060103000100000001000000" +
        "11010400010000007A000000" +
        "150103000100000001000000" +
        "160104000100000002000000" +
        "170104000100000004000000" +
        "00000000004080FF");

    /// <summary>A grayscale TIFF using PackBits literal, repeated and no-op runs.</summary>
    private static readonly byte[] PackBitsGray = Convert.FromHexString(
        "49492A00080000000900" +
        "000104000100000002000000" +
        "010104000100000002000000" +
        "020103000100000008000000" +
        "030103000100000005800000" +
        "060103000100000001000000" +
        "11010400010000007A000000" +
        "150103000100000001000000" +
        "160104000100000002000000" +
        "170104000100000006000000" +
        "00000000FF00800140FF");

    /// <summary>A grayscale TIFF with a zlib-wrapped Deflate strip.</summary>
    private static readonly byte[] DeflateGray = Convert.FromHexString(
        "49492A00080000000900" +
        "000104000100000002000000" +
        "010104000100000002000000" +
        "020103000100000008000000" +
        "030103000100000008000000" +
        "060103000100000001000000" +
        "11010400010000007A000000" +
        "150103000100000001000000" +
        "160104000100000002000000" +
        "17010400010000000C000000" +
        "00000000789C637068F80F0002C301C0");

    /// <summary>A big-endian planar RGB TIFF with zlib-wrapped strips.</summary>
    private static readonly byte[] DeflatePlanarRgb = Convert.FromHexString(
        "4D4D002A00000008000A" +
        "010000040000000100000002" +
        "010100040000000100000002" +
        "010200030000000300000086" +
        "010300030000000100080000" +
        "010600030000000100020000" +
        "01110004000000030000008C" +
        "011500030000000100030000" +
        "011600040000000100000002" +
        "011700040000000300000098" +
        "011C00030000000100020000" +
        "00000000000800080008" +
        "000000A4000000B0000000BC0000000C0000000C0000000C" +
        "789CFBCFC0E0000004400140789C63F8CFA0000003210120789C6360F82F000002120110");

    /// <summary>An 8-bit grayscale TIFF with horizontal differences in each row.</summary>
    private static readonly byte[] PredictedGray = Convert.FromHexString(
        "49492A00080000000A00" +
        "000104000100000002000000" +
        "010104000100000002000000" +
        "020103000100000008000000" +
        "030103000100000001000000" +
        "060103000100000001000000" +
        "110104000100000086000000" +
        "150103000100000001000000" +
        "160104000100000002000000" +
        "170104000100000004000000" +
        "3D0103000100000002000000" +
        "000000000A0A1E0A");

    /// <summary>An 8-bit RGB TIFF with per-channel horizontal differences.</summary>
    private static readonly byte[] PredictedRgb = Convert.FromHexString(
        "49492A00080000000A00" +
        "000104000100000002000000" +
        "010104000100000002000000" +
        "020103000100000008000000" +
        "030103000100000001000000" +
        "060103000100000002000000" +
        "110104000100000086000000" +
        "150103000100000003000000" +
        "160104000100000002000000" +
        "17010400010000000C000000" +
        "3D0103000100000002000000" +
        "00000000FF000001FF000000FF402011");

    /// <summary>A PackBits planar RGB TIFF with horizontal differences.</summary>
    private static readonly byte[] PredictedPlanarRgb = Convert.FromHexString(
        "4D4D002A00000008000B" +
        "010000040000000100000002" +
        "010100040000000100000002" +
        "010200030000000300000092" +
        "010300030000000180050000" +
        "010600030000000100020000" +
        "011100040000000600000098" +
        "011500030000000100030000" +
        "011600040000000100000001" +
        "0117000400000006000000B0" +
        "011C00030000000100020000" +
        "013D00030000000100020000" +
        "00000000000800080008" +
        "000000C8000000CB000000CE000000D1000000D4000000D7" +
        "000000030000000300000003000000030000000300000003" +
        "01FF010100400100FF01002001000001FF11");

    /// <summary>An RGB TIFF using a PackBits literal run for each row.</summary>
    private static readonly byte[] PackBitsRgb = Convert.FromHexString(
        "49492A00080000000900" +
        "000104000100000002000000" +
        "010104000100000002000000" +
        "020103000100000008000000" +
        "030103000100000005800000" +
        "060103000100000002000000" +
        "11010400010000007A000000" +
        "150103000100000003000000" +
        "160104000100000002000000" +
        "17010400010000000E000000" +
        "0000000005FF000000FF00050000FF402010");

    /// <summary>An 8-bit grayscale TIFF with unassociated alpha.</summary>
    private static readonly byte[] GrayAlphaTiff = Convert.FromHexString(
        "49492A00080000000A00" +
        "000104000100000002000000" +
        "010104000100000002000000" +
        "020103000200000008000800" +
        "030103000100000001000000" +
        "060103000100000001000000" +
        "110104000100000086000000" +
        "150103000100000002000000" +
        "160104000100000002000000" +
        "170104000100000008000000" +
        "520103000100000002000000" +
        "00000000008040FF8080FF40");

    /// <summary>A big-endian RGB fixture with one strip per row.</summary>
    private static readonly byte[] BigEndianStrips = Convert.FromHexString(
        "4D4D002A00000008000A" +
        "010000040000000100000002" +
        "010100040000000100000002" +
        "010200030000000300000086" +
        "010300030000000100010000" +
        "010600030000000100020000" +
        "01110004000000020000008C" +
        "011500030000000100030000" +
        "011600040000000100000001" +
        "011700040000000200000094" +
        "011C00030000000100010000" +
        "000000000008000800080000009C000000A20000000600000006FF000000FF000000FF402010");

    /// <summary>A big-endian RGB fixture with two strips per color plane.</summary>
    private static readonly byte[] PlanarRgb = Convert.FromHexString(
        "4D4D002A00000008000A" +
        "010000040000000100000002" +
        "010100040000000100000002" +
        "010200030000000300000086" +
        "010300030000000100010000" +
        "010600030000000100020000" +
        "01110004000000060000008C" +
        "011500030000000100030000" +
        "011600040000000100000001" +
        "0117000400000006000000A4" +
        "011C00030000000100020000" +
        "00000000000800080008" +
        "000000BC000000BE000000C0000000C2000000C4000000C6" +
        "000000020000000200000002000000020000000200000002" +
        "FF00004000FF00200000FF10");

    /// <summary>A big-endian planar RGB image with PackBits-compressed row strips.</summary>
    private static readonly byte[] PackBitsPlanarRgb = Convert.FromHexString(
        "4D4D002A00000008000A" +
        "010000040000000100000002" +
        "010100040000000100000002" +
        "010200030000000300000086" +
        "010300030000000180050000" +
        "010600030000000100020000" +
        "01110004000000060000008C" +
        "011500030000000100030000" +
        "011600040000000100000001" +
        "0117000400000006000000A4" +
        "011C00030000000100020000" +
        "00000000000800080008" +
        "000000BC000000BF000000C2000000C5000000C8000000CB" +
        "000000030000000300000003000000030000000300000003" +
        "01FF000100400100FF01002001000001FF10");

    /// <summary>A grayscale and alpha image with independently compressed planar strips.</summary>
    private static readonly byte[] PackBitsPlanarGrayAlpha = Convert.FromHexString(
        "4D4D002A00000008000B" +
        "010000040000000100000002" +
        "010100040000000100000002" +
        "010200030000000200080008" +
        "010300030000000180050000" +
        "010600030000000100000000" +
        "011100040000000400000092" +
        "011500030000000100020000" +
        "011600040000000100000001" +
        "0117000400000004000000A2" +
        "011C00030000000100020000" +
        "015200030000000100020000" +
        "00000000" +
        "000000B2000000B5000000B8000000BB" +
        "00000003000000030000000300000003" +
        "0100400180FF0180FF014000");

    /// <summary>An RGBA image with independently compressed planar strips.</summary>
    private static readonly byte[] PackBitsPlanarRgba = Convert.FromHexString(
        "4D4D002A00000008000B" +
        "010000040000000100000002" +
        "010100040000000100000002" +
        "010200030000000400000092" +
        "010300030000000180050000" +
        "010600030000000100020000" +
        "01110004000000080000009A" +
        "011500030000000100040000" +
        "011600040000000100000001" +
        "0117000400000008000000BA" +
        "011C00030000000100020000" +
        "015200030000000100020000" +
        "000000000008000800080008" +
        "000000DA000000DD000000E0000000E3000000E6000000E9000000EC000000EF" +
        "0000000300000003000000030000000300000003000000030000000300000003" +
        "01FF000100400100FF01002001000001FF100180FF014000");

    /// <summary>A big-endian straight-alpha RGBA fixture with two strips per plane.</summary>
    private static readonly byte[] PlanarRgba = Convert.FromHexString(
        "4D4D002A00000008000B" +
        "010000040000000100000002" +
        "010100040000000100000002" +
        "010200030000000400000092" +
        "010300030000000100010000" +
        "010600030000000100020000" +
        "01110004000000080000009A" +
        "011500030000000100040000" +
        "011600040000000100000001" +
        "0117000400000008000000BA" +
        "011C00030000000100020000" +
        "015200030000000100020000" +
        "000000000008000800080008" +
        "000000DA000000DC000000DE000000E0000000E2000000E4000000E6000000E8" +
        "0000000200000002000000020000000200000002000000020000000200000002" +
        "FF00004000FF00200000FF1080FF4000");

    /// <summary>A big-endian grayscale and straight-alpha fixture with two strips per plane.</summary>
    private static readonly byte[] PlanarGrayAlpha = Convert.FromHexString(
        "4D4D002A00000008000B" +
        "010000040000000100000002" +
        "010100040000000100000002" +
        "010200030000000200080008" +
        "010300030000000100010000" +
        "010600030000000100000000" +
        "011100040000000400000092" +
        "011500030000000100020000" +
        "011600040000000100000001" +
        "0117000400000004000000A2" +
        "011C00030000000100020000" +
        "015200030000000100020000" +
        "00000000" +
        "000000B2000000B4000000B6000000B8" +
        "00000002000000020000000200000002" +
        "004080FF80FF4000");

    /// <summary>A big-endian grayscale fixture marked planar with two row strips.</summary>
    private static readonly byte[] PlanarGray = Convert.FromHexString(
        "4D4D002A00000008000A" +
        "010000040000000100000002" +
        "010100040000000100000002" +
        "010200030000000100080000" +
        "010300030000000100010000" +
        "010600030000000100010000" +
        "011100040000000200000086" +
        "011500030000000100010000" +
        "011600040000000100000001" +
        "01170004000000020000008E" +
        "011C00030000000100020000" +
        "0000000000000096000000980000000200000002004080FF");

    /// <summary>A libtiff-generated LZW image exercises dictionary growth with independently generated pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LibTiffLzwGrayscaleDecodes()
    {
        const int Width = 128;
        const int Height = 64;
        const int Multiplier = 73;
        const int ShiftOne = 3;
        const int ShiftTwo = 7;
        const int PixelBytes = 4;
        const int Red = 2;
        const int Alpha = 3;
        byte[] encoded = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "lzw-reference.tiff"));
        var decoder = new SkiaImageDecoder();
        byte[] pixels = decoder.DecodeBgra32(encoded, out int width, out int height);
        await Assert.That(width).IsEqualTo(Width);
        await Assert.That(height).IsEqualTo(Height);
        bool matches = true;
        for (int index = 0; index < Width * Height; index++)
        {
            byte expected = unchecked((byte)((index * Multiplier) ^ (index >> ShiftOne) ^ (index >> ShiftTwo)));
            int offset = index * PixelBytes;
            matches &= pixels[offset] == expected && pixels[offset + 1] == expected && pixels[offset + Red] == expected && pixels[offset + Alpha] == byte.MaxValue;
        }

        await Assert.That(matches).IsTrue();
    }

    /// <summary>A libtiff RGB image combines LZW with horizontal prediction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LibTiffLzwRgbWithPredictorDecodes()
    {
        const int Width = 64;
        const int Height = 32;
        const int RedMultiplier = 17;
        const int GreenMultiplier = 37;
        const int GreenOffset = 9;
        const int BlueMultiplier = 71;
        const int BlueOffset = 23;
        const int PixelBytes = 4;
        const int Red = 2;
        const int Alpha = 3;
        byte[] encoded = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "lzw-rgb-predictor.tiff"));
        byte[] pixels = new SkiaImageDecoder().DecodeBgra32(encoded, out int width, out int height);
        await Assert.That(width).IsEqualTo(Width);
        await Assert.That(height).IsEqualTo(Height);
        bool matches = true;
        for (int index = 0; index < Width * Height; index++)
        {
            int offset = index * PixelBytes;
            matches &= pixels[offset] == unchecked((byte)((index * BlueMultiplier) + BlueOffset)) &&
                pixels[offset + 1] == unchecked((byte)((index * GreenMultiplier) + GreenOffset)) &&
                pixels[offset + Red] == unchecked((byte)(index * RedMultiplier)) && pixels[offset + Alpha] == byte.MaxValue;
        }

        await Assert.That(matches).IsTrue();
    }

    /// <summary>An LZW strip without its initial clear code is rejected.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task LzwWithoutClearIsRejected()
    {
        const int FirstStripByte = 8;
        byte[] encoded = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "lzw-reference.tiff"));
        encoded[FirstStripByte] = 0;
        await Assert.That(() => new SkiaImageDecoder().DecodeFrames(encoded, BitmapCreateOptions.None)).Throws<FormatException>();
    }

    /// <summary>Incomplete or out-of-range TIFF color maps are rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidPaletteIsRejected()
    {
        const int CountOffset = 4;
        byte[] encoded = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "palette-lzw.tiff"));
        int directory = DirectoryOffset(encoded);
        int count = BinaryPrimitives.ReadUInt16LittleEndian(encoded.AsSpan(directory));
        int colorMap = FindEntry(encoded, directory, count, ColorMapTag);
        byte[] shortMap = (byte[])encoded.Clone();
        BinaryPrimitives.WriteUInt32LittleEndian(shortMap.AsSpan(colorMap + CountOffset), 1);
        var decoder = new SkiaImageDecoder();
        await Assert.That(() => decoder.DecodeFrames(shortMap, BitmapCreateOptions.None)).Throws<FormatException>();
        byte[] badOffset = (byte[])encoded.Clone();
        BinaryPrimitives.WriteUInt32LittleEndian(badOffset.AsSpan(colorMap + ValueOffset), uint.MaxValue);
        await Assert.That(() => decoder.DecodeFrames(badOffset, BitmapCreateOptions.None)).Throws<FormatException>();
    }

    /// <summary>Unknown packed fill-order values are rejected.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task PackedPaletteUnknownFillOrderIsRejected()
    {
        const ushort UnknownFillOrder = 3;
        byte[] encoded = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "palette4-lzw.tiff"));
        int directory = DirectoryOffset(encoded);
        int count = BinaryPrimitives.ReadUInt16LittleEndian(encoded.AsSpan(directory));
        int fillOrder = FindEntry(encoded, directory, count, FillOrderTag);
        BinaryPrimitives.WriteUInt16LittleEndian(encoded.AsSpan(fillOrder + ValueOffset), UnknownFillOrder);
        await Assert.That(() => new SkiaImageDecoder().DecodeFrames(encoded, BitmapCreateOptions.None)).Throws<NotSupportedException>();
    }

    /// <summary>The LZW next-code case and a dictionary reset preserve output order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LzwNextCodeAndResetDecode()
    {
        const int ExpectedLength = 4;
        byte[] encoded = Convert.FromHexString("80106050021404");
        byte[] expected = "AAAB"u8.ToArray();
        await Assert.That(TiffLzwDecoder.Decode(encoded, ExpectedLength).SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Missing end codes and output-size mismatches are rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IncompleteLzwStreamIsRejected()
    {
        const int ExpectedLength = 3;
        byte[] incomplete = Convert.FromHexString("80106050");
        byte[] complete = Convert.FromHexString("8010605010");
        await Assert.That(() => TiffLzwDecoder.Decode(incomplete, ExpectedLength)).Throws<FormatException>();
        await Assert.That(() => TiffLzwDecoder.Decode(complete, ExpectedLength + 1)).Throws<FormatException>();
        await Assert.That(() => TiffLzwDecoder.Decode(complete, ExpectedLength - 1)).Throws<FormatException>();
    }

    /// <summary>Encoder-produced RGB and RGBA frames decode to frozen independent snapshots.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EncoderFramesRoundTripWithAlpha()
    {
        byte[] bytes = Encode(OpaquePixels, AlphaPixels);
        var decoder = new SkiaImageDecoder();
        var frames = decoder.DecodeFrames(bytes, BitmapCreateOptions.None);
        await Assert.That(frames.Count).IsEqualTo(TwoFrames);
        await AssertFrame(frames[0], OpaquePixels);
        await AssertFrame(frames[1], AlphaPixels);
        await AssertFrame(decoder.Decode(bytes), OpaquePixels);
        byte[] first = decoder.DecodeBgra32(bytes, out int width, out int height);
        await Assert.That(width).IsEqualTo(Side);
        await Assert.That(height).IsEqualTo(Side);
        await Assert.That(first.SequenceEqual(OpaquePixels)).IsTrue();
        byte[] png = decoder.EncodePng(bytes);
        await Assert.That(png.AsSpan().StartsWith(Convert.FromHexString("89504E470D0A1A0A"))).IsTrue();
    }

    /// <summary>Big-endian directories and separate row strips decode in raster order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BigEndianMultipleStripsDecode()
    {
        var frames = new SkiaImageDecoder().DecodeFrames(BigEndianStrips, BitmapCreateOptions.None);
        await Assert.That(frames.Count).IsEqualTo(1);
        await AssertFrame(frames[0], OpaquePixels);
    }

    /// <summary>Planar RGB is decoded by plane and strip, preserving raster order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BigEndianPlanarRgbStripsDecode()
    {
        var decoder = new SkiaImageDecoder();
        var frames = decoder.DecodeFrames(PlanarRgb, BitmapCreateOptions.None);
        await Assert.That(frames.Count).IsEqualTo(1);
        await AssertFrame(frames[0], OpaquePixels);
        await Assert.That(decoder.DecodeBgra32(PlanarRgb, out _, out _).SequenceEqual(OpaquePixels)).IsTrue();
    }

    /// <summary>PackBits strips are independently expanded in plane and row order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PackBitsPlanarRgbStripsDecode()
    {
        var decoder = new SkiaImageDecoder();
        await AssertFrame(decoder.DecodeFrames(PackBitsPlanarRgb, BitmapCreateOptions.None)[0], OpaquePixels);
        await Assert.That(decoder.DecodeBgra32(PackBitsPlanarRgb, out _, out _).SequenceEqual(OpaquePixels)).IsTrue();
    }

    /// <summary>PackBits grayscale planes preserve white-is-zero and straight alpha.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PackBitsPlanarGrayscaleAlphaDecodes()
    {
        byte[] expected = Convert.FromHexString("FFFFFF80BFBFBFFF7F7F7F4000000000");
        var decoder = new SkiaImageDecoder();
        await AssertFrame(decoder.DecodeFrames(PackBitsPlanarGrayAlpha, BitmapCreateOptions.None)[0], expected);
    }

    /// <summary>PackBits RGBA planes retain their straight alpha samples.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PackBitsPlanarRgbaDecodes()
    {
        var decoder = new SkiaImageDecoder();
        await AssertFrame(decoder.DecodeFrames(PackBitsPlanarRgba, BitmapCreateOptions.None)[0], AlphaPixels);
    }

    /// <summary>A truncated compressed plane is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TruncatedPackBitsPlanarStripIsRejected()
    {
        byte[] truncated = PackBitsPlanarRgb[..^1];
        await Assert.That(() => new SkiaImageDecoder().DecodeFrames(truncated, BitmapCreateOptions.None)).Throws<FormatException>();
    }

    /// <summary>Planar RGBA keeps each unassociated alpha sample with its color.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BigEndianPlanarRgbaStripsDecode()
    {
        var decoder = new SkiaImageDecoder();
        var frames = decoder.DecodeFrames(PlanarRgba, BitmapCreateOptions.None);
        await Assert.That(frames.Count).IsEqualTo(1);
        await AssertFrame(frames[0], AlphaPixels);
        await Assert.That(decoder.DecodeBgra32(PlanarRgba, out _, out _).SequenceEqual(AlphaPixels)).IsTrue();
    }

    /// <summary>An RGBA image whose extra sample is associated alpha keeps its premultiplied samples and reports the premultiplied format.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AssociatedAlphaRgbaDecodesAsPremultiplied()
    {
        const int ExtraSamplesValueLowByte = 139;
        byte[] encoded = (byte[])PlanarRgba.Clone();
        encoded[ExtraSamplesValueLowByte] = 1;
        var frame = new SkiaImageDecoder().DecodeFrames(encoded, BitmapCreateOptions.None)[0];
        var pixels = new byte[AlphaPixels.Length];
        frame.CopyPixels(pixels, Stride, 0);

        await Assert.That(frame.Format == PixelFormats.Pbgra32).IsTrue();
        await Assert.That(pixels.SequenceEqual(AlphaPixels)).IsTrue();
    }

    /// <summary>An RGBA image with an unspecified extra sample is rejected, as before.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnspecifiedAlphaRgbaIsRejected()
    {
        const int ExtraSamplesValueLowByte = 139;
        byte[] encoded = (byte[])PlanarRgba.Clone();
        encoded[ExtraSamplesValueLowByte] = 0;

        await Assert.That(() => new SkiaImageDecoder().DecodeFrames(encoded, BitmapCreateOptions.None)).Throws<NotSupportedException>();
    }

    /// <summary>Planar grayscale applies both intensity interpretations while retaining straight alpha.</summary>
    /// <param name="blackIsZero">Whether zero represents black.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BigEndianPlanarGrayscaleAlphaDecodes(bool blackIsZero)
    {
        const int PhotometricLowByte = 67;
        byte[] encoded = (byte[])PlanarGrayAlpha.Clone();
        encoded[PhotometricLowByte] = blackIsZero ? (byte)1 : (byte)0;
        byte[] expected = Convert.FromHexString(blackIsZero
            ? "00000080404040FF80808040FFFFFF00"
            : "FFFFFF80BFBFBFFF7F7F7F4000000000");
        var decoder = new SkiaImageDecoder();
        await AssertFrame(decoder.DecodeFrames(encoded, BitmapCreateOptions.None)[0], expected);
        await Assert.That(decoder.DecodeBgra32(encoded, out _, out _).SequenceEqual(expected)).IsTrue();
    }

    /// <summary>A planar grayscale image without alpha is opaque.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BigEndianPlanarGrayscaleIsOpaque()
    {
        byte[] expected = Convert.FromHexString(OpaqueGrayHex);
        var decoder = new SkiaImageDecoder();
        await AssertFrame(decoder.DecodeFrames(PlanarGray, BitmapCreateOptions.None)[0], expected);
    }

    /// <summary>A truncated grayscale alpha plane is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TruncatedPlanarGrayscaleAlphaIsRejected()
    {
        byte[] truncated = PlanarGrayAlpha[..^1];
        await Assert.That(() => new SkiaImageDecoder().DecodeFrames(truncated, BitmapCreateOptions.None)).Throws<FormatException>();
    }

    /// <summary>A truncated planar alpha strip is rejected before any pixel read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TruncatedPlanarAlphaStripIsRejected()
    {
        byte[] truncated = PlanarRgba[..^1];
        await Assert.That(() => new SkiaImageDecoder().DecodeFrames(truncated, BitmapCreateOptions.None)).Throws<FormatException>();
    }

    /// <summary>A truncated planar strip is rejected before reading its pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TruncatedPlanarStripIsRejected()
    {
        byte[] truncated = PlanarRgb[..^1];
        await Assert.That(() => new SkiaImageDecoder().DecodeFrames(truncated, BitmapCreateOptions.None)).Throws<FormatException>();
    }

    /// <summary>Both grayscale interpretations preserve the expected sample brightness.</summary>
    /// <param name="whiteIsZero">Whether zero represents white.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GrayscaleSamplesDecode(bool whiteIsZero)
    {
        byte[] bytes = (byte[])GrayTiff.Clone();
        if (whiteIsZero)
        {
            int directory = DirectoryOffset(bytes);
            int count = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(directory));
            int photometric = FindEntry(bytes, directory, count, PhotometricTag);
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(photometric + ValueOffset), 0);
        }

        byte[] expected = Convert.FromHexString(whiteIsZero
            ? "FFFFFFFFBFBFBFFF7F7F7FFF000000FF"
            : OpaqueGrayHex);
        var decoder = new SkiaImageDecoder();
        var frames = decoder.DecodeFrames(bytes, BitmapCreateOptions.None);
        await Assert.That(frames.Count).IsEqualTo(1);
        await AssertFrame(frames[0], expected);
        await Assert.That(decoder.DecodeBgra32(bytes, out _, out _).SequenceEqual(expected)).IsTrue();
    }

    /// <summary>PackBits literal, repeat and no-op runs decode to grayscale pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PackBitsGrayscaleRunsDecode()
    {
        byte[] expected = Convert.FromHexString("000000FF000000FF404040FFFFFFFFFF");
        var decoder = new SkiaImageDecoder();
        await AssertFrame(decoder.DecodeFrames(PackBitsGray, BitmapCreateOptions.None)[0], expected);
        await Assert.That(decoder.DecodeBgra32(PackBitsGray, out _, out _).SequenceEqual(expected)).IsTrue();
    }

    /// <summary>A zlib-wrapped Deflate strip decodes to grayscale pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeflateGrayscaleDecodes()
    {
        byte[] expected = Convert.FromHexString(OpaqueGrayHex);
        var decoder = new SkiaImageDecoder();
        await AssertFrame(decoder.DecodeFrames(DeflateGray, BitmapCreateOptions.None)[0], expected);
        await Assert.That(decoder.DecodeBgra32(DeflateGray, out _, out _).SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Deflate-compressed color planes are expanded independently.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task DeflatePlanarRgbDecodes() =>
        AssertFrame(new SkiaImageDecoder().DecodeFrames(DeflatePlanarRgb, BitmapCreateOptions.None)[0], OpaquePixels);

    /// <summary>Legacy Deflate uses the same zlib-wrapped planar strip layout.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task LegacyDeflatePlanarRgbDecodes()
    {
        const int CompressionValueOffset = 54;
        const ushort LegacyDeflate = 32_946;
        byte[] encoded = (byte[])DeflatePlanarRgb.Clone();
        BinaryPrimitives.WriteUInt16BigEndian(encoded.AsSpan(CompressionValueOffset), LegacyDeflate);
        return AssertFrame(new SkiaImageDecoder().DecodeFrames(encoded, BitmapCreateOptions.None)[0], OpaquePixels);
    }

    /// <summary>Malformed, truncated and oversized Deflate output is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidDeflateIsRejected()
    {
        const int StripOffset = 122;
        const int OversizedEncodedLength = 13;
        byte[] malformed = (byte[])DeflateGray.Clone();
        malformed[StripOffset] = 0;
        var decoder = new SkiaImageDecoder();
        await Assert.That(() => decoder.DecodeFrames(malformed, BitmapCreateOptions.None)).Throws<FormatException>();
        byte[] truncated = DeflateGray[..^1];
        await Assert.That(() => decoder.DecodeFrames(truncated, BitmapCreateOptions.None)).Throws<FormatException>();
        int truncatedDirectory = DirectoryOffset(truncated);
        int truncatedCount = BinaryPrimitives.ReadUInt16LittleEndian(truncated.AsSpan(truncatedDirectory));
        int truncatedLengths = FindEntry(truncated, truncatedDirectory, truncatedCount, StripLengthsTag);
        BinaryPrimitives.WriteUInt32LittleEndian(truncated.AsSpan(truncatedLengths + ValueOffset), (uint)(truncated.Length - StripOffset));
        await Assert.That(() => decoder.DecodeFrames(truncated, BitmapCreateOptions.None)).Throws<FormatException>();
        byte[] oversized = (byte[])DeflateGray.Clone();
        int directory = DirectoryOffset(oversized);
        int count = BinaryPrimitives.ReadUInt16LittleEndian(oversized.AsSpan(directory));
        int lengths = FindEntry(oversized, directory, count, StripLengthsTag);
        BinaryPrimitives.WriteUInt32LittleEndian(oversized.AsSpan(lengths + ValueOffset), OversizedEncodedLength);
        Array.Resize(ref oversized, StripOffset + OversizedEncodedLength);
        Convert.FromHexString("789C637068F8CF0000048301C0").CopyTo(oversized, StripOffset);
        await Assert.That(() => decoder.DecodeFrames(oversized, BitmapCreateOptions.None)).Throws<FormatException>();
    }

    /// <summary>Deflate data is expanded before horizontal differencing is undone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeflateHorizontalPredictorDecodes()
    {
        const int ExpandedLength = 4;
        const int EncodedLength = 12;
        byte[] bytes = (byte[])PredictedGray.Clone();
        int directory = DirectoryOffset(bytes);
        int count = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(directory));
        int compression = FindEntry(bytes, directory, count, CompressionTag);
        int lengths = FindEntry(bytes, directory, count, StripLengthsTag);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(compression + ValueOffset), DeflateCompression);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(lengths + ValueOffset), EncodedLength);
        Array.Resize(ref bytes, bytes.Length - ExpandedLength + EncodedLength);
        Convert.FromHexString("789CE3E292E302000090003D").CopyTo(bytes, bytes.Length - EncodedLength);
        byte[] expected = Convert.FromHexString("0A0A0AFF141414FF1E1E1EFF282828FF");
        await AssertFrame(new SkiaImageDecoder().DecodeFrames(bytes, BitmapCreateOptions.None)[0], expected);
    }

    /// <summary>PackBits literal runs preserve RGB channel order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PackBitsRgbDecodes()
    {
        var decoder = new SkiaImageDecoder();
        await AssertFrame(decoder.DecodeFrames(PackBitsRgb, BitmapCreateOptions.None)[0], OpaquePixels);
    }

    /// <summary>Horizontal differencing restarts for each row in uncompressed and PackBits strips.</summary>
    /// <param name="compressed">Whether to compress the strip with PackBits.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GrayscaleHorizontalPredictorDecodes(bool compressed)
    {
        const int ExpandedLength = 4;
        const int EncodedLength = 6;
        byte[] bytes = (byte[])PredictedGray.Clone();
        if (compressed)
        {
            int directory = DirectoryOffset(bytes);
            int count = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(directory));
            int compression = FindEntry(bytes, directory, count, CompressionTag);
            int lengths = FindEntry(bytes, directory, count, StripLengthsTag);
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(compression + ValueOffset), PackBitsCompression);
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(lengths + ValueOffset), EncodedLength);
            Array.Resize(ref bytes, bytes.Length - ExpandedLength + EncodedLength);
            Convert.FromHexString("010A0A011E0A").CopyTo(bytes, bytes.Length - EncodedLength);
        }

        byte[] expected = Convert.FromHexString("0A0A0AFF141414FF1E1E1EFF282828FF");
        await AssertFrame(new SkiaImageDecoder().DecodeFrames(bytes, BitmapCreateOptions.None)[0], expected);
    }

    /// <summary>Horizontal differences are reconstructed independently for each compressed plane.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task PlanarPackBitsHorizontalPredictorDecodes() =>
        AssertFrame(new SkiaImageDecoder().DecodeFrames(PredictedPlanarRgb, BitmapCreateOptions.None)[0], OpaquePixels);

    /// <summary>Chunky RGB differences use the preceding sample of the same channel.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task RgbHorizontalPredictorDecodes() =>
        AssertFrame(new SkiaImageDecoder().DecodeFrames(PredictedRgb, BitmapCreateOptions.None)[0], OpaquePixels);

    /// <summary>Unsupported predictor values are rejected instead of being ignored.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownPredictorIsRejected()
    {
        const ushort UnsupportedPredictor = 3;
        byte[] bytes = (byte[])PredictedGray.Clone();
        int directory = DirectoryOffset(bytes);
        int count = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(directory));
        int predictor = FindEntry(bytes, directory, count, PredictorTag);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(predictor + ValueOffset), UnsupportedPredictor);
        await Assert.That(() => new SkiaImageDecoder().DecodeFrames(bytes, BitmapCreateOptions.None)).Throws<NotSupportedException>();
    }

    /// <summary>Truncated input and runs exceeding the expected output are rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MalformedPackBitsRunsAreRejected()
    {
        const int RepeatControl = 122;
        const byte OverflowingRepeat = 252;
        byte[] truncated = PackBitsGray[..^1];
        var decoder = new SkiaImageDecoder();
        await Assert.That(() => decoder.DecodeFrames(truncated, BitmapCreateOptions.None)).Throws<FormatException>();
        byte[] overflowing = (byte[])PackBitsGray.Clone();
        overflowing[RepeatControl] = OverflowingRepeat;
        await Assert.That(() => decoder.DecodeFrames(overflowing, BitmapCreateOptions.None)).Throws<FormatException>();
    }

    /// <summary>Grayscale samples retain straight alpha for both grayscale interpretations.</summary>
    /// <param name="whiteIsZero">Whether zero represents white.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GrayscaleAlphaSamplesDecode(bool whiteIsZero)
    {
        byte[] bytes = (byte[])GrayAlphaTiff.Clone();
        if (whiteIsZero)
        {
            int directory = DirectoryOffset(bytes);
            int count = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(directory));
            int photometric = FindEntry(bytes, directory, count, PhotometricTag);
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(photometric + ValueOffset), 0);
        }

        byte[] expected = Convert.FromHexString(whiteIsZero
            ? "FFFFFF80BFBFBFFF7F7F7F8000000040"
            : "00000080404040FF80808080FFFFFF40");
        var decoder = new SkiaImageDecoder();
        await AssertFrame(decoder.DecodeFrames(bytes, BitmapCreateOptions.None)[0], expected);
        await Assert.That(decoder.DecodeBgra32(bytes, out _, out _).SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Associated grayscale alpha is not silently treated as straight alpha.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AssociatedGrayscaleAlphaIsRejected()
    {
        byte[] bytes = (byte[])GrayAlphaTiff.Clone();
        int directory = DirectoryOffset(bytes);
        int count = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(directory));
        int alpha = FindEntry(bytes, directory, count, ExtraSamplesTag);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(alpha + ValueOffset), 1);
        await Assert.That(() => new SkiaImageDecoder().DecodeFrames(bytes, BitmapCreateOptions.None)).Throws<NotSupportedException>();
    }

    /// <summary>Centimetre resolution is converted to DPI without scaling a missing or invalid default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CentimetreResolutionPreservesInvalidDefault()
    {
        byte[] bytes = Encode(OpaquePixels);
        int directory = DirectoryOffset(bytes);
        int count = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(directory));
        int unit = FindEntry(bytes, directory, count, ResolutionUnitTag);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(unit + ValueOffset), CentimetreUnit);
        int horizontal = FindEntry(bytes, directory, count, ResolutionXTag);
        int rational = (int)BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(horizontal + ValueOffset));
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(rational), 0);
        var frame = new SkiaImageDecoder().DecodeFrames(bytes, BitmapCreateOptions.None)[0];
        await Assert.That(frame.DpiX).IsEqualTo(Dpi);
        await Assert.That(frame.DpiY).IsEqualTo(Dpi * CentimetresPerInch);
    }

    /// <summary>Unsupported compression and malformed directory chains fail without unsafe reads.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidAndUnsupportedDirectoriesAreRejected()
    {
        byte[] compressed = Encode(OpaquePixels);
        int directory = DirectoryOffset(compressed);
        int count = BinaryPrimitives.ReadUInt16LittleEndian(compressed.AsSpan(directory));
        int compression = FindEntry(compressed, directory, count, CompressionTag);
        BinaryPrimitives.WriteUInt16LittleEndian(compressed.AsSpan(compression + ValueOffset), UnsupportedCompression);
        var decoder = new SkiaImageDecoder();
        await Assert.That(() => decoder.DecodeFrames(compressed, BitmapCreateOptions.None)).Throws<NotSupportedException>();

        byte[] cyclic = Encode(OpaquePixels);
        directory = DirectoryOffset(cyclic);
        count = BinaryPrimitives.ReadUInt16LittleEndian(cyclic.AsSpan(directory));
        int next = directory + CountSize + (count * EntrySize);
        BinaryPrimitives.WriteUInt32LittleEndian(cyclic.AsSpan(next), (uint)directory);
        await Assert.That(() => decoder.DecodeFrames(cyclic, BitmapCreateOptions.None)).Throws<FormatException>();
        byte[] truncated = cyclic[..^1];
        await Assert.That(() => decoder.DecodeFrames(truncated, BitmapCreateOptions.None)).Throws<FormatException>();

        byte[] invalidOffset = Encode(OpaquePixels);
        directory = DirectoryOffset(invalidOffset);
        count = BinaryPrimitives.ReadUInt16LittleEndian(invalidOffset.AsSpan(directory));
        int strip = FindEntry(invalidOffset, directory, count, StripOffsetsTag);
        BinaryPrimitives.WriteUInt32LittleEndian(invalidOffset.AsSpan(strip + ValueOffset), uint.MaxValue);
        await Assert.That(() => decoder.DecodeFrames(invalidOffset, BitmapCreateOptions.None)).Throws<FormatException>();

        byte[] oversized = Encode(OpaquePixels);
        directory = DirectoryOffset(oversized);
        count = BinaryPrimitives.ReadUInt16LittleEndian(oversized.AsSpan(directory));
        int width = FindEntry(oversized, directory, count, WidthTag);
        BinaryPrimitives.WriteUInt32LittleEndian(oversized.AsSpan(width + ValueOffset), uint.MaxValue);
        await Assert.That(() => decoder.DecodeFrames(oversized, BitmapCreateOptions.None)).Throws<FormatException>();
    }

    /// <summary>Checks a decoded frame's size, DPI and exact pixels.</summary>
    /// <param name="frame">The decoded frame.</param>
    /// <param name="expected">The expected BGRA pixels.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertFrame(BitmapSource frame, byte[] expected)
    {
        var pixels = new byte[expected.Length];
        BitmapSource display = frame.Format == PixelFormats.Gray8 ? new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0) : frame;
        display.CopyPixels(pixels, Stride, 0);
        await Assert.That(frame.IsFrozen).IsTrue();
        await Assert.That(frame.PixelWidth).IsEqualTo(Side);
        await Assert.That(frame.PixelHeight).IsEqualTo(Side);
        await Assert.That(frame.DpiX).IsEqualTo(Dpi);
        await Assert.That(frame.DpiY).IsEqualTo(Dpi);
        await Assert.That(pixels.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Encodes fixture pixel arrays as TIFF frames.</summary>
    /// <param name="frames">The source BGRA frames.</param>
    /// <returns>The encoded TIFF.</returns>
    private static byte[] Encode(params byte[][] frames)
    {
        var encoder = new TiffBitmapEncoder();
        foreach (byte[] pixels in frames)
        {
            var image = BitmapSource.Create(Side, Side, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Stride);
            encoder.Frames.Add(BitmapFrame.Create(image));
        }

        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    /// <summary>Reads the first directory offset of an encoder-produced TIFF.</summary>
    /// <param name="bytes">The encoded TIFF.</param>
    /// <returns>The directory offset.</returns>
    private static int DirectoryOffset(byte[] bytes) => (int)BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(FirstDirectoryOffset));

    /// <summary>Finds a fixture directory entry by tag.</summary>
    /// <param name="bytes">The encoded TIFF.</param>
    /// <param name="directory">The directory offset.</param>
    /// <param name="count">The entry count.</param>
    /// <param name="tag">The requested tag.</param>
    /// <returns>The entry offset.</returns>
    private static int FindEntry(byte[] bytes, int directory, int count, ushort tag)
    {
        for (int index = 0; index < count; index++)
        {
            int offset = directory + CountSize + (index * EntrySize);
            if (BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(offset)) == tag)
            {
                return offset;
            }
        }

        throw new InvalidOperationException("The fixture tag was not found.");
    }
}
