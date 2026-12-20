// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Collections.Specialized;
using System.Text;
using System.Windows.Media.Imaging;
using RPF.Platform.Input;

namespace RPF.Platform.Tests;

/// <summary>Checks the clipboard payload encoders and decoders and the managed clipboard backend over a recording native backend.</summary>
[NotInParallel]
public sealed class ClipboardFormatsTests
{
    /// <summary>A PNG of one pixel.</summary>
    private const string PngBase64 = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVQIHWP4z8DwHwAFgAI/ScLbtAAAAABJRU5ErkJggg==";

    /// <summary>The first test path.</summary>
    private const string FirstPath = "/tmp/a";

    /// <summary>The second test path.</summary>
    private const string SecondPath = "/tmp/b";

    /// <summary>The name of a custom format that holds text.</summary>
    private const string CustomText = "My.Text";

    /// <summary>The name of a custom format that holds a stream.</summary>
    private const string CustomStream = "My.Stream";

    /// <summary>The name of a custom format that holds an object.</summary>
    private const string CustomObject = "My.Object";

    /// <summary>The size of the header of a DROPFILES structure.</summary>
    private const int DropFilesHeader = 20;

    /// <summary>The size of a BITMAPINFOHEADER.</summary>
    private const int InfoHeader = 40;

    /// <summary>The offset of the pixel offset in a bitmap file header.</summary>
    private const int PixelOffsetField = 10;

    /// <summary>The offset of the bit count in a bitmap info header.</summary>
    private const int BitCountField = 14;

    /// <summary>The offset of the compression in a bitmap info header.</summary>
    private const int CompressionField = 16;

    /// <summary>The offset of the color count in a bitmap info header.</summary>
    private const int ColorsUsedField = 32;

    /// <summary>The bytes of a one pixel 32 bit bitmap.</summary>
    private const int OnePixel = 4;

    /// <summary>The bits per pixel of the direct color test bitmaps.</summary>
    private const int DirectBits = 32;

    /// <summary>The bits per pixel of the indexed test bitmap.</summary>
    private const int IndexedBits = 8;

    /// <summary>The number of entries of the color table of the indexed test bitmap.</summary>
    private const int IndexedColors = 256;

    /// <summary>The bytes of the three channel masks.</summary>
    private const int MaskBytes = 12;

    /// <summary>The compression value of a bitmap with channel masks.</summary>
    private const int BitFields = 3;

    /// <summary>The number of paths of the file list tests.</summary>
    private const int PathCount = 2;

    /// <summary>The number of characters of the fragment of the offsets test.</summary>
    private const int FragmentLength = 4;

    /// <summary>An offset that lies far behind the data.</summary>
    private const int FarOffset = 5000;

    /// <summary>Round trips the host record of a file list, dropping empty entries.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task FileListRecordRoundTrips()
    {
        var record = ClipboardFileList.EncodeRecord(["/a/b c.txt", "/d/é.txt"]);
        var paths = ClipboardFileList.DecodeRecord(record);
        await Assert.That(paths.Count).IsEqualTo(PathCount);
        await Assert.That(paths[1]).IsEqualTo("/d/é.txt");
        await Assert.That(ClipboardFileList.DecodeRecord("\0\0"u8).Count).IsEqualTo(0);
    }

    /// <summary>Writes percent-encoded CRLF terminated file URIs and reads them back.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task UriListUsesPercentEncodedFileUris()
    {
        var list = Encoding.UTF8.GetString(ClipboardFileList.ToUriList(["/tmp/a b.txt", "/tmp/é#.txt"]));
        await Assert.That(list).IsEqualTo("file:///tmp/a%20b.txt\r\nfile:///tmp/%C3%A9%23.txt\r\n");
        var paths = ClipboardFileList.FromUriList(Encoding.UTF8.GetBytes(list));
        await Assert.That(paths[0]).IsEqualTo("/tmp/a b.txt");
        await Assert.That(paths[1]).IsEqualTo("/tmp/é#.txt");
    }

