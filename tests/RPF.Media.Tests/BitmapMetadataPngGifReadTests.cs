// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media.Imaging;
using static RPF.Media.Tests.BitmapMetadataTestImages;

namespace RPF.Media.Tests;

/// <summary>Checks the read-only metadata of decoded PNG and GIF images.</summary>
[NotInParallel]
public sealed class BitmapMetadataPngGifReadTests
{
    /// <summary>The NETSCAPE application identifier with its authentication code.</summary>
    private const string NetscapeApplication = "NETSCAPE2.0";

    /// <summary>The graphics-control delay query.</summary>
    private const string DelayQuery = "/grctlext/Delay";

    /// <summary>The title query of the PNG text chunks.</summary>
    private const string TitleQuery = "/tEXt/{str=Title}";

    /// <summary>The keyword of a PNG title chunk.</summary>
    private const string TitleKeyword = "Title";

    /// <summary>The title text of the PNG fixtures.</summary>
    private const string TitleText = "Northern lights";

    /// <summary>The number of frames in a two-image GIF file.</summary>
    private const int TwoFrames = 2;

    /// <summary>The graphics-control block name.</summary>
    private const string ControlBlock = "/grctlext";

    /// <summary>The packed field of a graphics-control extension with disposal 2 and transparency.</summary>
    private const byte DisposalAndTransparency = 0x09;

    /// <summary>The packed field of an interlaced image descriptor.</summary>
    private const byte Interlaced = 0x40;

    /// <summary>The number of bytes removed from the end of a PNG file to truncate it.</summary>
    private const int PngTruncation = 30;

    /// <summary>The offset of the length of the first chunk after IHDR.</summary>
    private const int FirstChunkOffset = 33;

    /// <summary>The number of bytes kept of a truncated GIF file.</summary>
    private const int GifPrefix = 20;

    /// <summary>The number of bytes removed from the end of a GIF file to truncate it.</summary>
    private const int GifTruncation = 6;

    /// <summary>The rating of the XMP fixture.</summary>
    private const int FiveStars = 5;

    /// <summary>A delay of a quarter of a second in hundredths.</summary>
    private const ushort QuarterSecond = 25;

    /// <summary>A short delay in hundredths of a second.</summary>
    private const ushort ShortDelay = 9;

    /// <summary>The transparent color index of the frame fixture.</summary>
    private const byte TransparentIndex = 3;

    /// <summary>The left offset of the first frame fixture.</summary>
    private const ushort LeftOffset = 1;

    /// <summary>The top offset of the first frame fixture.</summary>
    private const ushort TopOffset = 2;

    /// <summary>The delay assigned to a cloned graphics-control extension.</summary>
    private const ushort NewDelay = 77;

    /// <summary>The ancillary PNG chunks are exposed with WIC property names and types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngAncillaryChunks()
    {
        var png = Png(
            ("gAMA", [0x00, 0x00, 0xB1, 0x8F]),
            ("cHRM", BigEndianLongs("31270,32900,64000,33000,30000,60000,15000,6000")),
            ("sRGB", [0x01]),
            ("tIME", [0x07, 0xE5, 0x05, 0x06, 0x07, 0x08, 0x09]),
            ("bKGD", [0x10, 0x00, 0x20, 0x00, 0x30, 0x00]),
            ("hIST", [0x00, 0x01, 0x00, 0x02, 0x00, 0x03]));
        var metadata = FirstFrameMetadata(png);
        var mismatches = Check(
            metadata,
            "/gAMA/ImageGamma => uint32:45455",
            "/cHRM/WhitePointX => uint32:31270",
            "/cHRM/BlueY => uint32:6000",
            "/sRGB/RenderingIntent => byte:1",
            "/tIME/Year => uint16:2021",
            "/tIME/Second => byte:9",
            "/bKGD/BackgroundColor => uint32:1056816",
            "/hIST/Frequencies => uint16[]:1,2,3",
            "/gAMA => metadata:gAMA@/gAMA");
        string[] names = [.. (IEnumerable<string>)metadata];
        await Assert.That(mismatches).IsEqualTo(string.Empty);
        await Assert.That(metadata.Format).IsEqualTo("png");
        await Assert.That(string.Join(",", names)).IsEqualTo("/gAMA,/cHRM,/sRGB,/tIME,/bKGD,/hIST");
    }

