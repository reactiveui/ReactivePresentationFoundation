// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Rewrites the entries of TIFF directories inside a copy of the file, reusing the space of the existing values.</summary>
/// <param name="file">The file bytes that are edited.</param>
/// <param name="bigEndian">Whether the file is big-endian.</param>
internal sealed class TiffDirectoryPatch(byte[] file, bool bigEndian)
{
    /// <summary>The size of the TIFF header.</summary>
    private const int HeaderSize = 8;

    /// <summary>The size of one directory entry.</summary>
    private const int EntrySize = 12;

    /// <summary>The size of the inline value field.</summary>
    private const int InlineSize = 4;

    /// <summary>The offset of the field type within a directory entry.</summary>
    private const int TypeOffset = 2;

    /// <summary>The offset of the element count within a directory entry.</summary>
    private const int CountOffset = 4;

    /// <summary>The offset of the value field within a directory entry.</summary>
    private const int ValueOffset = 8;

    /// <summary>The maximum depth of nested directories.</summary>
    private const int MaxDepth = 3;

    /// <summary>The RATIONAL field type.</summary>
    private const ushort TypeRational = 5;

    /// <summary>The SRATIONAL field type.</summary>
    private const ushort TypeSignedRational = 10;

    /// <summary>The tag that points at the EXIF directory.</summary>
    private const ushort ExifPointerTag = 0x8769;

    /// <summary>The tag that points at the GPS directory.</summary>
    private const ushort GpsPointerTag = 0x8825;

    /// <summary>The tag that points at the interoperability directory.</summary>
    private const ushort InteropPointerTag = 0xA005;

    /// <summary>The tag of the XMP packet.</summary>
    private const ushort XmpTag = 700;

    /// <summary>The tag of the IPTC-NAA records.</summary>
    private const ushort IptcTag = 33_723;

    /// <summary>The size of a 32-bit unit.</summary>
    private const int Unit32 = 4;

    /// <summary>The size of a 16-bit unit.</summary>
    private const int Unit16 = 2;

    /// <summary>Rewrites a directory and its sub-directories.</summary>
    /// <param name="offset">The offset of the directory.</param>
    /// <param name="before">The block read from the original file.</param>
    /// <param name="after">The edited block.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <returns>Whether every change fits the existing space.</returns>
    internal bool Patch(uint offset, MetadataNode before, MetadataNode after, int depth)
    {
        if (offset < HeaderSize || offset > file.Length - Unit16)
        {
            return false;
        }

        var count = Math.Min(TiffIfdReader.ReadUInt16(file, (int)offset, bigEndian), (file.Length - (int)offset - Unit16) / EntrySize);
        var entries = (int)offset + Unit16;
        var kept = new List<byte[]>(count);
        for (var i = 0; i < count; i++)
        {
            var entry = file.AsSpan(entries + (i * EntrySize), EntrySize).ToArray();
            if (!PatchEntry(entry, before, after, depth, out var drop))
            {
                return false;
            }

            if (!drop)
            {
                kept.Add(entry);
            }
        }

        WriteDirectory(entries, count, kept);
        return true;
    }

    /// <summary>Gets the number of bytes between swapped units for a field type.</summary>
    /// <param name="type">The field type.</param>
    /// <param name="width">The size of one element.</param>
    /// <returns>The size of the byte-order unit.</returns>
    private static int SwapUnit(ushort type, int width) => type is TypeRational or TypeSignedRational ? Unit32 : width;

    /// <summary>Serializes an XMP packet so that it fills a given capacity.</summary>
    /// <param name="packet">The packet block.</param>
    /// <param name="capacity">The available bytes.</param>
    /// <returns>The packet, or null when it does not fit.</returns>
    private static byte[]? XmpBytes(MetadataNode packet, int capacity)
    {
        var bare = XmpMetadataWriter.Write(packet, 0);
        return bare.Length > capacity ? null : XmpMetadataWriter.Write(packet, capacity - bare.Length);
    }

    /// <summary>Gets the tag that stores a packet block.</summary>
    /// <param name="tag">The tag.</param>
    /// <returns>The block name, or null when the tag does not hold a packet.</returns>
    private static string? PacketName(ushort tag) => tag switch
    {
        XmpTag => "xmp",
        IptcTag => "iptc",
        _ => null,
    };

