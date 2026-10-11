// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using static RPF.Media.Tests.BitmapMetadataInPlaceFixtures;
using static RPF.Media.Tests.BitmapMetadataTestImages;

namespace RPF.Media.Tests;

/// <summary>Checks that in-place metadata writers update the chunks of a PNG file inside the original stream.</summary>
[NotInParallel]
public sealed class BitmapMetadataInPlacePngTests
{
    /// <summary>The query of the title text.</summary>
    private const string TitleQuery = "/tEXt/{str=Title}";

    /// <summary>The query of the author text.</summary>
    private const string AuthorQuery = "/tEXt/{str=Author}";

    /// <summary>The query of the international description.</summary>
    private const string DescriptionQuery = "/iTXt/TextEntry";

    /// <summary>The query of the XMP title.</summary>
    private const string XmpTitleQuery = "/xmp/dc:title/x-default";

    /// <summary>The query of the gamma.</summary>
    private const string GammaQuery = "/gAMA/ImageGamma";

    /// <summary>The query of the background color.</summary>
    private const string BackgroundQuery = "/bKGD/BackgroundColor";

    /// <summary>The number of padding spaces inside the XMP packet of the fixture.</summary>
    private const int XmpPadding = 400;

    /// <summary>The number of frames the host reports.</summary>
    private const int OneFrame = 1;

    /// <summary>The length of an XMP text that cannot fit the fixture.</summary>
    private const int OversizedXmpLength = 1600;

    /// <summary>The gamma written by the tests.</summary>
    private const uint NewGamma = 100_000;

    /// <summary>The background color written by the tests, as it is displayed.</summary>
    private const string NewBackground = "uint16[]:170,187,204";

    /// <summary>The bytes that precede the image in the offset test.</summary>
    private static readonly byte[] Prefix = [0x01, 0x02, 0x03];

    /// <summary>The XMP packet of the fixture.</summary>
    private static readonly string XmpPacket = PaddedXmp(
        "<dc:title><rdf:Alt><rdf:li xml:lang='x-default'>Old XMP title</rdf:li></rdf:Alt></dc:title>",
        XmpPadding);

    /// <summary>A shorter text is saved in the chunk and the freed bytes become a padding chunk, so the file length is unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShorterTextIsSavedAndFileLengthIsUnchanged()
    {
        var stream = CreateStream();
        var length = stream.Length;
        var saved = SaveFrame(stream, OneFrame, 0, static writer => writer.SetQuery(TitleQuery, "Short title"));
        var mismatches = Check(
            Reread(stream, OneFrame, 0),
            $"{TitleQuery} => string:Short title",
            $"{AuthorQuery} => string:Ann",
            $"{DescriptionQuery} => string:Intl text here",
            $"{GammaQuery} => uint32:45455",
            $"{BackgroundQuery} => uint16[]:4096,8192,12288");
        await Assert.That(saved).IsTrue();
        await Assert.That(stream.Length).IsEqualTo(length);
        await Assert.That(mismatches).IsEqualTo(string.Empty);
        await Assert.That(VerifyPng(stream.ToArray())).IsEqualTo(string.Empty);
    }

    /// <summary>A text of the same size is rewritten in its chunk,.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SameSizeTextIsRewritten()
    {
        var stream = CreateStream();
        var saved = SaveFrame(stream, OneFrame, 0, static writer =>
        {
            writer.SetQuery(AuthorQuery, "Bob");
            writer.SetQuery(DescriptionQuery, "INTL TEXT HERE");
        });
        var mismatches = Check(
            Reread(stream, OneFrame, 0),
            $"{AuthorQuery} => string:Bob",
            $"{DescriptionQuery} => string:INTL TEXT HERE",
            $"{TitleQuery} => string:A fairly long original title");
        await Assert.That(saved).IsTrue();
        await Assert.That(mismatches).IsEqualTo(string.Empty);
        await Assert.That(VerifyPng(stream.ToArray())).IsEqualTo(string.Empty);
    }

    /// <summary>A text that does not fit, a new keyword, or a leftover too small for a padding chunk is rejected and leaves the stream untouched.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangesThatDoNotFitAreRejected()
    {
        var stream = CreateStream();
        var before = stream.ToArray();
        var tooLong = SaveFrame(stream, OneFrame, 0, static writer => writer.SetQuery(AuthorQuery, "Annabelle"));
        var newKeyword = SaveFrame(stream, OneFrame, 0, static writer => writer.SetQuery("/tEXt/{str=Comment}", "x"));
        var leftover = SaveFrame(stream, OneFrame, 0, static writer => writer.SetQuery(AuthorQuery, "An"));
        var newBlock = SaveFrame(stream, OneFrame, 0, static writer => writer.SetQuery("/sRGB/RenderingIntent", (byte)0));
        await Assert.That(tooLong).IsFalse();
        await Assert.That(newKeyword).IsFalse();
        await Assert.That(leftover).IsFalse();
        await Assert.That(newBlock).IsFalse();
        await Assert.That(stream.ToArray().AsSpan().SequenceEqual(before)).IsTrue();
    }

