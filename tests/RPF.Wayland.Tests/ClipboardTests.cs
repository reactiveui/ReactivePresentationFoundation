// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland.Tests;

/// <summary>Checks the clipboard packet codec and the format-to-MIME mapping against the host's rules.</summary>
public class ClipboardTests
{
    /// <summary>The host format name of a file list.</summary>
    private const string FileDropName = "FileDrop";

    /// <summary>The MIME type of a URI list.</summary>
    private const string UriListMime = "text/uri-list";

    /// <summary>The MIME type GNOME file managers use for copied files.</summary>
    private const string GnomeFilesMime = "x-special/gnome-copied-files";

    /// <summary>A packet decodes to the records it was encoded from.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task PacketRoundTripsRecords()
    {
        List<(string Name, byte[] Data)> records = [("UnicodeText", "héllo"u8.ToArray()), ("Bitmap", "abc"u8.ToArray()), ("Empty", [])];

        var decoded = ClipboardPacket.Decode(ClipboardPacket.Encode(records));

        await Assert.That(decoded).IsNotNull();
        await Assert.That(decoded!.Count).IsEqualTo(records.Count);
        for (var index = 0; index < records.Count; index++)
        {
            await Assert.That(decoded[index].Name).IsEqualTo(records[index].Name);
            await Assert.That(decoded[index].Data.SequenceEqual(records[index].Data)).IsTrue();
        }
    }

    /// <summary>Every prefix of a valid packet, and any packet with trailing bytes, is rejected.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TruncatedAndTrailingPacketsAreRejected()
    {
        var packet = ClipboardPacket.Encode([("UnicodeText", "abc"u8.ToArray())]);

        for (var length = 0; length < packet.Length; length++)
        {
            await Assert.That(ClipboardPacket.Decode(packet.AsSpan(0, length))).IsNull();
        }

        await Assert.That(ClipboardPacket.Decode([.. packet, 0])).IsNull();
    }

    /// <summary>A packet claiming more formats than the limit is rejected before any record is read.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TooManyFormatsAreRejected()
    {
        byte[] packet = BitConverter.GetBytes((uint)ClipboardPacket.MaximumFormats + 1);

        await Assert.That(ClipboardPacket.Decode(packet)).IsNull();
    }

    /// <summary>Host format names map to the MIME types other applications understand.</summary>
    /// <param name="name">The host format name.</param>
    /// <param name="expected">The first MIME type advertised.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments("UnicodeText", "text/plain;charset=utf-8")]
    [Arguments("Text", "text/plain")]
    [Arguments("Rich Text Format", "text/rtf")]
    [Arguments("HTML Format", "text/html")]
    [Arguments("application/custom", "application/custom")]
    public async Task FormatMapsToMime(string name, string expected)
    {
        var mimes = ClipboardMimeMap.ExternalMimes(name, []);

        await Assert.That(mimes.Count).IsGreaterThan(0);
        await Assert.That(mimes[0]).IsEqualTo(expected);
    }

    /// <summary>Foreign MIME types map back to the host's canonical names.</summary>
    /// <param name="mime">The MIME type.</param>
    /// <param name="expected">The host format name.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments("text/plain;charset=utf-8", "UnicodeText")]
    [Arguments("UTF8_STRING", "UnicodeText")]
    [Arguments("text/html", "HTML Format")]
    [Arguments("image/png", "Bitmap")]
    [Arguments("application/x-something", "application/x-something")]
    public async Task MimeMapsToFormat(string mime, string expected)
    {
        await Assert.That(ClipboardMimeMap.CanonicalName(mime)).IsEqualTo(expected);
    }

    /// <summary>The private packet type has no canonical name, so it is never read as a data format.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task PrivatePacketTypeHasNoCanonicalName()
    {
        await Assert.That(ClipboardMimeMap.CanonicalName(ClipboardMimeMap.PrivatePacketMime)).IsNull();
    }

