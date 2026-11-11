// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;

namespace RPF.Wpf.Skia;

/// <summary>Validates nested type-13 TIFF directories read by WPF during JPEG loading.</summary>
internal static class ExifNestedIfdValidator
{
    /// <summary>The TIFF directory entry size.</summary>
    private const int EntrySize = 12;

    /// <summary>The TIFF type representing an IFD pointer.</summary>
    private const ushort IfdType = 13;

    /// <summary>The TIFF type field offset.</summary>
    private const int TypeOffset = 2;

    /// <summary>The TIFF count field offset.</summary>
    private const int CountOffset = 4;

    /// <summary>The TIFF value field offset.</summary>
    private const int ValueOffset = 8;

    /// <summary>The minimum remaining bytes for a readable nested pointer.</summary>
    private const int MinimumDirectoryBytes = 4;

    /// <summary>The size of a TIFF header.</summary>
    private const int TiffHeaderSize = 8;

    /// <summary>Validates unrelated type-13 fields and overflow before thumbnail lookups.</summary>
    /// <param name="tiff">The TIFF payload.</param>
    /// <param name="littleEndian">Whether fields are little endian.</param>
    /// <param name="first">The first entry offset.</param>
    /// <param name="count">The number of entries.</param>
    internal static void ValidateUnrelated(ReadOnlySpan<byte> tiff, bool littleEndian, int first, int count)
    {
        var seen = new HashSet<ushort>();
        for (int i = 0; i < count; i++)
        {
            var entry = tiff.Slice(first + (i * EntrySize), EntrySize);
            ushort tag = Read16(entry, littleEndian);
            if (Read16(entry[TypeOffset..], littleEndian) == IfdType)
            {
                CheckCountOverflow(entry, littleEndian);
                if (tag is not (0x0103 or 0x0201 or 0x0202) && seen.Add(tag))
                {
                    ValidateEntry(tiff, entry, littleEndian);
                }
            }
            else
            {
                _ = seen.Add(tag);
            }
        }
    }

    /// <summary>Tests whether an IFD entry points to readable TIFF bytes.</summary>
    /// <param name="tiff">The TIFF payload.</param>
    /// <param name="entry">The directory entry.</param>
    /// <param name="littleEndian">Whether fields are little endian.</param>
    /// <returns>Whether the entry refers to an accessible nested directory.</returns>
    internal static bool IsReadable(ReadOnlySpan<byte> tiff, ReadOnlySpan<byte> entry, bool littleEndian)
    {
        uint offset = Read32(entry[ValueOffset..], littleEndian);
        if (offset < TiffHeaderSize || tiff.Length < MinimumDirectoryBytes || offset > (uint)(tiff.Length - MinimumDirectoryBytes))
        {
            return false;
        }

        uint count = Read32(entry[CountOffset..], littleEndian);
        return count <= 1 || ((ulong)count * sizeof(uint)) <= (uint)tiff.Length - offset;
    }

    /// <summary>Validates the nested metadata referenced by an IFD entry.</summary>
    /// <param name="tiff">The TIFF payload.</param>
    /// <param name="entry">The IFD entry.</param>
    /// <param name="littleEndian">Whether fields are little endian.</param>
    internal static void ValidateEntry(ReadOnlySpan<byte> tiff, ReadOnlySpan<byte> entry, bool littleEndian)
    {
        CheckCountOverflow(entry, littleEndian);
        uint count = Read32(entry[CountOffset..], littleEndian);
        if (count == 0 || !IsReadable(tiff, entry, littleEndian))
        {
            return;
        }

        if (count != 1)
        {
            throw new FileFormatException("The nested EXIF directory field has an invalid count.");
        }

        var pending = new Stack<(int[] Entries, int Next, uint Offset)>();
        var active = new HashSet<uint>();
        var complete = new HashSet<uint>();
        uint root = Read32(entry[ValueOffset..], littleEndian);
        _ = active.Add(root);
        pending.Push(ReadDirectory(tiff, root, littleEndian));
        while (pending.TryPop(out var directory))
        {
            if (directory.Next >= directory.Entries.Length)
            {
                _ = active.Remove(directory.Offset);
                _ = complete.Add(directory.Offset);
                continue;
            }

            var item = tiff.Slice(directory.Entries[directory.Next], EntrySize);
            pending.Push((directory.Entries, directory.Next + 1, directory.Offset));
            if (Read16(item[TypeOffset..], littleEndian) == IfdType && TryGetChild(tiff, item, littleEndian, out uint child))
            {
                PushChild(tiff, child, littleEndian, pending, active, complete);
            }
        }
    }

