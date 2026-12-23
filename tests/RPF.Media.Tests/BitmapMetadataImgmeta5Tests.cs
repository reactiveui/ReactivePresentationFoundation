// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static RPF.Media.Tests.BitmapMetadataInPlaceFixtures;
using static RPF.Media.Tests.BitmapMetadataTestImages;
using static RPF.Media.Tests.BitmapMetadataTestValues;

namespace RPF.Media.Tests;

/// <summary>
/// Checks the PNG palette histogram, the TIFF thumbnail directory, the metadata padding that lets an in-place writer add entries,
/// the quantization tables that an in-place JPEG writer cannot change, a removed JFIF block and the GIF plain text in place.
/// </summary>
[NotInParallel]
public sealed class BitmapMetadataImgmeta5Tests
{
    /// <summary>The TIFF thumbnail query or value used by the native contract.</summary>
    private const string ThumbnailPath = "/ifd/thumb";

    /// <summary>The TIFF thumbnail query or value used by the native contract.</summary>
    private const string SubDirectoryPath = "/ifd/{ushort=330}";

    /// <summary>The TIFF thumbnail query or value used by the native contract.</summary>
    private const string NamedDescriptionPath = "/ifd/thumb/{ushort=270}";

    /// <summary>The TIFF thumbnail query or value used by the native contract.</summary>
    private const string NumericDescriptionPath = "/ifd/{ushort=330}/{ushort=270}";

    /// <summary>The TIFF thumbnail query or value used by the native contract.</summary>
    private const string OriginalDescription = "small";

    /// <summary>The TIFF thumbnail query or value used by the native contract.</summary>
    private const string UpdatedDescription = "changed";

    /// <summary>The number of bytes of the PNG signature.</summary>
    private const int SignatureLength = 8;

    /// <summary>The number of bytes of a chunk besides its data: length, type and checksum.</summary>
    private const int ChunkOverhead = 12;

    /// <summary>The number of bytes of the chunk type.</summary>
    private const int TypeLength = 4;

    /// <summary>The offset of the color type in an encoded PNG file.</summary>
    private const int ColorTypeOffset = 25;

    /// <summary>The color type of a palette image.</summary>
    private const byte PaletteColorType = 3;

    /// <summary>The number of entries of a quantization table.</summary>
    private const int TableSize = 64;

    /// <summary>The padding asked for the directories and packets of the tests.</summary>
    private const uint Padding = 200;

    /// <summary>The padding of an XMP packet that is larger than the default.</summary>
    private const uint XmpPadding = 4096;

    /// <summary>The padding of an XMP packet that is not set.</summary>
    private const uint DefaultXmpPadding = 2048;

    /// <summary>The padding that is smaller than the entry added by a test.</summary>
    private const uint TinyPadding = 8;

    /// <summary>The XMP title written by the packet tests.</summary>
    private const string XmpRow = "/xmp/dc:title/x-default <= string:Dune";

    /// <summary>The query of the camera model.</summary>
    private const string ModelQuery = "/ifd/{ushort=272}";

    /// <summary>The query of the camera model in the EXIF segment of a JPEG file.</summary>
    private const string JpegModelQuery = "/app1/ifd/{ushort=272}";

    /// <summary>The query of the padding of the primary directory.</summary>
    private const string PaddingQuery = "/ifd/PaddingSchema:Padding";

    /// <summary>The query of the padding of the primary directory of a JPEG file.</summary>
    private const string JpegPaddingQuery = "/app1/ifd/PaddingSchema:Padding";

    /// <summary>The model text written by the growth tests.</summary>
    private const string ModelText = "Model X";

    /// <summary>The text of the plain text extension fixture.</summary>
    private const string LongText = "hello";

    /// <summary>The width and height of the test images.</summary>
    private const int Side = 2;

    /// <summary>The resolution of the test images.</summary>
    private const int Dpi = 96;

    /// <summary>The left position written to a plain text extension.</summary>
    private const ushort NewLeft = 9;

    /// <summary>The start of the entries of the chrominance table of the fixture.</summary>
    private const int SecondStart = 2;

    /// <summary>The bits per pixel of the PNG image inside the icon fixture.</summary>
    private const byte BitsPerPixel = 32;

    /// <summary>The size of the directory of the icon fixture; the image follows it.</summary>
    private const byte IconHeaderSize = 22;

    /// <summary>The offset of the image size in the directory of the icon fixture.</summary>
    private const int IconSizeOffset = 14;

