// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.IO.Packaging;
using System.Text;

namespace RPF.WindowsBase.Tests;

/// <summary>Shared fixtures for the compound storage parity tests, including an independent check of the serialized directory.</summary>
internal static class CompoundStorageParityHelpers
{
    /// <summary>The sector size of containers created on memory streams.</summary>
    internal const int SectorSize = 512;

    /// <summary>The number of FAT entries in one sector.</summary>
    private const int EntriesPerSector = SectorSize / sizeof(int);

    /// <summary>The size of a directory entry in bytes.</summary>
    private const int EntrySize = 128;

    /// <summary>The number of directory entries in one sector.</summary>
    private const int EntriesPerDirectorySector = SectorSize / EntrySize;

    /// <summary>The multiplier that spreads a byte pattern across its values.</summary>
    private const int PatternMultiplier = 31;

    /// <summary>The offset of the first directory sector in the header.</summary>
    private const int FirstDirectorySectorOffset = 48;

    /// <summary>The offset of the FAT sector count in the header.</summary>
    private const int FatSectorCountOffset = 44;

    /// <summary>The offset of the first DIFAT entry in the header.</summary>
    private const int HeaderDifatOffset = 76;

    /// <summary>The offset of the name length in a directory entry.</summary>
    private const int EntryNameLengthOffset = 64;

    /// <summary>The offset of the object type in a directory entry.</summary>
    private const int EntryTypeOffset = 66;

    /// <summary>The offset of the color in a directory entry.</summary>
    private const int EntryColorOffset = 67;

    /// <summary>The offset of the left sibling in a directory entry.</summary>
    private const int EntryLeftOffset = 68;

    /// <summary>The offset of the right sibling in a directory entry.</summary>
    private const int EntryRightOffset = 72;

    /// <summary>The offset of the child in a directory entry.</summary>
    private const int EntryChildOffset = 76;

    /// <summary>The red color code of the format.</summary>
    private const byte RedColor = 0;

    /// <summary>The black color code of the format.</summary>
    private const byte BlackColor = 1;

    /// <summary>The object type code of a storage.</summary>
    private const byte StorageType = 1;

    /// <summary>The object type code of the root entry.</summary>
    private const byte RootType = 5;

    /// <summary>The sibling identifier that denotes no entry.</summary>
    private const int NoStream = -1;

    /// <summary>The black height of an absent child.</summary>
    private const int AbsentBlackHeight = 1;

    /// <summary>Creates an empty container that writes to a memory stream.</summary>
    /// <param name="stream">The memory stream.</param>
    /// <returns>The container.</returns>
    internal static CompoundFileContainer CreateContainer(MemoryStream stream) => CompoundFileContainerFactory.CreateOnStream(stream, FileMode.Create);

    /// <summary>Opens the container that a memory stream holds.</summary>
    /// <param name="stream">The memory stream.</param>
    /// <returns>The container.</returns>
    internal static CompoundFileContainer OpenContainer(MemoryStream stream) => CompoundFileContainerFactory.CreateOnStream(stream);

    /// <summary>Builds a deterministic byte pattern.</summary>
    /// <param name="length">The number of bytes.</param>
    /// <param name="seed">The seed that changes the pattern.</param>
    /// <returns>The bytes.</returns>
    internal static byte[] Pattern(int length, int seed)
    {
        var bytes = new byte[length];
        for (var i = 0; i < length; i++)
        {
            bytes[i] = (byte)((i * PatternMultiplier) + seed);
        }

        return bytes;
    }

    /// <summary>Replaces the whole content of a stream element.</summary>
    /// <param name="info">The stream handle.</param>
    /// <param name="data">The new content.</param>
    internal static void WriteStream(StreamInfo info, byte[] data)
    {
        using var stream = info.GetStream(FileMode.Create);
        stream.Write(data, 0, data.Length);
    }

    /// <summary>Reads the whole content of a stream element.</summary>
    /// <param name="info">The stream handle.</param>
    /// <returns>The content.</returns>
    internal static byte[] ReadStream(StreamInfo info)
    {
        using var stream = info.GetStream(FileMode.Open, FileAccess.Read);
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }

    /// <summary>Lists the rule violations of the directory of a serialized container, parsed directly from the bytes.</summary>
    /// <param name="file">The serialized container.</param>
    /// <returns>The violations, which is empty for a valid directory.</returns>
    internal static List<string> ValidateDirectory(byte[] file)
    {
        var fat = ReadFat(file);
        var entries = ReadEntries(file, fat);
        var violations = new List<string>();
        for (var sid = 0; sid < entries.Length; sid++)
        {
            if (entries[sid].Type is RootType or StorageType)
            {
                ValidateSiblingTree(entries, entries[sid].Child, violations);
            }
        }

        return violations;
    }

