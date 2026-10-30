// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.IO.Packaging;

/// <summary>The allocation tables and mini stream of one committed container layout, bound to the container stream.</summary>
internal sealed class CompoundFileTables
{
    /// <summary>Initializes a new instance of the <see cref="CompoundFileTables"/> class.</summary>
    /// <param name="file">The container stream that holds the committed layout.</param>
    /// <param name="sectorShift">The base two logarithm of the regular sector size.</param>
    /// <param name="fat">The FAT.</param>
    /// <param name="miniFat">The mini FAT.</param>
    /// <param name="miniStreamStart">The first sector of the mini stream container.</param>
    /// <param name="miniStreamLength">The length of the mini stream container in bytes.</param>
    internal CompoundFileTables(Stream file, int sectorShift, int[] fat, int[] miniFat, int miniStreamStart, long miniStreamLength)
    {
        File = file;
        SectorShift = sectorShift;
        Fat = fat;
        MiniFat = miniFat;
        MiniContainer = miniStreamLength > 0
            ? CompoundFileSectorChain.ForFile(file, fat, miniStreamStart, miniStreamLength, sectorShift)
            : null;
    }

    /// <summary>Gets the container stream.</summary>
    internal Stream File { get; }

    /// <summary>Gets the base two logarithm of the regular sector size.</summary>
    internal int SectorShift { get; }

    /// <summary>Gets the FAT.</summary>
    internal int[] Fat { get; }

    /// <summary>Gets the mini FAT.</summary>
    internal int[] MiniFat { get; }

    /// <summary>Gets the chain that reads the mini stream container, or <see langword="null"/> when there is none.</summary>
    internal CompoundFileSectorChain? MiniContainer { get; }

    /// <summary>Creates the chain that reads the bytes of a stream stored in this layout.</summary>
    /// <param name="startSector">The first sector of the stream.</param>
    /// <param name="length">The length of the stream in bytes.</param>
    /// <returns>The chain, or <see langword="null"/> for an empty stream.</returns>
    internal CompoundFileSectorChain? CreateChain(int startSector, long length)
    {
        if (length == 0)
        {
            return null;
        }

        if (length < CompoundFileConstants.MiniStreamCutoff)
        {
            if (MiniContainer is null)
            {
                throw new IOException(CompoundFileMessages.CorruptContainer);
            }

            return CompoundFileSectorChain.ForMiniStream(MiniContainer, MiniFat, startSector, length);
        }

        return CompoundFileSectorChain.ForFile(File, Fat, startSector, length, SectorShift);
    }
}
