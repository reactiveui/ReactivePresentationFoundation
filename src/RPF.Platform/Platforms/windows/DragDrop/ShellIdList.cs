// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;

namespace RPF.Platform.Windows;

/// <summary>Builds and reads the <c>Shell IDList Array</c> format, the <c>CIDA</c> structure: a count, then the offsets of the folder's item id list and of each item's list, then the lists.</summary>
internal static class ShellIdList
{
    /// <summary>The bytes of one unsigned 32-bit field of the structure.</summary>
    private const int FieldSize = sizeof(uint);

    /// <summary>The number of fields before the offsets of the items: the count and the offset of the folder.</summary>
    private const int LeadingFields = 2;

    /// <summary>Builds the structure.</summary>
    /// <param name="folder">The item id list of the parent folder, ending with its two-byte terminator.</param>
    /// <param name="items">The item id lists of the items, relative to the folder, each ending with its terminator.</param>
    /// <returns>The bytes of the structure.</returns>
    internal static byte[] Build(byte[] folder, IReadOnlyList<byte[]> items)
    {
        ArgumentNullException.ThrowIfNull(folder);
        ArgumentNullException.ThrowIfNull(items);
        var headerSize = FieldSize * (LeadingFields + items.Count);
        var total = headerSize + folder.Length;
        for (var index = 0; index < items.Count; index++)
        {
            total += items[index].Length;
        }

        var result = new byte[total];
        BinaryPrimitives.WriteUInt32LittleEndian(result, (uint)items.Count);
        var offset = headerSize;
        BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(FieldSize), (uint)offset);
        folder.CopyTo(result, offset);
        offset += folder.Length;
        for (var index = 0; index < items.Count; index++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(FieldSize * (LeadingFields + index)), (uint)offset);
            items[index].CopyTo(result, offset);
            offset += items[index].Length;
        }

        return result;
    }

    /// <summary>Reads the structure.</summary>
    /// <param name="structure">The bytes of the structure.</param>
    /// <param name="folder">Receives the item id list of the parent folder.</param>
    /// <param name="items">Receives the item id lists of the items.</param>
    /// <returns><see langword="false"/> when the offsets do not lie inside the bytes in ascending order.</returns>
    internal static bool TryRead(ReadOnlySpan<byte> structure, out byte[] folder, out List<byte[]> items)
    {
        folder = [];
        items = [];
        if (structure.Length < FieldSize)
        {
            return false;
        }

        var count = BinaryPrimitives.ReadUInt32LittleEndian(structure);
        var headerSize = (ulong)FieldSize * ((ulong)LeadingFields + count);
        if (headerSize > (ulong)structure.Length)
        {
            return false;
        }

        var lists = new List<byte[]>((int)count + 1);
        var start = (int)headerSize;
        for (var index = 0; index <= count; index++)
        {
            var begin = (int)BinaryPrimitives.ReadUInt32LittleEndian(structure[(FieldSize * (1 + index))..]);
            var end = index == count ? structure.Length : (int)BinaryPrimitives.ReadUInt32LittleEndian(structure[(FieldSize * (LeadingFields + index))..]);
            if (begin < start || end < begin || end > structure.Length)
            {
                return false;
            }

            lists.Add(structure[begin..end].ToArray());
            start = end;
        }

        folder = lists[0];
        lists.RemoveAt(0);
        items = lists;
        return true;
    }
}
