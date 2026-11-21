// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using static RPF.Media.Tests.BitmapMetadataInPlaceFixtures;
using static RPF.Media.Tests.BitmapMetadataTestImages;

namespace RPF.Media.Tests;

/// <summary>Checks that in-place metadata writers update the directory entries of a TIFF file inside the original stream.</summary>
[NotInParallel]
public sealed class BitmapMetadataInPlaceTiffTests
{
    /// <summary>The query of the camera manufacturer.</summary>
    private const string MakeQuery = "/ifd/{ushort=271}";

    /// <summary>The query of the camera model.</summary>
    private const string ModelQuery = "/ifd/{ushort=272}";

    /// <summary>The query of the orientation.</summary>
    private const string OrientationQuery = "/ifd/{ushort=274}";

    /// <summary>The query of the horizontal resolution.</summary>
    private const string ResolutionQuery = "/ifd/{ushort=282}";

    /// <summary>The query of the original date.</summary>
    private const string DateQuery = "/ifd/exif/{ushort=36867}";

    /// <summary>The query of the XMP title.</summary>
    private const string XmpTitleQuery = "/ifd/xmp/dc:title/x-default";

    /// <summary>The number of frames of the fixture.</summary>
    private const int TwoFrames = 2;

    /// <summary>The number of padding spaces in the XMP packet of the fixture.</summary>
    private const int XmpPadding = 300;

    /// <summary>The orientation written by the tests.</summary>
    private const ushort NewOrientation = 6;

    /// <summary>The shift of the denominator in a packed rational.</summary>
    private const int DenominatorShift = 32;

    /// <summary>The resolution of the fixture, as a packed rational of 72 over 1.</summary>
    private const ulong OldResolution = 72UL | (1UL << DenominatorShift);

    /// <summary>The resolution written by the tests, as a packed rational of 300 over 1.</summary>
    private const ulong NewResolution = 300UL | (1UL << DenominatorShift);

    /// <summary>The XMP packet of the fixture.</summary>
    private static readonly string XmpPacket = PaddedXmp(
        "<dc:title><rdf:Alt><rdf:li xml:lang='x-default'>Old XMP title</rdf:li></rdf:Alt></dc:title>",
        XmpPadding);

    /// <summary>Shorter text is saved in the existing value space and the file keeps its length, for either byte order.</summary>
    /// <param name="bigEndian">Whether the file is big-endian.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ShorterTextIsSavedInPlace(bool bigEndian)
    {
        var stream = CreateStream(bigEndian);
        var length = stream.Length;
        var saved = SaveFrame(stream, TwoFrames, 0, static writer =>
        {
            writer.SetQuery(MakeQuery, "Acme");
            writer.SetQuery(ModelQuery, "M");
        });
        var mismatches = Check(
            Reread(stream, TwoFrames, 0),
            $"{MakeQuery} => string:Acme",
            $"{ModelQuery} => string:M",
            $"{OrientationQuery} => uint16:1",
            $"{DateQuery} => string:2020:01:02 03:04:05",
            $"{ResolutionQuery} => uint64:{OldResolution}");
        var second = Check(Reread(stream, TwoFrames, 1), $"{MakeQuery} => string:Second");
        await Assert.That(saved).IsTrue();
        await Assert.That(stream.Length).IsEqualTo(length);
        await Assert.That(mismatches).IsEqualTo(string.Empty);
        await Assert.That(second).IsEqualTo(string.Empty);
    }

