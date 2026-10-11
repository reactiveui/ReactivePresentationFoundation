// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.IO.Packaging;

/// <summary>Byte offsets of the header fields and directory entry fields of a compound file container.</summary>
internal static class CompoundFileLayoutOffsets
{
    /// <summary>The offset of the minor version field.</summary>
    internal const int MinorVersion = 24;

    /// <summary>The offset of the major version field.</summary>
    internal const int MajorVersion = 26;

    /// <summary>The offset of the byte order field.</summary>
    internal const int ByteOrder = 28;

    /// <summary>The offset of the sector shift field.</summary>
    internal const int SectorShift = 30;

    /// <summary>The offset of the mini sector shift field.</summary>
    internal const int MiniSectorShift = 32;

    /// <summary>The offset of the directory sector count field.</summary>
    internal const int DirectorySectorCount = 40;

    /// <summary>The offset of the FAT sector count field.</summary>
    internal const int FatSectorCount = 44;

    /// <summary>The offset of the first directory sector field.</summary>
    internal const int FirstDirectorySector = 48;

    /// <summary>The offset of the mini stream cutoff field.</summary>
    internal const int MiniStreamCutoff = 56;

    /// <summary>The offset of the first mini FAT sector field.</summary>
    internal const int FirstMiniFatSector = 60;

    /// <summary>The offset of the mini FAT sector count field.</summary>
    internal const int MiniFatSectorCount = 64;

    /// <summary>The offset of the first DIFAT sector field.</summary>
    internal const int FirstDifatSector = 68;

    /// <summary>The offset of the DIFAT sector count field.</summary>
    internal const int DifatSectorCount = 72;

    /// <summary>The offset of the first of the 109 DIFAT entries stored in the header.</summary>
    internal const int HeaderDifat = 76;

    /// <summary>The offset of the name length field within a directory entry.</summary>
    internal const int EntryNameBytes = 64;

    /// <summary>The offset of the object type field within a directory entry.</summary>
    internal const int EntryObjectType = 66;

    /// <summary>The offset of the color field within a directory entry.</summary>
    internal const int EntryColor = 67;

    /// <summary>The offset of the left sibling field within a directory entry.</summary>
    internal const int EntryLeft = 68;

    /// <summary>The offset of the right sibling field within a directory entry.</summary>
    internal const int EntryRight = 72;

    /// <summary>The offset of the child field within a directory entry.</summary>
    internal const int EntryChild = 76;

    /// <summary>The offset of the class identifier field within a directory entry.</summary>
    internal const int EntryClassId = 80;

    /// <summary>The offset of the state bits field within a directory entry.</summary>
    internal const int EntryStateBits = 96;

    /// <summary>The offset of the creation time field within a directory entry.</summary>
    internal const int EntryCreationTime = 100;

    /// <summary>The offset of the modification time field within a directory entry.</summary>
    internal const int EntryModificationTime = 108;

    /// <summary>The offset of the starting sector field within a directory entry.</summary>
    internal const int EntryStartSector = 116;

    /// <summary>The offset of the stream size field within a directory entry.</summary>
    internal const int EntrySize = 120;
}
