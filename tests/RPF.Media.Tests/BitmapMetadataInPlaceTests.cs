// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;
using static RPF.Media.Tests.BitmapMetadataTestImages;
using static RPF.Media.Tests.BitmapMetadataTestValues;

namespace RPF.Media.Tests;

/// <summary>Checks that in-place metadata writers update a JPEG file in its original stream.</summary>
[NotInParallel]
public sealed class BitmapMetadataInPlaceTests
{
    /// <summary>The query of the camera manufacturer.</summary>
    private const string MakeQuery = "/app1/ifd/{ushort=271}";

    /// <summary>The query of the XMP title.</summary>
    private const string TitleQuery = "/xmp/dc:title/x-default";

    /// <summary>The query of the JPEG comment.</summary>
    private const string CommentQuery = "/com/TextEntry";

    /// <summary>A text longer than any segment of the fixture.</summary>
    private const int LongText = 5000;

    /// <summary>The number of junk bytes in front of the image in the offset test.</summary>
    private const int LeadingBytes = 3;

    /// <summary>The number of frames the host reports.</summary>
    private const int OneFrame = 1;

    /// <summary>The metadata of the fixture file.</summary>
    private static readonly string[] FixtureRows =
    [
        "/app1/ifd/{ushort=271} <= string:Contoso",
        "/app1/ifd/{ushort=272} <= string:Model-1",
        "/xmp/dc:title/x-default <= string:Sunset",
        "/xmp/dc:creator/{ulong=0} <= string:Ann",
        "/app13/irb/8bimiptc/iptc/{ushort=5} <= string:Harbour",
        "/com/TextEntry <= string:original comment",
    ];

