// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.IO.Packaging;

/// <summary>
/// Reads the bytes of one sector chain. Sectors are resolved through an allocation table (the FAT or the mini FAT),
/// and the sector bytes come either from the container file or from the mini stream container.
/// </summary>
internal sealed class CompoundFileSectorChain
{
    /// <summary>The tables whose container stream holds the sectors, used for chains of regular sectors.</summary>
    private readonly CompoundFileTables? _owner;

    /// <summary>The chain that reads the mini stream container, used for chains of mini sectors.</summary>
    private readonly CompoundFileSectorChain? _miniContainer;

    /// <summary>The allocation table that links the sectors.</summary>
    private readonly int[] _table;

    /// <summary>The first sector of the chain.</summary>
    private readonly int _startSector;

    /// <summary>The base two logarithm of the sector size of this chain.</summary>
    private readonly int _shift;

    /// <summary>Whether the sectors are regular file sectors, whose first sector follows the header.</summary>
    private readonly bool _fileSectors;

    /// <summary>The logical length of the chain in bytes.</summary>
    private readonly long _length;

    /// <summary>The chain index of the cached sector.</summary>
    private int _cachedIndex;

    /// <summary>The sector at the cached chain index.</summary>
    private int _cachedSector;

    /// <summary>Initializes a new instance of the <see cref="CompoundFileSectorChain"/> class.</summary>
    /// <param name="owner">The tables whose container stream holds the sectors, or <see langword="null"/> for a mini chain.</param>
    /// <param name="miniContainer">The mini stream container chain, or <see langword="null"/> for a file chain.</param>
    /// <param name="table">The allocation table.</param>
    /// <param name="startSector">The first sector of the chain.</param>
    /// <param name="length">The logical length of the chain in bytes.</param>
    /// <param name="shift">The base two logarithm of the sector size.</param>
    /// <param name="fileSectors">Whether the sectors are regular file sectors.</param>
    private CompoundFileSectorChain(CompoundFileTables? owner, CompoundFileSectorChain? miniContainer, int[] table, int startSector, long length, int shift, bool fileSectors)
    {
        _owner = owner;
        _miniContainer = miniContainer;
        _table = table;
        _startSector = startSector;
        _length = length;
        _shift = shift;
        _fileSectors = fileSectors;
        _cachedSector = startSector;
    }

    /// <summary>Gets the number of logical bytes in the chain.</summary>
    internal long Length => _length;

    /// <summary>Creates a chain of regular sectors that are read from the container file.</summary>
    /// <param name="owner">The tables whose container stream holds the sectors.</param>
    /// <param name="table">The FAT.</param>
    /// <param name="startSector">The first sector of the chain.</param>
    /// <param name="length">The logical length of the chain in bytes.</param>
    /// <param name="shift">The base two logarithm of the sector size.</param>
    /// <returns>The chain.</returns>
    internal static CompoundFileSectorChain ForFile(CompoundFileTables owner, int[] table, int startSector, long length, int shift)
        => new(owner, null, table, startSector, length, shift, fileSectors: true);

    /// <summary>Creates a chain of mini sectors whose bytes are stored in the mini stream container.</summary>
    /// <param name="miniContainer">The chain that reads the mini stream container.</param>
    /// <param name="miniTable">The mini FAT.</param>
    /// <param name="startSector">The first mini sector of the chain.</param>
    /// <param name="length">The logical length of the chain in bytes.</param>
    /// <returns>The chain.</returns>
    internal static CompoundFileSectorChain ForMiniStream(CompoundFileSectorChain miniContainer, int[] miniTable, int startSector, long length)
        => new(null, miniContainer, miniTable, startSector, length, CompoundFileConstants.MiniSectorShift, fileSectors: false);

    /// <summary>Reads bytes from the chain, starting at a logical position.</summary>
    /// <param name="position">The logical position within the chain.</param>
    /// <param name="buffer">The destination buffer.</param>
    /// <returns>The number of bytes read, which is less than the buffer length only at the end of the chain.</returns>
    internal int Read(long position, Span<byte> buffer)
    {
        if (position < 0 || position >= _length || buffer.IsEmpty)
        {
            return 0;
        }

        var total = (int)Math.Min(buffer.Length, _length - position);
        var end = position + total;
        var sectorSize = 1 << _shift;
        var last = (end - 1) >> _shift;
        for (var index = position >> _shift; index <= last; index++)
        {
            var sectorStart = index << _shift;
            var from = Math.Max(position, sectorStart);
            var count = (int)(Math.Min(end, sectorStart + sectorSize) - from);
            var sector = SectorAt(index);
            var offset = ((long)sector << _shift) + (_fileSectors ? sectorSize : 0) + (from - sectorStart);
            ReadRaw(offset, buffer.Slice((int)(from - position), count));
        }

        return total;
    }

    /// <summary>Returns the sector that follows the given sector in the allocation table.</summary>
    /// <param name="sector">The current sector.</param>
    /// <returns>The next sector identifier, which may mark the end of the chain.</returns>
    private int Successor(int sector) => _table[ValidSector(sector)];

    /// <summary>Checks that a sector identifier refers to an allocated table entry.</summary>
    /// <param name="sector">The sector identifier.</param>
    /// <returns>The same identifier.</returns>
    private int ValidSector(int sector)
    {
        if (sector < 0 || sector >= _table.Length)
        {
            throw new IOException(CompoundFileMessages.CorruptContainer);
        }

        return sector;
    }

    /// <summary>Resolves the sector that holds the given chain index, walking forward from the cached position when possible.</summary>
    /// <param name="index">The zero-based sector index within the chain.</param>
    /// <returns>The sector identifier.</returns>
    private int SectorAt(long index)
    {
        if (index < _cachedIndex)
        {
            _cachedIndex = 0;
            _cachedSector = _startSector;
        }

        while (_cachedIndex < index)
        {
            _cachedSector = Successor(_cachedSector);
            _cachedIndex++;
        }

        return ValidSector(_cachedSector);
    }

    /// <summary>Reads a run of bytes at an absolute offset in the file or in the mini stream container.</summary>
    /// <param name="offset">The absolute offset.</param>
    /// <param name="destination">The destination span, which is zero-filled past the end of the source.</param>
    private void ReadRaw(long offset, Span<byte> destination)
    {
        int read;
        if (_fileSectors)
        {
            var file = _owner!.File;
            file.Position = offset;
            read = file.ReadAtLeast(destination, destination.Length, throwOnEndOfStream: false);
        }
        else
        {
            read = _miniContainer!.Read(offset, destination);
        }

        destination.Slice(read).Clear();
    }
}
