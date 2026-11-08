// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Buffers.Binary;
using System.Numerics;
using System.Text;

namespace System.IO.Packaging;

/// <summary>
/// Serializes an element tree as a complete compound file container. Each stream occupies one contiguous run of sectors
/// (or mini sectors), so every FAT chain is sequential and the whole layout is known before the first byte is written.
/// </summary>
internal static class CompoundFileWriter
{
    /// <summary>A block of zero bytes used for padding.</summary>
    private static readonly byte[] ZeroBlock = new byte[CompoundFileConstants.BufferChunkSize];

    /// <summary>Serializes the tree into the output stream.</summary>
    /// <param name="root">The root node.</param>
    /// <param name="shift">The base two logarithm of the sector size, 9 or 12.</param>
    /// <param name="output">The stream that receives the container, which is written from its current position.</param>
    /// <returns>The layout of the written container.</returns>
    internal static CompoundFileLayout Write(CompoundFileNode root, int shift, Stream output)
    {
        var plan = CreatePlan(root, shift);
        WriteContainer(output, plan);
        foreach (var entry in plan.Streams)
        {
            entry.Node.StartSector = entry.Start;
        }

        return new(plan.Fat, plan.MiniFat, plan.MiniContainerStart, plan.MiniContainerBytes, plan.StreamNodes());
    }

    /// <summary>Computes the sector layout and the allocation tables for a tree.</summary>
    /// <param name="root">The root node.</param>
    /// <param name="shift">The base two logarithm of the sector size.</param>
    /// <returns>The plan.</returns>
    private static ContainerPlan CreatePlan(CompoundFileNode root, int shift)
    {
        var sectorSize = 1 << shift;
        var entriesPerSector = sectorSize / sizeof(int);
        var directory = BuildDirectory(root);
        var streams = new List<WriterEntry>();
        var miniStreams = new List<WriterEntry>();
        var regularStreams = new List<WriterEntry>();
        long miniSectorCount = 0;
        foreach (var entry in directory)
        {
            if (entry.Node.IsStorage)
            {
                continue;
            }

            streams.Add(entry);
            AllocateStream(entry, ref miniSectorCount, miniStreams, regularStreams);
        }

        var miniContainerBytes = miniSectorCount * CompoundFileConstants.MiniSectorSize;
        var miniContainerSectors = CeilDiv(miniContainerBytes, sectorSize);
        var miniFatSectors = CeilDiv(miniSectorCount * sizeof(int), sectorSize);
        var cursor = 0L;
        var miniContainerStart = miniContainerSectors > 0 ? (int)cursor : CompoundFileConstants.EndOfChain;
        cursor += miniContainerSectors;
        foreach (var entry in regularStreams)
        {
            entry.Start = (int)cursor;
            cursor += CeilDiv(entry.Size, sectorSize);
        }

        var miniFatStart = miniFatSectors > 0 ? (int)cursor : CompoundFileConstants.EndOfChain;
        cursor += miniFatSectors;
        var directorySectors = CeilDiv((long)directory.Count * CompoundFileConstants.DirectoryEntrySize, sectorSize);
        var directoryStart = (int)cursor;
        cursor += directorySectors;
        var fatSectors = ComputeFatSectors(cursor, entriesPerSector, out var difatSectors);
        var fatStart = (int)cursor;
        cursor += fatSectors;
        var difatStart = difatSectors > 0 ? (int)cursor : CompoundFileConstants.EndOfChain;
        var plan = new ContainerPlan
        {
            Directory = directory,
            Streams = streams,
            MiniStreams = miniStreams,
            RegularStreams = regularStreams,
            SectorShift = shift,
            MiniContainerStart = miniContainerStart,
            MiniContainerBytes = miniContainerBytes,
            MiniContainerSectors = miniContainerSectors,
            MiniFatStart = miniFatStart,
            MiniFatSectors = miniFatSectors,
            DirectoryStart = directoryStart,
            DirectorySectors = directorySectors,
            FatStart = fatStart,
            FatSectors = (int)fatSectors,
            DifatStart = difatStart,
            DifatSectors = (int)difatSectors,
        };

        BuildTables(plan, entriesPerSector, sectorSize);
        return plan;
    }

