// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Buffers.Binary;
using System.Text;

namespace System.IO.Packaging;

/// <summary>Parses a compound file container: header, FAT (including DIFAT), directory, mini FAT and the element tree.</summary>
internal static class CompoundFileReader
{
    /// <summary>Loads the element tree and allocation tables of a container.</summary>
    /// <param name="file">The container stream.</param>
    /// <param name="tables">The allocation tables bound to the container stream.</param>
    /// <returns>The root node.</returns>
    /// <exception cref="IOException">The stream is not a valid compound file.</exception>
    internal static CompoundFileNode Load(Stream file, out CompoundFileTables tables)
    {
        if (file.Length < CompoundFileConstants.HeaderSize)
        {
            throw Corrupt();
        }

        Span<byte> headerBytes = stackalloc byte[CompoundFileConstants.HeaderSize];
        ReadAt(file, 0, headerBytes);
        var header = CompoundFileHeader.Parse(headerBytes);
        var fat = ReadFat(file, header, file.Length);
        var entries = ReadDirectory(file, fat, header);
        var miniFat = ReadMiniFat(file, fat, header.SectorShift, header.FirstMiniFatSector);
        if (entries.Length == 0 || entries[0].Type != CompoundFileConstants.TypeRoot)
        {
            throw Corrupt();
        }

        var rootEntry = entries[0];
        tables = new(file, header.SectorShift, fat, miniFat, rootEntry.Start, rootEntry.Size);
        var root = CompoundFileNode.CreateStorage(CompoundFileConstants.RootEntryName);
        root.ClassId = rootEntry.ClassId;
        root.StateBits = rootEntry.StateBits;
        root.CreationTime = rootEntry.CreationTime;
        root.ModificationTime = rootEntry.ModificationTime;
        var visited = new bool[entries.Length];
        visited[0] = true;
        BuildChildren(root, rootEntry.Child, entries, visited, tables);
        return root;
    }

    /// <summary>Creates the node for a directory entry.</summary>
    /// <param name="entry">The directory entry.</param>
    /// <param name="tables">The allocation tables.</param>
    /// <returns>The node.</returns>
    private static CompoundFileNode CreateNode(in CompoundFileRawDirectoryEntry entry, CompoundFileTables tables)
    {
        if (entry.Name is null)
        {
            throw Corrupt();
        }

        var node = entry.Type switch
        {
            CompoundFileConstants.TypeStorage => CompoundFileNode.CreateStorage(entry.Name),
            CompoundFileConstants.TypeStream => CompoundFileNode.CreateStream(entry.Name, new(tables.CreateChain(entry.Start, entry.Size))),
            _ => throw Corrupt(),
        };

        node.ClassId = entry.ClassId;
        node.StateBits = entry.StateBits;
        node.CreationTime = entry.CreationTime;
        node.ModificationTime = entry.ModificationTime;
        return node;
    }

    /// <summary>Builds the children of a storage by traversing its sibling tree in order.</summary>
    /// <param name="parent">The storage node.</param>
    /// <param name="firstSibling">The root of the sibling tree.</param>
    /// <param name="entries">The directory entries.</param>
    /// <param name="visited">Marks the directory entries already attached, which detects cycles.</param>
    /// <param name="tables">The allocation tables, used to bind stream content.</param>
    private static void BuildChildren(CompoundFileNode parent, int firstSibling, CompoundFileRawDirectoryEntry[] entries, bool[] visited, CompoundFileTables tables)
    {
        var children = parent.Children!;
        var pending = new Stack<int>();
        var current = firstSibling;
        while (current != CompoundFileConstants.NoStream || pending.Count > 0)
        {
            current = PushLeftPath(current, entries, visited, pending);
            current = pending.Pop();
            ref readonly var entry = ref entries[current];
            var node = CreateNode(in entry, tables);
            if (node.IsStorage)
            {
                BuildChildren(node, entry.Child, entries, visited, tables);
            }

            if (children.ContainsKey(entry.Name!))
            {
                throw Corrupt();
            }

            children.Add(entry.Name!, node);
            current = entry.Right;
        }
    }

    /// <summary>Pushes a sibling and all of its left descendants onto the pending stack, marking each as visited.</summary>
    /// <param name="current">The first sibling of the path.</param>
    /// <param name="entries">The directory entries.</param>
    /// <param name="visited">Marks the directory entries already attached.</param>
    /// <param name="pending">The stack of siblings waiting to be attached.</param>
    /// <returns>The identifier that ends the path, which is <see cref="CompoundFileConstants.NoStream"/>.</returns>
    private static int PushLeftPath(int current, CompoundFileRawDirectoryEntry[] entries, bool[] visited, Stack<int> pending)
    {
        var sibling = current;
        while (sibling != CompoundFileConstants.NoStream)
        {
            if ((uint)sibling >= (uint)entries.Length || visited[sibling])
            {
                throw Corrupt();
            }

            visited[sibling] = true;
            pending.Push(sibling);
            sibling = entries[sibling].Left;
        }

        return sibling;
    }

