// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace System.Windows.Media.Imaging;

/// <summary>Writes metadata blocks as little-endian TIFF image file directories.</summary>
internal static class TiffIfdWriter
{
    /// <summary>The BYTE field type.</summary>
    private const ushort TypeByte = 1;

    /// <summary>The ASCII field type.</summary>
    private const ushort TypeAscii = 2;

    /// <summary>The SHORT field type.</summary>
    private const ushort TypeShort = 3;

    /// <summary>The LONG field type.</summary>
    private const ushort TypeLong = 4;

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

    /// <summary>The size of a 16-bit value.</summary>
    private const int Word = 2;

    /// <summary>The size of a 32-bit value.</summary>
    private const int DoubleWord = 4;

    /// <summary>The size of a 64-bit value.</summary>
    private const int QuadWord = 8;

    /// <summary>The size of one directory entry.</summary>
    private const int EntrySize = 12;

    /// <summary>The TIFF magic number.</summary>
    private const ushort Magic = 42;

    /// <summary>The tag that points at the EXIF directory.</summary>
    private const ushort ExifPointerTag = 0x8769;

    /// <summary>The tag that points at the GPS directory.</summary>
    private const ushort GpsPointerTag = 0x8825;

    /// <summary>The tag that points at the interoperability directory.</summary>
    private const ushort InteropPointerTag = 0xA005;

    /// <summary>The prefix of a directory tag key.</summary>
    private const string TagPrefix = "{ushort=";

    /// <summary>The tag of the EXIF user comment.</summary>
    private const ushort UserCommentTag = 0x9286;

    /// <summary>The encoders of the stored value types.</summary>
    private static readonly Dictionary<Type, Func<object, (ushort Type, uint Count, byte[] Bytes)>> Encoders = new()
    {
        [typeof(byte)] = static value => (TypeByte, 1, [(byte)value]),
        [typeof(byte[])] = static value => (TypeByte, (uint)((byte[])value).Length, (byte[])value),
        [typeof(sbyte)] = static value => (TypeSignedByte, 1, [unchecked((byte)(sbyte)value)]),
        [typeof(sbyte[])] = static value => EncodeSignedBytes((sbyte[])value),
        [typeof(string)] = static value => EncodeAscii((string)value),
        [typeof(BitmapMetadataBlob)] = static value => EncodeBlob((BitmapMetadataBlob)value),
        [typeof(ushort)] = static value => Numbers(TypeShort, Word, [ToBits(value)]),
        [typeof(ushort[])] = static value => Numbers(TypeShort, Word, ToBits((Array)value)),
        [typeof(short)] = static value => Numbers(TypeSignedShort, Word, [ToBits(value)]),
        [typeof(short[])] = static value => Numbers(TypeSignedShort, Word, ToBits((Array)value)),
        [typeof(uint)] = static value => Numbers(TypeLong, DoubleWord, [ToBits(value)]),
        [typeof(uint[])] = static value => Numbers(TypeLong, DoubleWord, ToBits((Array)value)),
        [typeof(int)] = static value => Numbers(TypeSignedLong, DoubleWord, [ToBits(value)]),
        [typeof(int[])] = static value => Numbers(TypeSignedLong, DoubleWord, ToBits((Array)value)),
        [typeof(float)] = static value => Numbers(TypeFloat, DoubleWord, [ToBits(value)]),
        [typeof(float[])] = static value => Numbers(TypeFloat, DoubleWord, ToBits((Array)value)),
        [typeof(ulong)] = static value => Numbers(TypeRational, QuadWord, [ToBits(value)]),
        [typeof(ulong[])] = static value => Numbers(TypeRational, QuadWord, ToBits((Array)value)),
        [typeof(long)] = static value => Numbers(TypeSignedRational, QuadWord, [ToBits(value)]),
        [typeof(long[])] = static value => Numbers(TypeSignedRational, QuadWord, ToBits((Array)value)),
        [typeof(double)] = static value => Numbers(TypeDouble, QuadWord, [ToBits(value)]),
        [typeof(double[])] = static value => Numbers(TypeDouble, QuadWord, ToBits((Array)value)),
    };