    /// <summary>Builds the FAT and mini FAT that the layout requires.</summary>
    /// <param name="plan">The plan whose tables are set.</param>
    /// <param name="entriesPerSector">The number of FAT entries per sector.</param>
    /// <param name="sectorSize">The sector size in bytes.</param>
    private static void BuildTables(ContainerPlan plan, int entriesPerSector, int sectorSize)
    {
        var fat = new int[plan.FatSectors * entriesPerSector];
        Array.Fill(fat, CompoundFileConstants.FreeSector);
        var miniFat = new int[plan.MiniFatSectors * entriesPerSector];
        Array.Fill(miniFat, CompoundFileConstants.FreeSector);
        FillChain(fat, plan.MiniContainerStart, plan.MiniContainerSectors);
        foreach (var entry in plan.RegularStreams)
        {
            FillChain(fat, entry.Start, CeilDiv(entry.Size, sectorSize));
        }

        foreach (var entry in plan.MiniStreams)
        {
            FillChain(miniFat, entry.Start, CeilDiv(entry.Size, CompoundFileConstants.MiniSectorSize));
        }

        FillChain(fat, plan.MiniFatStart, plan.MiniFatSectors);
        FillChain(fat, plan.DirectoryStart, plan.DirectorySectors);
        for (var i = 0; i < plan.FatSectors; i++)
        {
            fat[plan.FatStart + i] = CompoundFileConstants.FatSector;
        }

        for (var i = 0; i < plan.DifatSectors; i++)
        {
            fat[plan.DifatStart + i] = CompoundFileConstants.DifatSector;
        }

        plan.Fat = fat;
        plan.MiniFat = miniFat;
    }

    /// <summary>Flattens the tree into directory entries and links each storage's children into a balanced red-black sibling tree.</summary>
    /// <param name="root">The root node.</param>
    /// <returns>The directory entries, with the root entry first.</returns>
    private static List<WriterEntry> BuildDirectory(CompoundFileNode root)
    {
        var entries = new List<WriterEntry> { new(root, CompoundFileConstants.TypeRoot) };
        var pending = new Stack<int>();
        pending.Push(0);
        while (pending.TryPop(out var parentIndex))
        {
            AssignChildren(entries, parentIndex, pending);
        }

        return entries;
    }

    /// <summary>Adds the children of one storage to the directory and links them into a sibling tree.</summary>
    /// <param name="entries">The directory entries.</param>
    /// <param name="parentIndex">The index of the storage entry.</param>
    /// <param name="pending">The remaining storage entries to visit.</param>
    private static void AssignChildren(List<WriterEntry> entries, int parentIndex, Stack<int> pending)
    {
        var children = entries[parentIndex].Node.Children!;
        if (children.Count == 0)
        {
            entries[parentIndex].Child = CompoundFileConstants.NoStream;
            return;
        }

        var indices = new List<int>(children.Count);
        foreach (var child in children.Values)
        {
            indices.Add(entries.Count);
            entries.Add(new(child, child.IsStorage ? CompoundFileConstants.TypeStorage : CompoundFileConstants.TypeStream));
        }

        var maxDepth = BitOperations.Log2((uint)indices.Count);
        entries[parentIndex].Child = LinkSiblings(entries, indices, 0, indices.Count - 1, 0, maxDepth);
        for (var i = indices.Count - 1; i >= 0; i--)
        {
            var index = indices[i];
            if (entries[index].Node.IsStorage)
            {
                pending.Push(index);
            }
        }
    }

