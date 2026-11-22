// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;
using static RPF.Media.Tests.BitmapMetadataTestImages;

namespace RPF.Media.Tests;

/// <summary>Checks the query syntax of the "Native Image Format Metadata Queries" and "Metadata Query Language Overview" pages.</summary>
[NotInParallel]
public sealed class BitmapMetadataDocumentedQueryTests
{
    /// <summary>The Make value of the primary directory.</summary>
    private const string MakeValue = "Contoso";

    /// <summary>The Model value of the thumbnail directory.</summary>
    private const string ThumbModel = "Thumb";

    /// <summary>The title text of the XMP fixtures.</summary>
    private const string TitleText = "Harbour";

    /// <summary>The query of the IPTC block of a JPEG file.</summary>
    private const string JpegIptc = "/app13/irb/8bimiptc/iptc";

    /// <summary>The IRB identifier of the IPTC resource: the signature 8BIM and the resource number 0x0404.</summary>
    private const string IptcResourceId = "{ulonglong=61857348781060}";

    /// <summary>The keywords written by name.</summary>
    private static readonly string[] WrittenKeywords = ["a", "b"];

    /// <summary>The XMP subject items written through an implied bag.</summary>
    private static readonly string[] Subjects = ["sand", "worm"];

    /// <summary>The XMP creator items written through an implied sequence.</summary>
    private static readonly string[] Creators = ["Ann", "Bob"];