    /// <summary>Gets the name of the sub-directory a pointer tag refers to.</summary>
    /// <param name="tag">The tag.</param>
    /// <returns>The block name, or null.</returns>
    private static string? PointerName(ushort tag) => tag switch
    {
        ExifPointerTag => "exif",
        GpsPointerTag => "gps",
        InteropPointerTag => "interop",
        _ => null,
    };

    /// <summary>Stores bytes in the inline value field.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="bytes">The bytes, at most four.</param>
    /// <returns>Always true.</returns>
    private static bool StoreInline(byte[] entry, byte[] bytes)
    {
        entry.AsSpan(ValueOffset, InlineSize).Clear();
        bytes.CopyTo(entry, ValueOffset);
        return true;
    }

    /// <summary>Writes the surviving entries over the directory and zeroes the freed space.</summary>
    /// <param name="entries">The position of the first entry.</param>
    /// <param name="oldCount">The original number of entries.</param>
    /// <param name="kept">The entries to keep.</param>
    private void WriteDirectory(int entries, int oldCount, List<byte[]> kept)
    {
        var oldNext = entries + (oldCount * EntrySize);
        var nextValue = oldNext <= file.Length - Unit32 ? file.AsSpan(oldNext, Unit32).ToArray() : [];
        var position = entries;
        foreach (var entry in kept)
        {
            entry.CopyTo(file, position);
            position += EntrySize;
        }

        if (kept.Count == oldCount)
        {
            return;
        }

        file.AsSpan(position, Math.Min(oldNext + nextValue.Length, file.Length) - position).Clear();
        nextValue.CopyTo(file, position);
        WriteUInt16(entries - Unit16, (ushort)kept.Count);
    }

    /// <summary>Rewrites one entry.</summary>
    /// <param name="entry">The entry bytes, modified when the value changes.</param>
    /// <param name="before">The block read from the original file.</param>
    /// <param name="after">The edited block.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="drop">Whether the entry has to be removed from the directory.</param>
    /// <returns>Whether the change fits the existing space.</returns>
    private bool PatchEntry(byte[] entry, MetadataNode before, MetadataNode after, int depth, out bool drop)
    {
        drop = false;
        var tag = TiffIfdReader.ReadUInt16(entry, 0, bigEndian);
        if (PointerName(tag) is { } directory)
        {
            return PatchDirectory(entry, directory, before, after, depth, out drop);
        }

        if (PacketName(tag) is { } packet && before.Values.GetValueOrDefault(packet) is MetadataNode packetBefore)
        {
            return PatchPacket(entry, packet, packetBefore, after, out drop);
        }

        var key = MetadataNode.ItemKey("ushort", tag);
        if (!before.Values.TryGetValue(key, out var oldValue))
        {
            return true;
        }

        if (!after.Values.TryGetValue(key, out var newValue))
        {
            drop = true;
            return true;
        }

        return MetadataEquality.AreEqual(oldValue, newValue) || PatchValue(entry, newValue);
    }

    /// <summary>Rewrites a sub-directory.</summary>
    /// <param name="entry">The pointer entry.</param>
    /// <param name="name">The block name.</param>
    /// <param name="before">The parent block read from the original file.</param>
    /// <param name="after">The edited parent block.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="drop">Whether the pointer has to be removed.</param>
    /// <returns>Whether the change fits.</returns>
    private bool PatchDirectory(byte[] entry, string name, MetadataNode before, MetadataNode after, int depth, out bool drop)
    {
        drop = false;
        if (before.Values.GetValueOrDefault(name) is not MetadataNode childBefore || depth >= MaxDepth)
        {
            return true;
        }

        if (after.Values.GetValueOrDefault(name) is not MetadataNode childAfter)
        {
            drop = true;
            return true;
        }

        return Patch(TiffIfdReader.ReadUInt32(entry, ValueOffset, bigEndian), childBefore, childAfter, depth + 1);
    }

