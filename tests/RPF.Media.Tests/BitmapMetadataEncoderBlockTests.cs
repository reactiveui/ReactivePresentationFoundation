// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Windows.Media.Imaging;
using static RPF.Media.Tests.BitmapMetadataInPlaceFixtures;
using static RPF.Media.Tests.BitmapMetadataTestImages;
using static RPF.Media.Tests.BitmapMetadataTestValues;

namespace RPF.Media.Tests;

/// <summary>
/// Checks the blocks the encoders and the in-place writer write besides EXIF, XMP and text: the JFIF segment and the Photoshop
/// image resources of JPEG, the image resources of TIFF, the zTXt, pHYs and sPLT chunks of PNG and the GIF plain text extension.
/// </summary>
[NotInParallel]
public sealed class BitmapMetadataEncoderBlockTests
{
    /// <summary>The horizontal density written to a JFIF segment in place.</summary>
    private const ushort NewDensity = 300;

    /// <summary>The horizontal pixels per unit written to a pHYs chunk in place.</summary>
    private const uint NewPixelsPerUnit = 3000;

    /// <summary>The text of the tEXt entries of the in-place tests.</summary>
    private const string EntryText = "Lights";

    /// <summary>The keyword of the first tEXt entry of the in-place tests.</summary>
    private const string EntryKeyword = "Title";

    /// <summary>The number of times the long text is repeated to make a profile that compresses well.</summary>
    private const int ProfileRepeats = 8;

    /// <summary>The text of a zTXt chunk that is long enough for a shorter text to leave room for a padding chunk.</summary>
    private const string LongText = "The quick brown fox jumps over the lazy dog while the band plays on and nobody minds the weather";

    /// <summary>Gets the bytes of the chunk type of the physical pixel size.</summary>
    private static ReadOnlySpan<byte> PhysicalChunkType => "pHYs"u8;

    /// <summary>The JPEG encoder writes the JFIF fields of <c>/app0</c> and the image resources of <c>/app13/irb</c>.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegEncoderWritesJfifFieldsAndImageResources()
    {
        string[] rows =
        [
            "/app0/{ushort=1} <= byte:1",
            "/app0/{ushort=2} <= uint16:300",
            "/app0/{ushort=3} <= uint16:150",
            "/app13/irb/8bimiptc/iptc/object name <= string:Harbour",
            "/app13/irb/8bimResInfo/HResolution <= uint32:19660800",
            "/app13/irb/8bimResInfo/VResolution <= uint32:9830400",
        ];
        var metadata = new BitmapMetadata("jpg");
        Fill(metadata, rows);
        var decoded = FirstFrameMetadata(Encode(new JpegBitmapEncoder(), metadata));
        await Assert.That(Check(decoded, Expect(rows))).IsEqualTo(string.Empty);
    }

    /// <summary>The TIFF encoder writes the image resources of <c>/ifd/irb</c>.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TiffEncoderWritesImageResources()
    {
        string[] rows =
        [
            "/ifd/irb/8bimiptc/iptc/object name <= string:Harbour",
            "/ifd/irb/8bimiptc/iptc/keywords <= string[]:boat,water",
        ];
        var metadata = new BitmapMetadata("tiff");
        Fill(metadata, rows);
        var decoded = FirstFrameMetadata(Encode(new TiffBitmapEncoder(), metadata));
        await Assert.That(Check(decoded, Expect(rows))).IsEqualTo(string.Empty);
    }

    /// <summary>The PNG encoder writes zTXt and sPLT chunks and one pHYs chunk, which is the one of the metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngEncoderWritesCompressedTextPhysicalSizeAndPalette()
    {
        string[] rows =
        [
            "/zTXt/Keyword <= string:Note",
            "/zTXt/TextEntry <= string:compressed text",
            "/pHYs/PixelsPerUnitX <= uint32:2835",
            "/pHYs/PixelsPerUnitY <= uint32:1417",
            "/pHYs/UnitSpecifier <= byte:1",
            "/sPLT/PaletteName <= string:pal",
            "/sPLT/SampleDepth <= byte:8",
            "/sPLT/Entries <= byte[]:1,2,3,255,0,5",
        ];
        var metadata = new BitmapMetadata("png");
        Fill(metadata, rows);
        var png = Encode(new PngBitmapEncoder(), metadata);
        var decoded = FirstFrameMetadata(png);
        await Assert.That(Check(decoded, Expect(rows))).IsEqualTo(string.Empty);
        await Assert.That(VerifyPng(png)).IsEqualTo(string.Empty);
        await Assert.That(CountPhysicalChunks(png)).IsEqualTo(1);
    }