    /// <summary>
    /// Links sorted siblings into a balanced binary search tree. Every level above the deepest is black and the deepest level is red,
    /// which satisfies the red-black rules because subtree sizes differ by at most one.
    /// </summary>
    /// <param name="entries">The directory entries.</param>
    /// <param name="indices">The sorted directory indices of the siblings.</param>
    /// <param name="low">The first position of the range.</param>
    /// <param name="high">The last position of the range.</param>
    /// <param name="depth">The depth of the range root within the sibling tree.</param>
    /// <param name="maxDepth">The depth of the deepest level of the sibling tree.</param>
    /// <returns>The directory index of the range root, or <see cref="CompoundFileConstants.NoStream"/> for an empty range.</returns>
    private static int LinkSiblings(List<WriterEntry> entries, List<int> indices, int low, int high, int depth, int maxDepth)
    {
        if (low > high)
        {
            return CompoundFileConstants.NoStream;
        }

        var middle = low + ((high - low + 1) >> 1);
        var index = indices[middle];
        entries[index].Left = LinkSiblings(entries, indices, low, middle - 1, depth + 1, maxDepth);
        entries[index].Right = LinkSiblings(entries, indices, middle + 1, high, depth + 1, maxDepth);
        entries[index].Color = depth > 0 && depth == maxDepth ? CompoundFileConstants.Red : CompoundFileConstants.Black;
        return index;
    }

    /// <summary>Computes the number of FAT sectors that can address every sector of the container, including the DIFAT sectors.</summary>
    /// <param name="nonFatSectors">The number of sectors other than FAT and DIFAT sectors.</param>
    /// <param name="entriesPerSector">The number of FAT entries per sector.</param>
    /// <param name="difatSectors">The number of DIFAT sectors that list the FAT sectors.</param>
    /// <returns>The number of FAT sectors.</returns>
    private static long ComputeFatSectors(long nonFatSectors, int entriesPerSector, out long difatSectors)
    {
        var fatSectors = 1L;
        while (true)
        {
            difatSectors = fatSectors > CompoundFileConstants.HeaderDifatEntries
                ? CeilDiv(fatSectors - CompoundFileConstants.HeaderDifatEntries, entriesPerSector - 1)
                : 0L;
            if (fatSectors * entriesPerSector >= nonFatSectors + fatSectors + difatSectors)
            {
                return fatSectors;
            }

            fatSectors++;
        }
    }

    /// <summary>Assigns a stream to the mini stream container or to regular sectors.</summary>
    /// <param name="entry">The stream entry.</param>
    /// <param name="miniSectorCount">The number of mini sectors allocated so far.</param>
    /// <param name="miniStreams">The streams in the mini stream container.</param>
    /// <param name="regularStreams">The streams in regular sectors.</param>
    private static void AllocateStream(WriterEntry entry, ref long miniSectorCount, List<WriterEntry> miniStreams, List<WriterEntry> regularStreams)
    {
        var length = entry.Node.Content!.Length;
        entry.Size = length;
        if (length == 0)
        {
            entry.Start = CompoundFileConstants.EndOfChain;
        }
        else if (length < CompoundFileConstants.MiniStreamCutoff)
        {
            entry.Start = (int)miniSectorCount;
            miniSectorCount += CeilDiv(length, CompoundFileConstants.MiniSectorSize);
            miniStreams.Add(entry);
        }
        else
        {
            regularStreams.Add(entry);
        }
    }

    /// <summary>Links the sectors of a chain consecutively in an allocation table.</summary>
    /// <param name="table">The allocation table.</param>
    /// <param name="start">The first sector of the chain.</param>
    /// <param name="count">The number of sectors in the chain.</param>
    private static void FillChain(int[] table, int start, long count)
    {
        for (var i = 0; i < count; i++)
        {
            table[start + i] = i + 1 < count ? start + i + 1 : CompoundFileConstants.EndOfChain;
        }
    }

    /// <summary>Divides and rounds up.</summary>
    /// <param name="value">The dividend.</param>
    /// <param name="divisor">The positive divisor.</param>
    /// <returns>The smallest quotient not less than the exact quotient.</returns>
    private static long CeilDiv(long value, long divisor) => (value + divisor - 1) / divisor;