    /// <summary>Rewrites an XMP or IPTC packet in the space of the tag.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="name">The block name.</param>
    /// <param name="before">The packet block read from the original file.</param>
    /// <param name="after">The edited parent block.</param>
    /// <param name="drop">Whether the entry has to be removed.</param>
    /// <returns>Whether the packet fits.</returns>
    private bool PatchPacket(byte[] entry, string name, MetadataNode before, MetadataNode after, out bool drop)
    {
        drop = false;
        if (after.Values.GetValueOrDefault(name) is not MetadataNode packet)
        {
            drop = true;
            return true;
        }

        if (MetadataEquality.NodesEqual(before, packet))
        {
            return true;
        }

        var capacity = (int)TiffIfdReader.ReadUInt32(entry, CountOffset, bigEndian) * Math.Max(1, TiffIfdReader.ElementSize(TiffIfdReader.ReadUInt16(entry, TypeOffset, bigEndian)));
        var bytes = name == "xmp" ? XmpBytes(packet, capacity) : IptcMetadataWriter.Write(packet);
        if (bytes is null || bytes.Length > capacity)
        {
            return false;
        }

        var padded = new byte[capacity];
        bytes.CopyTo(padded, 0);
        return StoreValue(entry, padded);
    }

    /// <summary>Replaces the value of an entry with a value of another type when it fits.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Whether the value fits the space of the old one.</returns>
    private bool PatchValue(byte[] entry, object value)
    {
        if (!TiffIfdWriter.TryEncode(value, out var field))
        {
            return false;
        }

        var bytes = field.Bytes;
        var width = TiffIfdReader.ElementSize(field.Type);
        var unit = SwapUnit(field.Type, width);
        if (bigEndian && unit > 1)
        {
            for (var i = 0; i + unit <= bytes.Length; i += unit)
            {
                Array.Reverse(bytes, i, unit);
            }
        }

        var oldSize = TiffIfdReader.ElementSize(TiffIfdReader.ReadUInt16(entry, TypeOffset, bigEndian)) * (long)TiffIfdReader.ReadUInt32(entry, CountOffset, bigEndian);
        var space = oldSize > InlineSize ? oldSize : InlineSize;
        if (bytes.Length > space)
        {
            return false;
        }

        WriteUInt16(entry, TypeOffset, field.Type);
        WriteUInt32(entry, CountOffset, field.Count);
        return bytes.Length <= InlineSize ? StoreInline(entry, bytes) : StoreExternal(entry, bytes, (int)oldSize);
    }

    /// <summary>Stores bytes of an unchanged size in the inline field or at the old external location.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="bytes">The bytes.</param>
    /// <returns>Whether the location is inside the file.</returns>
    private bool StoreValue(byte[] entry, byte[] bytes) =>
        bytes.Length <= InlineSize ? StoreInline(entry, bytes) : StoreExternal(entry, bytes, bytes.Length);

    /// <summary>Stores bytes at the external location of the entry and clears the rest of the old space.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="bytes">The bytes.</param>
    /// <param name="oldSize">The size of the old value.</param>
    /// <returns>Whether the location is inside the file.</returns>
    private bool StoreExternal(byte[] entry, byte[] bytes, int oldSize)
    {
        var location = TiffIfdReader.ReadUInt32(entry, ValueOffset, bigEndian);
        var size = Math.Max(oldSize, bytes.Length);
        if (oldSize <= InlineSize || location > file.Length || size > file.Length - location)
        {
            return false;
        }

        file.AsSpan((int)location, size).Clear();
        bytes.CopyTo(file, (int)location);
        return true;
    }

    /// <summary>Writes a 16-bit value into an entry or the file.</summary>
    /// <param name="entry">The destination.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="value">The value.</param>
    private void WriteUInt16(byte[] entry, int offset, ushort value)
    {
        if (bigEndian)
        {
            BinaryPrimitives.WriteUInt16BigEndian(entry.AsSpan(offset), value);
        }
        else
        {
            BinaryPrimitives.WriteUInt16LittleEndian(entry.AsSpan(offset), value);
        }
    }

    /// <summary>Writes a 16-bit value into the file.</summary>
    /// <param name="offset">The offset.</param>
    /// <param name="value">The value.</param>
    private void WriteUInt16(int offset, ushort value) => WriteUInt16(file, offset, value);

    /// <summary>Writes a 32-bit value into an entry.</summary>
    /// <param name="entry">The destination.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="value">The value.</param>
    private void WriteUInt32(byte[] entry, int offset, uint value)
    {
        if (bigEndian)
        {
            BinaryPrimitives.WriteUInt32BigEndian(entry.AsSpan(offset), value);
        }
        else
        {
            BinaryPrimitives.WriteUInt32LittleEndian(entry.AsSpan(offset), value);
        }
    }
}