    /// <summary>Gets the character code of a Unicode user comment.</summary>
    private static ReadOnlySpan<byte> UnicodeCode => "UNICODE\0"u8;

    /// <summary>Writes a TIFF structure of one or two directories, as stored in a JPEG EXIF segment.</summary>
    /// <param name="ifd0">The primary directory.</param>
    /// <param name="ifd1">The thumbnail directory, or null.</param>
    /// <returns>The TIFF structure.</returns>
    internal static byte[] WriteStructure(MetadataNode ifd0, MetadataNode? ifd1)
    {
        using var output = new MemoryStream();
        output.Write("II"u8);
        WriteUInt16(output, Magic);
        WriteUInt32(output, 0);
        var first = WriteDirectory(output, Prepare(ifd0, output, []), 0, out var nextField, MetadataPadding.Of(ifd0));
        var second = ifd1 is null ? 0 : WriteDirectory(output, Prepare(ifd1, output, []), 0, out _);
        var bytes = output.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(Word + Word), (uint)first);
        if (second != 0)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(nextField), (uint)second);
        }

        return bytes;
    }

    /// <summary>Writes the value data and sub-directories of a block and returns its directory entries.</summary>
    /// <param name="ifd">The directory block.</param>
    /// <param name="output">The destination, positioned where the data can be appended.</param>
    /// <param name="extra">Owned buffer to extend. Existing entries take precedence over the block's own.</param>
    /// <returns>The entries, not yet sorted.</returns>
    internal static List<TiffEntry> Prepare(MetadataNode ifd, Stream output, List<TiffEntry> extra)
    {
        var entries = extra;
        _ = entries.EnsureCapacity(entries.Count + ifd.Values.Count);
        foreach (var (key, value) in ifd.Values)
        {
            if (value is MetadataNode child)
            {
                AddSubDirectory(entries, output, key, child);
            }
            else if (TryGetTag(key, out var tag))
            {
                AddValue(entries, output, tag, value);
            }
        }

        return entries;
    }

    /// <summary>Writes a directory of entries, sorted by tag, and returns its offset.</summary>
    /// <param name="output">The destination.</param>
    /// <param name="entries">The entries.</param>
    /// <param name="next">The offset of the next directory, or zero.</param>
    /// <param name="nextField">The offset of the next-directory field, for patching.</param>
    /// <param name="padding">The bytes of padding that follow the directory, or zero; the directory gets an entry that holds them.</param>
    /// <returns>The offset of the directory.</returns>
    internal static int WriteDirectory(Stream output, List<TiffEntry> entries, int next, out int nextField, int padding = 0)
    {
        PadToWord(output);
        var offset = (int)output.Position;
        var seen = new HashSet<ushort>(entries.Count);
        var ordered = new List<TiffEntry>(entries.Count);
        foreach (var entry in entries)
        {
            if (seen.Add(entry.Tag))
            {
                ordered.Add(entry);
            }
        }

        var padded = padding > 0 && seen.Add(MetadataPadding.Tag);
        if (padded)
        {
            var paddingStart = offset + Word + ((ordered.Count + 1) * EntrySize) + DoubleWord;
            ordered.Add(new(MetadataPadding.Tag, TypeUndefined, (uint)padding, (uint)paddingStart));
        }

        ordered.Sort(static (left, right) => left.Tag.CompareTo(right.Tag));
        WriteUInt16(output, (ushort)ordered.Count);
        foreach (var entry in ordered)
        {
            WriteUInt16(output, entry.Tag);
            WriteUInt16(output, entry.Type);
            WriteUInt32(output, entry.Count);
            WriteUInt32(output, entry.Value);
        }

        nextField = (int)output.Position;
        WriteUInt32(output, (uint)next);
        if (padded)
        {
            output.Write(new byte[padding]);
        }

        return offset;
    }

    /// <summary>Stores a value inline or after the data written so far and returns its entry.</summary>
    /// <param name="output">The destination.</param>
    /// <param name="tag">The tag.</param>
    /// <param name="type">The field type.</param>
    /// <param name="count">The element count.</param>
    /// <param name="bytes">The little-endian value bytes.</param>
    /// <returns>The directory entry.</returns>
    internal static TiffEntry StoreValue(Stream output, ushort tag, ushort type, uint count, byte[] bytes)
    {
        if (bytes.Length <= DoubleWord)
        {
            Span<byte> inline = stackalloc byte[DoubleWord];
            bytes.CopyTo(inline);
            return new(tag, type, count, BinaryPrimitives.ReadUInt32LittleEndian(inline));
        }

        PadToWord(output);
        var offset = (uint)output.Position;
        output.Write(bytes);
        return new(tag, type, count, offset);
    }

    /// <summary>Encodes a stored value as a little-endian TIFF field.</summary>
    /// <param name="value">The stored value.</param>
    /// <param name="field">The field type, element count and value bytes.</param>
    /// <returns>Whether the value has a TIFF representation.</returns>
    internal static bool TryEncode(object value, out (ushort Type, uint Count, byte[] Bytes) field)
    {
        field = default;
        if (!Encoders.TryGetValue(value.GetType(), out var encode))
        {
            return false;
        }

        field = encode(value);
        return field.Count != 0;
    }

    /// <summary>Encodes SBYTE values.</summary>
    /// <param name="values">The values.</param>
    /// <returns>The field.</returns>
    private static (ushort Type, uint Count, byte[] Bytes) EncodeSignedBytes(sbyte[] values) =>
        (TypeSignedByte, (uint)values.Length, Array.ConvertAll(values, static item => unchecked((byte)item)));

    /// <summary>Encodes a string as an ASCII field with a terminating NUL.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The field.</returns>
    private static (ushort Type, uint Count, byte[] Bytes) EncodeAscii(string text)
    {
        var bytes = new byte[Encoding.UTF8.GetByteCount(text) + 1];
        _ = Encoding.UTF8.GetBytes(text, bytes);
        return (TypeAscii, (uint)bytes.Length, bytes);
    }

    /// <summary>Encodes an opaque blob as an UNDEFINED field.</summary>
    /// <param name="blob">The blob.</param>
    /// <returns>The field.</returns>
    private static (ushort Type, uint Count, byte[] Bytes) EncodeBlob(BitmapMetadataBlob blob)
    {
        var bytes = blob.InternalGetBlobValue();
        return (TypeUndefined, (uint)bytes.Length, bytes);
    }

    /// <summary>Encodes numeric elements of a fixed width in little-endian order.</summary>
    /// <param name="type">The field type.</param>
    /// <param name="width">The width of one element in bytes.</param>
    /// <param name="bits">The bit patterns of the elements.</param>
    /// <returns>The field.</returns>
    private static (ushort Type, uint Count, byte[] Bytes) Numbers(ushort type, int width, ulong[] bits)
    {
        var bytes = new byte[bits.Length * width];
        Span<byte> pattern = stackalloc byte[QuadWord];
        for (var i = 0; i < bits.Length; i++)
        {
            BinaryPrimitives.WriteUInt64LittleEndian(pattern, bits[i]);
            pattern[..width].CopyTo(bytes.AsSpan(i * width));
        }

        return (type, (uint)bits.Length, bytes);
    }

    /// <summary>Stores a value and adds its entry when the value has a TIFF representation.</summary>
    /// <param name="entries">The directory entries.</param>
    /// <param name="output">The destination.</param>
    /// <param name="tag">The tag.</param>
    /// <param name="value">The stored value.</param>
    private static void AddValue(List<TiffEntry> entries, Stream output, ushort tag, object value)
    {
        if (tag == UserCommentTag && value is string comment)
        {
            var body = Encoding.Unicode.GetBytes(comment);
            entries.Add(StoreValue(output, tag, TypeUndefined, (uint)(body.Length + UnicodeCode.Length), [.. UnicodeCode, .. body]));
            return;
        }

        if (!Encoders.TryGetValue(value.GetType(), out var encode))
        {
            return;
        }

        var (type, count, bytes) = encode(value);
        if (count == 0)
        {
            return;
        }

        entries.Add(StoreValue(output, tag, type, count, bytes));
    }

    /// <summary>Writes a sub-directory and adds its pointer entry.</summary>
    /// <param name="entries">The entries of the parent directory.</param>
    /// <param name="output">The destination.</param>
    /// <param name="name">The block name.</param>
    /// <param name="child">The sub-directory block.</param>
    private static void AddSubDirectory(List<TiffEntry> entries, Stream output, string name, MetadataNode child)
    {
        var tag = PointerTag(name);
        if (tag == 0)
        {
            return;
        }

        var offset = WriteDirectory(output, Prepare(child, output, []), 0, out _, MetadataPadding.Of(child));
        entries.Add(new(tag, TypeLong, 1, (uint)offset));
    }

    /// <summary>Gets the pointer tag of a sub-directory block.</summary>
    /// <param name="name">The block name.</param>
    /// <returns>The tag, or zero when the block is not a sub-directory.</returns>
    private static ushort PointerTag(string name) => name switch
    {
        "exif" => ExifPointerTag,
        "gps" => GpsPointerTag,
        "interop" => InteropPointerTag,
        _ => 0,
    };

    /// <summary>Parses a <c>{ushort=n}</c> item key.</summary>
    /// <param name="key">The item key.</param>
    /// <param name="tag">The tag.</param>
    /// <returns>Whether the key addresses a directory tag.</returns>
    private static bool TryGetTag(string key, out ushort tag)
    {
        tag = 0;
        return key.StartsWith(TagPrefix, StringComparison.Ordinal) && key.EndsWith('}')
            && ushort.TryParse(key.AsSpan(TagPrefix.Length, key.Length - TagPrefix.Length - 1), NumberStyles.None, CultureInfo.InvariantCulture, out tag);
    }

    /// <summary>Converts a numeric value to its bit pattern.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The bit pattern; floating-point values use their IEEE representation and signed values are sign-extended.</returns>
    private static ulong ToBits(object value) => value switch
    {
        float single => BitConverter.SingleToUInt32Bits(single),
        double number => BitConverter.DoubleToUInt64Bits(number),
        short number => unchecked((ulong)number),
        int number => unchecked((ulong)number),
        long number => unchecked((ulong)number),
        ushort number => number,
        uint number => number,
        ulong number => number,
        _ => 0,
    };

    /// <summary>Converts every element of a numeric array to its bit pattern.</summary>
    /// <param name="array">The array.</param>
    /// <returns>The bit patterns.</returns>
    private static ulong[] ToBits(Array array)
    {
        var result = new ulong[array.Length];
        var index = 0;
        foreach (var item in array)
        {
            result[index] = ToBits(item!);
            index++;
        }

        return result;
    }

    /// <summary>Pads the stream to a word boundary.</summary>
    /// <param name="output">The destination.</param>
    private static void PadToWord(Stream output)
    {
        if ((output.Position & 1) == 0)
        {
            return;
        }

        output.WriteByte(0);
    }

    /// <summary>Writes a little-endian 16-bit value.</summary>
    /// <param name="output">The destination.</param>
    /// <param name="value">The value.</param>
    private static void WriteUInt16(Stream output, ushort value)
    {
        Span<byte> bytes = stackalloc byte[Word];
        BinaryPrimitives.WriteUInt16LittleEndian(bytes, value);
        output.Write(bytes);
    }

    /// <summary>Writes a little-endian 32-bit value.</summary>
    /// <param name="output">The destination.</param>
    /// <param name="value">The value.</param>
    private static void WriteUInt32(Stream output, uint value)
    {
        Span<byte> bytes = stackalloc byte[DoubleWord];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
        output.Write(bytes);
    }
}