    /// <summary>A value of another type that fits the entry is stored with the new type; numeric values are rewritten.</summary>
    /// <param name="bigEndian">Whether the file is big-endian.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ValuesOfOtherTypesAndNumbersAreRewritten(bool bigEndian)
    {
        var stream = CreateStream(bigEndian);
        var saved = SaveFrame(stream, TwoFrames, 0, static writer =>
        {
            writer.SetQuery(ModelQuery, NewOrientation);
            writer.SetQuery(OrientationQuery, NewOrientation);
            writer.SetQuery(ResolutionQuery, NewResolution);
        });
        var mismatches = Check(
            Reread(stream, TwoFrames, 0),
            $"{ModelQuery} => uint16:{NewOrientation}",
            $"{OrientationQuery} => uint16:{NewOrientation}",
            $"{ResolutionQuery} => uint64:{NewResolution}",
            $"{MakeQuery} => string:Contoso Ltd");
        await Assert.That(saved).IsTrue();
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>A sub-directory value is rewritten in place.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExifValueIsSavedInPlace()
    {
        var stream = CreateStream(false);
        var saved = SaveFrame(stream, TwoFrames, 0, static writer => writer.SetQuery(DateQuery, "2021:12:31 23:59:59"));
        var mismatches = Check(Reread(stream, TwoFrames, 0), $"{DateQuery} => string:2021:12:31 23:59:59");
        await Assert.That(saved).IsTrue();
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>A value larger than the space of the entry, and an entry that does not exist, are rejected and leave the stream untouched.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangesThatDoNotFitAreRejected()
    {
        var stream = CreateStream(false);
        var before = stream.ToArray();
        var longer = SaveFrame(stream, TwoFrames, 0, static writer => writer.SetQuery(MakeQuery, "A much longer manufacturer name"));
        var inlineOverflow = SaveFrame(stream, TwoFrames, 0, static writer => writer.SetQuery(ModelQuery, "Model"));
        var newTag = SaveFrame(stream, TwoFrames, 0, static writer => writer.SetQuery("/ifd/{ushort=315}", "A"));
        var newBlock = SaveFrame(stream, TwoFrames, 0, static writer => writer.SetQuery("/ifd/gps/{ushort=1}", "N"));
        await Assert.That(longer).IsFalse();
        await Assert.That(inlineOverflow).IsFalse();
        await Assert.That(newTag).IsFalse();
        await Assert.That(newBlock).IsFalse();
        await Assert.That(stream.ToArray().AsSpan().SequenceEqual(before)).IsTrue();
    }

    /// <summary>A removed entry disappears from the directory, the other entries and the directory chain stay valid.</summary>
    /// <param name="bigEndian">Whether the file is big-endian.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RemovedEntryShrinksTheDirectory(bool bigEndian)
    {
        var stream = CreateStream(bigEndian);
        var length = stream.Length;
        var saved = SaveFrame(stream, TwoFrames, 0, static writer => writer.RemoveQuery(ModelQuery));
        var mismatches = Check(
            Reread(stream, TwoFrames, 0),
            $"{ModelQuery} => null",
            $"{MakeQuery} => string:Contoso Ltd",
            $"{OrientationQuery} => uint16:1",
            $"{DateQuery} => string:2020:01:02 03:04:05");
        var second = Check(Reread(stream, TwoFrames, 1), $"{MakeQuery} => string:Second");
        await Assert.That(saved).IsTrue();
        await Assert.That(stream.Length).IsEqualTo(length);
        await Assert.That(mismatches).IsEqualTo(string.Empty);
        await Assert.That(second).IsEqualTo(string.Empty);
    }

    /// <summary>The XMP packet of tag 700 is rewritten with new padding so that it keeps its size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task XmpPacketIsRewrittenWithinItsTag()
    {
        var stream = CreateStream(false);
        var length = stream.Length;
        var saved = SaveFrame(stream, TwoFrames, 0, static writer => writer.SetQuery(XmpTitleQuery, "A newer and longer XMP title"));
        var mismatches = Check(
            Reread(stream, TwoFrames, 0),
            $"{XmpTitleQuery} => string:A newer and longer XMP title",
            $"{MakeQuery} => string:Contoso Ltd");
        await Assert.That(saved).IsTrue();
        await Assert.That(stream.Length).IsEqualTo(length);
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>The writer of the second frame edits the second directory only.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SecondFrameWriterEditsTheSecondDirectory()
    {
        var stream = CreateStream(true);
        var saved = SaveFrame(stream, TwoFrames, 1, static writer => writer.SetQuery(MakeQuery, "Sec"));
        var first = Check(Reread(stream, TwoFrames, 0), $"{MakeQuery} => string:Contoso Ltd");
        var second = Check(Reread(stream, TwoFrames, 1), $"{MakeQuery} => string:Sec");
        await Assert.That(saved).IsTrue();
        await Assert.That(first).IsEqualTo(string.Empty);
        await Assert.That(second).IsEqualTo(string.Empty);
    }

    /// <summary>The decoder-level writer of a TIFF edits the first directory.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecoderLevelWriterEditsTheFirstDirectory()
    {
        var stream = CreateStream(false);
        var saved = SaveContainer(stream, static writer => writer.SetQuery(MakeQuery, "Acme"));
        var mismatches = Check(Reread(stream, TwoFrames, 0), $"{MakeQuery} => string:Acme");
        await Assert.That(saved).IsTrue();
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>Creates a writable stream that holds a two-directory TIFF file.</summary>
    /// <param name="bigEndian">Whether the file is big-endian.</param>
    /// <returns>The stream, positioned at the start.</returns>
    private static MemoryStream CreateStream(bool bigEndian)
    {
        var exif = new BitmapMetadataTestIfd().Add("36867 ascii 2020:01:02 03:04:05");
        var first = new BitmapMetadataTestIfd()
            .Add("271 ascii Contoso Ltd")
            .Add("272 ascii Mod")
            .Add("274 short 1")
            .Add("282 rational 72/1")
            .Add($"700 undefined {XmpPacket}")
            .Child("34665", exif);
        var second = new BitmapMetadataTestIfd().Add("271 ascii Second");
        return new(Tiff(bigEndian, first, second));
    }
}
