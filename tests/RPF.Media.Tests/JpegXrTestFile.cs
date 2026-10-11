// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace RPF.Media.Tests;

/// <summary>Edits the image file directories of a JPEG XR file: renames entries, adds entries and chains a second image.</summary>
internal static class JpegXrTestFile
{
    /// <summary>The position of the offset of the first directory in the file header.</summary>
    private const int FirstDirectoryPosition = 4;

    /// <summary>The size of a directory entry.</summary>
    private const int EntrySize = 12;

    /// <summary>The size of the entry count of a directory.</summary>
    private const int CountSize = 2;

    /// <summary>The position of the field type in an entry.</summary>
    private const int TypePosition = 2;

    /// <summary>The position of the value count in an entry.</summary>
    private const int CountPosition = 4;

    /// <summary>The position of the value or value offset in an entry.</summary>
    private const int ValuePosition = 8;

    /// <summary>The largest value stored in the entry itself.</summary>
    private const int InlineSize = 4;

    /// <summary>The tag of the image offset, whose value is an offset whatever its size.</summary>
    private const ushort ImageOffsetTag = 0xBCC0;

    /// <summary>The tag of the alpha offset, whose value is an offset whatever its size.</summary>
    private const ushort AlphaOffsetTag = 0xBCC2;

    /// <summary>The SHORT field type.</summary>
    private const ushort ShortType = 3;

    /// <summary>The LONG field type.</summary>
    private const ushort LongType = 4;

    /// <summary>The RATIONAL field type.</summary>
    private const ushort RationalType = 5;

    /// <summary>The SSHORT field type.</summary>
    private const ushort SignedShortType = 8;

    /// <summary>The SLONG field type.</summary>
    private const ushort SignedLongType = 9;

    /// <summary>The SRATIONAL field type.</summary>
    private const ushort SignedRationalType = 10;

    /// <summary>The FLOAT field type.</summary>
    private const ushort FloatType = 11;

    /// <summary>The DOUBLE field type.</summary>
    private const ushort DoubleType = 12;