    /// <summary>Metadata that fits the padding of the XMP packet is saved and a fresh decode sees it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task XmpChangeFitsPaddingAndIsVisibleToFreshDecode()
    {
        var stream = CreateStream();
        var length = stream.Length;
        var saved = false;
        WithHost(OneFrame, () =>
        {
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.Default);
            var writer = decoder.Frames[0].CreateInPlaceBitmapMetadataWriter()!;
            writer.SetQuery(TitleQuery, "A much longer title than before");
            writer.SetQuery("/xmp/dc:creator/{ulong=1}", "Bob");
            saved = writer.TrySave();
        });
        var fresh = FirstFrameMetadata(stream.ToArray());
        await Assert.That(saved).IsTrue();
        await Assert.That(stream.Length).IsEqualTo(length);
        var mismatches = Check(
            fresh,
            "/xmp/dc:title/x-default => string:A much longer title than before",
            "/xmp/dc:creator/{ulong=1} => string:Bob",
            "/app1/ifd/{ushort=271} => string:Contoso",
            "/app13/irb/8bimiptc/iptc/{ushort=5} => string:Harbour",
            "/com/TextEntry => string:original comment");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>EXIF, IPTC and comment changes that fit their segments are saved through the decoder-level writer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShorterExifIptcAndCommentAreSaved()
    {
        var stream = CreateStream();
        var saved = false;
        WithHost(OneFrame, () =>
        {
            var writer = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnDemand).CreateInPlaceBitmapMetadataWriter();
            writer.SetQuery(MakeQuery, "AB");
            writer.RemoveQuery("/app1/ifd/{ushort=272}");
            writer.SetQuery("/app13/irb/8bimiptc/iptc/{ushort=5}", "Dock");
            writer.SetQuery(CommentQuery, "short");
            saved = writer.TrySave();
        });
        var fresh = FirstFrameMetadata(stream.ToArray());
        await Assert.That(saved).IsTrue();
        var mismatches = Check(
            fresh,
            $"{MakeQuery} => string:AB",
            "/app1/ifd/{ushort=272} => null",
            "/app13/irb/8bimiptc/iptc/{ushort=5} => string:Dock",
            $"{CommentQuery} => string:short",
            "/xmp/dc:title/x-default => string:Sunset");
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>Metadata that does not fit the existing space fails to save and leaves the stream untouched.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OversizedChangeIsRejectedAndStreamUnchanged()
    {
        var stream = CreateStream();
        var before = stream.ToArray();
        bool exifSaved = true;
        bool xmpSaved = true;
        bool commentSaved = true;
        bool newBlockSaved = true;
        WithHost(OneFrame, () =>
        {
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.Default);
            var exif = decoder.Frames[0].CreateInPlaceBitmapMetadataWriter()!;
            exif.SetQuery(MakeQuery, new string('x', LongText));
            exifSaved = exif.TrySave();
            var xmp = decoder.Frames[0].CreateInPlaceBitmapMetadataWriter()!;
            xmp.SetQuery(TitleQuery, new string('y', LongText));
            xmpSaved = xmp.TrySave();
            var comment = decoder.Frames[0].CreateInPlaceBitmapMetadataWriter()!;
            comment.SetQuery(CommentQuery, new string('z', LongText));
            commentSaved = comment.TrySave();
            var block = decoder.Frames[0].CreateInPlaceBitmapMetadataWriter()!;
            block.SetQuery("/app1/ifd/gps/{ushort=1}", "N");
            newBlockSaved = block.TrySave();
        });
        await Assert.That(exifSaved).IsFalse();
        await Assert.That(xmpSaved).IsFalse();
        await Assert.That(commentSaved).IsFalse();
        await Assert.That(newBlockSaved).IsFalse();
        await Assert.That(stream.ToArray().AsSpan().SequenceEqual(before)).IsTrue();
    }

    /// <summary>A new block that has no segment to live in cannot be saved.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlockWithoutExistingSegmentIsRejected()
    {
        var metadata = new BitmapMetadata("jpg");
        Fill(metadata, "/app1/ifd/{ushort=271} <= string:Contoso");
        var stream = new MemoryStream(Encode(new JpegBitmapEncoder(), metadata));
        var saved = true;
        WithHost(OneFrame, () =>
        {
            var writer = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.Default).Frames[0].CreateInPlaceBitmapMetadataWriter()!;
            writer.SetQuery(TitleQuery, "x");
            saved = writer.TrySave();
        });
        await Assert.That(saved).IsFalse();
    }

    /// <summary>The writer starts with the frame's metadata, is mutable, and cannot be cloned.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WriterStartsWithFrameMetadata()
    {
        var stream = CreateStream();
        var isReadOnly = true;
        var make = string.Empty;
        var format = string.Empty;
        var cloneThrows = false;
        WithHost(OneFrame, () =>
        {
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.Default);
            var writer = decoder.Frames[0].CreateInPlaceBitmapMetadataWriter()!;
            isReadOnly = writer.IsReadOnly;
            make = Describe(writer.GetQuery(MakeQuery));
            format = writer.Format;
            cloneThrows = Throws<InvalidOperationException>(() => writer.Clone());
        });
        await Assert.That(isReadOnly).IsFalse();
        await Assert.That(make).IsEqualTo("string:Contoso");
        await Assert.That(format).IsEqualTo("jpg");
        await Assert.That(cloneThrows).IsTrue();
    }

    /// <summary>An image that starts after other data in the stream is updated at its own position.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImageAtStreamOffsetIsUpdatedInPlace()
    {
        var image = Encode(new JpegBitmapEncoder(), Filled());
        var stream = new MemoryStream();
        stream.Write(new byte[LeadingBytes]);
        stream.Write(image);
        stream.Position = LeadingBytes;
        var saved = false;
        WithHost(OneFrame, () =>
        {
            var writer = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.Default).Frames[0].CreateInPlaceBitmapMetadataWriter()!;
            writer.SetQuery(TitleQuery, "Moved");
            saved = writer.TrySave();
        });
        var content = stream.ToArray();
        var fresh = FirstFrameMetadata(content[LeadingBytes..]);
        await Assert.That(saved).IsTrue();
        await Assert.That(content.AsSpan(0, LeadingBytes).ContainsAnyExcept((byte)0)).IsFalse();
        await Assert.That(Describe(fresh.GetQuery(TitleQuery))).IsEqualTo("string:Moved");
    }

    /// <summary>Writers need a writable seekable stream and a cache option that keeps it, and only JPEG is supported.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WriterCreationValidatesStreamCacheOptionAndFormat()
    {
        var jpeg = Encode(new JpegBitmapEncoder(), Filled());
        var png = Encode(new PngBitmapEncoder(), new("png"));
        var readOnlyCreation = true;
        var onLoadCreation = true;
        var pngCreation = true;
        var closedFailure = false;
        var sourceFrame = true;
        WithHost(OneFrame, () =>
        {
            var readOnly = BitmapDecoder.Create(new MemoryStream(jpeg, false), BitmapCreateOptions.None, BitmapCacheOption.Default);
            readOnlyCreation = Throws<InvalidOperationException>(() => readOnly.CreateInPlaceBitmapMetadataWriter());
            var onLoad = BitmapDecoder.Create(new MemoryStream(jpeg), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            onLoadCreation = Throws<InvalidOperationException>(() => onLoad.CreateInPlaceBitmapMetadataWriter());
            var pngDecoder = BitmapDecoder.Create(new MemoryStream(png), BitmapCreateOptions.None, BitmapCacheOption.Default);
            pngCreation = Throws<NotSupportedException>(() => pngDecoder.CreateInPlaceBitmapMetadataWriter());
            var closed = new MemoryStream(jpeg);
            var writer = BitmapDecoder.Create(closed, BitmapCreateOptions.None, BitmapCacheOption.Default).CreateInPlaceBitmapMetadataWriter();
            closed.Dispose();
            closedFailure = Throws<ObjectDisposedException>(() => writer.TrySave());
            sourceFrame = BitmapFrame.Create(CreatePixels()).CreateInPlaceBitmapMetadataWriter() is null;
        });
        await Assert.That(readOnlyCreation).IsTrue();
        await Assert.That(onLoadCreation).IsTrue();
        await Assert.That(pngCreation).IsTrue();
        await Assert.That(closedFailure).IsTrue();
        await Assert.That(sourceFrame).IsTrue();
    }

    /// <summary>A decoder opened with OnLoad has read everything, so its frames and metadata remain readable after the stream is closed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnLoadDecoderOutlivesItsStream()
    {
        var stream = CreateStream();
        var title = string.Empty;
        WithHost(OneFrame, () =>
        {
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            stream.Dispose();
            title = ((BitmapMetadata)decoder.Frames[0].Metadata!).Title!;
        });
        await Assert.That(title).IsEqualTo("Sunset");
    }

    /// <summary>Creates the metadata used by the fixture file.</summary>
    /// <returns>The metadata.</returns>
    private static BitmapMetadata Filled()
    {
        var metadata = new BitmapMetadata("jpg");
        Fill(metadata, FixtureRows);
        return metadata;
    }

    /// <summary>Creates a writable stream that holds the fixture file.</summary>
    /// <returns>The stream, positioned at the start.</returns>
    private static MemoryStream CreateStream() => new(Encode(new JpegBitmapEncoder(), Filled()));

    /// <summary>Runs an action and reports whether it throws the given exception type.</summary>
    /// <typeparam name="T">The exception type.</typeparam>
    /// <param name="action">The action.</param>
    /// <returns>Whether the exact exception type was thrown.</returns>
    private static bool Throws<T>(Action action)
        where T : Exception
    {
        try
        {
            action();
        }
        catch (Exception exception) when (exception.GetType() == typeof(T))
        {
            return true;
        }

        return false;
    }
}
