// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using System.Windows.Media.Imaging;
using static RPF.Media.Tests.BitmapMetadataTestImages;

namespace RPF.Media.Tests;

/// <summary>Checks the item names and value types of the "Native Image Format Metadata Queries" tables.</summary>
[NotInParallel]
public sealed class BitmapMetadataDocumentedTypeTests
{
    /// <summary>The offset of the color type in a PNG file built by the test helpers.</summary>
    private const int ColorTypeOffset = 25;

    /// <summary>The palette color type.</summary>
    private const byte PaletteType = 3;

    /// <summary>The grayscale color type.</summary>
    private const byte GrayType = 0;

    /// <summary>The size of a JPEG quantization table.</summary>
    private const int TableSize = 64;

    /// <summary>The value the chrominance table counts down from.</summary>
    private const int TableBase = 200;

    /// <summary>The query of the PNG background color.</summary>
    private const string BackgroundQuery = "/bKGD/BackgroundColor";

    /// <summary>The query of the first iTXt block.</summary>
    private const string FirstText = "/iTXt";

    /// <summary>The query of the second iTXt block.</summary>
    private const string SecondText = "/[1]iTXt";

    /// <summary>The query of the third iTXt block.</summary>
    private const string ThirdText = "/[2]iTXt";

    /// <summary>The text of the compressed iTXt fixture.</summary>
    private const string CompressedText = "compressed text, compressed text, compressed text";

    /// <summary>The bytes of the embedded profile fixture.</summary>
    private static readonly byte[] ProfileBytes = [0x00, 0x00, 0x02, 0x30, 0x6C, 0x63, 0x6D, 0x73, 0x41, 0x42];

    /// <summary>The PNG background color is a byte for palette images, a ushort for gray images and a ushort array for truecolor images.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngBackgroundColorUsesTheDocumentedTypes()
    {
        var rgb = FirstFrameMetadata(Png(("bKGD", [0x10, 0x00, 0x20, 0x00, 0x30, 0x00])));
        var wide = FirstFrameMetadata(Png(("bKGD", [0x01, 0x02, 0x03, 0x04, 0x05, 0x06])));
        var palette = FirstFrameMetadata(WithColorType(Png(("bKGD", [0x05])), PaletteType));
        var gray = FirstFrameMetadata(WithColorType(Png(("bKGD", [0x00, 0x7F])), GrayType));
        await Assert.That(Check(rgb, $"{BackgroundQuery} => uint16[]:4096,8192,12288")).IsEqualTo(string.Empty);
        await Assert.That(Check(wide, $"{BackgroundQuery} => uint16[]:258,772,1286")).IsEqualTo(string.Empty);
        await Assert.That(Check(palette, $"{BackgroundQuery} => byte:5")).IsEqualTo(string.Empty);
        await Assert.That(Check(gray, $"{BackgroundQuery} => uint16:127")).IsEqualTo(string.Empty);
    }