    /// <summary>The text chunks are addressed by keyword and feed the policy properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngTextChunksAndPolicies()
    {
        var png = Png(
            ("tEXt", TextChunk(TitleKeyword, TitleText)),
            ("tEXt", TextChunk("Author", "Ida")),
            ("tEXt", TextChunk("Comment", "clear night")),
            ("tEXt", TextChunk("Copyright", "(c) Ida")),
            ("tEXt", TextChunk("Software", "Paint")),
            ("iTXt", InternationalTextChunk("Description", "Ünïcode")),
            ("tEXt", [0x41, 0x42]));
        var metadata = FirstFrameMetadata(png);
        var mismatches = Check(
            metadata,
            $"{TitleQuery} => string:{TitleText}",
            "/tEXt/{str=title} => string:Northern lights",
            "/iTXt/{str=Description} => string:Ünïcode",
            "/tEXt/{str=Missing} => null");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
        await Assert.That(metadata.Title).IsEqualTo(TitleText);
        await Assert.That(string.Join("|", metadata.Author!)).IsEqualTo("Ida");
        await Assert.That(metadata.Comment).IsEqualTo("clear night");
        await Assert.That(metadata.Copyright).IsEqualTo("(c) Ida");
        await Assert.That(metadata.ApplicationName).IsEqualTo("Paint");
        await Assert.That(metadata.Keywords).IsNull();
        await Assert.That(metadata.CameraModel).IsNull();
        await Assert.That(metadata.Rating).IsEqualTo(0);
        await Assert.That(() => metadata.Subject).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>An XMP packet in an iTXt chunk is exposed as <c>/xmp</c> and feeds the policies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngXmpPacket()
    {
        var packet = Xmp(
            "<dc:title><rdf:Alt><rdf:li xml:lang='x-default'>Aurora</rdf:li></rdf:Alt></dc:title><xmp:Rating>5</xmp:Rating>" +
            "<tiff:Make>Contoso</tiff:Make><dc:subject><rdf:Bag><rdf:li>a</rdf:li><rdf:li>b</rdf:li></rdf:Bag></dc:subject>");
        var metadata = FirstFrameMetadata(Png(("iTXt", InternationalTextChunk("XML:com.adobe.xmp", packet))));
        await Assert.That(Describe(metadata.GetQuery("/xmp/dc:title/x-default"))).IsEqualTo("string:Aurora");
        await Assert.That(metadata.Title).IsEqualTo("Aurora");
        await Assert.That(metadata.Rating).IsEqualTo(FiveStars);
        await Assert.That(metadata.CameraManufacturer).IsEqualTo("Contoso");
        await Assert.That(string.Join("|", metadata.Keywords!)).IsEqualTo("a|b");
        await Assert.That(metadata.ContainsQuery("/iTXt/{str=XML:com.adobe.xmp}")).IsFalse();
    }

    /// <summary>PNG decoders have no container metadata, the frame is read-only, and a clone is mutable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngFrameMetadataIsReadOnlyAndCloneable()
    {
        BitmapMetadata? containerMetadata = new("png");
        BitmapMetadata? frameMetadata = null;
        WithDecoder(Png(("tEXt", TextChunk(TitleKeyword, "T"))), 1, decoder =>
        {
            containerMetadata = decoder.Metadata;
            frameMetadata = decoder.Frames[0].Metadata as BitmapMetadata;
        });
        await Assert.That(containerMetadata).IsNull();
        await Assert.That(frameMetadata!.IsReadOnly).IsTrue();
        await Assert.That(() => frameMetadata.SetQuery(TitleQuery, "x")).ThrowsExactly<InvalidOperationException>();
        var clone = frameMetadata.Clone();
        await Assert.That(clone.IsReadOnly).IsFalse();
        await Assert.That(Describe(clone.GetQuery(TitleQuery))).IsEqualTo("string:T");
    }

    /// <summary>Malformed PNG chunks are ignored without throwing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MalformedPngChunksAreIgnored()
    {
        var valid = Png(("tEXt", TextChunk(TitleKeyword, "Kept")));
        var truncated = valid[..(valid.Length - PngTruncation)];
        var hugeLength = (byte[])valid.Clone();
        PutBigEndian(hugeLength, FirstChunkOffset, uint.MaxValue);
        foreach (var file in new[] { truncated, hugeLength, Png(("gAMA", [0x01])), Png(("tIME", [0x01, 0x02])), Png(("hIST", [0x01])), Png(("iTXt", [0x41, 0x00, 0x01, 0x00, 0x00])) })
        {
            var metadata = FirstFrameMetadata(file);
            await Assert.That(metadata).IsNotNull();
            await Assert.That(metadata.ContainsQuery("/gAMA")).IsFalse();
        }
    }

    /// <summary>The GIF decoder exposes the logical screen, application and comment extensions at container level.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GifContainerMetadata()
    {
        var gif = Gif(GifApplication(NetscapeApplication, [0x01, 0x00, 0x00]), GifComment("made by hand"), GifImage(0, 0, 0));
        BitmapMetadata? container = null;
        WithDecoder(gif, 1, decoder => container = decoder.Metadata);
        await Assert.That(container).IsNotNull();
        await Assert.That(container!.IsReadOnly).IsTrue();
        var mismatches = Check(
            container,
            "/logscrdesc/Signature => byte[]:71,73,70,56,57,97",
            "/logscrdesc/Width => uint16:4",
            "/logscrdesc/Height => uint16:3",
            "/logscrdesc/GlobalColorTableFlag => boolean:True",
            "/logscrdesc/ColorResolution => byte:7",
            "/logscrdesc/SortFlag => boolean:False",
            "/logscrdesc/GlobalColorTableSize => byte:1",
            "/logscrdesc/BackgroundColorIndex => byte:5",
            "/logscrdesc/PixelAspectRatio => byte:7",
            "/appext/Application => byte[]:78,69,84,83,67,65,80,69,50,46,48",
            "/appext/Data => byte[]:1,0,0",
            "/commentext/TextEntry => string:made by hand");
        string[] names = [.. (IEnumerable<string>)container];
        await Assert.That(mismatches).IsEqualTo(string.Empty);
        await Assert.That(container.Format).IsEqualTo("gif");
        await Assert.That(string.Join(",", names)).IsEqualTo("/logscrdesc,/appext,/commentext");
    }

    /// <summary>Every GIF frame exposes its own graphics-control extension and image descriptor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GifFrameMetadata()
    {
        var gif = Gif(GifControl(DisposalAndTransparency, QuarterSecond, TransparentIndex), GifImage(LeftOffset, TopOffset, Interlaced), GifImage(0, 0, 0));
        BitmapMetadata? first = null;
        BitmapMetadata? second = null;
        WithDecoder(gif, TwoFrames, decoder =>
        {
            first = decoder.Frames[0].Metadata as BitmapMetadata;
            second = decoder.Frames[1].Metadata as BitmapMetadata;
        });
        var mismatches = Check(
            first!,
            $"{DelayQuery} => uint16:25",
            "/grctlext/Disposal => byte:2",
            "/grctlext/TransparencyFlag => boolean:True",
            "/grctlext/UserInputFlag => boolean:False",
            "/grctlext/TransparentColorIndex => byte:3",
            "/imgdesc/Left => uint16:1",
            "/imgdesc/Top => uint16:2",
            "/imgdesc/Width => uint16:2",
            "/imgdesc/Height => uint16:1",
            "/imgdesc/InterlaceFlag => boolean:True",
            "/imgdesc/LocalColorTableFlag => boolean:False",
            $"{ControlBlock} => metadata:grctlext@{ControlBlock}");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
        await Assert.That(first!.Format).IsEqualTo("gif");
        await Assert.That(Describe(second!.GetQuery("/imgdesc/Left"))).IsEqualTo("uint16:0");
        await Assert.That(second.GetQuery(DelayQuery)).IsNull();
        await Assert.That(second.ContainsQuery(ControlBlock)).IsFalse();
        var control = (BitmapMetadata)first.GetQuery(ControlBlock);
        await Assert.That(Describe(control.GetQuery("/Delay"))).IsEqualTo("uint16:25");
        await Assert.That(() => first.GetQuery("/foo")).ThrowsExactly<IOException>();
        await Assert.That(() => first.Title).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>A clone of decoded GIF frame metadata is mutable and independent of the decoded frame.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GifFrameCloneIsMutable()
    {
        var metadata = FirstFrameMetadata(Gif(GifControl(0, QuarterSecond, 0), GifImage(0, 0, 0)));
        var clone = metadata.Clone();
        clone.SetQuery(DelayQuery, NewDelay);
        await Assert.That(() => metadata.SetQuery(DelayQuery, NewDelay)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(Describe(clone.GetQuery(DelayQuery))).IsEqualTo("uint16:77");
        await Assert.That(Describe(metadata.GetQuery(DelayQuery))).IsEqualTo("uint16:25");
        await Assert.That(clone.IsReadOnly).IsFalse();
    }

    /// <summary>Malformed GIF data produces partial metadata without throwing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MalformedGifIsIgnored()
    {
        var valid = Gif(GifControl(0, ShortDelay, 0), GifImage(0, 0, 0));
        foreach (var file in new[] { valid[..GifPrefix], valid[..(valid.Length - GifTruncation)], Gif([0x21, 0xFF, 0xC8, 0x01, 0x02]) })
        {
            BitmapMetadata? container = null;
            WithDecoder(file, 1, decoder => container = decoder.Metadata);
            await Assert.That(container).IsNotNull();
            await Assert.That(Describe(container!.GetQuery("/logscrdesc/Width"))).IsEqualTo("uint16:4");
        }
    }
}
