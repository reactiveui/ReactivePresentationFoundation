// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace RPF.Media.Tests;

/// <summary>Builds a TIFF image file directory from textual field specifications of the form <c>tag type value</c>.</summary>
internal sealed class BitmapMetadataTestIfd
{
    /// <summary>The size of a 16-bit value.</summary>
    private const int Word = sizeof(ushort);

    /// <summary>The size of a 32-bit value.</summary>
    private const int DoubleWord = sizeof(uint);

    /// <summary>The size of a 64-bit value.</summary>
    private const int QuadWord = sizeof(ulong);

    /// <summary>The size of a directory entry.</summary>
    private const int EntrySize = 12;

    /// <summary>The offset of the value field in an entry.</summary>
    private const int ValueOffset = 8;

    /// <summary>The offset of the count field in an entry.</summary>
    private const int CountOffset = 4;

    /// <summary>The number of bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The number of fields in a field specification.</summary>
    private const int SpecFields = 3;

    /// <summary>The LONG field type code.</summary>
    private const ushort LongType = 4;

    /// <summary>The field types by specification name, with their codes and element sizes.</summary>
    private static readonly Dictionary<string, (ushort Code, int Size)> Types = new(StringComparer.Ordinal)
    {
        ["byte"] = (0x01, 1),
        ["ascii"] = (0x02, 1),
        ["short"] = (0x03, Word),
        ["long"] = (LongType, DoubleWord),
        ["rational"] = (0x05, QuadWord),
        ["sbyte"] = (0x06, 1),
        ["undefined"] = (0x07, 1),
        ["sshort"] = (0x08, Word),
        ["slong"] = (0x09, DoubleWord),
        ["srational"] = (0x0A, QuadWord),
        ["float"] = (0x0B, DoubleWord),
        ["double"] = (0x0C, QuadWord),
        ["utf16"] = (0x01, 1),
    };

    /// <summary>The entries of this directory.</summary>
    private readonly List<(ushort Tag, ushort Type, uint Count, Func<bool, byte[]> Data, BitmapMetadataTestIfd? Child)> _entries = [];

    /// <summary>Writes a 16-bit value into a list.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="value">The value.</param>
    /// <param name="bigEndian">Whether to write big-endian.</param>
    internal static void PutUInt16(List<byte> buffer, int offset, ushort value, bool bigEndian)
    {
        Span<byte> bytes = stackalloc byte[Word];
        if (bigEndian)
        {
            BinaryPrimitives.WriteUInt16BigEndian(bytes, value);
        }
        else
        {
            BinaryPrimitives.WriteUInt16LittleEndian(bytes, value);
        }

        for (var i = 0; i < bytes.Length; i++)
        {
            buffer[offset + i] = bytes[i];
        }
    }

    /// <summary>Writes a 32-bit value into a list.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="value">The value.</param>
    /// <param name="bigEndian">Whether to write big-endian.</param>
    internal static void PutUInt32(IList<byte> buffer, int offset, uint value, bool bigEndian)
    {
        Span<byte> bytes = stackalloc byte[DoubleWord];
        if (bigEndian)
        {
            BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        }
        else
        {
            BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
        }

        for (var i = 0; i < bytes.Length; i++)
        {
            buffer[offset + i] = bytes[i];
        }
    }

    /// <summary>Adds a field.</summary>
    /// <param name="spec">The tag, type name and value, separated by spaces.</param>
    /// <returns>This directory.</returns>
    internal BitmapMetadataTestIfd Add(string spec)
    {
        var parts = spec.Split(' ', SpecFields);
        var tag = ushort.Parse(parts[0], CultureInfo.InvariantCulture);
        var (code, size) = Types[parts[1]];
        var value = parts[2];
        var count = (uint)(Encode(parts[1], size, value, false).Length / size);
        _entries.Add((tag, code, count, bigEndian => Encode(parts[1], size, value, bigEndian), null));
        return this;
    }

    /// <summary>Adds a sub-directory pointer.</summary>
    /// <param name="tag">The pointer tag.</param>
    /// <param name="child">The sub-directory.</param>
    /// <returns>This directory.</returns>
    internal BitmapMetadataTestIfd Child(string tag, BitmapMetadataTestIfd child)
    {
        _entries.Add((ushort.Parse(tag, CultureInfo.InvariantCulture), LongType, 1, static _ => new byte[DoubleWord], child));
        return this;
    }

    /// <summary>Writes the directory, its values and its sub-directories at the end of the buffer.</summary>
    /// <param name="buffer">The file buffer.</param>
    /// <param name="bigEndian">Whether to write big-endian.</param>
    /// <returns>The offset of the next-directory field.</returns>
    internal int Write(List<byte> buffer, bool bigEndian)
    {
        var start = buffer.Count;
        var ordered = _entries.ToArray();
        Array.Sort(ordered, static (left, right) => left.Tag.CompareTo(right.Tag));
        buffer.AddRange(new byte[Word + (ordered.Length * EntrySize) + DoubleWord]);
        PutUInt16(buffer, start, (ushort)ordered.Length, bigEndian);
        for (var i = 0; i < ordered.Length; i++)
        {
            WriteEntry(buffer, start + Word + (i * EntrySize), ordered[i], bigEndian);
        }

        return start + Word + (ordered.Length * EntrySize);
    }

