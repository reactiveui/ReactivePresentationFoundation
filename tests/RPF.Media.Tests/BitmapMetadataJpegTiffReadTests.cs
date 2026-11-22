// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices.ComTypes;
using System.Windows.Media.Imaging;
using static RPF.Media.Tests.BitmapMetadataTestImages;

namespace RPF.Media.Tests;

/// <summary>Checks the read-only metadata of decoded JPEG and TIFF frames.</summary>
[NotInParallel]
public sealed class BitmapMetadataJpegTiffReadTests
{
    /// <summary>The Make query of a JPEG file.</summary>
    private const string MakeQuery = "/app1/ifd/{ushort=271}";

    /// <summary>The Make value of the second TIFF directory.</summary>
    private const string SecondValue = "Second";

    /// <summary>The query of the primary EXIF directory.</summary>
    private const string IfdQuery = "/app1/ifd";

    /// <summary>The rating of the policy fixture.</summary>
    private const int FourStars = 4;

    /// <summary>The rating of the fallback fixture.</summary>
    private const int ThreeStars = 3;

    /// <summary>The EXIF capture date used by the fixtures.</summary>
    private const string CaptureDate = "2021:05:06 07:08:09";

    /// <summary>The Make value used by the fixtures.</summary>
    private const string MakeValue = "Contoso";

    /// <summary>The array query used by the copy test.</summary>
    private const string ShortsQuery = "/app1/ifd/{ushort=40008}";

    /// <summary>The number of frames in a two-image TIFF file.</summary>
    private const int TwoFrames = 2;

    /// <summary>The length at which the directory of a test file is cut.</summary>
    private const int TruncatedLength = 40;

    /// <summary>The offset of the first directory of a TIFF file.</summary>
    private const int FirstDirectoryOffset = 8;

    /// <summary>A JPEG file with EXIF values of every field type is read in both byte orders.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegExifValuesUseWicTypes()
    {
        foreach (var bigEndian in new[] { false, true })
        {
            var metadata = FirstFrameMetadata(Jpeg(ExifSegment(Tiff(bigEndian, ExifDirectory()))));
            var mismatches = Check(
                metadata,
                $"{MakeQuery} => string:{MakeValue}",
                "/app1/ifd/{ushort=274} => uint16:6",
                "/app1/ifd/{ushort=282} => uint64:4294967368",
                "/app1/ifd/{ushort=40001} => int64:17179869183",
                "/app1/ifd/{ushort=40002} => byte:1",
                "/app1/ifd/{ushort=40003} => int16:-2",
                "/app1/ifd/{ushort=40004} => int32:-3",
                "/app1/ifd/{ushort=40005} => sbyte:-4",
                "/app1/ifd/{ushort=40006} => single:1.5",
                "/app1/ifd/{ushort=40007} => double:2.25",
                $"{ShortsQuery} => uint16[]:100,200,300",
                "/app1/ifd/{ushort=40009} => uint32[]:5,70000",
                "/app1/ifd/{ushort=40010} => byte[]:1,2,3,4,5,6",
                "/app1/ifd/{ushort=40011} => sbyte[]:-1,2",
                "/app1/ifd/{ushort=40012} => int16[]:-1,2",
                "/app1/ifd/{ushort=40013} => single[]:0.5,-1",
                "/app1/ifd/{ushort=40014} => int64[]:8589934591,8589934594",
                "/app1/ifd/exif/{ushort=36864} => blob:30323331",
                $"/app1/ifd/exif/{{ushort=36867}} => string:{CaptureDate}");
            await Assert.That(mismatches).IsEqualTo(string.Empty);
        }
    }

    /// <summary>The GPS and interoperability sub-directories and the thumbnail directory are separate blocks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegExposesGpsInteropAndThumbnailBlocks()
    {
        var thumbnail = new BitmapMetadataTestIfd().Add("259 short 6");
        var metadata = FirstFrameMetadata(Jpeg(ExifSegment(Tiff(false, ExifDirectory(), thumbnail))));
        var mismatches = Check(
            metadata,
            "/app1/ifd/gps/{ushort=0} => byte[]:2,3,0,0",
            "/app1/ifd/gps/{ushort=1} => string:N",
            "/app1/ifd/gps/{ushort=2} => uint64[]:4294967343,4294967326,4294967311",
            "/app1/ifd/exif/interop/{ushort=1} => string:R98",
            "/app1/thumb/{ushort=259} => uint16:6",
            "/app1/thumb => metadata:ifd@/app1/thumb",
            "/app1/ifd/exif/interop => metadata:interop@/app1/ifd/exif/interop");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
        await Assert.That(metadata.ContainsQuery("/app1/thumb")).IsTrue();
    }