    /// <summary>Reads only local file entries of a URI list and skips comments.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task UriListReaderSkipsCommentsAndForeignSchemes()
    {
        var text = "# comment\r\nhttps://example.org/x\r\nfile://localhost/tmp/one\r\nfile://remote/tmp/two\r\nfile:///tmp/three\r\n\r\n"u8;
        var paths = ClipboardFileList.FromUriList(text);
        await Assert.That(paths.Count).IsEqualTo(PathCount);
        await Assert.That(paths[0]).IsEqualTo("/tmp/one");
        await Assert.That(paths[1]).IsEqualTo("/tmp/three");
    }

    /// <summary>Writes Windows drive paths as file URIs and reads the drive letter back.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task WindowsDrivePathsRoundTripThroughFileUris()
    {
        var uri = ClipboardFileList.ToFileUri("C:\\Users\\me\\a b.txt");
        await Assert.That(uri).IsEqualTo("file:///C:/Users/me/a%20b.txt");
        await Assert.That(ClipboardFileList.TryFromFileUri(uri, out var path)).IsTrue();
        await Assert.That(path).IsEqualTo("C:/Users/me/a b.txt");
    }

    /// <summary>Builds a wide DROPFILES structure with the names offset, the wide flag and the closing NUL.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task DropFilesStructureIsWellFormed()
    {
        const string first = "C:\\a.txt";
        const string second = "C:\\b.txt";
        var drop = ClipboardFileList.ToDropFiles([first, second]);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(drop)).IsEqualTo((uint)DropFilesHeader);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(drop.AsSpan(DropFilesHeader - sizeof(uint)))).IsEqualTo(1U);
        var names = first.Length + 1 + second.Length + 1 + 1;
        await Assert.That(drop.Length).IsEqualTo(DropFilesHeader + (names * sizeof(char)));
        var paths = ClipboardFileList.FromDropFiles(drop);
        await Assert.That(paths.Count).IsEqualTo(PathCount);
        await Assert.That(paths[1]).IsEqualTo(second);
    }

    /// <summary>Reads ANSI DROPFILES and rejects inconsistent offsets without throwing.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task DropFilesReaderHandlesAnsiAndInvalidInput()
    {
        var names = "one\0two\0\0"u8.ToArray();
        var drop = new byte[DropFilesHeader + names.Length];
        BinaryPrimitives.WriteUInt32LittleEndian(drop, DropFilesHeader);
        names.CopyTo(drop, DropFilesHeader);
        var paths = ClipboardFileList.FromDropFiles(drop);
        await Assert.That(paths.Count).IsEqualTo(PathCount);
        await Assert.That(paths[0]).IsEqualTo("one");
        BinaryPrimitives.WriteUInt32LittleEndian(drop, FarOffset);
        await Assert.That(ClipboardFileList.FromDropFiles(drop).Count).IsEqualTo(0);
        await Assert.That(ClipboardFileList.FromDropFiles("ab"u8).Count).IsEqualTo(0);
    }

    /// <summary>Writes the clipboard HTML header with offsets that select the fragment, and reads the fragment back.</summary>
    /// <param name="fragment">The HTML fragment.</param>
    /// <returns>The test task.</returns>
    [Test]
    [Arguments("<b>x</b>")]
    [Arguments("<p>é€ and 日本</p>")]
    public async Task HtmlEnvelopeOffsetsSelectTheFragment(string fragment)
    {
        var envelope = ClipboardHtml.Envelope(fragment);
        await Assert.That(ClipboardHtml.HasHeader(envelope)).IsTrue();
        await Assert.That(ClipboardHtml.Fragment(envelope)).IsEqualTo(fragment);
    }

    /// <summary>Reads clipboard HTML from other applications: by offsets, by comments, and without either.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task HtmlReaderHonoursOffsetsThenCommentsThenTheWholeText()
    {
        const string prefix = "<html><!--StartFragment-->";
        const string blank = "Version:1.0\r\nStartHTML:0000000000\r\nEndHTML:0000000000\r\nStartFragment:0000000000\r\nEndFragment:0000000000\r\n";
        var start = (blank.Length + prefix.Length).ToString("D10", System.Globalization.CultureInfo.InvariantCulture);
        var end = (blank.Length + prefix.Length + FragmentLength).ToString("D10", System.Globalization.CultureInfo.InvariantCulture);
        var offsets = blank.Replace("StartFragment:0000000000", $"StartFragment:{start}", StringComparison.Ordinal)
            .Replace("EndFragment:0000000000", $"EndFragment:{end}", StringComparison.Ordinal) + prefix + "abcd<!--EndFragment--></html>";
        await Assert.That(ClipboardHtml.Fragment(Encoding.UTF8.GetBytes(offsets))).IsEqualTo("abcd");
        var comments = "Version:1.0\r\nStartFragment:99999\r\nEndFragment:1\r\n<html><!--StartFragment--><i>x</i><!--EndFragment--></html>"u8;
        await Assert.That(ClipboardHtml.Fragment(comments)).IsEqualTo("<i>x</i>");
        await Assert.That(ClipboardHtml.Fragment("<p>plain</p>"u8)).IsEqualTo("<p>plain</p>");
        await Assert.That(ClipboardHtml.Fragment("Version:1.0\r\n<p>after</p>"u8)).IsEqualTo("<p>after</p>");
    }

    /// <summary>Puts the pixel offset after the masks and color table of a bitmap.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task BitmapFilesPointAtThePixels()
    {
        const int plainOffset = ClipboardDib.FileHeaderSize + InfoHeader;
        var plain = Dib(DirectBits, 0, 0, OnePixel);
        var file = ClipboardDib.ToBitmapFile(plain)!;
        await Assert.That(file.Length).IsEqualTo(ClipboardDib.FileHeaderSize + plain.Length);
        await Assert.That(file[0]).IsEqualTo((byte)'B');
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(PixelOffsetField))).IsEqualTo((uint)plainOffset);
        var masked = ClipboardDib.ToBitmapFile(Dib(DirectBits, BitFields, 0, OnePixel + MaskBytes))!;
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(masked.AsSpan(PixelOffsetField))).IsEqualTo((uint)(plainOffset + MaskBytes));
        var indexed = ClipboardDib.ToBitmapFile(Dib(IndexedBits, 0, 0, (IndexedColors * OnePixel) + 1))!;
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(indexed.AsSpan(PixelOffsetField))).IsEqualTo((uint)(plainOffset + (IndexedColors * OnePixel)));
        await Assert.That(ClipboardDib.ToBitmapFile("abc"u8)).IsNull();
        await Assert.That(ClipboardDib.ToBitmapFile(plain.AsSpan(0, InfoHeader - 1))).IsNull();
    }

    /// <summary>
    /// Publishes a file list, an image and custom formats and reads them back through the managed backend.
    /// A plain object is serializable (<see cref="Type.IsSerializable"/>), so it is published as WPF renders it without <c>BinaryFormatter</c>: as the exception that says why.
    /// </summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task BackendTransfersFilesImagesAndCustomFormats()
    {
        var native = new MemoryClipboardBackend();
        var backend = new PlatformClipboardBackend(native);
        var data = new DataObject();
        data.SetFileDropList(new StringCollection { FirstPath, SecondPath });
        data.SetImage(RPF.Presentation.BitmapSourceHost.CreateEncoded(Convert.FromBase64String(PngBase64), 1, 1));
        data.SetData(CustomText, "custom", false);
        data.SetData("My.Bytes", "xy"u8.ToArray(), false);
        await using var stream = new MemoryStream("z"u8.ToArray());
        data.SetData(CustomStream, stream, false);
        data.SetData(CustomObject, new(), false);
        backend.SetDataObject(data, true);
        await Assert.That(native.Persisted).IsTrue();
        var names = new List<string>();
        foreach (var (name, _) in ClipboardPacket.Decode(native.Packet!)!)
        {
            names.Add(name);
        }

        await Assert.That(names.Contains(CustomObject)).IsTrue();
        await Assert.That(names.Contains(CustomStream)).IsTrue();
        await Assert.That(ReferenceEquals(backend.GetDataObject(), data)).IsTrue();
        var other = new PlatformClipboardBackend(native).GetDataObject();
        var list = other.GetData(DataFormats.FileDrop, false) as string[];
        await Assert.That(list!.Length).IsEqualTo(PathCount);
        await Assert.That(list[1]).IsEqualTo(SecondPath);
        var image = other.GetData(DataFormats.Bitmap, false);
        await Assert.That(image is BitmapSource || image is byte[]).IsTrue();
        await Assert.That(Encoding.UTF8.GetString((byte[])other.GetData(CustomText, false)!)).IsEqualTo("custom");
        await Assert.That(((byte[])other.GetData(CustomStream, false)!)[0]).IsEqualTo((byte)'z');
        await Assert.That(other.GetDataPresent(CustomObject, false)).IsTrue();
        await Assert.That(other.GetData(CustomObject, false)).IsTypeOf<NotSupportedException>();
    }

    /// <summary>Forgets the published data object when the clipboard changes or is cleared.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task BackendReturnsOwnDataOnlyWhileTheClipboardIsUnchanged()
    {
        var native = new MemoryClipboardBackend();
        var backend = new PlatformClipboardBackend(native);
        var data = new DataObject(DataFormats.UnicodeText, "one");
        backend.SetDataObject(data, false);
        await Assert.That(native.Persisted).IsFalse();
        native.ReplacePacket(ClipboardPacket.Encode([("UnicodeText", "foreign"u8.ToArray())]));
        var current = backend.GetDataObject();
        await Assert.That(ReferenceEquals(current, data)).IsFalse();
        await Assert.That(current.GetData(DataFormats.UnicodeText)).IsEqualTo("foreign");
        backend.SetDataObject(data, false);
        backend.Clear();
        await Assert.That(native.Packet).IsNull();
    }

    /// <summary>Builds a device independent bitmap with a plain info header followed by filler bytes.</summary>
    /// <param name="bitCount">The bits per pixel.</param>
    /// <param name="compression">The compression.</param>
    /// <param name="colorsUsed">The color table entries used.</param>
    /// <param name="payload">The number of bytes after the header.</param>
    /// <returns>The bitmap bytes.</returns>
    private static byte[] Dib(int bitCount, int compression, int colorsUsed, int payload)
    {
        var dib = new byte[InfoHeader + payload];
        BinaryPrimitives.WriteUInt32LittleEndian(dib, InfoHeader);
        BinaryPrimitives.WriteUInt16LittleEndian(dib.AsSpan(BitCountField), (ushort)bitCount);
        BinaryPrimitives.WriteUInt32LittleEndian(dib.AsSpan(CompressionField), (uint)compression);
        BinaryPrimitives.WriteUInt32LittleEndian(dib.AsSpan(ColorsUsedField), (uint)colorsUsed);
        return dib;
    }

    /// <summary>A native backend whose clipboard is a packet held in memory.</summary>
    private sealed class MemoryClipboardBackend : InertWindowBackend, INativeWindowBackend
    {
        /// <summary>The status of a clipboard that holds nothing.</summary>
        private const int Empty = -2;

        /// <summary>Gets the stored packet, or null when empty.</summary>
        internal byte[]? Packet { get; private set; }

        /// <summary>Gets a value indicating whether the last publication asked to persist.</summary>
        internal bool Persisted { get; private set; }

        /// <inheritdoc />
        public new int GetClipboard(out byte[]? packet)
        {
            packet = Packet;
            return Packet is null ? Empty : 0;
        }

        /// <inheritdoc />
        public new int SetClipboard(ReadOnlySpan<byte> packet, bool persist)
        {
            Packet = packet.ToArray();
            Persisted = persist;
            return 0;
        }

        /// <inheritdoc />
        public new int ClearClipboard()
        {
            Packet = null;
            return 0;
        }

        /// <summary>Replaces the stored packet, as another application would.</summary>
        /// <param name="packet">The packet.</param>
        internal void ReplacePacket(byte[] packet) => Packet = packet;
    }
}