    /// <summary>Writes one directory entry.</summary>
    /// <param name="buffer">The file buffer.</param>
    /// <param name="position">The entry position.</param>
    /// <param name="entry">The entry.</param>
    /// <param name="bigEndian">Whether to write big-endian.</param>
    private static void WriteEntry(
        List<byte> buffer,
        int position,
        (ushort Tag, ushort Type, uint Count, Func<bool, byte[]> Data, BitmapMetadataTestIfd? Child) entry,
        bool bigEndian)
    {
        PutUInt16(buffer, position, entry.Tag, bigEndian);
        PutUInt16(buffer, position + Word, entry.Type, bigEndian);
        PutUInt32(buffer, position + CountOffset, entry.Count, bigEndian);
        if (entry.Child is not null)
        {
            var childOffset = buffer.Count;
            _ = entry.Child.Write(buffer, bigEndian);
            PutUInt32(buffer, position + ValueOffset, (uint)childOffset, bigEndian);
            return;
        }

        var data = entry.Data(bigEndian);
        if (data.Length <= DoubleWord)
        {
            for (var i = 0; i < data.Length; i++)
            {
                buffer[position + ValueOffset + i] = data[i];
            }

            return;
        }

        PutUInt32(buffer, position + ValueOffset, (uint)buffer.Count, bigEndian);
        buffer.AddRange(data.Length % Word == 0 ? data : [.. data, 0x00]);
    }

    /// <summary>Encodes the value text of a field.</summary>
    /// <param name="type">The type name.</param>
    /// <param name="size">The element size.</param>
    /// <param name="value">The value text.</param>
    /// <param name="bigEndian">Whether to write big-endian.</param>
    /// <returns>The value bytes.</returns>
    private static byte[] Encode(string type, int size, string value, bool bigEndian)
    {
        if (type == "ascii")
        {
            return [.. Encoding.ASCII.GetBytes(value), 0];
        }

        if (type == "utf16")
        {
            return Encoding.Unicode.GetBytes($"{value}\0");
        }

        if (type == "undefined")
        {
            return Encoding.ASCII.GetBytes(value);
        }

        var items = value.Split(',');
        var result = new byte[items.Length * size];
        for (var i = 0; i < items.Length; i++)
        {
            WriteChunks(result.AsSpan(i * size, size), Parse(type, items[i]), bigEndian);
        }

        return result;
    }

    /// <summary>Parses one numeric element into the fixed-width fields it is stored in.</summary>
    /// <param name="type">The type name.</param>
    /// <param name="text">The element text.</param>
    /// <returns>The fields in storage order.</returns>
    private static (ulong Bits, int Width)[] Parse(string type, string text)
    {
        if (type is not ("rational" or "srational"))
        {
            return [ParseScalar(type, text)];
        }

        var invariant = CultureInfo.InvariantCulture;
        var parts = text.Split('/');
        var numerator = type == "srational" ? unchecked((uint)int.Parse(parts[0], invariant)) : uint.Parse(parts[0], invariant);
        return [(numerator, DoubleWord), (uint.Parse(parts[1], invariant), DoubleWord)];
    }

    /// <summary>Parses a non-rational numeric element.</summary>
    /// <param name="type">The type name.</param>
    /// <param name="text">The element text.</param>
    /// <returns>The bits and the width of the field.</returns>
    private static (ulong Bits, int Width) ParseScalar(string type, string text)
    {
        var invariant = CultureInfo.InvariantCulture;
        return type switch
        {
            "byte" => (byte.Parse(text, invariant), 1),
            "sbyte" => (unchecked((byte)sbyte.Parse(text, invariant)), 1),
            "short" => (ushort.Parse(text, invariant), Word),
            "sshort" => (unchecked((ushort)short.Parse(text, invariant)), Word),
            "long" => (uint.Parse(text, invariant), DoubleWord),
            "slong" => (unchecked((uint)int.Parse(text, invariant)), DoubleWord),
            "float" => (BitConverter.SingleToUInt32Bits(float.Parse(text, invariant)), DoubleWord),
            _ => (BitConverter.DoubleToUInt64Bits(double.Parse(text, invariant)), QuadWord),
        };
    }

    /// <summary>Writes fixed-width fields one after the other.</summary>
    /// <param name="destination">The destination.</param>
    /// <param name="chunks">The fields.</param>
    /// <param name="bigEndian">Whether to write big-endian.</param>
    private static void WriteChunks(Span<byte> destination, (ulong Bits, int Width)[] chunks, bool bigEndian)
    {
        var offset = 0;
        foreach (var (bits, width) in chunks)
        {
            for (var k = 0; k < width; k++)
            {
                destination[offset + (bigEndian ? width - 1 - k : k)] = (byte)(bits >> (k * BitsPerByte));
            }

            offset += width;
        }
    }
}
