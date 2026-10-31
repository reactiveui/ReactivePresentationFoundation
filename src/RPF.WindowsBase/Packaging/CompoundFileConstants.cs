// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.IO.Packaging;

/// <summary>Format constants of the OLE compound file (CFB) container used by <see cref="StorageInfo"/> and <see cref="StreamInfo"/>.</summary>
internal static class CompoundFileConstants
{
    /// <summary>The eight-byte file signature, read as a little-endian value.</summary>
    internal const ulong Signature = 0xE11AB1A1E011CFD0UL;

    /// <summary>The byte order mark that identifies little-endian containers.</summary>
    internal const ushort ByteOrderMark = 0xFFFE;

    /// <summary>The minor version written into new containers.</summary>
    internal const ushort MinorVersion = 0x003E;

    /// <summary>The major version of containers that use 512-byte sectors.</summary>
    internal const ushort MajorVersion3 = 3;

    /// <summary>The major version of containers that use 4096-byte sectors.</summary>
    internal const ushort MajorVersion4 = 4;

    /// <summary>The size of the container header in bytes.</summary>
    internal const int HeaderSize = 512;

    /// <summary>The number of DIFAT entries stored in the header.</summary>
    internal const int HeaderDifatEntries = 109;

    /// <summary>The size of one directory entry in bytes.</summary>
    internal const int DirectoryEntrySize = 128;

    /// <summary>The size of a class identifier in bytes.</summary>
    internal const int ClassIdSize = 16;

    /// <summary>The maximum size of a directory entry name in bytes, including the terminator.</summary>
    internal const int MaxNameBytes = 64;

    /// <summary>The maximum number of characters in an element name.</summary>
    internal const int MaxNameCharacters = 31;

    /// <summary>The log base two of the mini sector size.</summary>
    internal const int MiniSectorShift = 6;

    /// <summary>The size of a mini sector in bytes.</summary>
    internal const int MiniSectorSize = 1 << MiniSectorShift;

    /// <summary>Streams smaller than this many bytes are stored in the mini stream.</summary>
    internal const int MiniStreamCutoff = 4096;

    /// <summary>The log base two of the sector size of version 3 containers.</summary>
    internal const int Shift512 = 9;

    /// <summary>The log base two of the sector size of version 4 containers.</summary>
    internal const int Shift4096 = 12;

    /// <summary>The sector size of containers that use 512-byte sectors.</summary>
    internal const int SectorSize512 = 512;

    /// <summary>The sector size of containers that use 4096-byte sectors.</summary>
    internal const int SectorSize4096 = 4096;

    /// <summary>The largest sector size, which bounds the stack buffers used when writing a container.</summary>
    internal const int MaxSectorSize = SectorSize4096;

    /// <summary>The buffer size of the temporary and container file streams.</summary>
    internal const int FileBufferSize = 4096;

    /// <summary>The largest length of a stream, which is the largest size the 32-bit directory size field of a version 3 container holds.</summary>
    internal const long MaxStreamLength = uint.MaxValue;

    /// <summary>The size of the pooled chunks that hold modified stream content.</summary>
    internal const int BufferChunkSize = 4096;

    /// <summary>The size of the bounded copy buffer used when serializing containers.</summary>
    internal const int CopyBufferSize = 64 * 1024;

    /// <summary>Marks a free sector in the allocation tables.</summary>
    internal const int FreeSector = -1;

    /// <summary>Marks the last sector of a chain.</summary>
    internal const int EndOfChain = -2;

    /// <summary>Marks a sector that holds FAT entries.</summary>
    internal const int FatSector = -3;

    /// <summary>Marks a sector that holds DIFAT entries.</summary>
    internal const int DifatSector = -4;

    /// <summary>Denotes the absence of a directory sibling or child.</summary>
    internal const int NoStream = -1;

    /// <summary>Directory entry type for an unused slot.</summary>
    internal const byte TypeUnknown = 0;

    /// <summary>Directory entry type for a storage.</summary>
    internal const byte TypeStorage = 1;

    /// <summary>Directory entry type for a stream.</summary>
    internal const byte TypeStream = 2;

    /// <summary>Directory entry type for the root entry.</summary>
    internal const byte TypeRoot = 5;

    /// <summary>The red color of a directory tree node.</summary>
    internal const byte Red = 0;

    /// <summary>The black color of a directory tree node.</summary>
    internal const byte Black = 1;

    /// <summary>The name written into the root directory entry.</summary>
    internal const string RootEntryName = "Root Entry";
}