    /// <summary>Writes the header and every sector of the container, in layout order.</summary>
    /// <param name="output">The destination stream.</param>
    /// <param name="plan">The computed plan.</param>
    private static void WriteContainer(Stream output, ContainerPlan plan)
    {
        var sectorSize = 1 << plan.SectorShift;
        Span<byte> buffer = stackalloc byte[CompoundFileConstants.MaxSectorSize];
        var sector = buffer.Slice(0, sectorSize);
        WriteHeader(sector, plan);
        output.Write(sector);

        long written = 0;
        foreach (var entry in plan.MiniStreams)
        {
            entry.Node.Content!.CopyTo(output);
            var padding = (CeilDiv(entry.Size, CompoundFileConstants.MiniSectorSize) * CompoundFileConstants.MiniSectorSize) - entry.Size;
            WritePadding(output, padding);
            written += entry.Size + padding;
        }

        WritePadding(output, (plan.MiniContainerSectors * sectorSize) - written);
        foreach (var entry in plan.RegularStreams)
        {
            entry.Node.Content!.CopyTo(output);
            WritePadding(output, (CeilDiv(entry.Size, sectorSize) * sectorSize) - entry.Size);
        }

        WriteIntegers(output, sector, plan.MiniFat, plan.MiniFatSectors);
        WriteDirectory(output, sector, plan);
        WriteIntegers(output, sector, plan.Fat, plan.FatSectors);
        WriteDifat(output, sector, plan);
        output.Flush();
    }

    /// <summary>Fills the header sector.</summary>
    /// <param name="sector">The sector-sized buffer, which is cleared first.</param>
    /// <param name="plan">The computed plan.</param>
    private static void WriteHeader(Span<byte> sector, ContainerPlan plan)
    {
        sector.Clear();
        BinaryPrimitives.WriteUInt64LittleEndian(sector, CompoundFileConstants.Signature);
        BinaryPrimitives.WriteUInt16LittleEndian(sector.Slice(CompoundFileLayoutOffsets.MinorVersion), CompoundFileConstants.MinorVersion);
        var majorVersion = plan.SectorShift == CompoundFileConstants.Shift4096 ? CompoundFileConstants.MajorVersion4 : CompoundFileConstants.MajorVersion3;
        BinaryPrimitives.WriteUInt16LittleEndian(sector.Slice(CompoundFileLayoutOffsets.MajorVersion), majorVersion);
        BinaryPrimitives.WriteUInt16LittleEndian(sector.Slice(CompoundFileLayoutOffsets.ByteOrder), CompoundFileConstants.ByteOrderMark);
        BinaryPrimitives.WriteUInt16LittleEndian(sector.Slice(CompoundFileLayoutOffsets.SectorShift), (ushort)plan.SectorShift);
        BinaryPrimitives.WriteUInt16LittleEndian(sector.Slice(CompoundFileLayoutOffsets.MiniSectorShift), CompoundFileConstants.MiniSectorShift);
        var directorySectorCount = plan.SectorShift == CompoundFileConstants.Shift4096 ? (uint)plan.DirectorySectors : 0U;
        BinaryPrimitives.WriteUInt32LittleEndian(sector.Slice(CompoundFileLayoutOffsets.DirectorySectorCount), directorySectorCount);
        BinaryPrimitives.WriteUInt32LittleEndian(sector.Slice(CompoundFileLayoutOffsets.FatSectorCount), (uint)plan.FatSectors);
        BinaryPrimitives.WriteInt32LittleEndian(sector.Slice(CompoundFileLayoutOffsets.FirstDirectorySector), plan.DirectoryStart);
        BinaryPrimitives.WriteInt32LittleEndian(sector.Slice(CompoundFileLayoutOffsets.MiniStreamCutoff), CompoundFileConstants.MiniStreamCutoff);
        BinaryPrimitives.WriteInt32LittleEndian(sector.Slice(CompoundFileLayoutOffsets.FirstMiniFatSector), plan.MiniFatStart);
        BinaryPrimitives.WriteUInt32LittleEndian(sector.Slice(CompoundFileLayoutOffsets.MiniFatSectorCount), (uint)plan.MiniFatSectors);
        BinaryPrimitives.WriteInt32LittleEndian(sector.Slice(CompoundFileLayoutOffsets.FirstDifatSector), plan.DifatStart);
        BinaryPrimitives.WriteUInt32LittleEndian(sector.Slice(CompoundFileLayoutOffsets.DifatSectorCount), (uint)plan.DifatSectors);
        for (var i = 0; i < CompoundFileConstants.HeaderDifatEntries; i++)
        {
            var value = i < plan.FatSectors ? plan.FatStart + i : CompoundFileConstants.FreeSector;
            BinaryPrimitives.WriteInt32LittleEndian(sector.Slice(CompoundFileLayoutOffsets.HeaderDifat + (i * sizeof(int))), value);
        }
    }