    /// <summary>Reads the FAT, following the DIFAT chain when the header does not list every FAT sector.</summary>
    /// <param name="file">The container stream.</param>
    /// <param name="header">The validated header.</param>
    /// <param name="fileLength">The length of the container stream.</param>
    /// <returns>The FAT.</returns>
    private static int[] ReadFat(Stream file, in CompoundFileHeader header, long fileLength)
    {
        var shift = header.SectorShift;
        var sectorSize = 1 << shift;
        var entriesPerSector = sectorSize / sizeof(int);
        if (header.FatSectorCount == 0 || header.FatSectorCount > fileLength / sectorSize)
        {
            throw Corrupt();
        }

        var fatSectors = ReadFatSectorList(file, header, fileLength);
        var entryCount = (long)fatSectors.Length * entriesPerSector;
        if (entryCount > int.MaxValue)
        {
            throw Corrupt();
        }

        var fat = new int[entryCount];
        var sector = new byte[sectorSize];
        for (var k = 0; k < fatSectors.Length; k++)
        {
            if (fatSectors[k] < 0)
            {
                throw Corrupt();
            }

            ReadSectorAt(file, fatSectors[k], shift, sector);
            for (var j = 0; j < entriesPerSector; j++)
            {
                fat[(k * entriesPerSector) + j] = BinaryPrimitives.ReadInt32LittleEndian(sector.AsSpan(j * sizeof(int)));
            }
        }

        return fat;
    }

    /// <summary>Lists the FAT sector identifiers from the header and the DIFAT chain.</summary>
    /// <param name="file">The container stream.</param>
    /// <param name="header">The validated header.</param>
    /// <param name="fileLength">The length of the container stream.</param>
    /// <returns>The FAT sector identifiers.</returns>
    private static int[] ReadFatSectorList(Stream file, in CompoundFileHeader header, long fileLength)
    {
        var shift = header.SectorShift;
        var sectorSize = 1 << shift;
        var entriesPerSector = sectorSize / sizeof(int);
        var maxReads = fileLength / sectorSize;
        var result = new int[header.FatSectorCount];
        var filled = 0;
        for (var i = 0; i < header.HeaderDifat.Length && filled < result.Length; i++)
        {
            result[filled] = header.HeaderDifat[i];
            filled++;
        }

        var difatSector = header.FirstDifatSector;
        var sector = new byte[sectorSize];
        for (var reads = 0L; filled < result.Length; reads++)
        {
            if (difatSector < 0 || reads > maxReads)
            {
                throw Corrupt();
            }

            ReadSectorAt(file, difatSector, shift, sector);
            var count = Math.Min(entriesPerSector - 1, result.Length - filled);
            for (var j = 0; j < count; j++)
            {
                result[filled] = BinaryPrimitives.ReadInt32LittleEndian(sector.AsSpan(j * sizeof(int)));
                filled++;
            }

            difatSector = BinaryPrimitives.ReadInt32LittleEndian(sector.AsSpan((entriesPerSector - 1) * sizeof(int)));
        }

        return result;
    }

    /// <summary>Reads the directory entries from their sector chain.</summary>
    /// <param name="file">The container stream.</param>
    /// <param name="fat">The FAT.</param>
    /// <param name="header">The validated header.</param>
    /// <returns>The directory entries, including unused slots.</returns>
    private static CompoundFileRawDirectoryEntry[] ReadDirectory(Stream file, int[] fat, in CompoundFileHeader header)
    {
        var sectorSize = 1 << header.SectorShift;
        var sectors = ChainSectors(fat, header.FirstDirectorySector);
        var perSector = sectorSize / CompoundFileConstants.DirectoryEntrySize;
        var entries = new CompoundFileRawDirectoryEntry[sectors.Count * perSector];
        var sector = new byte[sectorSize];
        for (var s = 0; s < sectors.Count; s++)
        {
            ReadSectorAt(file, sectors[s], header.SectorShift, sector);
            for (var e = 0; e < perSector; e++)
            {
                entries[(s * perSector) + e] = ParseEntry(sector.AsSpan(e * CompoundFileConstants.DirectoryEntrySize), header.MajorVersion);
            }
        }

        return entries;
    }

