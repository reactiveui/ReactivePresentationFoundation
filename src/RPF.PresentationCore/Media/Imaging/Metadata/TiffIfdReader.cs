// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Text;

namespace System.Windows.Media.Imaging;

/// <summary>Reads TIFF 6.0 and EXIF image file directories into metadata blocks without throwing on malformed data.</summary>
internal static class TiffIfdReader
{
    /// <summary>The size of the TIFF header.</summary>
    private const int HeaderSize = 8;

    /// <summary>The size of one directory entry.</summary>
    private const int EntrySize = 12;

    /// <summary>The maximum depth of nested directories.</summary>
    private const int MaxDepth = 3;

    /// <summary>The offset of the entry count within a directory entry.</summary>
    private const int CountOffset = 4;

    /// <summary>The offset of the value field within a directory entry.</summary>
    private const int ValueOffset = 8;

    /// <summary>The size of the inline value field.</summary>
    private const int InlineSize = 4;

    /// <summary>The offset of the magic number within the header.</summary>
    private const int MagicOffset = 2;

    /// <summary>The number of bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The size of a rational value.</summary>
    private const int RationalSize = 8;

    /// <summary>The size of a 32-bit value.</summary>
    private const int Size32 = 4;

    /// <summary>The size of a 16-bit value.</summary>
    private const int Size16 = 2;

    /// <summary>The BYTE field type.</summary>
    private const ushort TypeByte = 1;

    /// <summary>The ASCII field type.</summary>
    private const ushort TypeAscii = 2;

    /// <summary>The SHORT field type.</summary>
    private const ushort TypeShort = 3;

    /// <summary>The LONG field type.</summary>
    private const ushort TypeLong = 4;

    /// <summary>The TIFF directory pointer field type emitted by WIC.</summary>
    private const ushort TypeIfd = 13;

    /// <summary>The RATIONAL field type.</summary>
    private const ushort TypeRational = 5;

    /// <summary>The SBYTE field type.</summary>
    private const ushort TypeSignedByte = 6;

    /// <summary>The UNDEFINED field type.</summary>
    private const ushort TypeUndefined = 7;

    /// <summary>The SSHORT field type.</summary>
    private const ushort TypeSignedShort = 8;

    /// <summary>The SLONG field type.</summary>
    private const ushort TypeSignedLong = 9;

    /// <summary>The SRATIONAL field type.</summary>
    private const ushort TypeSignedRational = 10;

    /// <summary>The FLOAT field type.</summary>
    private const ushort TypeFloat = 11;

    /// <summary>The DOUBLE field type.</summary>
    private const ushort TypeDouble = 12;

    /// <summary>The tag that points at the EXIF directory.</summary>
    private const ushort ExifPointerTag = 34_665;

    /// <summary>The tag that points at the GPS directory.</summary>
    private const ushort GpsPointerTag = 34_853;

    /// <summary>The tag that points at the interoperability directory.</summary>
    private const ushort InteropPointerTag = 40_965;

    /// <summary>The tag of the sub-directories, whose first directory is the thumbnail directory.</summary>
    private const ushort SubIfdTag = 330;

    /// <summary>The WIC name of the thumbnail directory block.</summary>
    private const string ThumbnailName = "{ushort=330}";

    /// <summary>The tag of the EXIF user comment.</summary>
    private const ushort UserCommentTag = 37_510;

    /// <summary>The size of the character code that starts a user comment.</summary>
    private const int CharacterCodeSize = 8;

    /// <summary>The identifier type name of directory tags.</summary>
    private const string TagType = "ushort";

    /// <summary>The WIC short name of a directory block.</summary>
    private const string DirectoryName = "ifd";

    /// <summary>Reads one element of a field.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="data">The value bytes.</param>
    /// <param name="offset">The element offset.</param>
    /// <param name="bigEndian">Whether multi-byte values are big-endian.</param>
    /// <returns>The element.</returns>
    private delegate T ElementReader<out T>(ReadOnlySpan<byte> data, int offset, bool bigEndian);

