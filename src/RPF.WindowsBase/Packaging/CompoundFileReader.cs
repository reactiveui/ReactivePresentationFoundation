// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;

namespace System.IO.Packaging;

/// <summary>Parses a compound file container: header, FAT (including DIFAT), directory, mini FAT and the element tree.</summary>
internal static class CompoundFileReader
{
    /// <summary>Reads metadata without owning its compound file.</summary>
    private interface IProbeContent
    {
        /// <summary>Reads the requested logical range.</summary>
        /// <param name="position">The logical byte offset.</param>
        /// <param name="buffer">The destination span.</param>
        /// <returns>The number of bytes read.</returns>
        int Read(long position, Span<byte> buffer);
    }

    /// <summary>Checks a root directory stream without opening content or descending into child storages.</summary>
    /// <param name="file">The container stream.</param>
    /// <param name="name">The stream name.</param>
    /// <returns>Whether a root stream has the requested name.</returns>
    internal static bool HasRootStream(Stream file, string name)
    {
        var probe = OpenProbe(file);
        probe.ValidateDataSpaces();
        return probe.HasRootStream(name);
    }

    /// <summary>Opens a lazy probe and resolves the preliminary DataSpaces storage lookup.</summary>
    /// <param name="file">The compound file stream.</param>
    /// <param name="onFirstDirectorySector">An optional callback after reading the first directory sector.</param>
    /// <returns>The open root probe.</returns>
    internal static RootProbe OpenProbe(Stream file, Action? onFirstDirectorySector = null)
    {
        if (file.Length < CompoundFileConstants.HeaderSize)
        {
            throw Corrupt();
        }

        Span<byte> headerBytes = stackalloc byte[CompoundFileConstants.HeaderSize];
        ReadAt(file, 0, headerBytes);
        var header = CompoundFileHeader.Parse(headerBytes);
        var miniFatSectorCount = BinaryPrimitives.ReadUInt32LittleEndian(headerBytes.Slice(CompoundFileLayoutOffsets.MiniFatSectorCount));
        if ((miniFatSectorCount == 0) != (header.FirstMiniFatSector < 0)
            || (miniFatSectorCount == 0 && header.FirstMiniFatSector < CompoundFileConstants.EndOfChain)
            || (miniFatSectorCount != 0 && (((long)header.FirstMiniFatSector + 1) << header.SectorShift) + (1 << header.SectorShift) > file.Length))
        {
            throw Corrupt();
        }

        var fat = ReadFat(file, header, file.Length);
        var directory = ReadProbeDirectory(file, fat, header, onFirstDirectorySector);
        if (directory.Length == 0 || directory[CompoundFileLayoutOffsets.EntryObjectType] != CompoundFileConstants.TypeRoot)
        {
            throw Corrupt();
        }

        var child = BinaryPrimitives.ReadInt32LittleEndian(directory.AsSpan(CompoundFileLayoutOffsets.EntryChild));
        var tables = new Lazy<CompoundFileTables>(() => CreateProbeTables(file, directory, header, fat, []));
        var miniTables = new Lazy<ProbeMiniAllocation>(() => new(
            CreateProbeTables(file, directory, header, fat, [], false),
            header.FirstMiniFatSector,
            miniFatSectorCount,
            Math.Min(fat.Length, Math.Max(0, (file.Length >> header.SectorShift) - 1))));
        var root = new ProbeStorage(directory, child, tables, miniTables, header.MajorVersion);
        EncryptedPackageDataSpaceReader.IDataSpaceStorage? dataSpaces;
        try
        {
            dataSpaces = root.OpenStorage("\u0006DataSpaces");
        }
        catch (IOException error)
        {
            // The caller maps DataSpaces initialization failures to WPF's IStorage::OpenStorage error shape.
            throw new InvalidDataException(CompoundFileMessages.CorruptContainer, error);
        }

        return new(directory, child, dataSpaces, header, fat);
    }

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
        return LoadTree(file, header, fat, entries, out tables);
    }

    /// <summary>Builds a storage tree from an already-read directory and FAT.</summary>
    /// <param name="file">The stream backing the storage tree.</param>
    /// <param name="header">The validated container header.</param>
    /// <param name="fat">The container allocation table.</param>
    /// <param name="entries">The parsed directory entries.</param>
    /// <param name="tables">The allocation tables bound to the container stream.</param>
    /// <returns>The root node.</returns>
    private static CompoundFileNode LoadTree(Stream file, in CompoundFileHeader header, int[] fat, CompoundFileRawDirectoryEntry[] entries, out CompoundFileTables tables)
    {
        var miniFat = ReadMiniFat(file, fat, header.SectorShift, header.FirstMiniFatSector);
        if (entries.Length == 0 || entries[0].Type != CompoundFileConstants.TypeRoot)
        {
            throw Corrupt();
        }

        var rootEntry = entries[0];
        tables = new(file, header.SectorShift, fat, miniFat, rootEntry.Start, rootEntry.Size);
        var root = CreateRoot(rootEntry);
        var visited = new bool[entries.Length];
        visited[0] = true;
        BuildChildren(root, rootEntry.Child, entries, visited, tables);
        return root;
    }

    /// <summary>Creates a root storage from its directory entry.</summary>
    /// <param name="entry">The root directory entry.</param>
    /// <param name="loadChildren">The optional loader for the root's direct children.</param>
    /// <returns>The root node.</returns>
    private static CompoundFileNode CreateRoot(in CompoundFileRawDirectoryEntry entry, Func<SortedDictionary<string, CompoundFileNode>>? loadChildren = null)
        => ApplyEntryMetadata(CompoundFileNode.CreateStorage(CompoundFileConstants.RootEntryName, loadChildren), entry);

    /// <summary>Applies persisted metadata to a directory node.</summary>
    /// <param name="node">The directory node.</param>
    /// <param name="entry">The directory entry.</param>
    /// <returns>The node with its persisted metadata.</returns>
    private static CompoundFileNode ApplyEntryMetadata(CompoundFileNode node, in CompoundFileRawDirectoryEntry entry)
    {
        node.ClassId = entry.ClassId;
        node.StateBits = entry.StateBits;
        node.CreationTime = entry.CreationTime;
        node.ModificationTime = entry.ModificationTime;
        return node;
    }

    /// <summary>Reads raw directory sectors without validating entries unrelated to a named lookup.</summary>
    /// <param name="file">The container stream.</param>
    /// <param name="fat">The allocation table.</param>
    /// <param name="header">The validated header.</param>
    /// <param name="onFirstDirectorySector">An optional callback after reading the first directory sector.</param>
    /// <returns>The raw directory bytes.</returns>
    private static byte[] ReadProbeDirectory(Stream file, int[] fat, in CompoundFileHeader header, Action? onFirstDirectorySector)
    {
        var sectors = ProbeDirectorySectors(file, fat, header);
        var sectorSize = 1 << header.SectorShift;
        if ((long)sectors.Count * sectorSize > int.MaxValue)
        {
            throw Corrupt();
        }

        var directory = new byte[sectors.Count * sectorSize];
        for (var index = 0; index < sectors.Count; index++)
        {
            ReadSectorAt(file, sectors[index], header.SectorShift, directory.AsSpan(index * sectorSize, sectorSize));
            if (index == 0)
            {
                onFirstDirectorySector?.Invoke();
            }
        }

        return directory;
    }

    /// <summary>Validates the complete directory allocation chain before reading or allocating directory content.</summary>
    /// <param name="file">The compound stream.</param>
    /// <param name="fat">The allocation table.</param>
    /// <param name="header">The validated header.</param>
    /// <returns>The directory sectors in chain order.</returns>
    private static List<int> ProbeDirectorySectors(Stream file, int[] fat, in CompoundFileHeader header)
    {
        const int invalidDirectoryAllocation = unchecked((int)0x800300FA);
        var sectors = new List<int>();
        var visited = new HashSet<int>();
        var current = header.FirstDirectorySector;
        var lastCompleteSectorOffset = file.Length - (1 << header.SectorShift);
        while (current >= 0)
        {
            if (current >= fat.Length || !visited.Add(current))
            {
                throw new IOException(CompoundFileMessages.CorruptContainer, invalidDirectoryAllocation);
            }

            var offset = ((long)current + 1) << header.SectorShift;
            if (offset > lastCompleteSectorOffset)
            {
                throw new IOException(CompoundFileMessages.CorruptContainer, invalidDirectoryAllocation);
            }

            sectors.Add(current);
            current = fat[current];
        }

        if (current != CompoundFileConstants.EndOfChain)
        {
            throw new IOException(CompoundFileMessages.CorruptContainer, invalidDirectoryAllocation);
        }

        return sectors;
    }

    /// <summary>Follows only the sibling path needed to find a name, matching native structured-storage lookup.</summary>
    /// <param name="directory">The raw directory bytes.</param>
    /// <param name="first">The first sibling identifier.</param>
    /// <param name="name">The requested name.</param>
    /// <returns>The matching identifier, or minus one.</returns>
    private static int FindProbeEntry(byte[] directory, int first, string name)
    {
        var entryCount = directory.Length / CompoundFileConstants.DirectoryEntrySize;
        var visited = new HashSet<int>();
        var current = first;
        while (current != CompoundFileConstants.NoStream)
        {
            if (current <= 0 || current >= entryCount || !visited.Add(current))
            {
                throw Corrupt();
            }

            var entry = directory.AsSpan(current * CompoundFileConstants.DirectoryEntrySize, CompoundFileConstants.DirectoryEntrySize);
            var characters = entry[..CompoundFileConstants.MaxNameBytes];
            var length = ProbeNameByteLength(characters);
            var candidate = Encoding.Unicode.GetString(characters[..length]);
            var comparison = CompoundFileNameComparer.Instance.Compare(name, candidate);
            if (comparison == 0)
            {
                var declaredLength = BinaryPrimitives.ReadUInt16LittleEndian(entry[CompoundFileLayoutOffsets.EntryNameBytes..]);
                return length < characters.Length && declaredLength == length + sizeof(char) ? current : CompoundFileConstants.NoStream;
            }

            var nextOffset = comparison < 0 ? CompoundFileLayoutOffsets.EntryLeft : CompoundFileLayoutOffsets.EntryRight;
            current = BinaryPrimitives.ReadInt32LittleEndian(entry[nextOffset..]);
        }

        return CompoundFileConstants.NoStream;
    }

    /// <summary>Finds the native directory name terminator without trusting the declared name length.</summary>
    /// <param name="characters">The fixed-size UTF-16 name buffer.</param>
    /// <returns>The byte count before the terminator, or the full buffer length.</returns>
    private static int ProbeNameByteLength(ReadOnlySpan<byte> characters)
    {
        var length = 0;
        while (length < characters.Length && BinaryPrimitives.ReadUInt16LittleEndian(characters[length..]) != 0)
        {
            length += sizeof(char);
        }

        return length;
    }

    /// <summary>Creates payload allocation tables only when a metadata stream is opened.</summary>
    /// <param name="file">The container stream.</param>
    /// <param name="directory">The raw directory.</param>
    /// <param name="header">The validated header.</param>
    /// <param name="fat">The regular allocation table.</param>
    /// <param name="miniFat">The mini allocation table.</param>
    /// <param name="cacheSectors">Whether payload reads cache complete physical sectors.</param>
    /// <returns>The allocation tables.</returns>
    private static CompoundFileTables CreateProbeTables(Stream file, byte[] directory, in CompoundFileHeader header, int[] fat, int[] miniFat, bool cacheSectors = true)
    {
        var root = directory.AsSpan(0, CompoundFileConstants.DirectoryEntrySize);
        var start = BinaryPrimitives.ReadInt32LittleEndian(root[CompoundFileLayoutOffsets.EntryStartSector..]);
        var rawSize = BinaryPrimitives.ReadInt64LittleEndian(root[CompoundFileLayoutOffsets.EntrySize..]);
        var size = header.MajorVersion == CompoundFileConstants.MajorVersion3 ? (long)(uint)rawSize : rawSize;
        if (size < 0)
        {
            throw Corrupt();
        }

        return new(
            cacheSectors ? new ProbePayloadView(file, 1 << header.SectorShift) : EncryptedPackageProbeReader.GetPayloadStream(file),
            header.SectorShift,
            fat,
            miniFat,
            start,
            size);
    }

    /// <summary>Creates the node for a directory entry.</summary>
    /// <param name="entry">The directory entry.</param>
    /// <param name="tables">The allocation tables.</param>
    /// <param name="loadChildren">The optional loader for a storage's direct children.</param>
    /// <returns>The node.</returns>
    private static CompoundFileNode CreateNode(in CompoundFileRawDirectoryEntry entry, CompoundFileTables tables, Func<SortedDictionary<string, CompoundFileNode>>? loadChildren = null)
    {
        if (entry.Name is null)
        {
            throw Corrupt();
        }

        var node = entry.Type switch
        {
            CompoundFileConstants.TypeStorage => CompoundFileNode.CreateStorage(entry.Name, loadChildren),
            CompoundFileConstants.TypeStream => CompoundFileNode.CreateStream(entry.Name, new(tables.CreateChain(entry.Start, entry.Size))),
            _ => throw Corrupt(),
        };

        return ApplyEntryMetadata(node, entry);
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

    /// <summary>Creates the direct native error for an invalid mini-sector link.</summary>
    /// <returns>The structured-storage corruption failure.</returns>
    [SuppressMessage("Usage", "CA2201:Do not raise reserved exception types", Justification = "WPF propagates this COMException when reading a free mini-sector link.")]
    private static COMException MiniChainFailure()
    {
        const int corruptDocFile = unchecked((int)0x80030109);
        return new("The docfile has been corrupted. (0x80030109)", corruptDocFile);
    }

    /// <summary>Separates metadata validation from container opening and marker lookup exception handling.</summary>
    /// <param name="directory">The raw directory.</param>
    /// <param name="child">The root sibling tree.</param>
    /// <param name="dataSpaces">The optional DataSpaces storage.</param>
    /// <param name="header">The validated container header.</param>
    /// <param name="fat">The container allocation table.</param>
    internal sealed class RootProbe(byte[] directory, int child, EncryptedPackageDataSpaceReader.IDataSpaceStorage? dataSpaces, CompoundFileHeader header, int[] fat)
    {
        /// <summary>The initialized reference map used when querying a stream.</summary>
        private EncryptedPackageDataSpaceReader.ReferenceMap? _references;

        /// <summary>Validates eagerly initialized metadata without changing its exception types.</summary>
        internal void ValidateDataSpaces()
        {
            if (dataSpaces is null)
            {
                return;
            }

            _references = EncryptedPackageDataSpaceReader.Initialize(dataSpaces);
        }

        /// <summary>Finds the root marker without opening its payload.</summary>
        /// <param name="name">The requested marker.</param>
        /// <returns>Whether the root stream exists.</returns>
        internal bool HasRootStream(string name)
        {
            _references?.ValidateStreamLookup(name);
            try
            {
                var marker = FindProbeEntry(directory, child, name);
                return marker >= 0 && directory[(marker * CompoundFileConstants.DirectoryEntrySize) + CompoundFileLayoutOffsets.EntryObjectType] == CompoundFileConstants.TypeStream;
            }
            catch (IOException)
            {
                // WPF's final StreamExists lookup treats a corrupt marker search path as an absent stream.
                return false;
            }
        }

        /// <summary>Resolves the mapped transform stack for an existing root stream.</summary>
        /// <param name="name">The root stream name.</param>
        /// <returns>The serialized transform classes.</returns>
        internal EncryptedPackageDataSpaceReader.TransformDefinition?[] GetTransforms(string name) => _references?.GetTransforms(name) ?? [];

        /// <summary>Builds the complete tree for a storage handle from the directory and FAT read during the probe.</summary>
        /// <param name="file">The original stream that backs the returned tree.</param>
        /// <param name="tables">The allocation tables bound to the original stream.</param>
        /// <returns>The root node.</returns>
        internal CompoundFileNode LoadTree(Stream file, out CompoundFileTables tables)
        {
            var root = ParseEntry(directory, header.MajorVersion);
            var miniFat = ReadMiniFat(file, fat, header.SectorShift, header.FirstMiniFatSector);
            tables = new(file, header.SectorShift, fat, miniFat, root.Start, root.Size);
            var storage = new DeferredDirectory(directory, header.MajorVersion, tables, child);
            return CreateRoot(root, () => storage.LoadChildren(child));
        }
    }

    /// <summary>Materializes only the direct children of an accessed storage.</summary>
    /// <param name="directory">The raw directory entries.</param>
    /// <param name="version">The compound file major version.</param>
    /// <param name="tables">The backing allocation tables.</param>
    /// <param name="first">The root storage's first sibling identifier.</param>
    private sealed class DeferredDirectory(byte[] directory, ushort version, CompoundFileTables tables, int first)
    {
        /// <summary>The number of directory pointers to each entry, saturated at two.</summary>
        private readonly byte[] _incomingReferences = CountReferences(directory, first);

        /// <summary>The directory identifiers already attached to a parent, including the root.</summary>
        private readonly HashSet<int> _attached = [0];

        /// <summary>Serializes attachment of direct children to their respective parents.</summary>
        private readonly Lock _gate = new();

        /// <summary>Reads the sibling tree for one parent without opening its child storages.</summary>
        /// <param name="first">The first sibling identifier.</param>
        /// <returns>The direct children.</returns>
        internal SortedDictionary<string, CompoundFileNode> LoadChildren(int first)
        {
            try
            {
                return ReadChildren(first);
            }
            catch (IOException)
            {
                throw EncryptedPackageEnvelope.CreateStorageFailure(EncryptedPackageEnvelope.CompoundFileFailure);
            }
        }

        /// <summary>Counts physical pointers without parsing or opening unrelated directory entries.</summary>
        /// <param name="bytes">The raw directory.</param>
        /// <param name="first">The root storage's first sibling identifier.</param>
        /// <returns>The incoming reference counts.</returns>
        private static byte[] CountReferences(byte[] bytes, int first)
        {
            var counts = new byte[bytes.Length / CompoundFileConstants.DirectoryEntrySize];
            var pending = new Stack<int>();
            CountReference(first, counts, pending);
            while (pending.TryPop(out var index))
            {
                var entry = bytes.AsSpan(index * CompoundFileConstants.DirectoryEntrySize, CompoundFileConstants.DirectoryEntrySize);
                var type = entry[CompoundFileLayoutOffsets.EntryObjectType];
                if (type is CompoundFileConstants.TypeStorage or CompoundFileConstants.TypeStream)
                {
                    CountReference(BinaryPrimitives.ReadInt32LittleEndian(entry[CompoundFileLayoutOffsets.EntryLeft..]), counts, pending);
                    CountReference(BinaryPrimitives.ReadInt32LittleEndian(entry[CompoundFileLayoutOffsets.EntryRight..]), counts, pending);
                }

                if (type == CompoundFileConstants.TypeStorage)
                {
                    CountReference(BinaryPrimitives.ReadInt32LittleEndian(entry[CompoundFileLayoutOffsets.EntryChild..]), counts, pending);
                }
            }

            return counts;
        }

        /// <summary>Counts a pointer when it refers to a directory entry.</summary>
        /// <param name="target">The referenced directory identifier.</param>
        /// <param name="counts">The incoming reference counts.</param>
        /// <param name="pending">The entries whose pointers have yet to be read.</param>
        private static void CountReference(int target, byte[] counts, Stack<int> pending)
        {
            const byte multipleReferences = 2;
            if ((uint)target >= (uint)counts.Length || counts[target] >= multipleReferences)
            {
                return;
            }

            if (counts[target] == 0)
            {
                pending.Push(target);
            }

            counts[target]++;
        }

        /// <summary>Reads and attaches one sibling tree as a unit.</summary>
        /// <param name="first">The first sibling identifier.</param>
        /// <returns>The direct children.</returns>
        private SortedDictionary<string, CompoundFileNode> ReadChildren(int first)
        {
            SortedDictionary<string, CompoundFileNode> children = new(CompoundFileNameComparer.Instance);
            var pending = new Stack<int>();
            var visited = new HashSet<int>();
            pending.Push(first);
            lock (_gate)
            {
                while (pending.TryPop(out var identifier))
                {
                    if (identifier == CompoundFileConstants.NoStream)
                    {
                        continue;
                    }

                    if ((uint)identifier >= (uint)_incomingReferences.Length || _incomingReferences[identifier] > 1
                        || _attached.Contains(identifier)
                        || !visited.Add(identifier))
                    {
                        throw Corrupt();
                    }

                    var entry = ParseEntry(directory.AsSpan(identifier * CompoundFileConstants.DirectoryEntrySize), version);
                    var node = CreateNode(entry, tables, entry.Type == CompoundFileConstants.TypeStorage ? () => LoadChildren(entry.Child) : null);
                    if (!children.TryAdd(node.Name, node))
                    {
                        throw Corrupt();
                    }

                    pending.Push(entry.Right);
                    pending.Push(entry.Left);
                }

                _attached.UnionWith(visited);
            }

            return children;
        }
    }

    /// <summary>Exposes one storage's immediate children while deferring unrelated directory and payload validation.</summary>
    /// <param name="directory">The raw directory.</param>
    /// <param name="child">The storage's first child.</param>
    /// <param name="tables">The lazily initialized payload tables.</param>
    /// <param name="miniTables">The lazily initialized mini-stream tables.</param>
    /// <param name="version">The compound file major version.</param>
    private sealed class ProbeStorage(
        byte[] directory,
        int child,
        Lazy<CompoundFileTables> tables,
        Lazy<ProbeMiniAllocation> miniTables,
        ushort version) : EncryptedPackageDataSpaceReader.IDataSpaceStorage
    {
        /// <inheritdoc />
        public Stream? OpenStream(string name)
        {
            var identifier = FindProbeEntry(directory, child, name);
            if (!HasType(identifier, CompoundFileConstants.TypeStream))
            {
                return null;
            }

            var entry = ParseEntry(Entry(identifier), version);
            return new ProbeContentStream(() => OpenContentChain(entry), entry.Size);
        }

        /// <inheritdoc />
        public EncryptedPackageDataSpaceReader.IDataSpaceStorage? OpenStorage(string name)
        {
            var identifier = FindProbeEntry(directory, child, name);
            if (!HasType(identifier, CompoundFileConstants.TypeStorage))
            {
                return null;
            }

            var first = BinaryPrimitives.ReadInt32LittleEndian(Entry(identifier)[CompoundFileLayoutOffsets.EntryChild..]);
            return new ProbeStorage(directory, first, tables, miniTables, version);
        }

        /// <inheritdoc />
        public IEnumerable<string> GetStreamNames() => GetNames(CompoundFileConstants.TypeStream);

        /// <inheritdoc />
        public IEnumerable<string> GetStorageNames() => GetNames(CompoundFileConstants.TypeStorage);

        /// <summary>Creates the direct native enumeration exception exposed by WPF metadata initialization.</summary>
        /// <returns>The structured-storage enumeration failure.</returns>
        [SuppressMessage(
            "Usage",
            "CA2201:Do not raise reserved exception types",
            Justification = "WPF propagates IEnumSTATSTG corruption as a direct COMException during DataSpaces metadata enumeration.")]
        private static COMException CorruptEnumeration()
        {
            const int corruptDocFile = unchecked((int)0x80030109);
            return new("The docfile has been corrupted. (0x80030109)", corruptDocFile);
        }

        /// <summary>Reads one bounded raw entry.</summary>
        /// <param name="identifier">The directory identifier.</param>
        /// <returns>The entry bytes.</returns>
        private ReadOnlySpan<byte> Entry(int identifier) => directory.AsSpan(identifier * CompoundFileConstants.DirectoryEntrySize, CompoundFileConstants.DirectoryEntrySize);

        /// <summary>Checks the object type after a directed lookup.</summary>
        /// <param name="identifier">The identifier, or minus one.</param>
        /// <param name="type">The requested object type.</param>
        /// <returns>Whether the object has that type.</returns>
        private bool HasType(int identifier, byte type) => identifier >= 0 && Entry(identifier)[CompoundFileLayoutOffsets.EntryObjectType] == type;

        /// <summary>Enumerates the current storage's sibling tree without descending into any child storage.</summary>
        /// <param name="type">The selected object type.</param>
        /// <returns>The immediate child names.</returns>
        private List<string> GetNames(byte type)
        {
            var names = new List<string>();
            var visited = new HashSet<int>();
            var pending = new Stack<int>();
            var current = child;
            while (current != CompoundFileConstants.NoStream || pending.Count > 0)
            {
                PushLeft(current, visited, pending);
                current = pending.Pop();
                var entry = Entry(current);
                if (entry[CompoundFileLayoutOffsets.EntryObjectType] == type)
                {
                    var declaredLength = BinaryPrimitives.ReadUInt16LittleEndian(entry[CompoundFileLayoutOffsets.EntryNameBytes..]);
                    if (declaredLength is < sizeof(char) or > CompoundFileConstants.MaxNameBytes || declaredLength % sizeof(char) != 0)
                    {
                        throw CorruptEnumeration();
                    }

                    var length = ProbeNameByteLength(entry[..CompoundFileConstants.MaxNameBytes]);
                    if (length >= CompoundFileConstants.MaxNameBytes || declaredLength != length + sizeof(char))
                    {
                        throw CorruptEnumeration();
                    }

                    names.Add(Encoding.Unicode.GetString(entry[..length]));
                }

                current = BinaryPrimitives.ReadInt32LittleEndian(entry[CompoundFileLayoutOffsets.EntryRight..]);
            }

            return names;
        }

        /// <summary>Validates only allocation prefixes needed by the opened metadata stream.</summary>
        /// <param name="entry">The selected stream metadata.</param>
        /// <returns>The bounded content chain.</returns>
        private IProbeContent? OpenContentChain(in CompoundFileRawDirectoryEntry entry)
        {
            if (entry.Size == 0)
            {
                return null;
            }

            if (entry.Size < CompoundFileConstants.MiniStreamCutoff)
            {
                var root = Entry(0);
                var rootStart = BinaryPrimitives.ReadInt32LittleEndian(root[CompoundFileLayoutOffsets.EntryStartSector..]);
                return new ProbeMiniContent(miniTables.Value, rootStart, entry.Start, entry.Size);
            }

            var allocation = tables.Value;
            var physicalCount = Math.Min(allocation.Fat.Length, Math.Max(0, (allocation.File.Length >> allocation.SectorShift) - 1));
            var validator = new ProbeChainValidator(sector => allocation.Fat[sector], physicalCount, entry.Start, allocation.SectorShift);
            return new ProbeContent(allocation.CreateChain(entry.Start, entry.Size)!, validator);
        }

        /// <summary>Pushes a bounded sibling left path for enumeration.</summary>
        /// <param name="current">The first sibling.</param>
        /// <param name="visited">The cycle markers.</param>
        /// <param name="pending">The traversal stack.</param>
        private void PushLeft(int current, HashSet<int> visited, Stack<int> pending)
        {
            while (current != CompoundFileConstants.NoStream)
            {
                if (current <= 0 || current >= directory.Length / CompoundFileConstants.DirectoryEntrySize || !visited.Add(current))
                {
                    throw CorruptEnumeration();
                }

                pending.Push(current);
                current = BinaryPrimitives.ReadInt32LittleEndian(Entry(current)[CompoundFileLayoutOffsets.EntryLeft..]);
            }
        }
    }

    /// <summary>Validates only allocation sectors actually requested by metadata reads.</summary>
    /// <param name="successor">Reads the successor of a sector from the allocation table.</param>
    /// <param name="capacity">The number of addressable allocation entries.</param>
    /// <param name="first">The first chain sector.</param>
    /// <param name="shift">The sector size logarithm.</param>
    private sealed class ProbeChainValidator(Func<int, int> successor, long capacity, int first, int shift)
    {
        /// <summary>The resolved unique sector prefix.</summary>
        private readonly List<int> _sectors = [];

        /// <summary>The physical sectors already reached by this chain.</summary>
        private readonly HashSet<int> _visited = [];

        /// <summary>Gets the sector size logarithm.</summary>
        internal int Shift => shift;

        /// <summary>Checks the requested chain prefix without reading or revisiting its payload.</summary>
        /// <param name="index">The last required sector index.</param>
        internal void ValidateThrough(long index)
            => _ = Resolve(index);

        /// <summary>Resolves a requested sector without following an unused chain tail.</summary>
        /// <param name="index">The zero-based chain index.</param>
        /// <returns>The physical sector identifier.</returns>
        internal int Resolve(long index)
        {
            if (index < 0 || index >= capacity)
            {
                throw Corrupt();
            }

            while (_sectors.Count <= index)
            {
                var sector = _sectors.Count == 0 ? first : successor(_sectors[^1]);
                if (sector < 0 || sector >= capacity || !_visited.Add(sector))
                {
                    throw Corrupt();
                }

                _sectors.Add(sector);
            }

            return _sectors[(int)index];
        }
    }

    /// <summary>Pairs a metadata chain with incremental cycle validation.</summary>
    /// <param name="chain">The nonowning payload chain.</param>
    /// <param name="validator">The requested-sector validator.</param>
    private sealed class ProbeContent(CompoundFileSectorChain chain, ProbeChainValidator validator) : IProbeContent
    {
        /// <summary>Reads a bounded payload range after validating its requested allocation prefix.</summary>
        /// <param name="position">The logical byte position.</param>
        /// <param name="buffer">The destination bytes.</param>
        /// <returns>The number of bytes read.</returns>
        public int Read(long position, Span<byte> buffer)
        {
            var count = (int)Math.Min(buffer.Length, chain.Length - position);
            var total = 0;
            var sectorSize = 1 << validator.Shift;
            while (total < count)
            {
                var offset = position + total;
                validator.ValidateThrough(offset >> validator.Shift);
                var size = Math.Min(count - total, sectorSize - (int)(offset % sectorSize));
                total += chain.Read(offset, buffer.Slice(total, size));
            }

            return total;
        }
    }

    /// <summary>Resolves mini FAT pages only when a metadata read needs an entry in that page.</summary>
    /// <param name="tables">The regular container allocation tables.</param>
    /// <param name="first">The first mini FAT sector.</param>
    /// <param name="count">The declared number of mini FAT sectors.</param>
    /// <param name="physicalCount">The number of complete addressable file sectors.</param>
    private sealed class ProbeMiniAllocation(CompoundFileTables tables, int first, uint count, long physicalCount)
    {
        /// <summary>The cached mini FAT pages.</summary>
        private readonly Dictionary<int, int[]> _pages = [];

        /// <summary>The incrementally resolved mini FAT allocation chain.</summary>
        private readonly ProbeChainValidator _chain = new(sector => tables.Fat[sector], physicalCount, first, tables.SectorShift);

        /// <summary>Gets the container tables.</summary>
        internal CompoundFileTables Tables => tables;

        /// <summary>Gets the physical-sector allocation bound.</summary>
        internal long PhysicalCount => physicalCount;

        /// <summary>Gets the addressable mini-sector entry count.</summary>
        internal long Capacity => (long)count * ((1 << tables.SectorShift) / sizeof(int));

        /// <summary>Reads an allocation entry without reading later mini FAT pages.</summary>
        /// <param name="sector">The mini-sector identifier.</param>
        /// <returns>The following mini-sector identifier.</returns>
        internal int Successor(int sector)
        {
            var entriesPerPage = (1 << tables.SectorShift) / sizeof(int);
            var page = sector / entriesPerPage;
            if ((uint)page >= count)
            {
                throw Corrupt();
            }

            ref var entries = ref CollectionsMarshal.GetValueRefOrAddDefault(_pages, page, out _);
            if (entries is null)
            {
                var physical = _chain.Resolve(page);
                var bytes = new byte[1 << tables.SectorShift];
                ReadSectorAt(tables.File, physical, tables.SectorShift, bytes);
                entries = new int[entriesPerPage];
                for (var index = 0; index < entries.Length; index++)
                {
                    entries[index] = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(index * sizeof(int)));
                }
            }

            return entries[sector % entriesPerPage];
        }
    }

    /// <summary>Reads mini-sector payloads with lazy allocation and root-container traversal.</summary>
    /// <param name="allocation">The lazy mini allocation pages.</param>
    /// <param name="rootStart">The root mini-container's first physical sector.</param>
    /// <param name="first">The metadata stream's first mini sector.</param>
    /// <param name="length">The metadata stream's declared byte length.</param>
    private sealed class ProbeMiniContent(ProbeMiniAllocation allocation, int rootStart, int first, long length) : IProbeContent
    {
        /// <summary>The bounded logical prefix, which may contain repeated physical mini sectors.</summary>
        private readonly List<int> _sectors = [first];

        /// <summary>The root mini-container's incremental physical-sector chain.</summary>
        private readonly ProbeChainValidator _container = new(
            sector => allocation.Tables.Fat[sector],
            allocation.PhysicalCount,
            rootStart,
            allocation.Tables.SectorShift);

        /// <summary>The bounded logical stream buffer used by native mini-stream reads.</summary>
        private byte[]? _content;

        /// <inheritdoc />
        public int Read(long position, Span<byte> buffer)
        {
            if (_content is null)
            {
                var content = new byte[(int)length];
                var read = ReadContent(content);
                _content = read == content.Length ? content : content.AsSpan(0, read).ToArray();
            }

            if (position >= _content.Length)
            {
                return 0;
            }

            var count = (int)Math.Min(buffer.Length, _content.Length - position);
            _content.AsSpan((int)position, count).CopyTo(buffer);
            return count;
        }

        /// <summary>Reads contiguous mini-sector runs into the bounded logical stream buffer.</summary>
        /// <param name="buffer">The complete mini-stream buffer.</param>
        /// <returns>The content bytes available from the mini-container.</returns>
        private int ReadContent(Span<byte> buffer)
        {
            var total = 0;
            while (total < buffer.Length)
            {
                var index = total >> CompoundFileConstants.MiniSectorShift;
                var sector = Resolve(index);
                if (sector < 0 || sector >= allocation.Capacity)
                {
                    throw MiniChainFailure();
                }

                var size = ContiguousSize(index, sector, buffer.Length - total);
                var source = (long)sector << CompoundFileConstants.MiniSectorShift;
                var container = allocation.Tables.MiniContainer;
                if (container is null || source >= container.Length)
                {
                    return total;
                }

                size = (int)Math.Min(size, container.Length - source);
                _container.ValidateThrough((source + size - 1) >> allocation.Tables.SectorShift);
                var read = container.Read(source, buffer.Slice(total, size));
                total += read;
                if (read != size)
                {
                    return total;
                }
            }

            return total;
        }

        /// <summary>Finds the requested run of physically consecutive mini sectors.</summary>
        /// <param name="index">The first logical mini-sector index.</param>
        /// <param name="sector">The first physical mini-sector identifier.</param>
        /// <param name="remaining">The remaining logical byte count.</param>
        /// <returns>The contiguous byte count.</returns>
        private int ContiguousSize(int index, int sector, int remaining)
        {
            var size = Math.Min(remaining, CompoundFileConstants.MiniSectorSize);
            for (var next = 1; size < remaining && Resolve(index + next) == sector + next; next++)
            {
                size += Math.Min(remaining - size, CompoundFileConstants.MiniSectorSize);
            }

            return size;
        }

        /// <summary>Resolves only the bounded prefix requested by this mini stream.</summary>
        /// <param name="index">The logical mini-sector index.</param>
        /// <returns>The physical sector identifier or native invalid marker.</returns>
        private int Resolve(int index)
        {
            while (_sectors.Count <= index)
            {
                var previous = _sectors[^1];
                var next = previous < 0 ? previous : allocation.Successor(previous);
                _sectors.Add(next == CompoundFileConstants.EndOfChain ? previous + 1 : next);
            }

            return _sectors[index];
        }
    }

    /// <summary>Caches physical payload sectors using the full-sector reads made by native storage.</summary>
    /// <param name="file">The nonowning compound-file view.</param>
    /// <param name="sectorSize">The physical sector size.</param>
    private sealed class ProbePayloadView(Stream file, int sectorSize) : Stream
    {
        /// <summary>The single cached physical sector.</summary>
        private readonly byte[] _buffer = new byte[sectorSize];

        /// <summary>The cached sector offset, or minus one before the first read.</summary>
        private long _offset = -1;

        /// <inheritdoc />
        public override bool CanRead => true;

        /// <inheritdoc />
        public override bool CanSeek => true;

        /// <inheritdoc />
        public override bool CanWrite => false;

        /// <inheritdoc />
        public override long Length => file.Length;

        /// <inheritdoc />
        public override long Position { get; set; }

        /// <inheritdoc />
        public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

        /// <inheritdoc />
        public override int Read(Span<byte> buffer)
        {
            var total = 0;
            while (total < buffer.Length)
            {
                var offset = Position - (Position % sectorSize);
                if (offset != _offset)
                {
                    file.Position = offset;
                    if (file.Read(_buffer) != sectorSize)
                    {
                        throw Corrupt();
                    }

                    _offset = offset;
                }

                var start = (int)(Position - offset);
                var count = Math.Min(buffer.Length - total, sectorSize - start);
                _buffer.AsSpan(start, count).CopyTo(buffer[total..]);
                Position += count;
                total += count;
            }

            return total;
        }

        /// <inheritdoc />
        public override long Seek(long offset, SeekOrigin origin)
        {
            Position = origin switch
            {
                SeekOrigin.Begin => offset,
                SeekOrigin.Current => Position + offset,
                SeekOrigin.End => Length + offset,
                _ => throw new ArgumentOutOfRangeException(nameof(origin)),
            };
            return Position;
        }

        /// <inheritdoc />
        public override void Flush() => throw new NotSupportedException();

        /// <inheritdoc />
        public override void SetLength(long value) => throw new NotSupportedException();

        /// <inheritdoc />
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    /// <summary>Provides an independent read position over metadata content without owning the compound stream.</summary>
    /// <param name="open">Creates the payload chain only when content is first read.</param>
    /// <param name="length">The declared payload length.</param>
    private sealed class ProbeContentStream(Func<IProbeContent?> open, long length) : Stream
    {
        /// <summary>The deferred payload chain, which leaves existence checks independent of payload allocation.</summary>
        private readonly Lazy<IProbeContent?> _chain = new(open);

        /// <inheritdoc />
        public override bool CanRead => true;

        /// <inheritdoc />
        public override bool CanSeek => true;

        /// <inheritdoc />
        public override bool CanWrite => false;

        /// <inheritdoc />
        public override long Length => length;

        /// <inheritdoc />
        public override long Position { get; set; }

        /// <inheritdoc />
        public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

        /// <inheritdoc />
        public override int Read(Span<byte> buffer)
        {
            if (Position >= length || buffer.IsEmpty)
            {
                return 0;
            }

            var read = _chain.Value?.Read(Position, buffer) ?? 0;
            Position += read;
            return read;
        }

        /// <inheritdoc />
        public override long Seek(long offset, SeekOrigin origin)
        {
            Position = origin switch
            {
                SeekOrigin.Begin => offset,
                SeekOrigin.Current => Position + offset,
                SeekOrigin.End => length + offset,
                _ => throw new ArgumentOutOfRangeException(nameof(origin)),
            };
            return Position;
        }

        /// <inheritdoc />
        public override void Flush() => throw new NotSupportedException();

        /// <inheritdoc />
        public override void SetLength(long value) => throw new NotSupportedException();

        /// <inheritdoc />
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