    /// <summary>Reads the mini FAT from its sector chain.</summary>
    /// <param name="file">The container stream.</param>
    /// <param name="fat">The FAT.</param>
    /// <param name="shift">The base two logarithm of the sector size.</param>
    /// <param name="firstSector">The first mini FAT sector, or a negative value when there is none.</param>
    /// <returns>The mini FAT.</returns>
    private static int[] ReadMiniFat(Stream file, int[] fat, int shift, int firstSector)
    {
        if (firstSector < 0)
        {
            return [];
        }

        var sectorSize = 1 << shift;
        var entriesPerSector = sectorSize / sizeof(int);
        var sectors = ChainSectors(fat, firstSector);
        var miniFat = new int[sectors.Count * entriesPerSector];
        var sector = new byte[sectorSize];
        for (var s = 0; s < sectors.Count; s++)
        {
            ReadSectorAt(file, sectors[s], shift, sector);
            for (var j = 0; j < entriesPerSector; j++)
            {
                miniFat[(s * entriesPerSector) + j] = BinaryPrimitives.ReadInt32LittleEndian(sector.AsSpan(j * sizeof(int)));
            }
        }

        return miniFat;
    }

    /// <summary>Lists the sectors of a chain, failing on a broken or cyclic chain.</summary>
    /// <param name="fat">The FAT.</param>
    /// <param name="start">The first sector.</param>
    /// <returns>The sectors in chain order.</returns>
    private static List<int> ChainSectors(int[] fat, int start)
    {
        var sectors = new List<int>();
        var sector = start;
        while (sector >= 0)
        {
            if (sector >= fat.Length || sectors.Count > fat.Length)
            {
                throw Corrupt();
            }

            sectors.Add(sector);
            sector = fat[sector];
        }

        return sectors;
    }

    /// <summary>Parses one 128-byte directory entry.</summary>
    /// <param name="entry">The entry bytes.</param>
    /// <param name="majorVersion">The major version of the container.</param>
    /// <returns>The parsed entry.</returns>
    private static CompoundFileRawDirectoryEntry ParseEntry(ReadOnlySpan<byte> entry, ushort majorVersion)
    {
        var nameBytes = BinaryPrimitives.ReadUInt16LittleEndian(entry.Slice(CompoundFileLayoutOffsets.EntryNameBytes));
        string? name = null;
        if (nameBytes != 0)
        {
            if (nameBytes is < sizeof(char) or > CompoundFileConstants.MaxNameBytes || (nameBytes % sizeof(char)) != 0)
            {
                throw Corrupt();
            }

            name = Encoding.Unicode.GetString(entry.Slice(0, nameBytes - sizeof(char)));
        }

        var rawSize = BinaryPrimitives.ReadInt64LittleEndian(entry.Slice(CompoundFileLayoutOffsets.EntrySize));
        var size = majorVersion == CompoundFileConstants.MajorVersion3 ? (long)(uint)rawSize : rawSize;
        if (size < 0)
        {
            throw Corrupt();
        }

        return new(
            name,
            entry[CompoundFileLayoutOffsets.EntryObjectType],
            entry[CompoundFileLayoutOffsets.EntryColor],
            BinaryPrimitives.ReadInt32LittleEndian(entry.Slice(CompoundFileLayoutOffsets.EntryLeft)),
            BinaryPrimitives.ReadInt32LittleEndian(entry.Slice(CompoundFileLayoutOffsets.EntryRight)),
            BinaryPrimitives.ReadInt32LittleEndian(entry.Slice(CompoundFileLayoutOffsets.EntryChild)),
            new(entry.Slice(CompoundFileLayoutOffsets.EntryClassId, CompoundFileConstants.ClassIdSize)),
            BinaryPrimitives.ReadUInt32LittleEndian(entry.Slice(CompoundFileLayoutOffsets.EntryStateBits)),
            BinaryPrimitives.ReadInt64LittleEndian(entry.Slice(CompoundFileLayoutOffsets.EntryCreationTime)),
            BinaryPrimitives.ReadInt64LittleEndian(entry.Slice(CompoundFileLayoutOffsets.EntryModificationTime)),
            BinaryPrimitives.ReadInt32LittleEndian(entry.Slice(CompoundFileLayoutOffsets.EntryStartSector)),
            size);
    }

    /// <summary>Reads one sector of the container, zero-filling any bytes past the end of the stream.</summary>
    /// <param name="file">The container stream.</param>
    /// <param name="sector">The sector identifier.</param>
    /// <param name="shift">The base two logarithm of the sector size.</param>
    /// <param name="destination">The destination buffer.</param>
    private static void ReadSectorAt(Stream file, int sector, int shift, Span<byte> destination)
    {
        ReadAt(file, (long)(sector + 1) << shift, destination);
    }

    /// <summary>Reads bytes at an absolute offset, zero-filling any bytes past the end of the stream.</summary>
    /// <param name="file">The container stream.</param>
    /// <param name="offset">The absolute offset.</param>
    /// <param name="destination">The destination buffer.</param>
    private static void ReadAt(Stream file, long offset, Span<byte> destination)
    {
        file.Position = offset;
        var read = file.ReadAtLeast(destination, destination.Length, throwOnEndOfStream: false);
        destination.Slice(read).Clear();
    }

    /// <summary>Creates the exception for a malformed container.</summary>
    /// <returns>The exception.</returns>
    private static IOException Corrupt() => new(CompoundFileMessages.CorruptContainer);
}