    /// <summary>Reads the FAT of a container that lists its FAT sectors in the header.</summary>
    /// <param name="file">The serialized container.</param>
    /// <returns>The FAT entries.</returns>
    private static int[] ReadFat(byte[] file)
    {
        var fatSectorCount = (int)BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(FatSectorCountOffset));
        var fat = new int[fatSectorCount * EntriesPerSector];
        for (var k = 0; k < fatSectorCount; k++)
        {
            var sectorId = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(HeaderDifatOffset + (k * sizeof(int))));
            var offset = (sectorId + 1) * SectorSize;
            for (var j = 0; j < EntriesPerSector; j++)
            {
                fat[(k * EntriesPerSector) + j] = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(offset + (j * sizeof(int))));
            }
        }

        return fat;
    }

    /// <summary>Reads every directory entry by following the directory sector chain.</summary>
    /// <param name="file">The serialized container.</param>
    /// <param name="fat">The FAT.</param>
    /// <returns>The directory entries.</returns>
    private static DirectoryEntry[] ReadEntries(byte[] file, int[] fat)
    {
        var entries = new List<DirectoryEntry>();
        var sector = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(FirstDirectorySectorOffset));
        while (sector >= 0)
        {
            var offset = (sector + 1) * SectorSize;
            for (var e = 0; e < EntriesPerDirectorySector; e++)
            {
                entries.Add(ParseEntry(file.AsSpan(offset + (e * EntrySize), EntrySize)));
            }

            sector = fat[sector];
        }

        return entries.ToArray();
    }

    /// <summary>Parses one directory entry.</summary>
    /// <param name="entry">The 128 bytes of the entry.</param>
    /// <returns>The entry.</returns>
    private static DirectoryEntry ParseEntry(ReadOnlySpan<byte> entry)
    {
        var nameBytes = BinaryPrimitives.ReadUInt16LittleEndian(entry.Slice(EntryNameLengthOffset));
        var name = nameBytes == 0 ? string.Empty : Encoding.Unicode.GetString(entry.Slice(0, nameBytes - sizeof(char)));
        return new(
            name,
            entry[EntryTypeOffset],
            entry[EntryColorOffset],
            BinaryPrimitives.ReadInt32LittleEndian(entry.Slice(EntryLeftOffset)),
            BinaryPrimitives.ReadInt32LittleEndian(entry.Slice(EntryRightOffset)),
            BinaryPrimitives.ReadInt32LittleEndian(entry.Slice(EntryChildOffset)));
    }

    /// <summary>Checks one sibling tree for its root color, its colors, its black heights and its name order.</summary>
    /// <param name="entries">The directory entries.</param>
    /// <param name="root">The root of the sibling tree.</param>
    /// <param name="violations">Receives the violations.</param>
    private static void ValidateSiblingTree(DirectoryEntry[] entries, int root, List<string> violations)
    {
        if (root != NoStream && entries[root].Color != BlackColor)
        {
            violations.Add("The root of a sibling tree is not black.");
        }

        var previous = string.Empty;
        _ = CheckSubtree(entries, root, violations, ref previous);
    }

    /// <summary>Checks a subtree in order, returning its black height.</summary>
    /// <param name="entries">The directory entries.</param>
    /// <param name="sid">The root of the subtree.</param>
    /// <param name="violations">Receives the violations.</param>
    /// <param name="previous">The name of the previous entry in order.</param>
    /// <returns>The black height of the subtree, counting the absent children as black.</returns>
    private static int CheckSubtree(DirectoryEntry[] entries, int sid, List<string> violations, ref string previous)
    {
        if (sid == NoStream)
        {
            return AbsentBlackHeight;
        }

        var entry = entries[sid];
        var leftHeight = CheckSubtree(entries, entry.Left, violations, ref previous);
        if (previous.Length > 0 && Compare(previous, entry.Name) >= 0)
        {
            violations.Add($"'{entry.Name}' is out of order after '{previous}'.");
        }

        previous = entry.Name;
        var rightHeight = CheckSubtree(entries, entry.Right, violations, ref previous);
        if (leftHeight != rightHeight)
        {
            violations.Add($"Black heights differ below '{entry.Name}'.");
        }

        var redChild = IsRed(entries, entry.Left) || IsRed(entries, entry.Right);
        if (entry.Color == RedColor && redChild)
        {
            violations.Add($"Red '{entry.Name}' has a red child.");
        }

        return leftHeight + (entry.Color == BlackColor ? 1 : 0);
    }

    /// <summary>Determines whether a sibling is a red entry.</summary>
    /// <param name="entries">The directory entries.</param>
    /// <param name="sid">The sibling identifier.</param>
    /// <returns><see langword="true"/> when the sibling exists and is red.</returns>
    private static bool IsRed(DirectoryEntry[] entries, int sid) => sid != NoStream && entries[sid].Color == RedColor;

    /// <summary>Compares two names with the directory rule: shorter first, then case-insensitively.</summary>
    /// <param name="left">The first name.</param>
    /// <param name="right">The second name.</param>
    /// <returns>A negative, zero or positive value.</returns>
    private static int Compare(string left, string right)
    {
        return left.Length != right.Length
            ? left.Length - right.Length
            : string.CompareOrdinal(left.ToUpperInvariant(), right.ToUpperInvariant());
    }

    /// <summary>A parsed directory entry.</summary>
    /// <param name="Name">The element name.</param>
    /// <param name="Type">The object type.</param>
    /// <param name="Color">The color.</param>
    /// <param name="Left">The left sibling.</param>
    /// <param name="Right">The right sibling.</param>
    /// <param name="Child">The child tree root.</param>
    private readonly record struct DirectoryEntry(string Name, byte Type, byte Color, int Left, int Right, int Child);
}