    /// <summary>The GIF encoder writes the plain text extension of the container metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GifEncoderWritesPlainText()
    {
        string[] rows =
        [
            "/plaintext/Left <= uint16:1",
            "/plaintext/Top <= uint16:2",
            "/plaintext/Width <= uint16:3",
            "/plaintext/Height <= uint16:4",
            "/plaintext/CellWidth <= byte:5",
            "/plaintext/CellHeight <= byte:6",
            "/plaintext/ForegroundColorIndex <= byte:7",
            "/plaintext/BackgroundColorIndex <= byte:8",
            "/plaintext/TextEntry <= string:hi",
        ];
        var encoder = new GifBitmapEncoder();
        Fill(encoder.Metadata, rows);
        BitmapMetadata? container = null;
        WithDecoder(Encode(encoder, null), 1, decoder => container = decoder.Metadata);
        await Assert.That(Check(container!, Expect(rows))).IsEqualTo(string.Empty);
    }

    /// <summary>The in-place writer rewrites the JFIF fields and an IPTC item of the image resources of a JPEG file.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegJfifFieldsAndImageResourcesAreSavedInPlace()
    {
        var stream = new MemoryStream();
        await stream.WriteAsync(Jpeg(JfifSegment(), PhotoshopSegment(Iptc("5=Harbour"))));
        var length = stream.Length;
        var saved = SaveFrame(stream, 1, 0, static writer =>
        {
            writer.SetQuery("/app0/{ushort=2}", NewDensity);
            writer.SetQuery("/app13/irb/8bimiptc/iptc/object name", "Marinas");
        });
        var mismatches = Check(Reread(stream, 1, 0), "/app0/{ushort=2} => uint16:300", "/app13/irb/8bimiptc/iptc/object name => string:Marinas");
        await Assert.That(saved).IsTrue();
        await Assert.That(stream.Length).IsEqualTo(length);
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>The in-place writer rewrites a pHYs chunk and deflates a shorter zTXt text again, keeping the file length and the checksums.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngPhysicalSizeAndCompressedTextAreSavedInPlace()
    {
        var stream = new MemoryStream();
        await stream.WriteAsync(PngFile(
            ("pHYs", [0x00, 0x00, 0x0B, 0x13, 0x00, 0x00, 0x0B, 0x13, 0x01]),
            ("zTXt", [.. "Note"u8, 0x00, 0x00, .. await DeflateAsync(Encoding.Latin1.GetBytes(LongText), CompressionLevel.Optimal)])));
        var length = stream.Length;
        var saved = SaveFrame(stream, 1, 0, static writer =>
        {
            writer.SetQuery("/pHYs/PixelsPerUnitX", NewPixelsPerUnit);
            writer.SetQuery("/zTXt/TextEntry", "hi");
        });
        var mismatches = Check(Reread(stream, 1, 0), "/pHYs/PixelsPerUnitX => uint32:3000", "/pHYs/PixelsPerUnitY => uint32:2835", "/zTXt/Keyword => string:Note", "/zTXt/TextEntry => string:hi");
        await Assert.That(saved).IsTrue();
        await Assert.That(stream.Length).IsEqualTo(length);
        await Assert.That(VerifyPng(stream.ToArray())).IsEqualTo(string.Empty);
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>The in-place writer renames the keyword of a tEXt chunk to a keyword of the same length.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngTextKeywordIsRenamedInPlace()
    {
        var stream = new MemoryStream();
        await stream.WriteAsync(PngFile(("tEXt", TextChunk(EntryKeyword, EntryText))));
        var length = stream.Length;
        var saved = SaveFrame(stream, 1, 0, static writer => writer.SetQuery("/tEXt/Keyword", "Label"));
        var mismatches = Check(Reread(stream, 1, 0), "/tEXt/Keyword => string:Label", "/tEXt/{str=Label} => string:Lights");
        await Assert.That(saved).IsTrue();
        await Assert.That(stream.Length).IsEqualTo(length);
        await Assert.That(VerifyPng(stream.ToArray())).IsEqualTo(string.Empty);
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>A removed tEXt entry beside a new one is not taken for a rename when another keyword was removed too: the save reports that it does not fit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngTextEntriesReplacedByOneAreNotSavedInPlace()
    {
        var stream = new MemoryStream();
        await stream.WriteAsync(PngFile(("tEXt", TextChunk(EntryKeyword, EntryText)), ("tEXt", TextChunk("Maker", EntryText))));
        var before = stream.ToArray();
        var saved = SaveFrame(stream, 1, 0, static writer =>
        {
            writer.RemoveQuery("/tEXt/{str=Title}");
            writer.RemoveQuery("/tEXt/{str=Maker}");
            writer.SetQuery("/tEXt/{str=Label}", EntryText);
        });
        await Assert.That(saved).IsFalse();
        await Assert.That(stream.ToArray().AsSpan().SequenceEqual(before)).IsTrue();
    }

    /// <summary>
    /// The in-place writer renames an iCCP profile and deflates the profile again: the file stored the profile without compression,
    /// so the new chunk is shorter and a padding chunk fills the room.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngProfileNameIsSavedInPlace()
    {
        var profile = Encoding.Latin1.GetBytes(new StringBuilder().Insert(0, LongText, ProfileRepeats).ToString());
        var stream = new MemoryStream();
        await stream.WriteAsync(PngFile(("iCCP", [.. "one"u8, 0x00, 0x00, .. await DeflateAsync(profile, CompressionLevel.NoCompression)])));
        var length = stream.Length;
        var saved = SaveFrame(stream, 1, 0, static writer => writer.SetQuery("/iCCP/ProfileName", "two"));
        var reread = Reread(stream, 1, 0);
        await Assert.That(saved).IsTrue();
        await Assert.That(stream.Length).IsEqualTo(length);
        await Assert.That(VerifyPng(stream.ToArray())).IsEqualTo(string.Empty);
        await Assert.That(Check(reread, "/iCCP/ProfileName => string:two")).IsEqualTo(string.Empty);
        await Assert.That(Describe(reread.GetQuery("/iCCP/ProfileData"))).IsEqualTo(Describe(profile));
    }

    /// <summary>Turns assignment rows into the rows that <c>Check</c> compares.</summary>
    /// <param name="rows">The assignments.</param>
    /// <returns>The expectations.</returns>
    private static string[] Expect(string[] rows) => Array.ConvertAll(rows, static row => row.Replace(" <= ", " => ", StringComparison.Ordinal));

    /// <summary>Compresses bytes as a zlib stream.</summary>
    /// <param name="data">The bytes.</param>
    /// <param name="level">The compression level.</param>
    /// <returns>The zlib stream.</returns>
    private static async Task<byte[]> DeflateAsync(byte[] data, CompressionLevel level)
    {
        await using var packed = new MemoryStream();
        await using (var zlib = new ZLibStream(packed, level, true))
        {
            await zlib.WriteAsync(data);
        }

        return packed.ToArray();
    }

    /// <summary>Counts the pHYs chunk types in a file.</summary>
    /// <param name="data">The bytes to search.</param>
    /// <returns>The number of occurrences.</returns>
    private static int CountPhysicalChunks(ReadOnlySpan<byte> data)
    {
        var pattern = PhysicalChunkType;
        var count = 0;
        while (data.IndexOf(pattern) is var index and >= 0)
        {
            count++;
            data = data[(index + pattern.Length)..];
        }

        return count;
    }
}