    /// <summary>Changes the tag of an entry of the first directory.</summary>
    /// <param name="file">The file, changed in place.</param>
    /// <param name="tag">The tag to change.</param>
    /// <param name="replacement">The new tag.</param>
    internal static void RenameTag(byte[] file, ushort tag, ushort replacement)
    {
        var directory = (int)BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(FirstDirectoryPosition));
        var count = BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(directory));
        for (var i = 0; i < count; i++)
        {
            var entry = file.AsSpan(directory + CountSize + (i * EntrySize));
            if (BinaryPrimitives.ReadUInt16LittleEndian(entry) == tag)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(entry, replacement);
            }
        }
    }

    /// <summary>Rewrites the first directory at the end of the file with extra entries whose values follow it.</summary>
    /// <param name="file">The file.</param>
    /// <param name="entries">The tag, field type and value bytes of each extra entry.</param>
    /// <returns>The new file.</returns>
    internal static byte[] WithEntries(byte[] file, params (ushort Tag, ushort Type, byte[] Value)[] entries)
    {
        var directory = (int)BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(FirstDirectoryPosition));
        var output = new List<byte>(file);
        var start = output.Count + (output.Count & 1);
        var rows = ReadEntries(file, directory, 0);
        var values = new List<byte>();
        var count = rows.Count + entries.Length;
        var valueStart = start + CountSize + (count * EntrySize) + sizeof(uint);
        foreach (var (tag, type, value) in entries)
        {
            var row = new byte[EntrySize];
            BinaryPrimitives.WriteUInt16LittleEndian(row, tag);
            BinaryPrimitives.WriteUInt16LittleEndian(row.AsSpan(TypePosition), type);
            BinaryPrimitives.WriteUInt32LittleEndian(row.AsSpan(CountPosition), (uint)value.Length);
            if (value.Length <= InlineSize)
            {
                value.CopyTo(row, ValuePosition);
            }
            else
            {
                BinaryPrimitives.WriteUInt32LittleEndian(row.AsSpan(ValuePosition), (uint)(valueStart + values.Count));
                values.AddRange(value);
                if ((values.Count & 1) != 0)
                {
                    values.Add(0);
                }
            }

            rows.Add(row);
        }

        rows.Sort(static (left, right) => BinaryPrimitives.ReadUInt16LittleEndian(left).CompareTo(BinaryPrimitives.ReadUInt16LittleEndian(right)));
        AppendDirectory(output, rows, 0);
        output.AddRange(values);
        var result = output.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(FirstDirectoryPosition), (uint)start);
        return result;
    }

    /// <summary>Appends a second file and links a copy of its directory, with offsets moved, after the directory of the first.</summary>
    /// <param name="first">The first file.</param>
    /// <param name="second">The second file.</param>
    /// <returns>The file with two images.</returns>
    internal static byte[] WithSecondImage(byte[] first, byte[] second)
    {
        var output = new List<byte>(first);
        if ((output.Count & 1) != 0)
        {
            output.Add(0);
        }

        var shift = output.Count;
        output.AddRange(second);
        if ((output.Count & 1) != 0)
        {
            output.Add(0);
        }

        var secondDirectory = (int)BinaryPrimitives.ReadUInt32LittleEndian(second.AsSpan(FirstDirectoryPosition));
        var rows = ReadEntries(second, secondDirectory, shift);
        var start = output.Count;
        AppendDirectory(output, rows, 0);
        var result = output.ToArray();
        var firstDirectory = (int)BinaryPrimitives.ReadUInt32LittleEndian(first.AsSpan(FirstDirectoryPosition));
        var firstCount = BinaryPrimitives.ReadUInt16LittleEndian(first.AsSpan(firstDirectory));
        BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(firstDirectory + CountSize + (firstCount * EntrySize)), (uint)start);
        return result;
    }

    /// <summary>Reads the entries of a directory, moving the offsets they hold.</summary>
    /// <param name="file">The file.</param>
    /// <param name="directory">The offset of the directory.</param>
    /// <param name="shift">The amount added to every offset.</param>
    /// <returns>The entries.</returns>
    private static List<byte[]> ReadEntries(byte[] file, int directory, int shift)
    {
        var count = BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(directory));
        var rows = new List<byte[]>(count);
        for (var i = 0; i < count; i++)
        {
            var row = file.AsSpan(directory + CountSize + (i * EntrySize), EntrySize).ToArray();
            var tag = BinaryPrimitives.ReadUInt16LittleEndian(row);
            var size = ElementSize(BinaryPrimitives.ReadUInt16LittleEndian(row.AsSpan(TypePosition))) * BinaryPrimitives.ReadUInt32LittleEndian(row.AsSpan(CountPosition));
            if (shift != 0 && (size > InlineSize || tag is ImageOffsetTag or AlphaOffsetTag))
            {
                var value = BinaryPrimitives.ReadUInt32LittleEndian(row.AsSpan(ValuePosition));
                BinaryPrimitives.WriteUInt32LittleEndian(row.AsSpan(ValuePosition), (uint)(value + shift));
            }

            rows.Add(row);
        }

        return rows;
    }

    /// <summary>Appends a directory.</summary>
    /// <param name="output">The file being built.</param>
    /// <param name="rows">The entries.</param>
    /// <param name="next">The offset of the next directory.</param>
    private static void AppendDirectory(List<byte> output, List<byte[]> rows, uint next)
    {
        if ((output.Count & 1) != 0)
        {
            output.Add(0);
        }

        var count = new byte[CountSize];
        BinaryPrimitives.WriteUInt16LittleEndian(count, (ushort)rows.Count);
        output.AddRange(count);
        foreach (var row in rows)
        {
            output.AddRange(row);
        }

        var link = new byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32LittleEndian(link, next);
        output.AddRange(link);
    }

    /// <summary>Returns the size of one value of a field type.</summary>
    /// <param name="type">The field type.</param>
    /// <returns>The size in bytes.</returns>
    private static uint ElementSize(ushort type) => type switch
    {
        ShortType or SignedShortType => sizeof(ushort),
        LongType or SignedLongType or FloatType => sizeof(uint),
        RationalType or SignedRationalType or DoubleType => sizeof(ulong),
        _ => 1,
    };
}
