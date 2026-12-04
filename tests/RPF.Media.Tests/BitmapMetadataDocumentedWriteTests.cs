// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media.Imaging;
using static RPF.Media.Tests.BitmapMetadataInPlaceFixtures;
using static RPF.Media.Tests.BitmapMetadataTestImages;
using static RPF.Media.Tests.BitmapMetadataTestValues;

namespace RPF.Media.Tests;

/// <summary>Checks the documented blocks that were added to the readers, encoders and in-place writers: the GIF logical screen and TIFF IPTC stored as LONG values.</summary>
[NotInParallel]
public sealed class BitmapMetadataDocumentedWriteTests
{
    /// <summary>The query of the GIF logical screen descriptor.</summary>
    private const string Screen = "/logscrdesc";

    /// <summary>The query of the GIF background color index.</summary>
    private const string BackgroundQuery = "/logscrdesc/BackgroundColorIndex";

    /// <summary>The IPTC keyword of a TIFF fixture.</summary>
    private const string Keyword = "boat";

    /// <summary>The byte orders the TIFF fixtures use.</summary>
    private static readonly bool[] ByteOrders = [false, true];

    /// <summary>The rows that change the writable fields of the logical screen.</summary>
    private static readonly string[] ScreenRows =
    [
        $"{BackgroundQuery} <= byte:9",
        $"{Screen}/PixelAspectRatio <= byte:49",
        $"{Screen}/ColorResolution <= byte:2",
        $"{Screen}/SortFlag <= boolean:True",
    ];

    /// <summary>The expected values of the writable fields of the logical screen.</summary>
    private static readonly string[] ScreenExpected =
    [
        $"{BackgroundQuery} => byte:9",
        $"{Screen}/PixelAspectRatio => byte:49",
        $"{Screen}/ColorResolution => byte:2",
        $"{Screen}/SortFlag => boolean:True",
    ];

    /// <summary>The encoder writes the background color index, the pixel aspect ratio, the color resolution and the sort flag of the logical screen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GifEncoderWritesTheLogicalScreenFields()
    {
        var encoder = new GifBitmapEncoder();
        Fill(encoder.Metadata, ScreenRows);
        BitmapMetadata? container = null;
        WithDecoder(Encode(encoder, null), 1, decoder => container = decoder.Metadata);
        var mismatches = Check(container!, [.. ScreenExpected, $"{Screen}/GlobalColorTableFlag => boolean:False", $"{Screen}/Width => uint16:2"]);
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>The constructed logical screen accepts only the documented fields with their documented types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GifLogicalScreenValidatesFields()
    {
        var metadata = new BitmapMetadata("gif");
        await Assert.That(() => metadata.SetQuery($"{Screen}/Width", "text")).ThrowsExactly<ArgumentException>();
        await Assert.That(() => metadata.SetQuery($"{Screen}/Unknown", true)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => metadata.SetQuery($"{Screen}/Signature", Array.Empty<byte>())).ThrowsExactly<ArgumentException>();
        Fill(metadata, $"{Screen}/Width <= uint16:7");
        await Assert.That(Check(metadata, $"{Screen}/Width => uint16:7")).IsEqualTo(string.Empty);
    }

    /// <summary>The in-place writer rewrites the writable logical screen fields and keeps the length of the file.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InPlaceWriterRewritesTheLogicalScreen()
    {
        var stream = new MemoryStream(Gif(GifImage(0, 0, 0)), true);
        var length = stream.Length;
        var saved = SaveContainer(stream, static writer => Fill(writer, ScreenRows));
        var mismatches = Check(RereadContainer(stream), [.. ScreenExpected, $"{Screen}/GlobalColorTableSize => byte:1", $"{Screen}/Width => uint16:4"]);
        await Assert.That(saved).IsTrue();
        await Assert.That(stream.Length).IsEqualTo(length);
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>A change of the global color table fields of the logical screen is rejected and leaves the stream untouched.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InPlaceWriterRejectsChangesOfTheColorTableSize()
    {
        var stream = new MemoryStream(Gif(GifImage(0, 0, 0)), true);
        var before = stream.ToArray();
        var saved = SaveContainer(stream, static writer => Fill(writer, $"{Screen}/GlobalColorTableSize <= byte:3"));
        await Assert.That(saved).IsFalse();
        await Assert.That(stream.ToArray().AsSpan().SequenceEqual(before)).IsTrue();
    }

    /// <summary>IPTC records that a TIFF directory stores as a LONG array are exposed as <c>/ifd/iptc</c> in both byte orders.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TiffIptcStoredAsLongsIsExposed()
    {
        var records = Iptc("5=Dock", $"25={Keyword}");
        Array.Resize(ref records, (records.Length + sizeof(uint) - 1) / sizeof(uint) * sizeof(uint));
        foreach (var bigEndian in ByteOrders)
        {
            var longs = new List<string>();
            for (var offset = 0; offset < records.Length; offset += sizeof(uint))
            {
                var value = bigEndian ? BinaryPrimitives.ReadUInt32BigEndian(records.AsSpan(offset)) : BinaryPrimitives.ReadUInt32LittleEndian(records.AsSpan(offset));
                longs.Add(value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }

            var ifd = new BitmapMetadataTestIfd().Add($"33723 long {string.Join(',', longs)}");
            var metadata = FirstFrameMetadata(Tiff(bigEndian, ifd));
            var mismatches = Check(metadata, "/ifd/iptc/{ushort=5} => string:Dock", $"/ifd/iptc/keywords => string:{Keyword}", "/ifd/{ushort=33723}/caption => null");
            await Assert.That(mismatches).IsEqualTo(string.Empty);
        }
    }
}
