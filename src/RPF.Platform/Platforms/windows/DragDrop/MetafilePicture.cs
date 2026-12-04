// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;

namespace RPF.Platform.Windows;

/// <summary>The contents of a <c>METAFILEPICT</c>: mapping mode, extent and the metafile bits. The host carries it as three little-endian 32-bit integers and the bits.</summary>
/// <param name="Mapping">The mapping mode, <c>MM_</c> value.</param>
/// <param name="Width">The horizontal extent in the units of the mapping mode.</param>
/// <param name="Height">The vertical extent in the units of the mapping mode.</param>
/// <param name="Bits">The bytes of the Windows-format metafile.</param>
internal readonly record struct MetafilePicture(int Mapping, int Width, int Height, byte[] Bits)
{
    /// <summary>The bytes before the bits of a packed picture.</summary>
    internal const int HeaderSize = 3 * sizeof(int);

    /// <summary>The offset of the vertical extent in a packed picture.</summary>
    private const int HeightOffset = 2 * sizeof(int);

    /// <summary>Reads a picture from the host's encoding.</summary>
    /// <param name="packed">The packed bytes.</param>
    /// <returns>The picture, or null when the bytes are shorter than the header.</returns>
    internal static MetafilePicture? Unpack(ReadOnlySpan<byte> packed) => packed.Length < HeaderSize
        ? null
        : new MetafilePicture(
            BinaryPrimitives.ReadInt32LittleEndian(packed),
            BinaryPrimitives.ReadInt32LittleEndian(packed[sizeof(int)..]),
            BinaryPrimitives.ReadInt32LittleEndian(packed[HeightOffset..]),
            packed[HeaderSize..].ToArray());

    /// <summary>Gets the picture in the host's encoding.</summary>
    /// <returns>The mapping mode, the extent and the bits.</returns>
    internal byte[] Pack()
    {
        var result = new byte[HeaderSize + Bits.Length];
        BinaryPrimitives.WriteInt32LittleEndian(result, Mapping);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(sizeof(int)), Width);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(HeightOffset), Height);
        Bits.CopyTo(result, HeaderSize);
        return result;
    }
}