    /// <summary>Block queries return nested read-only metadata with the WIC format and location.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedBlockHasFormatLocationAndSharedReadOnlyState()
    {
        var metadata = FirstFrameMetadata(Jpeg(ExifSegment(Tiff(false, ExifDirectory()))));
        var ifd = (BitmapMetadata)metadata.GetQuery(IfdQuery);
        var exif = (BitmapMetadata)ifd.GetQuery("/exif");
        await Assert.That(metadata.Format).IsEqualTo("jpg");
        await Assert.That(metadata.Location).IsEqualTo("/");
        await Assert.That(metadata.IsReadOnly).IsTrue();
        await Assert.That(metadata.IsFrozen).IsTrue();
        await Assert.That(ifd.Format).IsEqualTo("ifd");
        await Assert.That(ifd.Location).IsEqualTo(IfdQuery);
        await Assert.That(ifd.IsReadOnly).IsTrue();
        await Assert.That(ifd.IsFrozen).IsTrue();
        await Assert.That(exif.Format).IsEqualTo("exif");
        await Assert.That(exif.Location).IsEqualTo("/app1/ifd/exif");
        await Assert.That(Describe(ifd.GetQuery("/{ushort=271}"))).IsEqualTo($"string:{MakeValue}");
        await Assert.That(Describe(exif.GetQuery("/{ushort=36867}"))).IsEqualTo($"string:{CaptureDate}");
    }

    /// <summary>Enumeration lists blocks as slash names and items as bracketed identifiers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumerationListsBlocksAndTags()
    {
        var ifd = new BitmapMetadataTestIfd().Add("271 ascii A").Add("272 ascii B");
        var metadata = FirstFrameMetadata(Jpeg(JfifSegment(), ExifSegment(Tiff(false, ifd)), CommentSegment("hello")));
        string[] top = [.. (IEnumerable<string>)metadata];
        string[] tags = [.. (IEnumerable<string>)metadata.GetQuery(IfdQuery)];
        await Assert.That(string.Join(",", top)).IsEqualTo("/app0,/app1,/com");
        await Assert.That(string.Join(",", tags)).IsEqualTo("{ushort=271},{ushort=272}");
        await Assert.That(Describe(metadata.GetQuery("/com/TextEntry"))).IsEqualTo("string:hello");
    }