    /// <summary>Reads the byte order and the offset of the first directory.</summary>
    /// <param name="tiff">The TIFF structure.</param>
    /// <param name="bigEndian">Whether multi-byte values are big-endian.</param>
    /// <param name="firstIfd">The offset of the first directory.</param>
    /// <returns>Whether the header is valid.</returns>
    internal static bool TryReadHeader(ReadOnlySpan<byte> tiff, out bool bigEndian, out uint firstIfd)
    {
        bigEndian = false;
        firstIfd = 0;
        if (tiff.Length < HeaderSize)
        {
            return false;
        }

        if (tiff[0] == 'M' && tiff[1] == 'M')
        {
            bigEndian = true;
        }
        else if (tiff[0] != 'I' || tiff[1] != 'I')
        {
            return false;
        }

        const ushort Magic = 42;
        var magic = bigEndian ? BinaryPrimitives.ReadUInt16BigEndian(tiff[MagicOffset..]) : BinaryPrimitives.ReadUInt16LittleEndian(tiff[MagicOffset..]);
        if (magic != Magic)
        {
            return false;
        }

        firstIfd = ReadUInt32(tiff, Size16 + Size16, bigEndian);
        return true;
    }

    /// <summary>Reads one directory and its sub-directories.</summary>
    /// <param name="tiff">The TIFF structure.</param>
    /// <param name="offset">The offset of the directory.</param>
    /// <param name="bigEndian">Whether multi-byte values are big-endian.</param>
    /// <param name="format">The WIC short name of the block.</param>
    /// <param name="nextIfd">The offset of the next directory, or zero.</param>
    /// <returns>The block, or null when the directory is outside the data.</returns>
    internal static MetadataNode? ReadDirectory(ReadOnlySpan<byte> tiff, uint offset, bool bigEndian, string format, out uint nextIfd) =>
        ReadDirectory(tiff, offset, bigEndian, format, 0, out nextIfd);

