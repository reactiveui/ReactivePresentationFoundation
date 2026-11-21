// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices.ComTypes;
using System.Windows.Media.Imaging;
using static RPF.Media.Tests.BitmapMetadataTestImages;
using static RPF.Media.Tests.BitmapMetadataTestValues;

namespace RPF.Media.Tests;

/// <summary>Checks that encoders write the metadata of their frames and that mutable metadata accepts queries and policies.</summary>
[NotInParallel]
public sealed class BitmapMetadataWriteTests
{
    /// <summary>The query of the camera manufacturer in a JPEG file.</summary>
    private const string MakeQuery = "/app1/ifd/{ushort=271}";

    /// <summary>The query of the camera model in a JPEG file.</summary>
    private const string ModelQuery = "/app1/ifd/{ushort=272}";

    /// <summary>The application name assigned by the policy tests.</summary>
    private const string EditorName = "Editor";

    /// <summary>The camera manufacturer assigned by the policy tests.</summary>
    private const string CompanyName = "Contoso";

    /// <summary>The query of the delay of a graphics-control extension.</summary>
    private const string DelayQuery = "/grctlext/Delay";

    /// <summary>The rating assigned by the policy tests.</summary>
    private const int FourStars = 4;

    /// <summary>The number of frames in the multi-frame TIFF test.</summary>
    private const int TwoFrames = 2;

    /// <summary>The size of a metadata value that cannot fit a JPEG segment.</summary>
    private const int OversizedValue = 70_000;

    /// <summary>The blocks of a JPEG file that carries no frame metadata: only the JFIF header the encoder writes.</summary>
    private const string JfifOnly = "/app0";

    /// <summary>The local date and time assigned by the policy tests.</summary>
    private const string CaptureDate = "2021-05-06T07:08:09";

    /// <summary>The metadata assignments of a JPEG round trip.</summary>
    private static readonly string[] JpegRows =
    [
        "/app1/ifd/{ushort=271} <= string:Contoso",
        "/app1/ifd/{ushort=274} <= uint16:6",
        "/app1/ifd/{ushort=282} <= uint64:4294967368",
        "/app1/ifd/{ushort=40001} <= int64:17179869183",
        "/app1/ifd/{ushort=40002} <= byte:1",
        "/app1/ifd/{ushort=40003} <= int16:-2",
        "/app1/ifd/{ushort=40004} <= int32:-3",
        "/app1/ifd/{ushort=40005} <= sbyte:-4",
        "/app1/ifd/{ushort=40006} <= single:1.5",
        "/app1/ifd/{ushort=40007} <= double:2.25",
        "/app1/ifd/{ushort=40008} <= uint16[]:100,200,300",
        "/app1/ifd/{ushort=40009} <= uint32[]:5,70000",
        "/app1/ifd/{ushort=40010} <= byte[]:1,2,3,4,5,6",
        "/app1/ifd/exif/{ushort=36864} <= blob:30323331",
        "/app1/ifd/exif/{ushort=36867} <= string:2021:05:06 07:08:09",
        "/app1/ifd/gps/{ushort=1} <= string:N",
        "/app1/ifd/gps/{ushort=2} <= uint64[]:4294967343,4294967326",
        "/app1/ifd/exif/interop/{ushort=1} <= string:R98",
        "/app1/thumb/{ushort=259} <= uint16:6",
        "/xmp/dc:title/x-default <= string:Sunset",
        "/xmp/dc:creator/{ulong=0} <= string:Ann",
        "/xmp/dc:creator/{ulong=1} <= string:Bob",
        "/xmp/dc:subject/{ulong=0} <= string:sea",
        "/xmp/xmp:CreatorTool <= string:Painter",
        "/app13/irb/8bimiptc/iptc/{ushort=5} <= string:Harbour",
        "/app13/irb/8bimiptc/iptc/{ushort=25} <= string[]:boat,water",
        "/com/TextEntry <= string:hello",
    ];

    /// <summary>JPEG frame metadata with every supported block survives saving and decoding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegFrameMetadataRoundTrips()
    {
        var metadata = new BitmapMetadata("jpg");
        Fill(metadata, JpegRows);
        var decoded = FirstFrameMetadata(Encode(new JpegBitmapEncoder(), metadata));
        await Assert.That(Check(decoded, Expect(JpegRows))).IsEqualTo(string.Empty);
        await Assert.That(((BitmapMetadata)decoded.GetQuery("/xmp/dc:title")).Format).IsEqualTo("xmpalt");
        await Assert.That(((BitmapMetadata)decoded.GetQuery("/xmp/dc:creator")).Format).IsEqualTo("xmpseq");
        await Assert.That(((BitmapMetadata)decoded.GetQuery("/xmp/dc:subject")).Format).IsEqualTo("xmpbag");
    }