    /// <summary>The documented JPEG block aliases of the IFD, EXIF, interoperability, thumbnail, IRB and IPTC blocks resolve to the named blocks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegBlockAliasesResolveToTheNamedBlocks()
    {
        var interop = new BitmapMetadataTestIfd().Add("1 ascii R98");
        var exif = new BitmapMetadataTestIfd().Add("36867 ascii 2021:05:06 07:08:09").Child("40965", interop);
        var ifd = new BitmapMetadataTestIfd().Add($"271 ascii {MakeValue}").Child("34665", exif);
        var thumb = new BitmapMetadataTestIfd().Add($"272 ascii {ThumbModel}");
        var metadata = FirstFrameMetadata(Jpeg(ExifSegment(Tiff(false, ifd, thumb)), PhotoshopSegment(Iptc("5=Harbour"))));
        var mismatches = Check(
            metadata,
            $"/app1/{{ushort=0}}/{{ushort=271}} => string:{MakeValue}",
            "/app1/{ushort=0} => metadata:ifd@/app1/ifd",
            $"/app1/{{ushort=1}}/{{ushort=272}} => string:{ThumbModel}",
            "/app1/{ushort=1} => metadata:ifd@/app1/thumb",
            "/app1/ifd/{ushort=34665} => metadata:exif@/app1/ifd/exif",
            "/app1/ifd/{ushort=34665}/{ushort=36867} => string:2021:05:06 07:08:09",
            "/app1/ifd/exif/{ushort=40965} => metadata:interop@/app1/ifd/exif/interop",
            "/app1/ifd/exif/{ushort=40965}/{ushort=1} => string:R98",
            "/app13/{ushort=0} => metadata:irb@/app13/irb",
            $"/app13/irb/{IptcResourceId} => metadata:8bimiptc@/app13/irb/8bimiptc",
            $"/app13/irb/{IptcResourceId}/iptc/{{ushort=5}} => string:Harbour");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>The documented TIFF tag aliases of the XMP, IPTC, EXIF and GPS blocks resolve to the named blocks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TiffTagAliasesResolveToTheNamedBlocks()
    {
        var packet = Xmp($"<dc:title><rdf:Alt><rdf:li xml:lang='x-default'>{TitleText}</rdf:li></rdf:Alt></dc:title>");
        var iim = string.Join(',', Iptc("5=Dock"));
        var exif = new BitmapMetadataTestIfd().Add("36867 ascii 2021:05:06 07:08:09");
        var gps = new BitmapMetadataTestIfd().Add("1 ascii N");
        var ifd = new BitmapMetadataTestIfd().Add($"700 undefined {packet}").Add($"33723 byte {iim}").Child("34665", exif).Child("34853", gps);
        var metadata = FirstFrameMetadata(Tiff(false, ifd));
        var mismatches = Check(
            metadata,
            "/ifd/{ushort=700} => metadata:xmp@/ifd/xmp",
            $"/ifd/{{ushort=700}}/dc:title/x-default => string:{TitleText}",
            "/ifd/{ushort=33723} => metadata:iptc@/ifd/iptc",
            "/ifd/{ushort=33723}/{ushort=5} => string:Dock",
            "/ifd/{ushort=34665} => metadata:exif@/ifd/exif",
            "/ifd/{ushort=34853}/{ushort=1} => string:N");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>IPTC items are addressed by the documented item names, with or without the string data expression and in any letter case.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IptcItemsAreAddressedByName()
    {
        var iptc = Iptc("25=boat", "25=water", "55=20210506", "65=Editor", "80=Cy", "116=(c) Cy", "120=A caption");
        var metadata = FirstFrameMetadata(Jpeg(PhotoshopSegment(iptc)));
        var mismatches = Check(
            metadata,
            $"{JpegIptc}/caption => string:A caption",
            $"{JpegIptc}/{{str=caption}} => string:A caption",
            $"{JpegIptc}/Caption => string:A caption",
            $"{JpegIptc}/{{str=By-Line}} => string:Cy",
            $"{JpegIptc}/keywords => string[]:boat,water",
            $"{JpegIptc}/copyright notice => string:(c) Cy",
            $"{JpegIptc}/date created => string:20210506",
            $"{JpegIptc}/Originating Program => string:Editor",
            $"{JpegIptc}/{{ushort=120}} => string:A caption",
            $"{JpegIptc}/{{str=time created}} => null");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>IPTC items written by name are stored as their datasets.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IptcItemsAreWrittenByName()
    {
        var metadata = new BitmapMetadata("jpg");
        metadata.SetQuery($"{JpegIptc}/caption", "Written");
        metadata.SetQuery($"{JpegIptc}/{{str=keywords}}", WrittenKeywords);
        metadata.SetQuery($"{JpegIptc}/by-line", "Cy");
        var mismatches = Check(
            metadata,
            $"{JpegIptc}/{{ushort=120}} => string:Written",
            $"{JpegIptc}/{{ushort=25}} => string[]:a,b",
            $"{JpegIptc}/{{ushort=80}} => string:Cy");
        metadata.RemoveQuery($"{JpegIptc}/caption");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
        await Assert.That(metadata.ContainsQuery($"{JpegIptc}/{{ushort=120}}")).IsFalse();
    }

    /// <summary>The index prefix <c>[n]name</c> and the any-block prefix <c>[*]name</c> select repeated blocks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RepeatedBlocksAreSelectedByIndexPrefix()
    {
        var gif = Gif(
            GifApplication("NETSCAPE2.0", [0x01, 0x00, 0x00]),
            GifApplication("OTHERAPP1.0", [0x09]),
            GifComment("first"),
            GifComment("second"),
            GifImage(0, 0, 0));
        BitmapMetadata? container = null;
        WithDecoder(gif, 1, decoder => container = decoder.Metadata);
        var mismatches = Check(
            container!,
            "/[0]appext/Data => byte[]:1,0,0",
            "/[1]appext/Data => byte[]:9",
            "/appext[1]/Data => byte[]:9",
            "/[*]appext/Data => byte[]:1,0,0",
            "/[0]commentext/TextEntry => string:first",
            "/[1]commentext/TextEntry => string:second",
            "/commentext/TextEntry => string:first",
            "/[1]commentext => metadata:commentext@/commentext[1]",
            "/[2]commentext/TextEntry => null");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>The PNG text policy path <c>/[*]tEXt/Creation Time</c> addresses a keyword by its plain name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngTextKeywordsAreAddressedByPlainName()
    {
        var png = Png(("tEXt", TextChunk("Title", "T")), ("tEXt", TextChunk("Creation Time", "Thu, 06 May 2021 07:08:09 GMT")));
        var metadata = FirstFrameMetadata(png);
        var mismatches = Check(
            metadata,
            "/[*]tEXt/Creation Time => string:Thu, 06 May 2021 07:08:09 GMT",
            "/tEXt/Creation Time => string:Thu, 06 May 2021 07:08:09 GMT",
            "/[0]tEXt/{str=Title} => string:T",
            "/[*]tEXt/{str=Missing} => null");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>Implied array blocks such as <c>&lt;xmpalt&gt;dc:title</c> address the array of the property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImpliedXmpArrayBlocksAreAccepted()
    {
        var packet = Xmp(
            "<dc:title><rdf:Alt><rdf:li xml:lang='x-default'>Dune</rdf:li></rdf:Alt></dc:title>" +
            "<dc:subject><rdf:Bag><rdf:li>sand</rdf:li><rdf:li>worm</rdf:li></rdf:Bag></dc:subject>");
        var metadata = FirstFrameMetadata(Jpeg(XmpSegment(packet)));
        var mismatches = Check(
            metadata,
            "/xmp/<xmpalt>dc:title/x-default => string:Dune",
            "/xmp/<xmpbag>dc:subject/{ulong=1} => string:worm",
            "/xmp/<xmpbag>dc:subject => metadata:xmpbag@/xmp/dc:subject");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>Writing through an implied array block creates the array from a string or a string array.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImpliedXmpArrayBlocksCreateArrays()
    {
        var metadata = new BitmapMetadata("jpg");
        metadata.SetQuery("/xmp/<xmpalt>dc:title", "Dune");
        metadata.SetQuery("/xmp/<xmpbag>dc:subject", Subjects);
        metadata.SetQuery("/xmp/<xmpseq>dc:creator", Creators);
        var mismatches = Check(
            metadata,
            "/xmp/dc:title => metadata:xmpalt@/xmp/dc:title",
            "/xmp/dc:title/x-default => string:Dune",
            "/xmp/dc:subject => metadata:xmpbag@/xmp/dc:subject",
            "/xmp/dc:subject/{ulong=0} => string:sand",
            "/xmp/dc:creator => metadata:xmpseq@/xmp/dc:creator",
            "/xmp/dc:creator/{ulong=1} => string:Bob");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>Queries are not case sensitive for block and item names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlockAndItemNamesIgnoreCase()
    {
        var packet = Xmp("<xmp:CreatorTool>Editor</xmp:CreatorTool>");
        var metadata = FirstFrameMetadata(Jpeg(XmpSegment(packet), CommentSegment("note")));
        var mismatches = Check(
            metadata,
            "/XMP/xmp:creatortool => string:Editor",
            "/Com/textentry => string:note");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }
}
