// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Globalization;
#if !NATIVE_AOT_FIXTURE
using System.Reflection;
#endif
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Builds small encoded images with hand-assembled metadata and decodes them through a pixel-less test host.</summary>
internal static class BitmapMetadataTestImages
{
    /// <summary>The separator between the query and the expected description in a check row.</summary>
    private const string RowSeparator = " => ";

    /// <summary>The size of a 16-bit value.</summary>
    private const int Word = sizeof(ushort);

    /// <summary>The size of a 32-bit value.</summary>
    private const int DoubleWord = sizeof(uint);

    /// <summary>The size of the global color table of the test GIF files: four entries of three bytes.</summary>
    private const int GlobalTableBytes = 12;

#if !NATIVE_AOT_FIXTURE
    /// <summary>The field of the registered decoder.</summary>
    private static readonly FieldInfo DecoderField = typeof(ImageServices).GetField("_decoder", BindingFlags.Static | BindingFlags.NonPublic)!;
#endif

    /// <summary>Decodes an image with a host that returns one blank frame per requested frame.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <param name="frameCount">The number of frames the host reports.</param>
    /// <param name="inspect">Receives the decoder while the host is registered.</param>
    internal static void WithDecoder(byte[] bytes, int frameCount, Action<BitmapDecoder> inspect) =>
        WithHost(frameCount, () =>
        {
            using var stream = new MemoryStream(bytes, false);
            inspect(BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad));
        });

    /// <summary>Runs an action while a host that decodes every container to blank frames is registered.</summary>
    /// <param name="frameCount">The number of frames the host reports.</param>
    /// <param name="action">The action.</param>
    internal static void WithHost(int frameCount, Action action) => WithHost(new BlankHost(frameCount), action);

    /// <summary>Runs an action while the given frame decoder host is registered.</summary>
    /// <param name="host">The host.</param>
    /// <param name="action">The action.</param>
    internal static void WithHost(IImageFrameDecoder host, Action action)
    {
#if NATIVE_AOT_FIXTURE
        // A Native AOT executable cannot reach the private decoder field by reflection; the fixture process uses this host only.
        ImageServices.Decoder = host;
        action();
#else
        var previous = DecoderField.GetValue(null);
        ImageServices.Decoder = host;
        try
        {
            action();
        }
        finally
        {
            DecoderField.SetValue(null, previous);
        }
#endif
    }

    /// <summary>Decodes an image and returns the metadata of its first frame.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <param name="frameCount">The number of frames the host reports.</param>
    /// <returns>The first frame's metadata.</returns>
    internal static BitmapMetadata FirstFrameMetadata(byte[] bytes, int frameCount = 1)
    {
        BitmapMetadata? result = null;
        WithDecoder(bytes, frameCount, decoder => result = decoder.Frames[0].Metadata as BitmapMetadata);
        return result!;
    }

    /// <summary>Formats a query result as <c>type:value</c> so tests can compare exact WIC value types as text.</summary>
    /// <param name="value">The query result.</param>
    /// <returns>The description.</returns>
    internal static string Describe(object? value) => value switch
    {
        null => "null",
        string text => $"string:{text}",
        BitmapMetadataBlob blob => $"blob:{Convert.ToHexString(blob.GetBlobValue())}",
        BitmapMetadata metadata => $"metadata:{metadata.Format}@{metadata.Location}",
        Array array => $"{array.GetType().GetElementType()!.Name.ToLowerInvariant()}[]:{DescribeElements(array)}",
        _ => string.Create(CultureInfo.InvariantCulture, $"{value.GetType().Name.ToLowerInvariant()}:{value}"),
    };

    /// <summary>Runs queries and compares each result with its expected description.</summary>
    /// <param name="metadata">The metadata to query.</param>
    /// <param name="rows">Rows written as <c>query => expected</c>, where expected is a <see cref="Describe"/> result.</param>
    /// <returns>The mismatches, one per line; empty when every row matched.</returns>
    internal static string Check(BitmapMetadata metadata, params string[] rows)
    {
        var failures = new List<string>();
        foreach (var row in rows)
        {
            var split = row.IndexOf(RowSeparator, StringComparison.Ordinal);
            var query = row[..split];
            var expected = row[(split + RowSeparator.Length)..];
            var actual = Describe(metadata.GetQuery(query));
            if (actual != expected)
            {
                failures.Add($"{query}: expected {expected} but was {actual}");
            }
        }

        return string.Join("; ", failures);
    }

    /// <summary>Builds a JPEG file from segments.</summary>
    /// <param name="segments">The marker segments, each already including its marker and length.</param>
    /// <returns>The file.</returns>
    internal static byte[] Jpeg(params byte[][] segments)
    {
        var buffer = new List<byte> { 0xFF, 0xD8 };
        foreach (var segment in segments)
        {
            buffer.AddRange(segment);
        }

        buffer.AddRange([0xFF, 0xDA, 0x00, 0x02, 0xFF, 0xD9]);
        return [.. buffer];
    }

    /// <summary>Builds a JPEG marker segment.</summary>
    /// <param name="marker">The marker byte after 0xFF.</param>
    /// <param name="payload">The payload.</param>
    /// <returns>The segment.</returns>
    internal static byte[] Segment(byte marker, byte[] payload)
    {
        var result = new byte[payload.Length + DoubleWord];
        result[0] = 0xFF;
        result[1] = marker;
        BinaryPrimitives.WriteUInt16BigEndian(result.AsSpan(Word), (ushort)(payload.Length + Word));
        payload.CopyTo(result, DoubleWord);
        return result;
    }

    /// <summary>Builds a JPEG comment segment.</summary>
    /// <param name="text">The comment.</param>
    /// <returns>The segment.</returns>
    internal static byte[] CommentSegment(string text) => Segment(0xFE, Encoding.ASCII.GetBytes(text));

    /// <summary>Builds a JFIF APP0 segment.</summary>
    /// <returns>The segment.</returns>
    internal static byte[] JfifSegment() => Segment(0xE0, [0x4A, 0x46, 0x49, 0x46, 0x00, 0x01, 0x01, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00]);

    /// <summary>Builds an EXIF APP1 segment.</summary>
    /// <param name="tiff">The TIFF structure.</param>
    /// <returns>The segment.</returns>
    internal static byte[] ExifSegment(byte[] tiff) => Segment(0xE1, [.. "Exif\0\0"u8, .. tiff]);

    /// <summary>Builds an XMP APP1 segment.</summary>
    /// <param name="xmp">The XMP packet text.</param>
    /// <returns>The segment.</returns>
    internal static byte[] XmpSegment(string xmp) => Segment(0xE1, [.. "http://ns.adobe.com/xap/1.0/\0"u8, .. Encoding.UTF8.GetBytes(xmp)]);

    /// <summary>Builds a Photoshop APP13 segment holding one IPTC resource.</summary>
    /// <param name="iptc">The IIM bytes.</param>
    /// <returns>The segment.</returns>
    internal static byte[] PhotoshopSegment(byte[] iptc)
    {
        var size = new byte[DoubleWord];
        BinaryPrimitives.WriteUInt32BigEndian(size, (uint)iptc.Length);
        byte[] padding = (iptc.Length & 1) == 0 ? [] : [0x00];
        return Segment(0xED, [.. "Photoshop 3.0\0"u8, .. "8BIM"u8, 0x04, 0x04, 0x00, 0x00, .. size, .. iptc, .. padding]);
    }

    /// <summary>Builds IPTC IIM application-record datasets.</summary>
    /// <param name="datasets">The datasets written as <c>number=text</c>.</param>
    /// <returns>The IIM bytes.</returns>
    internal static byte[] Iptc(params string[] datasets)
    {
        var buffer = new List<byte>();
        foreach (var entry in datasets)
        {
            var separator = entry.IndexOf('=');
            var data = Encoding.UTF8.GetBytes(entry[(separator + 1)..]);
            var length = new byte[Word];
            BinaryPrimitives.WriteUInt16BigEndian(length, (ushort)data.Length);
            buffer.AddRange([0x1C, 0x02, byte.Parse(entry.AsSpan(0, separator), CultureInfo.InvariantCulture), .. length, .. data]);
        }

        return [.. buffer];
    }

    /// <summary>Builds a TIFF file from a chain of directories.</summary>
    /// <param name="bigEndian">Whether the file is big-endian.</param>
    /// <param name="directories">The directories in chain order.</param>
    /// <returns>The file.</returns>
    internal static byte[] Tiff(bool bigEndian, params BitmapMetadataTestIfd[] directories)
    {
        var buffer = new List<byte>((bigEndian ? "MM\0*"u8 : "II*\0"u8).ToArray());
        buffer.AddRange(new byte[DoubleWord]);
        for (var i = 0; i < directories.Length; i++)
        {
            if (i == 0)
            {
                BitmapMetadataTestIfd.PutUInt32(buffer, DoubleWord, (uint)buffer.Count, bigEndian);
            }

            var next = directories[i].Write(buffer, bigEndian);
            if (i + 1 < directories.Length)
            {
                BitmapMetadataTestIfd.PutUInt32(buffer, next, (uint)buffer.Count, bigEndian);
            }
        }

        return [.. buffer];
    }

    /// <summary>Builds a PNG file from chunks.</summary>
    /// <param name="chunks">The chunk type and data pairs placed between IHDR and IEND.</param>
    /// <returns>The file.</returns>
    internal static byte[] Png(params (string Type, byte[] Data)[] chunks)
    {
        var buffer = new List<byte>([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        AddChunk(buffer, "IHDR", [0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01, 0x08, 0x02, 0x00, 0x00, 0x00]);
        foreach (var (type, data) in chunks)
        {
            AddChunk(buffer, type, data);
        }

        AddChunk(buffer, "IEND", []);
        return [.. buffer];
    }

    /// <summary>Builds a PNG tEXt payload of <c>keyword NUL text</c>.</summary>
    /// <param name="keyword">The keyword.</param>
    /// <param name="text">The text.</param>
    /// <returns>The payload.</returns>
    internal static byte[] TextChunk(string keyword, string text) => [.. Encoding.Latin1.GetBytes(keyword), 0x00, .. Encoding.Latin1.GetBytes(text)];

    /// <summary>Builds a PNG iTXt payload.</summary>
    /// <param name="keyword">The keyword.</param>
    /// <param name="text">The UTF-8 text.</param>
    /// <returns>The payload.</returns>
    internal static byte[] InternationalTextChunk(string keyword, string text) =>
        [.. Encoding.UTF8.GetBytes(keyword), 0x00, 0x00, 0x00, 0x00, 0x00, .. Encoding.UTF8.GetBytes(text)];

    /// <summary>Encodes unsigned 32-bit values as big-endian bytes.</summary>
    /// <param name="values">The values written as comma-separated decimal numbers.</param>
    /// <returns>The bytes.</returns>
    internal static byte[] BigEndianLongs(string values)
    {
        var items = values.Split(',');
        var result = new byte[items.Length * DoubleWord];
        for (var i = 0; i < items.Length; i++)
        {
            BinaryPrimitives.WriteUInt32BigEndian(result.AsSpan(i * DoubleWord), uint.Parse(items[i], CultureInfo.InvariantCulture));
        }

        return result;
    }

    /// <summary>Overwrites a big-endian 32-bit value.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="value">The value.</param>
    internal static void PutBigEndian(byte[] buffer, int offset, uint value) => BinaryPrimitives.WriteUInt32BigEndian(buffer.AsSpan(offset), value);

    /// <summary>Wraps a body in an RDF description.</summary>
    /// <param name="body">The attributes and child elements of the description.</param>
    /// <returns>The packet text.</returns>
    internal static string Xmp(string body) =>
        "<?xpacket begin='' id='W5M0MpCehiHzreSzNTczkc9d'?><x:xmpmeta xmlns:x='adobe:ns:meta/'>" +
        "<rdf:RDF xmlns:rdf='http://www.w3.org/1999/02/22-rdf-syntax-ns#' xmlns:dc='http://purl.org/dc/elements/1.1/' " +
        "xmlns:xmp='http://ns.adobe.com/xap/1.0/' xmlns:tiff='http://ns.adobe.com/tiff/1.0/' xmlns:exif='http://ns.adobe.com/exif/1.0/'>" +
        $"<rdf:Description rdf:about=''>{body}</rdf:Description></rdf:RDF></x:xmpmeta><?xpacket end='w'?>";

    /// <summary>Builds a GIF file with the given blocks between the logical screen and the trailer.</summary>
    /// <param name="blocks">The raw blocks.</param>
    /// <returns>The file.</returns>
    internal static byte[] Gif(params byte[][] blocks)
    {
        var buffer = new List<byte>("GIF89a"u8.ToArray());
        buffer.AddRange([0x04, 0x00, 0x03, 0x00, 0xF1, 0x05, 0x07]);
        buffer.AddRange(new byte[GlobalTableBytes]);
        foreach (var block in blocks)
        {
            buffer.AddRange(block);
        }

        buffer.Add(0x3B);
        return [.. buffer];
    }

    /// <summary>Builds an image block: descriptor, no local table, one empty data sub-block.</summary>
    /// <param name="left">The left position.</param>
    /// <param name="top">The top position.</param>
    /// <param name="packed">The packed field.</param>
    /// <returns>The block.</returns>
    internal static byte[] GifImage(ushort left, ushort top, byte packed) =>
        [0x2C, .. Little(left), .. Little(top), 0x02, 0x00, 0x01, 0x00, packed, 0x02, 0x01, 0x00, 0x00];

    /// <summary>Builds a graphic control extension block.</summary>
    /// <param name="packed">The packed field.</param>
    /// <param name="delay">The delay in hundredths of a second.</param>
    /// <param name="transparentIndex">The transparent color index.</param>
    /// <returns>The block.</returns>
    internal static byte[] GifControl(byte packed, ushort delay, byte transparentIndex) =>
        [0x21, 0xF9, 0x04, packed, .. Little(delay), transparentIndex, 0x00];

    /// <summary>Builds a comment extension block.</summary>
    /// <param name="text">The comment.</param>
    /// <returns>The block.</returns>
    internal static byte[] GifComment(string text) => [0x21, 0xFE, (byte)text.Length, .. Encoding.ASCII.GetBytes(text), 0x00];

    /// <summary>Builds an application extension block.</summary>
    /// <param name="application">The application identifier and authentication code.</param>
    /// <param name="data">The data.</param>
    /// <returns>The block.</returns>
    internal static byte[] GifApplication(string application, byte[] data) =>
        [0x21, 0xFF, (byte)application.Length, .. Encoding.ASCII.GetBytes(application), (byte)data.Length, .. data, 0x00];

    /// <summary>Formats the elements of an array.</summary>
    /// <param name="array">The array.</param>
    /// <returns>The comma-separated elements.</returns>
    private static string DescribeElements(Array array)
    {
        var parts = new List<string>();
        foreach (var item in array)
        {
            parts.Add(Convert.ToString(item, CultureInfo.InvariantCulture)!);
        }

        return string.Join(",", parts);
    }

    /// <summary>Encodes a 16-bit value as little-endian bytes.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The two bytes.</returns>
    private static byte[] Little(ushort value)
    {
        var result = new byte[Word];
        BinaryPrimitives.WriteUInt16LittleEndian(result, value);
        return result;
    }

    /// <summary>Appends a PNG chunk; the CRC is not validated by the metadata reader.</summary>
    /// <param name="buffer">The file buffer.</param>
    /// <param name="type">The chunk type.</param>
    /// <param name="data">The chunk data.</param>
    private static void AddChunk(List<byte> buffer, string type, byte[] data)
    {
        var length = new byte[DoubleWord];
        BinaryPrimitives.WriteUInt32BigEndian(length, (uint)data.Length);
        buffer.AddRange(length);
        buffer.AddRange(Encoding.ASCII.GetBytes(type));
        buffer.AddRange(data);
        buffer.AddRange(new byte[DoubleWord]);
    }

    /// <summary>A host that decodes every container to blank frames.</summary>
    /// <param name="frameCount">The number of frames.</param>
    private sealed class BlankHost(int frameCount) : IImageFrameDecoder
    {
        /// <summary>The number of bytes in a BGRA pixel.</summary>
        private const int PixelStride = 4;

        /// <summary>The test image resolution.</summary>
        private const int Dpi = 96;

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes) => Blank();

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => Blank();

        /// <inheritdoc/>
        public IReadOnlyList<BitmapSource> DecodeFrames(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options)
        {
            var frames = new BitmapSource[frameCount];
            for (var i = 0; i < frames.Length; i++)
            {
                frames[i] = Blank();
            }

            return frames;
        }

        /// <summary>Creates a frozen one-pixel bitmap.</summary>
        /// <returns>The bitmap.</returns>
        private static BitmapSource Blank()
        {
            var result = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, new byte[PixelStride], PixelStride);
            result.Freeze();
            return result;
        }
    }
}