    /// <summary>Each iTXt chunk is a block with the documented Keyword, CompressionFlag, LanguageTag, TranslatedKeyword and TextEntry items.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngInternationalTextChunksAreBlocksWithDocumentedItems()
    {
        var png = Png(
            ("iTXt", InternationalText("Description", 0, "en", "Beschreibung", "Ünïcode")),
            ("iTXt", InternationalText("Other", 0, string.Empty, string.Empty, "plain")),
            ("iTXt", InternationalText("Zipped", 1, "de", string.Empty, CompressedText)));
        var metadata = FirstFrameMetadata(png);
        var mismatches = Check(
            metadata,
            $"{FirstText} => metadata:iTXt@/iTXt",
            $"{FirstText}/Keyword => string:Description",
            $"{FirstText}/CompressionFlag => byte:0",
            $"{FirstText}/LanguageTag => string:en",
            $"{FirstText}/TranslatedKeyword => string:Beschreibung",
            $"{FirstText}/TextEntry => string:Ünïcode",
            $"{SecondText}/Keyword => string:Other",
            $"{SecondText}/TextEntry => string:plain",
            "/iTXt[1]/TextEntry => string:plain",
            $"{ThirdText}/Keyword => string:Zipped",
            $"{ThirdText}/CompressionFlag => byte:1",
            $"{ThirdText}/LanguageTag => string:de",
            $"{ThirdText}/TextEntry => string:{CompressedText}",
            "/[*]iTXt/TextEntry => string:Ünïcode");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>The iCCP chunk exposes the profile name and the inflated profile.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngProfileChunkExposesNameAndData()
    {
        var metadata = FirstFrameMetadata(Png(("iCCP", [.. "sRGB test"u8, 0x00, 0x00, .. Zlib(ProfileBytes)])));
        var mismatches = Check(
            metadata,
            "/iCCP => metadata:iCCP@/iCCP",
            "/iCCP/ProfileName => string:sRGB test",
            $"/iCCP/ProfileData => byte[]:{string.Join(',', ProfileBytes)}");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>The JFIF segment exposes the documented <c>/app0</c> items with their documented types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegApp0ExposesTheJfifFields()
    {
        var metadata = FirstFrameMetadata(Jpeg(JfifSegment()));
        var withThumbnail = FirstFrameMetadata(Jpeg(Segment(0xE0, [.. "JFIF\0"u8, 0x01, 0x02, 0x01, 0x00, 0x48, 0x00, 0x49, 0x01, 0x01, 0x11, 0x22, 0x33])));
        var mismatches = Check(
            metadata,
            "/app0 => metadata:app0@/app0",
            "/app0/{ushort=0} => uint16:257",
            "/app0/{ushort=1} => byte:0",
            "/app0/{ushort=2} => uint16:1",
            "/app0/{ushort=3} => uint16:1",
            "/app0/{ushort=4} => byte:0",
            "/app0/{ushort=5} => byte:0",
            "/app0/{ushort=6} => null");
        var thumbnailMismatches = Check(
            withThumbnail,
            "/app0/{ushort=0} => uint16:258",
            "/app0/{ushort=1} => byte:1",
            "/app0/{ushort=2} => uint16:72",
            "/app0/{ushort=3} => uint16:73",
            "/app0/{ushort=4} => byte:1",
            "/app0/{ushort=5} => byte:1",
            "/app0/{ushort=6} => blob:112233");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
        await Assert.That(thumbnailMismatches).IsEqualTo(string.Empty);
    }

    /// <summary>The Photoshop resolution resource is exposed as <c>/app13/irb/8bimResInfo</c> and other resources as blobs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegResolutionInfoAndGenericResources()
    {
        byte[] resolution =
        [
            0x00, 0x48, 0x00, 0x00, 0x00, 0x01, 0x00, 0x02,
            0x00, 0x60, 0x00, 0x00, 0x00, 0x03, 0x00, 0x04,
        ];
        var metadata = FirstFrameMetadata(Jpeg(PhotoshopResources((0x03ED, resolution), (0x0406, [0xAA, 0xBB, 0xCC, 0xDD]))));
        var mismatches = Check(
            metadata,
            "/app13/irb/8bimResInfo => metadata:8bimResInfo@/app13/irb/8bimResInfo",
            "/app13/irb/8bimResInfo/PString => string:",
            "/app13/irb/8bimResInfo/HResolution => uint32:4718592",
            "/app13/irb/8bimResInfo/HResolutionUnit => uint16:1",
            "/app13/irb/8bimResInfo/WidthUnit => uint16:2",
            "/app13/irb/8bimResInfo/VResolution => uint32:6291456",
            "/app13/irb/8bimResInfo/VResolutionUnit => uint16:3",
            "/app13/irb/8bimResInfo/HeightUnit => uint16:4",
            "/app13/irb/{ulonglong=61857348781037} => metadata:8bimResInfo@/app13/irb/8bimResInfo",
            "/app13/irb/{ulonglong=61857348781062}/{} => blob:AABBCCDD");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>The Photoshop resources of a TIFF directory (tag 34377) are exposed as <c>/ifd/irb</c> with the IPTC block and the resolution information.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TiffPhotoshopResourcesAreExposed()
    {
        var resolution = Convert.FromHexString("00480000000000000000000000000000");
        var resources = ResourceBytes((0x0404, Iptc("120=Resource caption")), (0x03ED, resolution));
        var ifd = new BitmapMetadataTestIfd().Add($"34377 byte {string.Join(',', resources)}");
        var metadata = FirstFrameMetadata(Tiff(false, ifd));
        var mismatches = Check(
            metadata,
            "/ifd/irb/8bimiptc/iptc/caption => string:Resource caption",
            "/ifd/irb/8bimResInfo/HResolution => uint32:4718592",
            "/ifd/irb => metadata:irb@/ifd/irb");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>The quantization tables are exposed as <c>/luminance/TableEntry</c> and <c>/chrominance/TableEntry</c> byte vectors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegQuantizationTablesAreExposed()
    {
        var luminance = new byte[TableSize];
        var chrominance = new byte[TableSize];
        for (var i = 0; i < luminance.Length; i++)
        {
            luminance[i] = (byte)(i + 1);
            chrominance[i] = (byte)(TableBase - i);
        }

        var metadata = FirstFrameMetadata(Jpeg(Segment(0xDB, [0x00, .. luminance]), Segment(0xDB, [0x01, .. chrominance])));
        await Assert.That(metadata.GetQuery("/luminance/TableEntry")).IsTypeOf<byte[]>();
        await Assert.That(((byte[])metadata.GetQuery("/luminance/TableEntry")!).AsSpan().SequenceEqual(luminance)).IsTrue();
        await Assert.That(((byte[])metadata.GetQuery("/chrominance/TableEntry")!).AsSpan().SequenceEqual(chrominance)).IsTrue();
        await Assert.That(metadata.GetQuery("/luminance")).IsTypeOf<BitmapMetadata>();
    }

    /// <summary>Repeated GIF comment extensions are all exposed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GifRepeatedCommentsAreExposed()
    {
        BitmapMetadata? container = null;
        WithDecoder(Gif(GifComment("one"), GifComment("two"), GifImage(0, 0, 0)), 1, decoder => container = decoder.Metadata);
        string[] names = [.. (IEnumerable<string>)container!];
        await Assert.That(string.Join(",", names)).IsEqualTo("/logscrdesc,/commentext,/commentext[1]");
        await Assert.That(container!.GetQuery("/commentext[1]/TextEntry")).IsEqualTo("two");
    }

    /// <summary>The items of the documented tables that keep their current representation are listed here so a change is noticed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ItemsTheDocumentationDoesNotDescribeKeepTheirRepresentation()
    {
        BitmapMetadata? container = null;
        WithDecoder(Gif(GifImage(0, 0, 0)), 1, decoder => container = decoder.Metadata);
        var mismatches = Check(
            container!,
            "/logscrdesc/ColorResolution => byte:7",
            "/logscrdesc/GlobalColorTableSize => byte:1");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>Sets the color type byte of the header chunk of a PNG test file.</summary>
    /// <param name="png">The file.</param>
    /// <param name="colorType">The color type.</param>
    /// <returns>The same array, with the new color type.</returns>
    private static byte[] WithColorType(byte[] png, byte colorType)
    {
        png[ColorTypeOffset] = colorType;
        return png;
    }

    /// <summary>Builds the data of an iTXt chunk.</summary>
    /// <param name="keyword">The keyword.</param>
    /// <param name="compression">The compression flag.</param>
    /// <param name="language">The language tag.</param>
    /// <param name="translated">The translated keyword.</param>
    /// <param name="text">The text.</param>
    /// <returns>The chunk data.</returns>
    private static byte[] InternationalText(string keyword, byte compression, string language, string translated, string text)
    {
        var body = Encoding.UTF8.GetBytes(text);
        return
        [
            .. Encoding.UTF8.GetBytes(keyword),
            0x00,
            compression,
            0x00,
            .. Encoding.ASCII.GetBytes(language),
            0x00,
            .. Encoding.UTF8.GetBytes(translated),
            0x00,
            .. compression == 0 ? body : Zlib(body),
        ];
    }

    /// <summary>Compresses data to a zlib stream.</summary>
    /// <param name="data">The data.</param>
    /// <returns>The zlib stream.</returns>
    private static byte[] Zlib(byte[] data)
    {
        using var output = new MemoryStream();
        using (var zlib = new ZLibStream(output, CompressionLevel.Optimal, true))
        {
            zlib.Write(data);
        }

        return output.ToArray();
    }

    /// <summary>Builds a Photoshop APP13 segment with image resources that have empty names.</summary>
    /// <param name="resources">The resource identifiers and data.</param>
    /// <returns>The segment.</returns>
    private static byte[] PhotoshopResources(params (ushort Id, byte[] Data)[] resources) => Segment(0xED, [.. "Photoshop 3.0\0"u8, .. ResourceBytes(resources)]);

    /// <summary>Builds a sequence of Photoshop image resources that have empty names.</summary>
    /// <param name="resources">The resource identifiers and data.</param>
    /// <returns>The resource bytes.</returns>
    private static byte[] ResourceBytes(params (ushort Id, byte[] Data)[] resources)
    {
        var payload = new List<byte>();
        foreach (var (id, data) in resources)
        {
            var header = new byte[sizeof(ushort) + sizeof(uint)];
            BinaryPrimitives.WriteUInt16BigEndian(header, id);
            BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(sizeof(ushort)), (uint)data.Length);
            payload.AddRange("8BIM"u8.ToArray());
            payload.AddRange(header[..sizeof(ushort)]);
            payload.AddRange([0x00, 0x00]);
            payload.AddRange(header[sizeof(ushort)..]);
            payload.AddRange(data);
            if ((data.Length & 1) != 0)
            {
                payload.Add(0x00);
            }
        }

        return [.. payload];
    }
}