    /// <summary>Writes the directory sectors, padding unused slots with free entries.</summary>
    /// <param name="output">The destination stream.</param>
    /// <param name="sector">The sector-sized buffer.</param>
    /// <param name="plan">The computed plan.</param>
    private static void WriteDirectory(Stream output, Span<byte> sector, ContainerPlan plan)
    {
        var perSector = sector.Length / CompoundFileConstants.DirectoryEntrySize;
        for (var sectorIndex = 0; sectorIndex < plan.DirectorySectors; sectorIndex++)
        {
            sector.Clear();
            for (var slot = 0; slot < perSector; slot++)
            {
                var index = (sectorIndex * perSector) + slot;
                var target = sector.Slice(slot * CompoundFileConstants.DirectoryEntrySize, CompoundFileConstants.DirectoryEntrySize);
                if (index < plan.Directory.Count)
                {
                    WriteDirectoryEntry(target, plan, plan.Directory[index]);
                }
                else
                {
                    WriteFreeEntry(target);
                }
            }

            output.Write(sector);
        }
    }

    /// <summary>Writes one directory entry.</summary>
    /// <param name="target">The 128-byte destination.</param>
    /// <param name="plan">The computed plan.</param>
    /// <param name="entry">The entry to write.</param>
    private static void WriteDirectoryEntry(Span<byte> target, ContainerPlan plan, WriterEntry entry)
    {
        target.Clear();
        var name = entry.Type == CompoundFileConstants.TypeRoot ? CompoundFileConstants.RootEntryName : entry.Node.Name;
        var nameBytes = Encoding.Unicode.GetBytes(name, target);
        BinaryPrimitives.WriteUInt16LittleEndian(target.Slice(CompoundFileLayoutOffsets.EntryNameBytes), (ushort)(nameBytes + sizeof(char)));
        target[CompoundFileLayoutOffsets.EntryObjectType] = entry.Type;
        target[CompoundFileLayoutOffsets.EntryColor] = entry.Type == CompoundFileConstants.TypeRoot ? CompoundFileConstants.Black : entry.Color;
        BinaryPrimitives.WriteInt32LittleEndian(target.Slice(CompoundFileLayoutOffsets.EntryLeft), entry.Left);
        BinaryPrimitives.WriteInt32LittleEndian(target.Slice(CompoundFileLayoutOffsets.EntryRight), entry.Right);
        BinaryPrimitives.WriteInt32LittleEndian(target.Slice(CompoundFileLayoutOffsets.EntryChild), entry.Child);
        _ = entry.Node.ClassId.TryWriteBytes(target.Slice(CompoundFileLayoutOffsets.EntryClassId, CompoundFileConstants.ClassIdSize));
        BinaryPrimitives.WriteUInt32LittleEndian(target.Slice(CompoundFileLayoutOffsets.EntryStateBits), entry.Node.StateBits);
        BinaryPrimitives.WriteInt64LittleEndian(target.Slice(CompoundFileLayoutOffsets.EntryCreationTime), entry.Node.CreationTime);
        BinaryPrimitives.WriteInt64LittleEndian(target.Slice(CompoundFileLayoutOffsets.EntryModificationTime), entry.Node.ModificationTime);
        var start = entry.Type switch
        {
            CompoundFileConstants.TypeRoot => plan.MiniContainerStart,
            CompoundFileConstants.TypeStream => entry.Start,
            _ => 0,
        };

        var size = entry.Type switch
        {
            CompoundFileConstants.TypeRoot => plan.MiniContainerBytes,
            CompoundFileConstants.TypeStream => entry.Size,
            _ => 0L,
        };

        BinaryPrimitives.WriteInt32LittleEndian(target.Slice(CompoundFileLayoutOffsets.EntryStartSector), start);
        BinaryPrimitives.WriteInt64LittleEndian(target.Slice(CompoundFileLayoutOffsets.EntrySize), size);
    }

