// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Globalization;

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

        var added = new List<AddedEntry>();
        if (!TryCollectAdded(before, after, added))
        {
            return false;
        }

        if (added.Count == 0)
        {
            WriteDirectory(entries, count, kept);
            return true;
        }

        return Grow(entries, count, kept, added);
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

    /// <summary>Sums the bytes that new entries take from the padding: the entries and the values that do not fit them.</summary>
    /// <param name="added">The new entries.</param>
    /// <returns>The bytes.</returns>
    private static long SpaceNeeded(List<AddedEntry> added)
    {
        var needed = (long)added.Count * EntrySize;
        foreach (var item in added)
        {
            needed += item.Bytes.Length > InlineSize ? (item.Bytes.Length + 1) & ~1 : 0;
        }

        return needed;
    }

    /// <summary>Parses a <c>{ushort=n}</c> item key.</summary>
    /// <param name="key">The item key.</param>
    /// <param name="tag">The tag.</param>
    /// <returns>Whether the key addresses a directory tag.</returns>
    private static bool TryGetTag(string key, out ushort tag)
    {
        const string Prefix = "{ushort=";
        tag = 0;
        return key.StartsWith(Prefix, StringComparison.Ordinal) && key.EndsWith('}')
            && ushort.TryParse(key.AsSpan(Prefix.Length, key.Length - Prefix.Length - 1), NumberStyles.None, CultureInfo.InvariantCulture, out tag);
    }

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

        var bytes = FileOrder(field.Type, field.Bytes);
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

    /// <summary>Converts little-endian field bytes to the byte order of the file.</summary>
    /// <param name="type">The field type.</param>
    /// <param name="bytes">The little-endian bytes, which are changed.</param>
    /// <returns>The bytes in the byte order of the file.</returns>
    private byte[] FileOrder(ushort type, byte[] bytes)
    {
        var unit = SwapUnit(type, TiffIfdReader.ElementSize(type));
        if (!bigEndian || unit <= 1)
        {
            return bytes;
        }

        for (var i = 0; i + unit <= bytes.Length; i += unit)
        {
            Array.Reverse(bytes, i, unit);
        }

        return bytes;
    }

    /// <summary>Collects the items that the edited block has and the original block did not have.</summary>
    /// <param name="before">The block read from the original file.</param>
    /// <param name="after">The edited block.</param>
    /// <param name="added">The new entries.</param>
    /// <returns>False when an added item cannot be stored as a directory entry.</returns>
    private bool TryCollectAdded(MetadataNode before, MetadataNode after, List<AddedEntry> added)
    {
        foreach (var (key, value) in after.Values)
        {
            if (before.Values.ContainsKey(key) || value is MetadataNode || !TryGetTag(key, out var tag))
            {
                continue;
            }

            if (PointerName(tag) is not null || PacketName(tag) is not null || !TiffIfdWriter.TryEncode(value, out var field))
            {
                return false;
            }

            added.Add(new(tag, field.Type, field.Count, FileOrder(field.Type, field.Bytes)));
        }

        return true;
    }

    /// <summary>Adds entries to a directory from the padding entry that directly follows it.</summary>
    /// <param name="entries">The position of the first entry.</param>
    /// <param name="oldCount">The original number of entries.</param>
    /// <param name="kept">The entries that stay.</param>
    /// <param name="added">The new entries.</param>
    /// <returns>Whether the padding is large enough for the entries and the values that do not fit the entries.</returns>
    private bool Grow(int entries, int oldCount, List<byte[]> kept, List<AddedEntry> added)
    {
        var index = FindPadding(kept);
        var oldNext = entries + (oldCount * EntrySize);
        if (index < 0 || oldNext > file.Length - Unit32)
        {
            return false;
        }

        var padding = kept[index];
        var start = TiffIfdReader.ReadUInt32(padding, ValueOffset, bigEndian);
        var length = TiffIfdReader.ReadUInt32(padding, CountOffset, bigEndian);
        var needed = SpaceNeeded(added);
        if (start != oldNext + Unit32 || (long)start + length > file.Length || needed > length)
        {
            return false;
        }

        var nextValue = file.AsSpan(oldNext, Unit32).ToArray();
        var end = (int)(start + length);
        file.AsSpan(entries, end - entries).Clear();
        var newNext = entries + ((kept.Count + added.Count) * EntrySize);
        WriteUInt32(padding, CountOffset, (uint)(length - needed));
        WriteUInt32(padding, ValueOffset, (uint)(newNext + Unit32));
        var all = new List<byte[]>(kept);
        var tail = end;
        foreach (var item in added)
        {
            all.Add(NewEntry(item, ref tail));
        }

        all.Sort(CompareTags);
        for (var i = 0; i < all.Count; i++)
        {
            all[i].CopyTo(file, entries + (i * EntrySize));
        }

        nextValue.CopyTo(file, newNext);
        WriteUInt16(entries - Unit16, (ushort)all.Count);
        return true;
    }

    /// <summary>Finds the padding entry of a directory.</summary>
    /// <param name="kept">The entries.</param>
    /// <returns>The index of the entry, or -1.</returns>
    private int FindPadding(List<byte[]> kept)
    {
        for (var i = 0; i < kept.Count; i++)
        {
            if (TiffIfdReader.ReadUInt16(kept[i], 0, bigEndian) == MetadataPadding.Tag)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Builds the entry of an added item and stores a value that does not fit the entry at the end of the padding.</summary>
    /// <param name="item">The item.</param>
    /// <param name="tail">The end of the unused part of the padding, moved down by the stored value.</param>
    /// <returns>The entry.</returns>
    private byte[] NewEntry(AddedEntry item, ref int tail)
    {
        var entry = new byte[EntrySize];
        WriteUInt16(entry, 0, item.Tag);
        WriteUInt16(entry, TypeOffset, item.Type);
        WriteUInt32(entry, CountOffset, item.Count);
        if (item.Bytes.Length <= InlineSize)
        {
            item.Bytes.CopyTo(entry, ValueOffset);
            return entry;
        }

        tail -= (item.Bytes.Length + 1) & ~1;
        item.Bytes.CopyTo(file, tail);
        WriteUInt32(entry, ValueOffset, (uint)tail);
        return entry;
    }

    /// <summary>Orders two entries by tag.</summary>
    /// <param name="left">The first entry.</param>
    /// <param name="right">The second entry.</param>
    /// <returns>The comparison of the tags.</returns>
    private int CompareTags(byte[] left, byte[] right) =>
        TiffIfdReader.ReadUInt16(left, 0, bigEndian).CompareTo(TiffIfdReader.ReadUInt16(right, 0, bigEndian));

    /// <summary>An item that is added to a directory.</summary>
    /// <param name="Tag">The tag.</param>
    /// <param name="Type">The field type.</param>
    /// <param name="Count">The element count.</param>
    /// <param name="Bytes">The value bytes in the byte order of the file.</param>
    private readonly record struct AddedEntry(ushort Tag, ushort Type, uint Count, byte[] Bytes);
}