    /// <summary>Absent entries return null, unknown blocks fail, and edits are rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QueryErrorsAndReadOnlyEditsMatchWpf()
    {
        var metadata = FirstFrameMetadata(Jpeg(ExifSegment(Tiff(false, ExifDirectory()))));
        await Assert.That(metadata.ContainsQuery(MakeQuery)).IsTrue();
        await Assert.That(metadata.ContainsQuery("/app1/ifd/{ushort=1}")).IsFalse();
        await Assert.That(metadata.ContainsQuery("/foo")).IsFalse();
        await Assert.That(metadata.GetQuery("/app1/ifd/{ushort=1}")).IsNull();
        await Assert.That(metadata.GetQuery("/xmp")).IsNull();
        await Assert.That(() => metadata.GetQuery("/foo")).ThrowsExactly<IOException>();
        await Assert.That(() => metadata.GetQuery("bad")).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => metadata.GetQuery(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => metadata.SetQuery(MakeQuery, "x")).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => metadata.RemoveQuery(MakeQuery)).ThrowsExactly<InvalidOperationException>();
        var clone = metadata.Clone();
        await Assert.That(clone.IsReadOnly).IsFalse();
        await Assert.That(clone.IsFrozen).IsFalse();
        await Assert.That(Describe(clone.GetQuery(MakeQuery))).IsEqualTo($"string:{MakeValue}");
        await Assert.That(clone.Format).IsEqualTo("jpg");
    }

    /// <summary>Returned arrays are copies, so callers cannot change the frozen metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReturnedArraysAreCopies()
    {
        var metadata = FirstFrameMetadata(Jpeg(ExifSegment(Tiff(false, ExifDirectory()))));
        var first = (ushort[])metadata.GetQuery(ShortsQuery);
        first[0] = ushort.MaxValue;
        await Assert.That(Describe(metadata.GetQuery(ShortsQuery))).IsEqualTo("uint16[]:100,200,300");
    }

    /// <summary>XMP properties are exposed with their WIC array blocks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegXmpPropertiesAndArrays()
    {
        var packet = Xmp(
            "<dc:title><rdf:Alt><rdf:li xml:lang='x-default'>Sunset</rdf:li><rdf:li xml:lang='de'>Sonnenuntergang</rdf:li></rdf:Alt></dc:title>" +
            "<dc:creator><rdf:Seq><rdf:li>Ann</rdf:li><rdf:li>Bob</rdf:li></rdf:Seq></dc:creator>" +
            "<dc:subject><rdf:Bag><rdf:li>sea</rdf:li><rdf:li>sky</rdf:li></rdf:Bag></dc:subject>" +
            "<xmp:CreatorTool>Painter 1.0</xmp:CreatorTool>");
        var metadata = FirstFrameMetadata(Jpeg(XmpSegment(packet)));
        var mismatches = Check(
            metadata,
            "/xmp/dc:title/x-default => string:Sunset",
            "/xmp/dc:title/de => string:Sonnenuntergang",
            "/xmp/dc:title => metadata:xmpalt@/xmp/dc:title",
            "/xmp/dc:creator/{ulong=1} => string:Bob",
            "/xmp/dc:creator => metadata:xmpseq@/xmp/dc:creator",
            "/xmp/dc:subject/{ulong=0} => string:sea",
            "/xmp/dc:subject => metadata:xmpbag@/xmp/dc:subject",
            "/xmp/xmp:CreatorTool => string:Painter 1.0",
            "/xmp => metadata:xmp@/xmp");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>The Photoshop image resource block exposes IPTC datasets, repeated ones as arrays.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegIptcDatasets()
    {
        var metadata = FirstFrameMetadata(Jpeg(PhotoshopSegment(Iptc("5=Harbour", "25=boat", "25=water", "80=Cy"))));
        var mismatches = Check(
            metadata,
            "/app13/irb/8bimiptc/iptc/{ushort=5} => string:Harbour",
            "/app13/irb/8bimiptc/iptc/{ushort=25} => string[]:boat,water",
            "/app13/irb/8bimiptc/iptc/{ushort=80} => string:Cy",
            "/app13/irb => metadata:irb@/app13/irb",
            "/app13/irb/8bimiptc => metadata:8bimiptc@/app13/irb/8bimiptc",
            "/app13/irb/8bimiptc/iptc => metadata:iptc@/app13/irb/8bimiptc/iptc");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>The policy properties read the first available WIC path of a JPEG file.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegPolicyProperties()
    {
        var exif = new BitmapMetadataTestIfd().Add($"36867 ascii {CaptureDate}");
        var ifd = new BitmapMetadataTestIfd()
            .Add($"271 ascii {MakeValue}").Add("272 ascii C-1").Add("305 ascii Editor").Add("33432 ascii (c) Contoso").Add("315 ascii Pat")
            .Add("40091 utf16 Dune").Add("40095 utf16 Sub").Add("40094 utf16 sand;worm").Add("18246 short 4")
            .Child("34665", exif);
        var xmp = Xmp("<dc:creator><rdf:Seq><rdf:li>Ann</rdf:li><rdf:li>Bob</rdf:li></rdf:Seq></dc:creator>");
        var metadata = FirstFrameMetadata(Jpeg(ExifSegment(Tiff(false, ifd)), XmpSegment(xmp), CommentSegment("note")));
        var expected = new DateTime(2021, 5, 6, 7, 8, 9, DateTimeKind.Unspecified).ToString(CultureInfo.CurrentCulture);
        await Assert.That(metadata.Title).IsEqualTo("Dune");
        await Assert.That(metadata.Subject).IsEqualTo("Sub");
        await Assert.That(string.Join("|", metadata.Keywords!)).IsEqualTo("sand|worm");
        await Assert.That(string.Join("|", metadata.Author!)).IsEqualTo("Pat");
        await Assert.That(metadata.CameraManufacturer).IsEqualTo(MakeValue);
        await Assert.That(metadata.CameraModel).IsEqualTo("C-1");
        await Assert.That(metadata.ApplicationName).IsEqualTo("Editor");
        await Assert.That(metadata.Copyright).IsEqualTo("(c) Contoso");
        await Assert.That(metadata.Comment).IsNull();
        await Assert.That(Describe(metadata.GetQuery("/com/TextEntry"))).IsEqualTo("string:note");
        await Assert.That(metadata.Rating).IsEqualTo(FourStars);
        await Assert.That(metadata.DateTaken).IsEqualTo(expected);
        await Assert.That(metadata.GetQuery("System.Photo.DateTaken")).IsTypeOf<FILETIME>();
        await Assert.That(metadata.ContainsQuery("System.Title")).IsTrue();
    }

    /// <summary>Policies fall back to XMP and IPTC when EXIF has no value, and absent policies are null.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegPolicyFallsBackToXmpAndIptc()
    {
        var xmp = Xmp($"{TitleBlock("From XMP")}<xmp:Rating>3</xmp:Rating>");
        var metadata = FirstFrameMetadata(Jpeg(XmpSegment(xmp), PhotoshopSegment(Iptc("25=a", "25=b", "116=IPTC (c)"))));
        await Assert.That(metadata.Title).IsEqualTo("From XMP");
        await Assert.That(metadata.Rating).IsEqualTo(ThreeStars);
        await Assert.That(string.Join("|", metadata.Keywords!)).IsEqualTo("a|b");
        await Assert.That(metadata.Copyright).IsEqualTo("IPTC (c)");
        await Assert.That(metadata.Subject).IsNull();
        await Assert.That(metadata.Author).IsNull();
        await Assert.That(metadata.DateTaken).IsNull();
        await Assert.That(metadata.ContainsQuery("System.Subject")).IsFalse();
    }

    /// <summary>A JPEG file without metadata segments still has an empty metadata object.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegWithoutSegmentsHasEmptyMetadata()
    {
        var metadata = FirstFrameMetadata(Jpeg());
        string[] names = [.. (IEnumerable<string>)metadata];
        await Assert.That(names.Length).IsEqualTo(0);
        await Assert.That(metadata.Title).IsNull();
    }

    /// <summary>Malformed metadata never throws and never reads past the buffer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MalformedMetadataIsIgnored()
    {
        var truncatedIfd = Tiff(false, ExifDirectory())[..TruncatedLength];
        var loop = Tiff(false, new BitmapMetadataTestIfd().Add("271 ascii x"));
        BitmapMetadataTestIfd.PutUInt32(loop, loop.Length - sizeof(uint), FirstDirectoryOffset, false);
        var badOffset = Tiff(false, new BitmapMetadataTestIfd().Add("271 ascii 1234567"));
        BitmapMetadataTestIfd.PutUInt32(badOffset, FirstDirectoryOffset + sizeof(ushort) + sizeof(uint) + sizeof(uint), uint.MaxValue - 1, false);
        byte[] oversizedSegment = [0xFF, 0xD8, 0xFF, 0xE1, 0xFF, 0xFF, 0x01, 0x02, 0x03];
        var badXmp = Jpeg(XmpSegment("<rdf:RDF><unclosed"));
        foreach (var file in new[] { Jpeg(ExifSegment(truncatedIfd)), Jpeg(ExifSegment(loop)), Jpeg(ExifSegment(badOffset)), oversizedSegment, badXmp })
        {
            var metadata = FirstFrameMetadata(file);
            await Assert.That(metadata).IsNotNull();
            await Assert.That(metadata.Title).IsNull();
        }
    }

    /// <summary>A TIFF file exposes one metadata object per directory in both byte orders.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TiffDirectoriesAreFrames()
    {
        foreach (var bigEndian in new[] { false, true })
        {
            var second = new BitmapMetadataTestIfd().Add($"271 ascii {SecondValue}").Add("274 short 3");
            var bytes = Tiff(bigEndian, ExifDirectory(), second);
            BitmapMetadata? one = null;
            BitmapMetadata? two = null;
            var containerMetadataUnsupported = false;
            WithDecoder(bytes, TwoFrames, decoder =>
            {
                one = decoder.Frames[0].Metadata as BitmapMetadata;
                two = decoder.Frames[1].Metadata as BitmapMetadata;
                try
                {
                    _ = decoder.Metadata;
                }
                catch (NotSupportedException)
                {
                    containerMetadataUnsupported = true;
                }
            });
            await Assert.That(containerMetadataUnsupported).IsTrue();
            await Assert.That(one!.Format).IsEqualTo("tiff");
            var mismatches = Check(one, $"/ifd/{{ushort=271}} => string:{MakeValue}", $"/ifd/exif/{{ushort=36867}} => string:{CaptureDate}", "/ifd/gps/{ushort=1} => string:N");
            await Assert.That(mismatches).IsEqualTo(string.Empty);
            mismatches = Check(two!, $"/ifd/{{ushort=271}} => string:{SecondValue}", "/ifd/{ushort=274} => uint16:3", "/ifd => metadata:ifd@/ifd");
            await Assert.That(mismatches).IsEqualTo(string.Empty);
            await Assert.That(two!.CameraManufacturer).IsEqualTo(SecondValue);
        }
    }

    /// <summary>A loop in the TIFF directory chain ends at the first repeated directory.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TiffDirectoryLoopIsBroken()
    {
        var bytes = Tiff(false, new BitmapMetadataTestIfd().Add("271 ascii x"));
        BitmapMetadataTestIfd.PutUInt32(bytes, bytes.Length - sizeof(uint), FirstDirectoryOffset, false);
        var metadata = FirstFrameMetadata(bytes);
        await Assert.That(Describe(metadata.GetQuery("/ifd/{ushort=271}"))).IsEqualTo("string:x");
    }

    /// <summary>TIFF XMP and IPTC tags are parsed into <c>/ifd/xmp</c> and <c>/ifd/iptc</c>.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TiffXmpAndIptcBlocks()
    {
        var packet = Xmp(TitleBlock("Tiff title"));
        var ifd = new BitmapMetadataTestIfd().Add($"700 undefined {packet}").Add("33723 undefined placeholder");
        var bytes = Tiff(false, ifd);
        var metadata = FirstFrameMetadata(bytes);
        await Assert.That(Describe(metadata.GetQuery("/ifd/xmp/dc:title/x-default"))).IsEqualTo("string:Tiff title");
        await Assert.That(metadata.Title).IsEqualTo("Tiff title");
        await Assert.That(metadata.ContainsQuery("/ifd/iptc")).IsFalse();
    }

    /// <summary>Builds an XMP title block with a default-language alternative.</summary>
    /// <param name="text">The title.</param>
    /// <returns>The XML.</returns>
    private static string TitleBlock(string text) => $"<dc:title><rdf:Alt><rdf:li xml:lang='x-default'>{text}</rdf:li></rdf:Alt></dc:title>";

    /// <summary>Builds a directory with every field type, an EXIF directory, a GPS directory and interoperability data.</summary>
    /// <returns>The directory.</returns>
    private static BitmapMetadataTestIfd ExifDirectory()
    {
        var interop = new BitmapMetadataTestIfd().Add("1 ascii R98");
        var exif = new BitmapMetadataTestIfd()
            .Add($"36867 ascii {CaptureDate}")
            .Add("36864 undefined 0231")
            .Child("40965", interop);
        var gps = new BitmapMetadataTestIfd()
            .Add("0 byte 2,3,0,0")
            .Add("1 ascii N")
            .Add("2 rational 47/1,30/1,15/1");
        return new BitmapMetadataTestIfd()
            .Add($"271 ascii {MakeValue}")
            .Add("274 short 6")
            .Add("282 rational 72/1")
            .Add("40001 srational -1/3")
            .Add("40002 byte 1")
            .Add("40003 sshort -2")
            .Add("40004 slong -3")
            .Add("40005 sbyte -4")
            .Add("40006 float 1.5")
            .Add("40007 double 2.25")
            .Add("40008 short 100,200,300")
            .Add("40009 long 5,70000")
            .Add("40010 byte 1,2,3,4,5,6")
            .Add("40011 sbyte -1,2")
            .Add("40012 sshort -1,2")
            .Add("40013 float 0.5,-1")
            .Add("40014 srational -1/1,2/2")
            .Child("34665", exif)
            .Child("34853", gps);
    }
}