    /// <summary>Writes an unused directory slot.</summary>
    /// <param name="target">The 128-byte destination.</param>
    private static void WriteFreeEntry(Span<byte> target)
    {
        target.Clear();
        BinaryPrimitives.WriteInt32LittleEndian(target.Slice(CompoundFileLayoutOffsets.EntryLeft), CompoundFileConstants.NoStream);
        BinaryPrimitives.WriteInt32LittleEndian(target.Slice(CompoundFileLayoutOffsets.EntryRight), CompoundFileConstants.NoStream);
        BinaryPrimitives.WriteInt32LittleEndian(target.Slice(CompoundFileLayoutOffsets.EntryChild), CompoundFileConstants.NoStream);
    }

    /// <summary>Writes the DIFAT sectors that list FAT sectors beyond the header entries.</summary>
    /// <param name="output">The destination stream.</param>
    /// <param name="sector">The sector-sized buffer.</param>
    /// <param name="plan">The computed plan.</param>
    private static void WriteDifat(Stream output, Span<byte> sector, ContainerPlan plan)
    {
        var entriesPerSector = sector.Length / sizeof(int);
        var lastSlot = (entriesPerSector - 1) * sizeof(int);
        for (var difat = 0; difat < plan.DifatSectors; difat++)
        {
            sector.Clear();
            for (var slot = 0; slot < entriesPerSector - 1; slot++)
            {
                var fatIndex = CompoundFileConstants.HeaderDifatEntries + (difat * (entriesPerSector - 1)) + slot;
                var value = fatIndex < plan.FatSectors ? plan.FatStart + fatIndex : CompoundFileConstants.FreeSector;
                BinaryPrimitives.WriteInt32LittleEndian(sector.Slice(slot * sizeof(int)), value);
            }

            var next = difat + 1 < plan.DifatSectors ? plan.DifatStart + difat + 1 : CompoundFileConstants.EndOfChain;
            BinaryPrimitives.WriteInt32LittleEndian(sector.Slice(lastSlot), next);
            output.Write(sector);
        }
    }

    /// <summary>Writes an array of 32-bit values as whole sectors.</summary>
    /// <param name="output">The destination stream.</param>
    /// <param name="sector">The sector-sized buffer.</param>
    /// <param name="values">The values, whose count covers every written sector.</param>
    /// <param name="sectorCount">The number of sectors to write.</param>
    private static void WriteIntegers(Stream output, Span<byte> sector, int[] values, long sectorCount)
    {
        var entriesPerSector = sector.Length / sizeof(int);
        for (var s = 0; s < sectorCount; s++)
        {
            for (var slot = 0; slot < entriesPerSector; slot++)
            {
                BinaryPrimitives.WriteInt32LittleEndian(sector.Slice(slot * sizeof(int)), values[(s * entriesPerSector) + slot]);
            }

            output.Write(sector);
        }
    }

    /// <summary>Writes zero bytes.</summary>
    /// <param name="output">The destination stream.</param>
    /// <param name="count">The number of zero bytes to write.</param>
    private static void WritePadding(Stream output, long count)
    {
        var blocks = CeilDiv(count, ZeroBlock.Length);
        for (long block = 0; block < blocks; block++)
        {
            var chunk = (int)Math.Min(ZeroBlock.Length, count - (block * ZeroBlock.Length));
            output.Write(ZeroBlock, 0, chunk);
        }
    }