    /// <summary>A JPEG file without frame metadata stays free of metadata segments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegWithoutMetadataHasNoSegments()
    {
        var decoded = FirstFrameMetadata(Encode(new JpegBitmapEncoder(), null));
        string[] names = [.. (IEnumerable<string>)decoded];
        await Assert.That(string.Join(",", names)).IsEqualTo(JfifOnly);
    }

    /// <summary>A value that does not fit a segment is dropped without failing the save.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OversizedJpegSegmentIsDropped()
    {
        var metadata = new BitmapMetadata("jpg");
        metadata.SetQuery("/app1/ifd/{ushort=40000}", new BitmapMetadataBlob(new byte[OversizedValue]));
        metadata.SetQuery("/com/TextEntry", "kept");
        var decoded = FirstFrameMetadata(Encode(new JpegBitmapEncoder(), metadata));
        await Assert.That(decoded.ContainsQuery("/app1")).IsFalse();
        await Assert.That(Describe(decoded.GetQuery("/com/TextEntry"))).IsEqualTo("string:kept");
    }

    /// <summary>TIFF frame metadata, including the XMP and IPTC packets, survives saving and decoding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TiffFrameMetadataRoundTrips()
    {
        string[] rows =
        [
            "/ifd/{ushort=271} <= string:Contoso",
            "/ifd/{ushort=274} <= uint16:6",
            "/ifd/{ushort=33434} <= uint64:4294967368",
            "/ifd/exif/{ushort=36867} <= string:2021:05:06 07:08:09",
            "/ifd/exif/interop/{ushort=1} <= string:R98",
            "/ifd/gps/{ushort=1} <= string:N",
            "/ifd/xmp/dc:title/x-default <= string:Tiff title",
            "/ifd/iptc/{ushort=5} <= string:Name",
        ];
        var metadata = new BitmapMetadata("tiff");
        Fill(metadata, rows);
        var decoded = FirstFrameMetadata(Encode(new TiffBitmapEncoder(), metadata));
        await Assert.That(Check(decoded, Expect(rows))).IsEqualTo(string.Empty);
    }