    /// <summary>Reads a 16-bit value.</summary>
    /// <param name="data">The data.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="bigEndian">Whether the value is big-endian.</param>
    /// <returns>The value.</returns>
    internal static ushort ReadUInt16(ReadOnlySpan<byte> data, int offset, bool bigEndian) =>
        bigEndian ? BinaryPrimitives.ReadUInt16BigEndian(data[offset..]) : BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);

    /// <summary>Reads a 32-bit value.</summary>
    /// <param name="data">The data.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="bigEndian">Whether the value is big-endian.</param>
    /// <returns>The value.</returns>
    internal static uint ReadUInt32(ReadOnlySpan<byte> data, int offset, bool bigEndian) =>
        bigEndian ? BinaryPrimitives.ReadUInt32BigEndian(data[offset..]) : BinaryPrimitives.ReadUInt32LittleEndian(data[offset..]);

    /// <summary>Gets the size in bytes of one element of a TIFF field type.</summary>
    /// <param name="type">The field type.</param>
    /// <returns>The element size, or zero for an unsupported type.</returns>
    internal static int ElementSize(ushort type) => type switch
    {
        TypeByte or TypeAscii or TypeSignedByte or TypeUndefined => 1,
        TypeShort or TypeSignedShort => Size16,
        TypeLong or TypeSignedLong or TypeFloat => Size32,
        TypeRational or TypeSignedRational or TypeDouble => RationalSize,
        _ => 0,
    };

    /// <summary>Reads one directory at the given depth.</summary>
    /// <param name="tiff">The TIFF structure.</param>
    /// <param name="offset">The offset of the directory.</param>
    /// <param name="bigEndian">Whether multi-byte values are big-endian.</param>
    /// <param name="format">The WIC short name of the block.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="nextIfd">The offset of the next directory, or zero.</param>
    /// <returns>The block, or null when the directory is outside the data.</returns>
    private static MetadataNode? ReadDirectory(ReadOnlySpan<byte> tiff, uint offset, bool bigEndian, string format, int depth, out uint nextIfd)
    {
        nextIfd = 0;
        if (offset < HeaderSize || offset > tiff.Length - Size16)
        {
            return null;
        }

        var count = ReadUInt16(tiff, (int)offset, bigEndian);
        var entries = (int)offset + Size16;
        var available = (tiff.Length - entries) / EntrySize;
        if (count > available)
        {
            count = (ushort)available;
        }

        var node = new MetadataNode { Format = format };
        for (var i = 0; i < count; i++)
        {
            ReadEntry(tiff, entries + (i * EntrySize), bigEndian, depth, node);
        }

        var end = entries + (count * EntrySize);
        if (end <= tiff.Length - Size32)
        {
            nextIfd = ReadUInt32(tiff, end, bigEndian);
        }

        return node;
    }

    /// <summary>Reads one directory entry into the block.</summary>
    /// <param name="tiff">The TIFF structure.</param>
    /// <param name="position">The entry position.</param>
    /// <param name="bigEndian">Whether multi-byte values are big-endian.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="node">The block receiving the entry.</param>
    private static void ReadEntry(ReadOnlySpan<byte> tiff, int position, bool bigEndian, int depth, MetadataNode node)
    {
        var tag = ReadUInt16(tiff, position, bigEndian);
        var type = ReadUInt16(tiff, position + Size16, bigEndian);
        var count = ReadUInt32(tiff, position + CountOffset, bigEndian);
        if (TryReadPointer(tiff, tag, type, position, bigEndian, depth, node))
        {
            return;
        }

        var size = ElementSize(type);
        if (size == 0 || count == 0 || (long)count * size > tiff.Length)
        {
            return;
        }

        var length = (int)count * size;
        ReadOnlySpan<byte> data;
        if (length <= InlineSize)
        {
            data = tiff.Slice(position + ValueOffset, length);
        }
        else
        {
            var valueOffset = ReadUInt32(tiff, position + ValueOffset, bigEndian);
            if (valueOffset > tiff.Length || length > tiff.Length - valueOffset)
            {
                return;
            }

            data = tiff.Slice((int)valueOffset, length);
        }

        node.AddItem(MetadataNode.ItemKey(TagType, tag), DecodeField(data, tag, type, (int)count, bigEndian));
    }

    /// <summary>Reads a sub-directory pointer tag into a nested block.</summary>
    /// <param name="tiff">The TIFF structure.</param>
    /// <param name="tag">The tag.</param>
    /// <param name="type">The field type.</param>
    /// <param name="position">The entry position.</param>
    /// <param name="bigEndian">Whether multi-byte values are big-endian.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="node">The block receiving the nested block.</param>
    /// <returns>Whether the tag is a sub-directory pointer.</returns>
    private static bool TryReadPointer(ReadOnlySpan<byte> tiff, ushort tag, ushort type, int position, bool bigEndian, int depth, MetadataNode node)
    {
        var name = tag switch
        {
            ExifPointerTag => "exif",
            GpsPointerTag => "gps",
            InteropPointerTag => "interop",
            SubIfdTag => ThumbnailName,
            _ => null,
        };
        if (name is null)
        {
            return false;
        }

        AddSubDirectory(tiff, type, position, bigEndian, depth, node, name);
        return true;
    }

    /// <summary>Reads the directory a pointer tag refers to and adds it to the block.</summary>
    /// <param name="tiff">The TIFF structure.</param>
    /// <param name="type">The field type.</param>
    /// <param name="position">The entry position.</param>
    /// <param name="bigEndian">Whether multi-byte values are big-endian.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="node">The block receiving the nested block.</param>
    /// <param name="name">The nested block name.</param>
    private static void AddSubDirectory(ReadOnlySpan<byte> tiff, ushort type, int position, bool bigEndian, int depth, MetadataNode node, string name)
    {
        if (depth >= MaxDepth || type is not (TypeLong or TypeIfd))
        {
            return;
        }

        var child = ReadDirectory(tiff, SubDirectoryOffset(tiff, position, bigEndian, name == ThumbnailName), bigEndian, name == ThumbnailName ? "sub" : name, depth + 1, out _);
        if (child is null)
        {
            return;
        }

        node.AddBlock(name, child);
    }

    /// <summary>Gets the offset of the directory a pointer entry refers to.</summary>
    /// <param name="tiff">The TIFF structure.</param>
    /// <param name="position">The entry position.</param>
    /// <param name="bigEndian">Whether multi-byte values are big-endian.</param>
    /// <param name="isList">Whether the entry may list several directories, of which the first is used.</param>
    /// <returns>The directory offset, or zero when the list is outside the data.</returns>
    private static uint SubDirectoryOffset(ReadOnlySpan<byte> tiff, int position, bool bigEndian, bool isList)
    {
        var value = ReadUInt32(tiff, position + ValueOffset, bigEndian);
        if (!isList || ReadUInt32(tiff, position + CountOffset, bigEndian) <= 1)
        {
            return value;
        }

        return value > tiff.Length - Size32 ? 0 : ReadUInt32(tiff, (int)value, bigEndian);
    }

    /// <summary>Converts the bytes of a directory entry to the value WIC returns, which is text for the EXIF user comment.</summary>
    /// <param name="data">The value bytes.</param>
    /// <param name="tag">The tag.</param>
    /// <param name="type">The field type.</param>
    /// <param name="count">The element count.</param>
    /// <param name="bigEndian">Whether multi-byte values are big-endian.</param>
    /// <returns>The scalar, array, string or blob.</returns>
    private static object DecodeField(ReadOnlySpan<byte> data, ushort tag, ushort type, int count, bool bigEndian) =>
        tag == UserCommentTag && type == TypeUndefined && TryDecodeUserComment(data, bigEndian, out var comment) ? comment : DecodeValue(data, type, count, bigEndian);

    /// <summary>Decodes an EXIF user comment, which WIC returns as text.</summary>
    /// <param name="data">The value bytes: an eight-byte character code and the text.</param>
    /// <param name="bigEndian">Whether multi-byte values are big-endian.</param>
    /// <param name="comment">The text.</param>
    /// <returns>Whether the character code is ASCII or Unicode.</returns>
    private static bool TryDecodeUserComment(ReadOnlySpan<byte> data, bool bigEndian, out string comment)
    {
        comment = string.Empty;
        if (data.Length < CharacterCodeSize)
        {
            return false;
        }

        var body = data[CharacterCodeSize..];
        if (data.StartsWith("ASCII\0\0\0"u8))
        {
            comment = Encoding.ASCII.GetString(body).TrimEnd('\0');
            return true;
        }

        if (!data.StartsWith("UNICODE\0"u8))
        {
            return false;
        }

        comment = (bigEndian ? Encoding.BigEndianUnicode : Encoding.Unicode).GetString(body).TrimEnd('\0');
        return true;
    }

    /// <summary>Converts the raw bytes of a field to the value type WIC returns.</summary>
    /// <param name="data">The value bytes.</param>
    /// <param name="type">The field type.</param>
    /// <param name="count">The element count.</param>
    /// <param name="bigEndian">Whether multi-byte values are big-endian.</param>
    /// <returns>The scalar, array, string or blob.</returns>
    private static object DecodeValue(ReadOnlySpan<byte> data, ushort type, int count, bool bigEndian) => type switch
    {
        TypeByte => DecodeBytes(data),
        TypeAscii => DecodeAscii(data),
        TypeSignedByte => DecodeSigned8(data),
        TypeUndefined => new BitmapMetadataBlob(data.ToArray()),
        _ => DecodeMultiByte(data, type, count, bigEndian),
    };

    /// <summary>Converts BYTE values to a scalar or array.</summary>
    /// <param name="data">The value bytes.</param>
    /// <returns>The value.</returns>
    private static object DecodeBytes(ReadOnlySpan<byte> data)
    {
        return data.Length == 1 ? (object)data[0] : data.ToArray();
    }

    /// <summary>Converts ASCII bytes to a string that ends at the first NUL.</summary>
    /// <param name="data">The value bytes.</param>
    /// <returns>The string.</returns>
    private static string DecodeAscii(ReadOnlySpan<byte> data)
    {
        var end = data.IndexOf((byte)0);
        return Encoding.UTF8.GetString(end < 0 ? data : data[..end]);
    }

    /// <summary>Converts signed bytes to a scalar or array.</summary>
    /// <param name="data">The value bytes.</param>
    /// <returns>The value.</returns>
    private static object DecodeSigned8(ReadOnlySpan<byte> data)
    {
        if (data.Length == 1)
        {
            return unchecked((sbyte)data[0]);
        }

        var result = new sbyte[data.Length];
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = unchecked((sbyte)data[i]);
        }

        return result;
    }

    /// <summary>Converts 16, 32 and 64-bit fields to a scalar or array.</summary>
    /// <param name="data">The value bytes.</param>
    /// <param name="type">The field type.</param>
    /// <param name="count">The element count.</param>
    /// <param name="bigEndian">Whether multi-byte values are big-endian.</param>
    /// <returns>The value.</returns>
    private static object DecodeMultiByte(ReadOnlySpan<byte> data, ushort type, int count, bool bigEndian) => type switch
    {
        TypeShort => Elements(data, count, Size16, bigEndian, ReadUInt16),
        TypeSignedShort => Elements(data, count, Size16, bigEndian, ReadInt16),
        TypeLong => Elements(data, count, Size32, bigEndian, ReadUInt32),
        TypeSignedLong => Elements(data, count, Size32, bigEndian, ReadInt32),
        TypeFloat => Elements(data, count, Size32, bigEndian, ReadSingle),
        TypeRational => Elements(data, count, RationalSize, bigEndian, ReadRational),
        TypeSignedRational => Elements(data, count, RationalSize, bigEndian, ReadSignedRational),
        _ => Elements(data, count, RationalSize, bigEndian, ReadDouble),
    };

    /// <summary>Reads the elements of a field as a scalar or an array.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="data">The value bytes.</param>
    /// <param name="count">The element count.</param>
    /// <param name="size">The element size.</param>
    /// <param name="bigEndian">Whether multi-byte values are big-endian.</param>
    /// <param name="read">Reads one element.</param>
    /// <returns>The scalar when the count is one; otherwise the array.</returns>
    private static object Elements<T>(ReadOnlySpan<byte> data, int count, int size, bool bigEndian, ElementReader<T> read)
        where T : notnull
    {
        var values = new T[count];
        for (var i = 0; i < count; i++)
        {
            values[i] = read(data, i * size, bigEndian);
        }

        return count == 1 ? values[0] : values;
    }

    /// <summary>Reads a signed 16-bit value.</summary>
    /// <param name="data">The data.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="bigEndian">Whether the value is big-endian.</param>
    /// <returns>The value.</returns>
    private static short ReadInt16(ReadOnlySpan<byte> data, int offset, bool bigEndian) => unchecked((short)ReadUInt16(data, offset, bigEndian));

    /// <summary>Reads a signed 32-bit value.</summary>
    /// <param name="data">The data.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="bigEndian">Whether the value is big-endian.</param>
    /// <returns>The value.</returns>
    private static int ReadInt32(ReadOnlySpan<byte> data, int offset, bool bigEndian) => unchecked((int)ReadUInt32(data, offset, bigEndian));

    /// <summary>Reads a single-precision value.</summary>
    /// <param name="data">The data.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="bigEndian">Whether the value is big-endian.</param>
    /// <returns>The value.</returns>
    private static float ReadSingle(ReadOnlySpan<byte> data, int offset, bool bigEndian) => BitConverter.UInt32BitsToSingle(ReadUInt32(data, offset, bigEndian));

    /// <summary>Reads a double-precision value.</summary>
    /// <param name="data">The data.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="bigEndian">Whether the value is big-endian.</param>
    /// <returns>The value.</returns>
    private static double ReadDouble(ReadOnlySpan<byte> data, int offset, bool bigEndian) => BitConverter.UInt64BitsToDouble(ReadUInt64(data, offset, bigEndian));

    /// <summary>Reads a 64-bit value.</summary>
    /// <param name="data">The data.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="bigEndian">Whether the value is big-endian.</param>
    /// <returns>The value.</returns>
    private static ulong ReadUInt64(ReadOnlySpan<byte> data, int offset, bool bigEndian) =>
        bigEndian ? BinaryPrimitives.ReadUInt64BigEndian(data[offset..]) : BinaryPrimitives.ReadUInt64LittleEndian(data[offset..]);

    /// <summary>Reads a rational as WIC packs it: numerator in the low half, denominator in the high half.</summary>
    /// <param name="data">The data.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="bigEndian">Whether the value is big-endian.</param>
    /// <returns>The packed rational.</returns>
    private static ulong ReadRational(ReadOnlySpan<byte> data, int offset, bool bigEndian) =>
        ReadUInt32(data, offset, bigEndian) | ((ulong)ReadUInt32(data, offset + Size32, bigEndian) << (Size32 * BitsPerByte));

    /// <summary>Reads a signed rational as WIC packs it.</summary>
    /// <param name="data">The data.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="bigEndian">Whether the value is big-endian.</param>
    /// <returns>The packed rational.</returns>
    private static long ReadSignedRational(ReadOnlySpan<byte> data, int offset, bool bigEndian) => unchecked((long)ReadRational(data, offset, bigEndian));
}