    /// <summary>One directory entry under construction.</summary>
    private sealed class WriterEntry
    {
        /// <summary>Initializes a new instance of the <see cref="WriterEntry"/> class.</summary>
        /// <param name="node">The element.</param>
        /// <param name="type">The directory object type.</param>
        internal WriterEntry(CompoundFileNode node, byte type)
        {
            Node = node;
            Type = type;
            Left = CompoundFileConstants.NoStream;
            Right = CompoundFileConstants.NoStream;
            Child = CompoundFileConstants.NoStream;
            Color = CompoundFileConstants.Red;
        }

        /// <summary>Gets the element.</summary>
        internal CompoundFileNode Node { get; }

        /// <summary>Gets the object type.</summary>
        internal byte Type { get; }

        /// <summary>Gets or sets the left sibling directory index.</summary>
        internal int Left { get; set; }

        /// <summary>Gets or sets the right sibling directory index.</summary>
        internal int Right { get; set; }

        /// <summary>Gets or sets the root directory index of the child sibling tree.</summary>
        internal int Child { get; set; }

        /// <summary>Gets or sets the red-black color.</summary>
        internal byte Color { get; set; }

        /// <summary>Gets or sets the first sector, or mini sector, of a stream.</summary>
        internal int Start { get; set; }

        /// <summary>Gets or sets the size of a stream in bytes.</summary>
        internal long Size { get; set; }
    }

    /// <summary>The sector assignments and allocation tables of one serialization.</summary>
    private sealed class ContainerPlan
    {
        /// <summary>Gets the directory entries, with the root entry first.</summary>
        internal List<WriterEntry> Directory { get; init; } = [];

        /// <summary>Gets the streams, in directory order.</summary>
        internal List<WriterEntry> Streams { get; init; } = [];

        /// <summary>Gets the streams stored in the mini stream container, in allocation order.</summary>
        internal List<WriterEntry> MiniStreams { get; init; } = [];

        /// <summary>Gets the streams stored in regular sectors, in allocation order.</summary>
        internal List<WriterEntry> RegularStreams { get; init; } = [];

        /// <summary>Gets the base two logarithm of the sector size.</summary>
        internal int SectorShift { get; init; }

        /// <summary>Gets or sets the FAT.</summary>
        internal int[] Fat { get; set; } = [];

        /// <summary>Gets or sets the mini FAT.</summary>
        internal int[] MiniFat { get; set; } = [];

        /// <summary>Gets the first mini stream container sector, or the end-of-chain marker when there is none.</summary>
        internal int MiniContainerStart { get; init; }

        /// <summary>Gets the length of the mini stream container in bytes.</summary>
        internal long MiniContainerBytes { get; init; }

        /// <summary>Gets the number of regular sectors of the mini stream container.</summary>
        internal long MiniContainerSectors { get; init; }

        /// <summary>Gets the first mini FAT sector.</summary>
        internal int MiniFatStart { get; init; }

        /// <summary>Gets the number of mini FAT sectors.</summary>
        internal long MiniFatSectors { get; init; }

        /// <summary>Gets the first directory sector.</summary>
        internal int DirectoryStart { get; init; }

        /// <summary>Gets the number of directory sectors.</summary>
        internal long DirectorySectors { get; init; }

        /// <summary>Gets the first FAT sector.</summary>
        internal int FatStart { get; init; }

        /// <summary>Gets the number of FAT sectors.</summary>
        internal int FatSectors { get; init; }

        /// <summary>Gets the first DIFAT sector, or the end-of-chain marker when there is none.</summary>
        internal int DifatStart { get; init; }

        /// <summary>Gets the number of DIFAT sectors.</summary>
        internal int DifatSectors { get; init; }

        /// <summary>Lists the streams of the container, for rebinding their content after the layout is committed.</summary>
        /// <returns>The stream nodes.</returns>
        internal List<CompoundFileNode> StreamNodes()
        {
            var nodes = new List<CompoundFileNode>(Streams.Count);
            foreach (var entry in Streams)
            {
                nodes.Add(entry.Node);
            }

            return nodes;
        }
    }
}