    /// <summary>Every frame of a multi-frame TIFF file keeps its own metadata and the directory chain stays valid.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MultiFrameTiffKeepsMetadataPerFrame()
    {
        var first = new BitmapMetadata("tiff");
        var second = new BitmapMetadata("tiff");
        Fill(first, "/ifd/{ushort=271} <= string:First", "/ifd/exif/{ushort=36867} <= string:2021:05:06 07:08:09");
        Fill(second, "/ifd/{ushort=271} <= string:Second", "/ifd/xmp/dc:title/x-default <= string:Two");
        var encoder = new TiffBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(CreatePixels(), null, first, null));
        encoder.Frames.Add(BitmapFrame.Create(CreatePixels(), null, null, null));
        encoder.Frames.Add(BitmapFrame.Create(CreatePixels(), null, second, null));
        await using var stream = new MemoryStream();
        encoder.Save(stream);
        var results = new List<string>();
        WithDecoder(stream.ToArray(), TwoFrames + 1, decoder =>
        {
            foreach (var frame in decoder.Frames)
            {
                results.Add(Describe((frame.Metadata as BitmapMetadata)?.GetQuery("/ifd/{ushort=271}")));
            }
        });
        await Assert.That(string.Join("|", results)).IsEqualTo("string:First|null|string:Second");
    }

    /// <summary>PNG text, numeric chunks and XMP survive saving and decoding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngFrameMetadataRoundTrips()
    {
        string[] rows =
        [
            "/tEXt/{str=Title} <= string:Northern lights",
            "/iTXt/{str=Description} <= string:Ünïcode ✓",
            "/gAMA/ImageGamma <= uint32:45455",
            "/sRGB/RenderingIntent <= byte:1",
            "/cHRM/WhitePointX <= uint32:31270",
            "/cHRM/WhitePointY <= uint32:32900",
            "/cHRM/RedX <= uint32:64000",
            "/cHRM/RedY <= uint32:33000",
            "/cHRM/GreenX <= uint32:30000",
            "/cHRM/GreenY <= uint32:60000",
            "/cHRM/BlueX <= uint32:15000",
            "/cHRM/BlueY <= uint32:6000",
            "/tIME/Year <= uint16:2021",
            "/tIME/Month <= byte:5",
            "/tIME/Day <= byte:6",
            "/tIME/Hour <= byte:7",
            "/tIME/Minute <= byte:8",
            "/tIME/Second <= byte:9",
            "/xmp/dc:title/x-default <= string:Aurora",
        ];
        var metadata = new BitmapMetadata("png");
        Fill(metadata, rows);
        var decoded = FirstFrameMetadata(Encode(new PngBitmapEncoder(), metadata));
        await Assert.That(Check(decoded, Expect(rows))).IsEqualTo(string.Empty);
    }

    /// <summary>GIF frame and container metadata survives saving and decoding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GifMetadataRoundTrips()
    {
        var frameMetadata = new BitmapMetadata("gif");
        Fill(frameMetadata, $"{DelayQuery} <= uint16:25", "/grctlext/Disposal <= byte:2", "/grctlext/UserInputFlag <= boolean:True");
        var encoder = new GifBitmapEncoder();
        Fill(encoder.Metadata, "/commentext/TextEntry <= string:made here", "/appext/Application <= byte[]:65,66,67,68,69,70,71,72,49,46,48", "/appext/Data <= byte[]:1,2,3");
        BitmapMetadata? container = null;
        BitmapMetadata? frame = null;
        WithDecoder(Encode(encoder, frameMetadata), 1, decoder =>
        {
            container = decoder.Metadata;
            frame = decoder.Frames[0].Metadata as BitmapMetadata;
        });
        var containerMismatch = Check(container!, "/commentext/TextEntry => string:made here", "/appext/Application => byte[]:65,66,67,68,69,70,71,72,49,46,48", "/appext/Data => byte[]:1,2,3");
        var frameMismatch = Check(frame!, $"{DelayQuery} => uint16:25", "/grctlext/Disposal => byte:2", "/grctlext/UserInputFlag => boolean:True");
        await Assert.That(containerMismatch).IsEqualTo(string.Empty);
        await Assert.That(frameMismatch).IsEqualTo(string.Empty);
    }

    /// <summary>The JPEG policy setters write through the EXIF paths and read back through the getters.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegPolicySettersRoundTrip()
    {
        var decoded = FirstFrameMetadata(Encode(new JpegBitmapEncoder(), FillPolicies(new("jpg"))));
        await AssertPolicies(decoded);
        await Assert.That(Check(decoded, "/app1/ifd/{ushort=18249} => uint16:75", "/app1/ifd/{ushort=271} => string:Contoso")).IsEqualTo(string.Empty);
    }

    /// <summary>The TIFF policy setters write through the primary directory.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TiffPolicySettersRoundTrip()
    {
        var decoded = FirstFrameMetadata(Encode(new TiffBitmapEncoder(), FillPolicies(new("tiff"))));
        await AssertPolicies(decoded);
        await Assert.That(Check(decoded, "/ifd/{ushort=271} => string:Contoso")).IsEqualTo(string.Empty);
    }

    /// <summary>The PNG policy setters write text chunks, or XMP for lists, camera data, dates and non-Latin-1 text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngPolicySettersRoundTrip()
    {
        var metadata = new BitmapMetadata("png") { Title = "Dune", Author = new(["Ann", "Bob"]), Copyright = "Здравствуйте" };
        metadata.ApplicationName = EditorName;
        metadata.Comment = "note";
        metadata.Keywords = new(["sand", "worm"]);
        metadata.CameraManufacturer = CompanyName;
        metadata.CameraModel = "C-1";
        metadata.DateTaken = CaptureDate;
        metadata.Rating = FourStars;
        var decoded = FirstFrameMetadata(Encode(new PngBitmapEncoder(), metadata));
        await Assert.That(decoded.Title).IsEqualTo("Dune");
        await Assert.That(string.Join("|", decoded.Author!)).IsEqualTo("Ann|Bob");
        await Assert.That(decoded.Copyright).IsEqualTo("Здравствуйте");
        await Assert.That(decoded.ApplicationName).IsEqualTo(EditorName);
        await Assert.That(decoded.Comment).IsEqualTo("note");
        await Assert.That(string.Join("|", decoded.Keywords!)).IsEqualTo("sand|worm");
        await Assert.That(decoded.CameraManufacturer).IsEqualTo(CompanyName);
        await Assert.That(decoded.CameraModel).IsEqualTo("C-1");
        await Assert.That(decoded.Rating).IsEqualTo(FourStars);
        await Assert.That(decoded.DateTaken).IsEqualTo(DateTime.Parse(CaptureDate, CultureInfo.InvariantCulture).ToString(CultureInfo.CurrentCulture));
        await Assert.That(Check(decoded, "/tEXt/{str=Title} => string:Dune", "/tEXt/{str=Software} => string:Editor", "/xmp/dc:rights/x-default => string:Здравствуйте")).IsEqualTo(string.Empty);
        await Assert.That(() => metadata.Subject = "x").ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Decoded metadata cloned into another frame (the WPF transcoding pattern) is accepted by every encoder.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClonedDecodedMetadataTranscodes()
    {
        var ifd = new BitmapMetadataTestIfd().Add("271 ascii Contoso").Add("40091 utf16 Dune");
        var xmp = Xmp("<dc:title><rdf:Alt><rdf:li xml:lang='x-default'>Sunset</rdf:li></rdf:Alt></dc:title>");
        var source = Jpeg(ExifSegment(Tiff(false, ifd)), XmpSegment(xmp), PhotoshopSegment(Iptc("5=Harbour")), CommentSegment("hello"));
        BitmapFrame? frame = null;
        WithDecoder(source, 1, decoder => frame = decoder.Frames[0]);
        var clone = ((BitmapMetadata)frame!.Metadata!).Clone();
        BitmapFrame Rebuild() => BitmapFrame.Create(frame, frame.Thumbnail, clone, frame.ColorContexts);
        var jpeg = new JpegBitmapEncoder();
        jpeg.Frames.Add(Rebuild());
        var tiff = new TiffBitmapEncoder();
        tiff.Frames.Add(Rebuild());
        var png = new PngBitmapEncoder();
        png.Frames.Add(Rebuild());
        var toJpeg = FirstFrameMetadata(Save(jpeg));
        var toTiff = FirstFrameMetadata(Save(tiff));
        var toPng = FirstFrameMetadata(Save(png));
        var jpegMismatches = Check(
            toJpeg,
            $"{MakeQuery} => string:Contoso",
            "/xmp/dc:title/x-default => string:Sunset",
            "/app13/irb/8bimiptc/iptc/{ushort=5} => string:Harbour",
            "/com/TextEntry => string:hello");
        await Assert.That(jpegMismatches).IsEqualTo(string.Empty);
        await Assert.That(Check(toTiff, "/ifd/{ushort=271} => string:Contoso", "/ifd/xmp/dc:title/x-default => string:Sunset", "/ifd/iptc/{ushort=5} => string:Harbour")).IsEqualTo(string.Empty);
        await Assert.That(Check(toPng, "/xmp/dc:title/x-default => string:Sunset")).IsEqualTo(string.Empty);
        await Assert.That(toJpeg.Title).IsEqualTo("Sunset");
        await Assert.That(toTiff.Title).IsEqualTo("Sunset");
    }

    /// <summary>Query writes validate the path and the value type, and nested views write through to the parent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QueryWritesAreValidated()
    {
        var metadata = new BitmapMetadata("jpg");
        await Assert.That(() => metadata.SetQuery(MakeQuery, new())).ThrowsExactly<ArgumentException>();
        await Assert.That(() => metadata.SetQuery("/foo/{ushort=1}", "x")).ThrowsExactly<IOException>();
        await Assert.That(() => metadata.SetQuery("bad", "x")).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => metadata.SetQuery("/xmp/dc:title/x-default", new byte[1])).ThrowsExactly<ArgumentException>();
        await Assert.That(() => metadata.SetQuery(null!, "x")).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => metadata.SetQuery(MakeQuery, null!)).ThrowsExactly<ArgumentNullException>();
        metadata.SetQuery(MakeQuery, CompanyName);
        var ifd = (BitmapMetadata)metadata.GetQuery("/app1/ifd");
        ifd.SetQuery("/{ushort=272}", "C-1");
        await Assert.That(Describe(metadata.GetQuery(ModelQuery))).IsEqualTo("string:C-1");
        metadata.RemoveQuery(ModelQuery);
        metadata.RemoveQuery("/app1/ifd/{ushort=1}");
        metadata.RemoveQuery("/nothing/{ushort=1}");
        await Assert.That(metadata.ContainsQuery(ModelQuery)).IsFalse();
        await Assert.That(metadata.ContainsQuery(MakeQuery)).IsTrue();
        await Assert.That(() => metadata.SetQuery("System.SimpleRating", FourStars)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => metadata.SetQuery("System.Nothing", "x")).ThrowsExactly<NotSupportedException>();
        await Assert.That(static () => new BitmapMetadata("gif").SetQuery("System.Title", "x")).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>A clone is independent, whole-metadata assignment copies content, and a frozen object rejects writes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloneAndRootAssignmentCopyContent()
    {
        var metadata = new BitmapMetadata("jpg");
        Fill(metadata, JpegRows);
        var clone = metadata.Clone();
        clone.SetQuery(MakeQuery, "Other");
        var copy = new BitmapMetadata("jpg");
        copy.SetQuery("/", metadata);
        metadata.Freeze();
        await Assert.That(Describe(metadata.GetQuery(MakeQuery))).IsEqualTo("string:Contoso");
        await Assert.That(Describe(clone.GetQuery(MakeQuery))).IsEqualTo("string:Other");
        await Assert.That(Check(copy, Expect(JpegRows))).IsEqualTo(string.Empty);
        await Assert.That(() => metadata.SetQuery(MakeQuery, "x")).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Metadata of another container format is ignored by an encoder that cannot embed it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IncompatibleMetadataIsIgnored()
    {
        var other = new BitmapMetadata("bmp");
        var decoded = FirstFrameMetadata(Encode(new JpegBitmapEncoder(), other));
        string[] names = [.. (IEnumerable<string>)decoded];
        await Assert.That(string.Join(",", names)).IsEqualTo(JfifOnly);
    }

    /// <summary>Turns the assignment rows into the expectation rows a decoded file must satisfy.</summary>
    /// <param name="rows">The assignment rows.</param>
    /// <returns>The check rows.</returns>
    private static string[] Expect(string[] rows) => Array.ConvertAll(rows, static row => row.Replace(" <= ", " => ", StringComparison.Ordinal));

    /// <summary>Encodes a configured encoder.</summary>
    /// <param name="encoder">The encoder with its frames.</param>
    /// <returns>The encoded file.</returns>
    private static byte[] Save(BitmapEncoder encoder)
    {
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    /// <summary>Assigns every policy property.</summary>
    /// <param name="metadata">The metadata.</param>
    /// <returns>The same metadata.</returns>
    private static BitmapMetadata FillPolicies(BitmapMetadata metadata)
    {
        metadata.Title = "Dune";
        metadata.Subject = "Sub";
        metadata.Comment = "note";
        metadata.Author = new(["Ann", "Bob"]);
        metadata.Keywords = new(["sand", "worm"]);
        metadata.Copyright = "(c) Contoso";
        metadata.ApplicationName = EditorName;
        metadata.CameraManufacturer = CompanyName;
        metadata.CameraModel = "C-1";
        metadata.DateTaken = CaptureDate;
        metadata.Rating = FourStars;
        return metadata;
    }

    /// <summary>Checks every policy property of decoded metadata.</summary>
    /// <param name="decoded">The decoded metadata.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertPolicies(BitmapMetadata decoded)
    {
        await Assert.That(decoded.Title).IsEqualTo("Dune");
        await Assert.That(decoded.Subject).IsEqualTo("Sub");
        await Assert.That(decoded.Comment).IsEqualTo("note");
        await Assert.That(string.Join("|", decoded.Author!)).IsEqualTo("Ann|Bob");
        await Assert.That(string.Join("|", decoded.Keywords!)).IsEqualTo("sand|worm");
        await Assert.That(decoded.Copyright).IsEqualTo("(c) Contoso");
        await Assert.That(decoded.ApplicationName).IsEqualTo(EditorName);
        await Assert.That(decoded.CameraManufacturer).IsEqualTo(CompanyName);
        await Assert.That(decoded.CameraModel).IsEqualTo("C-1");
        await Assert.That(decoded.Rating).IsEqualTo(FourStars);
        await Assert.That(decoded.GetQuery("System.Photo.DateTaken")).IsTypeOf<FILETIME>();
        await Assert.That(decoded.DateTaken).IsEqualTo(DateTime.Parse(CaptureDate, CultureInfo.InvariantCulture).ToString(CultureInfo.CurrentCulture));
    }
}
