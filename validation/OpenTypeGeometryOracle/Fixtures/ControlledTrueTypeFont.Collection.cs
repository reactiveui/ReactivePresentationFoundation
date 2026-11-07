// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.IO;

namespace RPF.FontOracle;

/// <summary>Builds TrueType collections with independently authored faces and shared tables.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Builds two TrueType faces with shared tables preceding the second face directory.</summary>
    /// <param name="version2">Whether to include the TTC version-two DSIG fields.</param>
    /// <param name="identity">The common native font-cache identity suffix.</param>
    /// <returns>The complete font collection.</returns>
    internal static byte[] CreateCollection(bool version2, string identity) =>
        CreateCollection(version2, identity, CreateCollectionFace);

    /// <summary>Builds a collection using a fixture for each selected face.</summary>
    /// <param name="version2">Whether to include the TTC version-two DSIG fields.</param>
    /// <param name="identity">The common native font-cache identity suffix.</param>
    /// <param name="createFace">Builds a standalone fixture for a face index and identity.</param>
    /// <returns>The complete font collection.</returns>
    private static byte[] CreateCollection(bool version2, string identity, Func<int, string, byte[]> createFace)
    {
        const uint collectionTag = 0x74746366;
        const int faceCount = 2;
        const int version2DsigSize = 12;
        var header = new byte[DirectoryHeaderSize + (faceCount * DoubleWordSize) + (version2 ? version2DsigSize : 0)];
        U32(header, 0, collectionTag);
        U32(header, 0x04, version2 ? 0x00020000U : 0x00010000U);
        U32(header, 0x08, faceCount);

        using var collection = new MemoryStream();
        collection.Write(header);
        var sharedTables = new Dictionary<uint, (byte[] Bytes, uint Offset)>();
        for (var faceIndex = 0; faceIndex < faceCount; faceIndex++)
        {
            U32(header, DirectoryHeaderSize + (faceIndex * DoubleWordSize), checked((uint)collection.Position));
            AppendCollectionFace(collection, createFace(faceIndex, identity), sharedTables);
        }

        collection.Position = 0;
        collection.Write(header);
        return collection.ToArray();
    }

    /// <summary>Builds independently distinguishable standalone faces for the collection.</summary>
    /// <param name="faceIndex">The face index in the collection.</param>
    /// <param name="identity">The common native font-cache identity suffix.</param>
    /// <returns>The standalone font.</returns>
    private static byte[] CreateCollectionFace(int faceIndex, string identity)
    {
        const uint headTag = 0x68656164;
        const uint cmapTag = 0x636D6170;
        const uint hmtxTag = 0x686D7478;
        const uint vmtxTag = 0x766D7478;
        const int glyphOneMetrics = DoubleWordSize;
        const int secondFaceLetterAGlyph = 2;
        const int secondFaceHeightShift = 200;
        const int secondFaceAdvanceWidth = 700;
        const int secondFaceAdvanceHeight = 1200;
        const int secondFaceTopBearing = 75;
        var tables = CopyFixtureTables(Create(
            verticalOffset: faceIndex * secondFaceHeightShift,
            curve: new($"{identity}Face{faceIndex}", null, null)));
        AddVerticalTables(tables);
        if (faceIndex == 1)
        {
            SetLetterAGlyph(tables[cmapTag], secondFaceLetterAGlyph);
            U16(tables[hmtxTag], glyphOneMetrics, secondFaceAdvanceWidth);
            U16(tables[vmtxTag], glyphOneMetrics, secondFaceAdvanceHeight);
            U16(tables[vmtxTag], glyphOneMetrics + WordSize, secondFaceTopBearing);
        }

        U32(tables[headTag], 0x08, 0);
        return Wrap(tables);
    }

    /// <summary>Changes the glyph index in the fixture's format-four segment for A.</summary>
    /// <param name="cmap">The controlled fixture's cmap.</param>
    /// <param name="glyphIndex">The replacement glyph index.</param>
    private static void SetLetterAGlyph(byte[] cmap, int glyphIndex)
    {
        const int letterADeltaOffset = 58;
        U16(cmap, letterADeltaOffset, glyphIndex - 'A');
    }

    /// <summary>Appends a face and points its directory to absolute collection table offsets.</summary>
    /// <param name="collection">The collection stream at the next directory offset.</param>
    /// <param name="font">The independently authored standalone font.</param>
    /// <param name="sharedTables">The table payloads already written for an earlier face.</param>
    private static void AppendCollectionFace(
        MemoryStream collection,
        byte[] font,
        Dictionary<uint, (byte[] Bytes, uint Offset)> sharedTables)
    {
        const uint headTag = 0x68656164;
        const int tableOffsetField = 8;
        const int tableLengthField = 12;
        var tableCount = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(0x04));
        var directory = font.AsSpan(0, DirectoryHeaderSize + (tableCount * DirectoryRecordSize));
        var directoryOffset = collection.Position;
        collection.Position += directory.Length;
        for (var index = 0; index < tableCount; index++)
        {
            var record = directory.Slice(DirectoryHeaderSize + (index * DirectoryRecordSize), DirectoryRecordSize);
            var tag = BinaryPrimitives.ReadUInt32BigEndian(record);
            var offset = checked((int)BinaryPrimitives.ReadUInt32BigEndian(record[tableOffsetField..]));
            var length = checked((int)BinaryPrimitives.ReadUInt32BigEndian(record[tableLengthField..]));
            var table = font.AsSpan(offset, length);
            if (tag == headTag)
            {
                U32(table, 0x08, 0);
            }

            if (!sharedTables.TryGetValue(tag, out var shared) || !table.SequenceEqual(shared.Bytes))
            {
                shared = (table.ToArray(), checked((uint)collection.Position));
                sharedTables[tag] = shared;
                collection.Write(table);
                collection.SetLength(Align(checked((int)collection.Length)));
                collection.Position = collection.Length;
            }

            U32(record, tableOffsetField, shared.Offset);
        }

        var end = collection.Position;
        collection.Position = directoryOffset;
        collection.Write(directory);
        collection.Position = end;
    }
}