    /// <summary>The indexes of the pixels of the indexed test image.</summary>
    private static readonly byte[] IndexPixels = [0, 1, 2, 3];

    /// <summary>The first bytes of a JPEG XR file: the signature is all that the container detection reads.</summary>
    private static readonly byte[] WmpHeader = [0x49, 0x49, 0xBC, 1, 0, 0, 0, 0];

    /// <summary>The filtered rows of the indexed test image: a filter type byte and the indexes of each row.</summary>
    private static readonly byte[] IndexRows = [0, 0, 1, 0, 2, 3];

    /// <summary>One plain text extension: the grid, the cell, the colors and the text <c>hello</c>.</summary>
    private static readonly byte[] PlainText =
        [0x21, 0x01, 0x0C, 1, 0, 2, 0, 3, 0, 4, 0, 5, 6, 7, 8, 0x05, (byte)'h', (byte)'e', (byte)'l', (byte)'l', (byte)'o', 0x00];

    /// <summary>A palette histogram is written after the palette of an indexed image and read back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HistogramIsWrittenAfterThePalette()
    {
        var metadata = new BitmapMetadata("png");
        Fill(metadata, "/hIST/Frequencies <= uint16[]:10,20,30,40");
        var png = EncodeIndexed(metadata);
        var mismatches = Check(FirstFrameMetadata(png), "/hIST/Frequencies => uint16[]:10,20,30,40");
        await Assert.That(png[ColorTypeOffset]).IsEqualTo(PaletteColorType);
        await Assert.That(ChunkTypes(png)).Contains("PLTE,hIST,IDAT");
        await Assert.That(VerifyPng(png)).IsEqualTo(string.Empty);
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>A histogram with another number of entries than the palette is not written.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HistogramOfAnotherLengthIsNotWritten()
    {
        var metadata = new BitmapMetadata("png");
        Fill(metadata, "/hIST/Frequencies <= uint16[]:10,20,30");
        var png = EncodeIndexed(metadata);
        await Assert.That(ChunkTypes(png)).DoesNotContain("hIST");
        await Assert.That(ChunkTypes(png)).Contains("PLTE");
    }

    /// <summary>A truecolor image has no palette, so a histogram is not written.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TruecolorImageGetsNoHistogram()
    {
        var metadata = new BitmapMetadata("png");
        Fill(metadata, "/hIST/Frequencies <= uint16[]:10,20,30,40");
        var png = Encode(new PngBitmapEncoder(), metadata);
        await Assert.That(ChunkTypes(png)).DoesNotContain("hIST");
        await Assert.That(ChunkTypes(png)).DoesNotContain("PLTE");
    }

    /// <summary>An indexed image is written as a palette image whose rows hold its indexes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IndexedImageKeepsItsIndexes()
    {
        var png = EncodeIndexed(null);
        await Assert.That(Rows(png)).IsEquivalentTo(IndexRows);
    }

    /// <summary>The TIFF encoder writes the thumbnail image and the tags of <c>/ifd/thumb</c> as a sub-directory.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TiffThumbnailIsWrittenAsSubDirectory()
    {
        var metadata = new BitmapMetadata("tiff");
        var block = new BitmapMetadata("ifd");
        Fill(block, "/{ushort=270} <= string:small", "/{ushort=256} <= uint32:99");
        metadata.SetQuery(ThumbnailPath, block);
        var tiff = EncodeTiff(CreatePixels(), CreatePixels(), metadata);
        var decoded = FirstFrameMetadata(tiff);
        await Assert.That(decoded.GetQuery(ThumbnailPath)).IsNull();
        var directory = (BitmapMetadata)decoded.GetQuery(SubDirectoryPath);
        await Assert.That(directory.Format).IsEqualTo("sub");
        await Assert.That(directory.Location).IsEqualTo(SubDirectoryPath);
        var mismatches = Check(decoded, "/ifd/{ushort=330}/{ushort=270} => string:small", "/ifd/{ushort=330}/{ushort=256} => uint32:2", "/ifd/{ushort=330}/{ushort=257} => uint32:2");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
        await Assert.That(decoded.GetQuery("/ifd/{ushort=330}/{ushort=273}")).IsNotNull();
        await Assert.That(decoded.GetQuery("/ifd/{ushort=330}/{ushort=279}")).IsNotNull();
    }

    /// <summary>The tags of a thumbnail block are written even when the frame has no thumbnail image.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TiffThumbnailBlockWithoutImageIsWritten()
    {
        var metadata = new BitmapMetadata("tiff");
        var block = new BitmapMetadata("ifd");
        Fill(block, "/{ushort=270} <= string:small");
        metadata.SetQuery(ThumbnailPath, block);
        var tiff = EncodeTiff(CreatePixels(), null, metadata);
        var mismatches = Check(FirstFrameMetadata(tiff), "/ifd/{ushort=330}/{ushort=270} => string:small");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
        var encodedAgain = EncodeTiff(CreatePixels(), null, FirstFrameMetadata(tiff));
        await Assert.That(FirstFrameMetadata(encodedAgain).GetQuery(NumericDescriptionPath)).IsEqualTo(OriginalDescription);
    }

    /// <summary>A frame without a thumbnail has no sub-directory.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TiffWithoutThumbnailHasNoSubDirectory()
    {
        var tiff = EncodeTiff(CreatePixels(), null, null);
        await Assert.That(FirstFrameMetadata(tiff).GetQuery(ThumbnailPath)).IsNull();
    }

    /// <summary>The thumbnail name inserts a block but cannot be traversed as a query alias.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TiffThumbnailNameIsInsertionOnly()
    {
        var metadata = new BitmapMetadata("tiff");
        await Assert.That(() => metadata.SetQuery(NamedDescriptionPath, OriginalDescription)).Throws<NotSupportedException>();
        await Assert.That(() => metadata.SetQuery(NumericDescriptionPath, OriginalDescription)).Throws<ArgumentException>();
        var block = new BitmapMetadata("ifd");
        block.SetQuery("/{ushort=270}", OriginalDescription);
        metadata.SetQuery(ThumbnailPath, block);
        await Assert.That(metadata.GetQuery(ThumbnailPath)).IsNull();
        await Assert.That(metadata.GetQuery(NamedDescriptionPath)).IsNull();
        await Assert.That(metadata.GetQuery(NumericDescriptionPath)).IsEqualTo(OriginalDescription);
        await Assert.That(() => metadata.SetQuery(NamedDescriptionPath, UpdatedDescription)).Throws<NotSupportedException>();
        metadata.SetQuery(NumericDescriptionPath, UpdatedDescription);
        await Assert.That(metadata.GetQuery(NumericDescriptionPath)).IsEqualTo(UpdatedDescription);
    }

    /// <summary>A TIFF produced by genuine WPF 11 exposes its thumbnail metadata by numeric tag.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeTiffThumbnailUsesNumericDirectory()
    {
        var metadata = FirstFrameMetadata(Convert.FromBase64String("SUkqABIAAACAACBQOCQUAQEAEQD+AAQAAQAAAAAAAAAAAQQAAQAAAAIAAAABAQQAAQAAAAIAAAACAQMABAAAAOQAAAADAQMAAQAA" +
            "AAUAAAAGAQMAAQAAAAIAAAARAQQAAQAAAAgAAAAVAQMAAQAAAAQAAAAWAQQAAQAAAAIAAAAXAQQAAQAAAAkAAAAaAQUAAQAAAOwA" +
            "AAAbAQUAAQAAAPQAAAAcAQMAAQAAAAEAAAAoAQMAAQAAAAIAAAA9AQMAAQAAAAIAAABKAQ0AAQAAAPwAAABSAQMAAQAAAAIAAAAA" +
            "AAAACAAIAAgACAAAdwEA6AMAAAB3AQDoAwAAAQAOAQIABgAAAA4BAAAAAAAAc21hbGwA"));
        await Assert.That(metadata.GetQuery(ThumbnailPath)).IsNull();
        await Assert.That(metadata.GetQuery(NamedDescriptionPath)).IsNull();
        var directory = (BitmapMetadata)metadata.GetQuery(SubDirectoryPath);
        await Assert.That(directory.Format).IsEqualTo("sub");
        await Assert.That(directory.Location).IsEqualTo(SubDirectoryPath);
        await Assert.That(directory.GetQuery("/{ushort=270}")).IsEqualTo(OriginalDescription);
    }

    /// <summary>The padding of a directory can only be set as a 32-bit unsigned value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PaddingMustBeAnUnsignedInteger()
    {
        var metadata = new BitmapMetadata("tiff");
        metadata.SetQuery(PaddingQuery, Padding);
        await Assert.That(metadata.GetQuery(PaddingQuery)).IsEqualTo(Padding);
        await Assert.That(() => metadata.SetQuery(PaddingQuery, "text")).ThrowsExactly<ArgumentException>();
        await Assert.That(() => metadata.SetQuery(PaddingQuery, (int)Padding)).ThrowsExactly<ArgumentException>();
    }

    /// <summary>The padding of an XMP packet sets the number of spaces before the packet trailer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task XmpPaddingSetsThePacketSize()
    {
        var plain = new BitmapMetadata("jpg");
        Fill(plain, XmpRow);
        var padded = new BitmapMetadata("jpg");
        Fill(padded, XmpRow, $"/xmp/PaddingSchema:Padding <= uint32:{XmpPadding}");
        var difference = Encode(new JpegBitmapEncoder(), padded).Length - Encode(new JpegBitmapEncoder(), plain).Length;
        await Assert.That(difference).IsEqualTo((int)(XmpPadding - DefaultXmpPadding));
    }

    /// <summary>A TIFF directory with padding takes a new entry in place and keeps the file length.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TiffEntryIsAddedFromThePadding()
    {
        var stream = new MemoryStream(EncodeTiff(CreatePixels(), null, TiffMetadata(Padding)));
        var length = stream.Length;
        var saved = SaveFrame(stream, 1, 0, static writer => writer.SetQuery(ModelQuery, ModelText));
        var mismatches = Check(Reread(stream, 1, 0), $"{ModelQuery} => string:{ModelText}", "/ifd/{ushort=271} => string:Contoso");
        await Assert.That(saved).IsTrue();
        await Assert.That(stream.Length).IsEqualTo(length);
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>A TIFF directory without padding cannot take a new entry: the save fails and the file is unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TiffEntryWithoutPaddingIsRefused()
    {
        var stream = new MemoryStream(EncodeTiff(CreatePixels(), null, TiffMetadata(0)));
        var before = stream.ToArray();
        var saved = SaveFrame(stream, 1, 0, static writer => writer.SetQuery(ModelQuery, ModelText));
        await Assert.That(saved).IsFalse();
        await Assert.That(stream.ToArray().AsSpan().SequenceEqual(before)).IsTrue();
    }

    /// <summary>A TIFF directory whose padding is smaller than the new entry cannot take it: the save fails and the file is unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TiffEntryLargerThanThePaddingIsRefused()
    {
        var stream = new MemoryStream(EncodeTiff(CreatePixels(), null, TiffMetadata(TinyPadding)));
        var before = stream.ToArray();
        var saved = SaveFrame(stream, 1, 0, static writer => writer.SetQuery(ModelQuery, ModelText));
        await Assert.That(saved).IsFalse();
        await Assert.That(stream.ToArray().AsSpan().SequenceEqual(before)).IsTrue();
    }

    /// <summary>An EXIF segment with padding takes a new entry in place.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegEntryIsAddedFromThePadding()
    {
        var stream = new MemoryStream(Encode(new JpegBitmapEncoder(), JpegMetadata(Padding)));
        var length = stream.Length;
        var saved = SaveFrame(stream, 1, 0, static writer => writer.SetQuery(JpegModelQuery, ModelText));
        var mismatches = Check(Reread(stream, 1, 0), $"{JpegModelQuery} => string:{ModelText}", "/app1/ifd/{ushort=271} => string:Contoso");
        await Assert.That(saved).IsTrue();
        await Assert.That(stream.Length).IsEqualTo(length);
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>An EXIF segment without padding cannot take a new entry: the save fails and the file is unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegEntryWithoutPaddingIsRefused()
    {
        var stream = new MemoryStream(Encode(new JpegBitmapEncoder(), JpegMetadata(0)));
        var before = stream.ToArray();
        var saved = SaveFrame(stream, 1, 0, static writer => writer.SetQuery(JpegModelQuery, ModelText));
        await Assert.That(saved).IsFalse();
        await Assert.That(stream.ToArray().AsSpan().SequenceEqual(before)).IsTrue();
    }

    /// <summary>A changed quantization table cannot be saved in place; the file is unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangedQuantizationTableIsRefused()
    {
        var stream = new MemoryStream(TableFile());
        var before = stream.ToArray();
        var luminance = SaveFrame(stream, 1, 0, static writer => writer.SetQuery("/luminance/TableEntry", Table(TableSize)));
        var chrominance = SaveFrame(stream, 1, 0, static writer => writer.SetQuery("/chrominance/TableEntry", Table(TableSize)));
        var removed = SaveFrame(stream, 1, 0, static writer => writer.RemoveQuery("/luminance"));
        await Assert.That(luminance).IsFalse();
        await Assert.That(chrominance).IsFalse();
        await Assert.That(removed).IsFalse();
        await Assert.That(stream.ToArray().AsSpan().SequenceEqual(before)).IsTrue();
    }

    /// <summary>The same quantization table and other changes in the same save are written.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnchangedQuantizationTableDoesNotBlockTheSave()
    {
        var stream = new MemoryStream(TableFile());
        var saved = SaveFrame(stream, 1, 0, static writer =>
        {
            writer.SetQuery("/luminance/TableEntry", Table(1));
            writer.SetQuery("/com/TextEntry", "world");
        });
        var mismatches = Check(Reread(stream, 1, 0), "/com/TextEntry => string:world");
        await Assert.That(saved).IsTrue();
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>A removed JFIF block cannot be saved in place; the file is unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovedJfifBlockIsRefused()
    {
        var stream = new MemoryStream(Jpeg(JfifSegment(), CommentSegment("hello")));
        var before = stream.ToArray();
        var saved = SaveFrame(stream, 1, 0, static writer => writer.RemoveQuery("/app0"));
        await Assert.That(saved).IsFalse();
        await Assert.That(stream.ToArray().AsSpan().SequenceEqual(before)).IsTrue();
    }

    /// <summary>A shorter GIF plain text keeps the file length and the grid fields.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GifPlainTextIsSavedInPlace()
    {
        var stream = new MemoryStream(Gif(PlainText));
        var length = stream.Length;
        var saved = SaveContainer(stream, static writer =>
        {
            writer.SetQuery("/plaintext/TextEntry", "hi");
            writer.SetQuery("/plaintext/Left", NewLeft);
        });
        var mismatches = Check(RereadContainer(stream), "/plaintext/TextEntry => string:hi", $"/plaintext/Left => uint16:{NewLeft}", "/plaintext/Top => uint16:2");
        await Assert.That(saved).IsTrue();
        await Assert.That(stream.Length).IsEqualTo(length);
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>A longer GIF plain text does not fit: the save fails and the file is unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LongerGifPlainTextIsRefused()
    {
        var stream = new MemoryStream(Gif(PlainText));
        var before = stream.ToArray();
        var saved = SaveContainer(stream, static writer => writer.SetQuery("/plaintext/TextEntry", $"{LongText}!"));
        await Assert.That(saved).IsFalse();
        await Assert.That(stream.ToArray().AsSpan().SequenceEqual(before)).IsTrue();
    }

    /// <summary>A removed GIF plain text becomes filler and keeps the file length.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovedGifPlainTextIsSavedInPlace()
    {
        var stream = new MemoryStream(Gif(PlainText));
        var length = stream.Length;
        var saved = SaveContainer(stream, static writer => writer.RemoveQuery("/plaintext"));
        await Assert.That(saved).IsTrue();
        await Assert.That(stream.Length).IsEqualTo(length);
        await Assert.That(RereadContainer(stream).GetQuery("/plaintext")).IsNull();
    }

    /// <summary>The in-place writer of a WMP file is not supported.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WmpWriterIsNotSupported()
    {
        var refused = false;
        WithHost(1, () =>
        {
            var decoder = BitmapDecoder.Create(new MemoryStream(WmpHeader), BitmapCreateOptions.None, BitmapCacheOption.Default);
            refused = Throws(() => decoder.CreateInPlaceBitmapMetadataWriter());
        });
        await Assert.That(refused).IsTrue();
    }

    /// <summary>The in-place writer of an ICO file is not supported.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IcoWriterIsNotSupported()
    {
        var png = Encode(new PngBitmapEncoder(), null);
        byte[] header = [0, 0, 1, 0, 1, 0, Side, Side, 0, 0, 1, 0, BitsPerPixel, 0, 0, 0, 0, 0, IconHeaderSize, 0, 0, 0];
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(IconSizeOffset), png.Length);
        var refused = false;
        WithHost(1, () =>
        {
            var decoder = BitmapDecoder.Create(new MemoryStream([.. header, .. png]), BitmapCreateOptions.None, BitmapCacheOption.Default);
            refused = Throws(() => decoder.CreateInPlaceBitmapMetadataWriter());
        });
        await Assert.That(refused).IsTrue();
    }

    /// <summary>Creates the metadata of a TIFF frame with a maker and an optional padding.</summary>
    /// <param name="padding">The padding of the directory, or zero.</param>
    /// <returns>The metadata.</returns>
    private static BitmapMetadata TiffMetadata(uint padding)
    {
        var metadata = new BitmapMetadata("tiff");
        metadata.SetQuery("/ifd/{ushort=271}", "Contoso");
        if (padding != 0)
        {
            metadata.SetQuery(PaddingQuery, padding);
        }

        return metadata;
    }

    /// <summary>Creates the metadata of a JPEG frame with a maker and an optional padding of the EXIF directory.</summary>
    /// <param name="padding">The padding of the directory, or zero.</param>
    /// <returns>The metadata.</returns>
    private static BitmapMetadata JpegMetadata(uint padding)
    {
        var metadata = new BitmapMetadata("jpg");
        metadata.SetQuery("/app1/ifd/{ushort=271}", "Contoso");
        if (padding != 0)
        {
            metadata.SetQuery(JpegPaddingQuery, padding);
        }

        return metadata;
    }

    /// <summary>Encodes one TIFF frame.</summary>
    /// <param name="pixels">The image.</param>
    /// <param name="thumbnail">The thumbnail image, or null.</param>
    /// <param name="metadata">The frame metadata, or null.</param>
    /// <returns>The file.</returns>
    private static byte[] EncodeTiff(BitmapSource pixels, BitmapSource? thumbnail, BitmapMetadata? metadata)
    {
        var encoder = new TiffBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(pixels, thumbnail, metadata, null));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    /// <summary>Encodes a two-by-two indexed image with a four color palette.</summary>
    /// <param name="metadata">The frame metadata, or null.</param>
    /// <returns>The PNG file.</returns>
    private static byte[] EncodeIndexed(BitmapMetadata? metadata)
    {
        var palette = new BitmapPalette([Colors.Red, Colors.Lime, Colors.Blue, Colors.White]);
        var pixels = BitmapSource.Create(Side, Side, Dpi, Dpi, PixelFormats.Indexed8, palette, IndexPixels, Side);
        pixels.Freeze();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(pixels, null, metadata, null));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    /// <summary>Inflates the image data of a PNG file.</summary>
    /// <param name="png">The file.</param>
    /// <returns>The filtered rows.</returns>
    private static byte[] Rows(byte[] png)
    {
        using var data = new MemoryStream();
        for (var position = SignatureLength; position + ChunkOverhead <= png.Length;)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(position));
            if (Encoding.ASCII.GetString(png, position + sizeof(int), TypeLength) == "IDAT")
            {
                data.Write(png, position + sizeof(int) + TypeLength, length);
            }

            position += length + ChunkOverhead;
        }

        data.Position = 0;
        using var zlib = new System.IO.Compression.ZLibStream(data, System.IO.Compression.CompressionMode.Decompress);
        using var rows = new MemoryStream();
        zlib.CopyTo(rows);
        return rows.ToArray();
    }

    /// <summary>Lists the chunk types of a PNG file.</summary>
    /// <param name="png">The file.</param>
    /// <returns>The types in file order, separated by commas.</returns>
    private static string ChunkTypes(byte[] png)
    {
        var types = new List<string>();
        var position = SignatureLength;
        while (position + ChunkOverhead <= png.Length)
        {
            types.Add(Encoding.ASCII.GetString(png, position + sizeof(int), TypeLength));
            position += BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(position)) + ChunkOverhead;
        }

        return string.Join(',', types);
    }

    /// <summary>Builds a JPEG file with a luminance and a chrominance table and a comment.</summary>
    /// <returns>The file.</returns>
    private static byte[] TableFile() =>
        Jpeg(JfifSegment(), Segment(0xDB, [0x00, .. Table(1)]), Segment(0xDB, [0x01, .. Table(SecondStart)]), CommentSegment("hello"));

    /// <summary>Builds a quantization table whose entries count up from a start value.</summary>
    /// <param name="start">The first entry.</param>
    /// <returns>The 64 entries.</returns>
    private static byte[] Table(int start)
    {
        var table = new byte[TableSize];
        for (var i = 0; i < table.Length; i++)
        {
            table[i] = (byte)(start + i);
        }

        return table;
    }

    /// <summary>Determines whether an action throws <see cref="NotSupportedException"/>.</summary>
    /// <param name="action">The action.</param>
    /// <returns>Whether it throws.</returns>
    private static bool Throws(Action action)
    {
        try
        {
            action();
            return false;
        }
        catch (NotSupportedException)
        {
            return true;
        }
    }
}