    /// <summary>Reads the bounds of one nested directory.</summary>
    /// <param name="tiff">The TIFF bytes.</param>
    /// <param name="offset">The directory offset.</param>
    /// <param name="littleEndian">Whether fields are little endian.</param>
    /// <returns>The entry offsets in tag order, the next index, and the directory offset.</returns>
    private static (int[] Entries, int Next, uint Offset) ReadDirectory(ReadOnlySpan<byte> tiff, uint offset, bool littleEndian)
    {
        const int CountSize = 2;
        int position = (int)offset;
        int count = Read16(tiff[position..], littleEndian);
        int first = position + CountSize;
        if ((long)count * EntrySize > tiff.Length - first)
        {
            throw new ArgumentException("The nested EXIF directory is incomplete.");
        }

        var entries = new (ushort Tag, int Position)[count];
        for (int i = 0; i < count; i++)
        {
            int entry = first + (i * EntrySize);
            entries[i] = (Read16(tiff[entry..], littleEndian), entry);
        }

        Array.Sort(entries);
        return (Array.ConvertAll(entries, static entry => entry.Position), 0, offset);
    }

    /// <summary>Adds a child directory unless it was already validated.</summary>
    /// <param name="tiff">The TIFF bytes.</param>
    /// <param name="offset">The child directory offset.</param>
    /// <param name="littleEndian">Whether fields are little endian.</param>
    /// <param name="pending">The pending directory frames.</param>
    /// <param name="active">The active ancestor offsets.</param>
    /// <param name="complete">The fully validated offsets.</param>
    private static void PushChild(ReadOnlySpan<byte> tiff, uint offset, bool littleEndian, Stack<(int[] Entries, int Next, uint Offset)> pending, HashSet<uint> active, HashSet<uint> complete)
    {
        if (active.Contains(offset))
        {
            throw new FileFormatException("The nested EXIF directories contain a cycle.");
        }

        if (complete.Contains(offset))
        {
            return;
        }

        _ = active.Add(offset);
        pending.Push(ReadDirectory(tiff, offset, littleEndian));
    }

    /// <summary>Gets a readable nested entry's directory offset.</summary>
    /// <param name="tiff">The TIFF bytes.</param>
    /// <param name="entry">The directory entry.</param>
    /// <param name="littleEndian">Whether fields are little endian.</param>
    /// <param name="offset">The nested directory offset.</param>
    /// <returns>Whether a readable nested directory was found.</returns>
    private static bool TryGetChild(ReadOnlySpan<byte> tiff, ReadOnlySpan<byte> entry, bool littleEndian, out uint offset)
    {
        offset = 0;
        CheckCountOverflow(entry, littleEndian);
        uint count = Read32(entry[CountOffset..], littleEndian);
        if (count == 0 || !IsReadable(tiff, entry, littleEndian))
        {
            return false;
        }

        if (count != 1)
        {
            throw new FileFormatException("The nested EXIF directory field has an invalid count.");
        }

        offset = Read32(entry[ValueOffset..], littleEndian);
        return true;
    }

    /// <summary>Checks the observed big-endian count overflow.</summary>
    /// <param name="entry">The directory entry.</param>
    /// <param name="littleEndian">Whether fields are little endian.</param>
    private static void CheckCountOverflow(ReadOnlySpan<byte> entry, bool littleEndian)
    {
        if (littleEndian || Read32(entry[CountOffset..], littleEndian) <= uint.MaxValue / sizeof(uint))
        {
            return;
        }

        throw new OverflowException("The nested EXIF directory count overflows.");
    }

    /// <summary>Reads a TIFF unsigned short.</summary>
    /// <param name="bytes">The input bytes.</param>
    /// <param name="littleEndian">Whether fields are little endian.</param>
    /// <returns>The value.</returns>
    private static ushort Read16(ReadOnlySpan<byte> bytes, bool littleEndian) => littleEndian
        ? BinaryPrimitives.ReadUInt16LittleEndian(bytes)
        : BinaryPrimitives.ReadUInt16BigEndian(bytes);

    /// <summary>Reads a TIFF unsigned integer.</summary>
    /// <param name="bytes">The input bytes.</param>
    /// <param name="littleEndian">Whether fields are little endian.</param>
    /// <returns>The value.</returns>
    private static uint Read32(ReadOnlySpan<byte> bytes, bool littleEndian) => littleEndian
        ? BinaryPrimitives.ReadUInt32LittleEndian(bytes)
        : BinaryPrimitives.ReadUInt32BigEndian(bytes);
}