    /// <summary>A removed text entry leaves a padding chunk of the same size and a fresh decode no longer sees it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovedTextBecomesPadding()
    {
        var stream = CreateStream();
        var length = stream.Length;
        var saved = SaveFrame(stream, OneFrame, 0, static writer => writer.RemoveQuery(AuthorQuery));
        var mismatches = Check(Reread(stream, OneFrame, 0), $"{AuthorQuery} => null", $"{TitleQuery} => string:A fairly long original title");
        await Assert.That(saved).IsTrue();
        await Assert.That(stream.Length).IsEqualTo(length);
        await Assert.That(mismatches).IsEqualTo(string.Empty);
        await Assert.That(VerifyPng(stream.ToArray())).IsEqualTo(string.Empty);
    }

    /// <summary>Fixed-size chunks are rewritten with their values and their CRCs recomputed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FixedChunksAreRewrittenWithNewCrc()
    {
        var stream = CreateStream();
        var saved = SaveFrame(stream, OneFrame, 0, static writer =>
        {
            writer.SetQuery(GammaQuery, NewGamma);
            BitmapMetadataTestValues.Fill(writer, $"{BackgroundQuery} <= {NewBackground}");
        });
        var mismatches = Check(
            Reread(stream, OneFrame, 0),
            $"{GammaQuery} => uint32:{NewGamma}",
            $"{BackgroundQuery} => {NewBackground}");
        await Assert.That(saved).IsTrue();
        await Assert.That(mismatches).IsEqualTo(string.Empty);
        await Assert.That(VerifyPng(stream.ToArray())).IsEqualTo(string.Empty);
    }

    /// <summary>The XMP packet is rewritten with new padding so that it keeps its size, and the PNG still verifies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task XmpPacketIsRewrittenWithinItsChunk()
    {
        var stream = CreateStream();
        var length = stream.Length;
        var saved = SaveFrame(stream, OneFrame, 0, static writer => writer.SetQuery(XmpTitleQuery, "A new and noticeably longer XMP title"));
        var mismatches = Check(
            Reread(stream, OneFrame, 0),
            $"{XmpTitleQuery} => string:A new and noticeably longer XMP title",
            $"{TitleQuery} => string:A fairly long original title");
        await Assert.That(saved).IsTrue();
        await Assert.That(stream.Length).IsEqualTo(length);
        await Assert.That(mismatches).IsEqualTo(string.Empty);
        await Assert.That(VerifyPng(stream.ToArray())).IsEqualTo(string.Empty);
    }

    /// <summary>An XMP packet that no longer fits its chunk is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OversizedXmpIsRejected()
    {
        var stream = CreateStream();
        var before = stream.ToArray();
        var saved = SaveFrame(stream, OneFrame, 0, static writer => writer.SetQuery(XmpTitleQuery, new string('x', OversizedXmpLength)));
        await Assert.That(saved).IsFalse();
        await Assert.That(stream.ToArray().AsSpan().SequenceEqual(before)).IsTrue();
    }

    /// <summary>The decoder-level writer of a PNG edits the same chunks as the frame writer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecoderLevelWriterEditsTheImage()
    {
        var stream = CreateStream();
        var saved = SaveContainer(stream, static writer => writer.SetQuery(AuthorQuery, "Eve"));
        var mismatches = Check(Reread(stream, OneFrame, 0), $"{AuthorQuery} => string:Eve");
        await Assert.That(saved).IsTrue();
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>A PNG that starts after other data in the stream is updated at its own position.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImageAtStreamOffsetIsUpdated()
    {
        var image = CreateStream().ToArray();
        var stream = new MemoryStream();
        stream.Write(Prefix);
        stream.Write(image);
        var saved = SaveFrame(stream, OneFrame, 0, static writer => writer.SetQuery(AuthorQuery, "Bob"), Prefix.Length);
        var content = stream.ToArray();
        var mismatches = Check(Reread(new(content[Prefix.Length..]), OneFrame, 0), $"{AuthorQuery} => string:Bob");
        await Assert.That(saved).IsTrue();
        await Assert.That(content[..Prefix.Length].AsSpan().SequenceEqual(Prefix)).IsTrue();
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>Creates a writable stream that holds the fixture file.</summary>
    /// <returns>The stream, positioned at the start.</returns>
    private static MemoryStream CreateStream() => new(PngFile(
        ("gAMA", BigEndianLongs("45455")),
        ("bKGD", [0x10, 0x00, 0x20, 0x00, 0x30, 0x00]),
        ("tEXt", TextChunk("Title", "A fairly long original title")),
        ("tEXt", TextChunk("Author", "Ann")),
        ("iTXt", InternationalTextChunk("Description", "Intl text here")),
        ("iTXt", InternationalTextChunk("XML:com.adobe.xmp", XmpPacket))));
}
