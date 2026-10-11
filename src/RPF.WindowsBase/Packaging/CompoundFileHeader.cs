// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Buffers.Binary;

namespace System.IO.Packaging;

/// <summary>The validated fields of a compound file header.</summary>
/// <param name="SectorShift">The base two logarithm of the regular sector size.</param>
/// <param name="MajorVersion">The major version, 3 or 4.</param>
/// <param name="FatSectorCount">The number of FAT sectors.</param>
/// <param name="FirstDirectorySector">The first directory sector.</param>
/// <param name="FirstMiniFatSector">The first mini FAT sector, or a negative value when there is none.</param>
/// <param name="FirstDifatSector">The first DIFAT sector, or a negative value when there is none.</param>
/// <param name="HeaderDifat">The 109 FAT sector identifiers stored in the header.</param>
internal readonly record struct CompoundFileHeader(
    int SectorShift,
    ushort MajorVersion,
    uint FatSectorCount,
    int FirstDirectorySector,
    int FirstMiniFatSector,
    int FirstDifatSector,
    int[] HeaderDifat)
{
    /// <summary>Parses and validates the header block of a container.</summary>
    /// <param name="bytes">The header block, which holds at least 512 bytes.</param>
    /// <returns>The parsed header.</returns>
    /// <exception cref="IOException">The header is not a valid compound file header.</exception>
    internal static CompoundFileHeader Parse(ReadOnlySpan<byte> bytes)
    {
        if (BinaryPrimitives.ReadUInt64LittleEndian(bytes) != CompoundFileConstants.Signature
            || BinaryPrimitives.ReadUInt16LittleEndian(bytes.Slice(CompoundFileLayoutOffsets.ByteOrder)) != CompoundFileConstants.ByteOrderMark)
        {
            throw new IOException(CompoundFileMessages.CorruptContainer);
        }

        var majorVersion = BinaryPrimitives.ReadUInt16LittleEndian(bytes.Slice(CompoundFileLayoutOffsets.MajorVersion));
        var shift = majorVersion switch
        {
            CompoundFileConstants.MajorVersion3 => CompoundFileConstants.Shift512,
            CompoundFileConstants.MajorVersion4 => CompoundFileConstants.Shift4096,
            _ => throw new IOException(CompoundFileMessages.CorruptContainer),
        };

        if (BinaryPrimitives.ReadUInt16LittleEndian(bytes.Slice(CompoundFileLayoutOffsets.SectorShift)) != shift
            || BinaryPrimitives.ReadUInt16LittleEndian(bytes.Slice(CompoundFileLayoutOffsets.MiniSectorShift)) != CompoundFileConstants.MiniSectorShift
            || BinaryPrimitives.ReadInt32LittleEndian(bytes.Slice(CompoundFileLayoutOffsets.MiniStreamCutoff)) != CompoundFileConstants.MiniStreamCutoff)
        {
            throw new IOException(CompoundFileMessages.CorruptContainer);
        }

        var difat = new int[CompoundFileConstants.HeaderDifatEntries];
        for (var i = 0; i < difat.Length; i++)
        {
            difat[i] = BinaryPrimitives.ReadInt32LittleEndian(bytes.Slice(CompoundFileLayoutOffsets.HeaderDifat + (i * sizeof(int))));
        }

        return new(
            shift,
            majorVersion,
            BinaryPrimitives.ReadUInt32LittleEndian(bytes.Slice(CompoundFileLayoutOffsets.FatSectorCount)),
            BinaryPrimitives.ReadInt32LittleEndian(bytes.Slice(CompoundFileLayoutOffsets.FirstDirectorySector)),
            BinaryPrimitives.ReadInt32LittleEndian(bytes.Slice(CompoundFileLayoutOffsets.FirstMiniFatSector)),
            BinaryPrimitives.ReadInt32LittleEndian(bytes.Slice(CompoundFileLayoutOffsets.FirstDifatSector)),
            difat);
    }
}