    /// <summary>Bitmap data advertises the standard type matching its signature.</summary>
    /// <param name="first">The first signature byte.</param>
    /// <param name="second">The second signature byte.</param>
    /// <param name="third">The third signature byte.</param>
    /// <param name="expected">The expected standard MIME type.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments((byte)0x89, (byte)0x50, (byte)0x4E, "image/png")]
    [Arguments((byte)0xFF, (byte)0xD8, (byte)0xFF, "image/jpeg")]
    [Arguments((byte)'B', (byte)'M', (byte)0, "image/bmp")]
    public async Task BitmapAdvertisesItsEncoding(byte first, byte second, byte third, string expected)
    {
        byte[] data = [first, second, third, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        var mimes = ClipboardMimeMap.ExternalMimes("Bitmap", data);

        await Assert.That(mimes.Contains(expected)).IsTrue();
    }

    /// <summary>A file list is offered as a URI list and as the GNOME copied files type, with percent-encoded file URIs.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task FileListIsOfferedAsUriList()
    {
        var record = ClipboardFileList.EncodeRecord(["/tmp/a b.txt", "/tmp/c.txt"]);

        var mimes = ClipboardMimeMap.ExternalMimes(FileDropName, record);

        await Assert.That(mimes[0]).IsEqualTo(UriListMime);
        await Assert.That(mimes.Contains(GnomeFilesMime)).IsTrue();
        await Assert.That(Encoding.UTF8.GetString(ClipboardMimeMap.ExternalPayload(FileDropName, UriListMime, record)))
            .IsEqualTo("file:///tmp/a%20b.txt\r\nfile:///tmp/c.txt\r\n");
        await Assert.That(Encoding.UTF8.GetString(ClipboardMimeMap.ExternalPayload(FileDropName, GnomeFilesMime, record)))
            .IsEqualTo("copy\nfile:///tmp/a%20b.txt\nfile:///tmp/c.txt");
        await Assert.That(ClipboardMimeMap.ExternalPayload("Csv", "text/csv", "ab"u8.ToArray())).IsEquivalentTo("ab"u8.ToArray());
    }

    /// <summary>URI lists received from other clients become file list records, and other types are kept as they are.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ReceivedUriListsBecomeFileLists()
    {
        await Assert.That(ClipboardMimeMap.CanonicalName(UriListMime)).IsEqualTo(FileDropName);
        await Assert.That(ClipboardMimeMap.CanonicalName(GnomeFilesMime)).IsEqualTo(FileDropName);
        var uris = "# files\r\nfile:///tmp/a%20b.txt\r\nhttps://example.org/\r\n"u8.ToArray();
        var paths = ClipboardFileList.DecodeRecord(ClipboardMimeMap.InternalPayload(UriListMime, uris));
        await Assert.That(paths.Count).IsEqualTo(1);
        await Assert.That(paths[0]).IsEqualTo("/tmp/a b.txt");
        var gnome = "cut\nfile:///tmp/x"u8.ToArray();
        await Assert.That(ClipboardFileList.DecodeRecord(ClipboardMimeMap.InternalPayload(GnomeFilesMime, gnome))[0]).IsEqualTo("/tmp/x");
        await Assert.That(ClipboardMimeMap.InternalPayload("text/css", "x"u8.ToArray())).IsEquivalentTo("x"u8.ToArray());
        var ordered = ClipboardMimeMap.Ordered(["application/x-other", UriListMime, "image/png"]);
        await Assert.That(ordered[0]).IsEqualTo(UriListMime);
    }

    /// <summary>Richer representations are read first and equal ranks keep their original order.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task OrderingPrefersRichFormatsAndIsStable()
    {
        var ordered = ClipboardMimeMap.Ordered(["text/plain", "application/b", "text/html", "application/a", "text/plain;charset=utf-8"]);

        await Assert.That(ordered[0]).IsEqualTo("text/plain;charset=utf-8");
        await Assert.That(ordered[1]).IsEqualTo("text/html");
        await Assert.That(ordered[2]).IsEqualTo("text/plain");
        await Assert.That(ordered[3]).IsEqualTo("application/b");
        await Assert.That(ordered[4]).IsEqualTo("application/a");
    }
}
