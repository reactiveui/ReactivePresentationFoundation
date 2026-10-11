// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Compression;
using System.Windows.Media.Imaging;
using static RPF.Media.Tests.BitmapMetadataInPlaceFixtures;
using static RPF.Media.Tests.BitmapMetadataTestImages;

namespace RPF.Media.Tests;

/// <summary>Checks the IPTC names, the extra PNG chunks, the GIF plain text extension, TIFF fixed size and the GIF screen size in place.</summary>
[NotInParallel]
public sealed class BitmapMetadataImgmeta4Tests
{
    /// <summary>The IPTC object name query by documented name.</summary>
    private const string ObjectNameQuery = "/app13/irb/8bimiptc/iptc/object name";

    /// <summary>The width written to a GIF file in place.</summary>
    private const ushort NewWidth = 9;

    /// <summary>One 8-bit sPLT entry: red, green, blue, alpha and a 16-bit frequency.</summary>
    private static readonly byte[] PaletteEntry = [1, 2, 3, 255, 0, 5];

    /// <summary>An IPTC dataset by name is read with the type of its dataset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IptcNameAddressesDataset()
    {
        var metadata = FirstFrameMetadata(Jpeg(PhotoshopSegment(Iptc("5=Harbour", "25=boat", "25=water"))));
        var mismatches = Check(
            metadata,
            $"{ObjectNameQuery} => string:Harbour",
            "/app13/irb/8bimiptc/iptc/keywords => string[]:boat,water",
            "/app13/irb/8bimiptc/iptc/{ushort=5} => string:Harbour");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>The pHYs, zTXt and sPLT chunks and the tEXt keyword are read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngExtraChunksAreRead()
    {
        await using var packed = new MemoryStream();
        await using (var zlib = new ZLibStream(packed, CompressionLevel.Optimal, true))
        {
            await zlib.WriteAsync("compressed text"u8.ToArray());
        }

        var png = Png(
            ("pHYs", [0x00, 0x00, 0x0B, 0x13, 0x00, 0x00, 0x0B, 0x13, 0x01]),
            ("tEXt", TextChunk("Title", "Lights")),
            ("zTXt", [.. "Note"u8, 0x00, 0x00, .. packed.ToArray()]),
            ("sPLT", [.. "pal"u8, 0x00, 0x08, .. PaletteEntry]));
        var metadata = FirstFrameMetadata(png);
        var mismatches = Check(
            metadata,
            "/pHYs/PixelsPerUnitX => uint32:2835",
            "/pHYs/PixelsPerUnitY => uint32:2835",
            "/pHYs/UnitSpecifier => byte:1",
            "/tEXt/Keyword => string:Title",
            "/zTXt/Keyword => string:Note",
            "/zTXt/TextEntry => string:compressed text",
            "/sPLT/PaletteName => string:pal",
            "/sPLT/SampleDepth => byte:8");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>A GIF plain text extension is read as a block.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GifPlainTextIsRead()
    {
        byte[] plain = [0x21, 0x01, 0x0C, 1, 0, 2, 0, 3, 0, 4, 0, 5, 6, 7, 8, 0x02, (byte)'h', (byte)'i', 0x00];
        BitmapMetadata? metadata = null;
        WithDecoder(Gif(plain), 1, decoder => metadata = decoder.Metadata);
        var mismatches = Check(
            metadata!,
            "/plaintext/Left => uint16:1",
            "/plaintext/Top => uint16:2",
            "/plaintext/Width => uint16:3",
            "/plaintext/Height => uint16:4",
            "/plaintext/CellWidth => byte:5",
            "/plaintext/ForegroundColorIndex => byte:7",
            "/plaintext/TextEntry => string:hi");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>TIFF frame metadata reports a fixed size and JPEG metadata does not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TiffMetadataIsFixedSize()
    {
        var tiff = FirstFrameMetadata(Tiff(false, new BitmapMetadataTestIfd().Add("271 ascii A")));
        var jpeg = FirstFrameMetadata(Jpeg(CommentSegment("x")));
        await Assert.That(tiff.IsFixedSize).IsTrue();
        await Assert.That(jpeg.IsFixedSize).IsFalse();
        await Assert.That(tiff.Clone().IsFixedSize).IsTrue();
    }

    /// <summary>A changed logical screen size of a GIF file is saved in place.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GifScreenSizeIsSavedInPlace()
    {
        var stream = new MemoryStream(Gif(GifImage(0, 0, 0)), true);
        var length = stream.Length;
        var saved = SaveContainer(stream, static writer => writer.SetQuery("/logscrdesc/Width", NewWidth));
        var mismatches = Check(RereadContainer(stream), "/logscrdesc/Width => uint16:9", "/logscrdesc/Height => uint16:3");
        await Assert.That(saved).IsTrue();
        await Assert.That(stream.Length).IsEqualTo(length);
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>A metadata value created on another thread is rejected when it is stored.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StoringMetadataOfAnotherThreadThrows()
    {
        BitmapMetadata? foreign = null;
        var thread = new Thread(() => foreign = new("ifd"));
        thread.Start();
        thread.Join();
        var outer = new BitmapMetadata("jpg");
        var thrown = false;
        try
        {
            outer.SetQuery("/app1/ifd", foreign);
        }
        catch (InvalidOperationException)
        {
            thrown = true;
        }

        await Assert.That(thrown).IsTrue();
    }
}
