// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/System/IO/Packaging/CompoundFile/FormatVersion.cs.
using System.Buffers.Binary;
using System.Text;

namespace System.IO.Packaging;

/// <summary>
/// The version record that a feature stores at the start of its data: the feature name as a length-prefixed string padded to 32 bits,
/// then the oldest version that may read the data, the oldest that may update it and the one that wrote it, each as two 16-bit numbers.
/// </summary>
/// <param name="FeatureIdentifier">The name of the feature.</param>
/// <param name="Reader">The oldest version that may read the data.</param>
/// <param name="Updater">The oldest version that may update the data.</param>
/// <param name="Writer">The version that wrote the data.</param>
internal readonly record struct CompoundFileFormatVersion(string FeatureIdentifier, CompoundFileVersionPair Reader, CompoundFileVersionPair Updater, CompoundFileVersionPair Writer)
{
    /// <summary>The alignment of the feature name, in bytes.</summary>
    private const int DwordSize = 4;

    /// <summary>The size of a major or minor number.</summary>
    private const int NumberSize = sizeof(short);

    /// <summary>The size of one version: its major and its minor number.</summary>
    private const int PairSize = 2 * NumberSize;

    /// <summary>The size of the three versions that follow the feature name.</summary>
    private const int VersionsSize = 3 * PairSize;

    /// <summary>Reads a version record from the start of some bytes.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="version">Receives the record.</param>
    /// <param name="length">Receives the number of bytes the record takes.</param>
    /// <returns><see langword="true"/> when the bytes hold a complete record.</returns>
    internal static bool TryRead(ReadOnlySpan<byte> bytes, out CompoundFileFormatVersion version, out int length)
    {
        version = default;
        length = 0;
        if (bytes.Length < sizeof(int))
        {
            return false;
        }

        var byteLength = BinaryPrimitives.ReadInt32LittleEndian(bytes);
        if (byteLength < 0 || byteLength % sizeof(char) != 0)
        {
            return false;
        }

        var padded = byteLength + ((DwordSize - (byteLength % DwordSize)) % DwordSize);
        var total = (long)sizeof(int) + padded + VersionsSize;
        if (total > bytes.Length)
        {
            return false;
        }

        var name = Encoding.Unicode.GetString(bytes.Slice(sizeof(int), byteLength));
        var position = sizeof(int) + padded;
        version = new(name, ReadPair(bytes, ref position), ReadPair(bytes, ref position), ReadPair(bytes, ref position));
        length = (int)total;
        return true;
    }

    /// <summary>Serializes the record.</summary>
    /// <returns>The bytes.</returns>
    internal byte[] ToBytes()
    {
        var name = Encoding.Unicode.GetBytes(FeatureIdentifier);
        var padded = name.Length + ((DwordSize - (name.Length % DwordSize)) % DwordSize);
        var bytes = new byte[sizeof(int) + padded + VersionsSize];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, name.Length);
        name.CopyTo(bytes, sizeof(int));
        var position = sizeof(int) + padded;
        WritePair(bytes, ref position, Reader);
        WritePair(bytes, ref position, Updater);
        WritePair(bytes, ref position, Writer);
        return bytes;
    }

    /// <summary>Reads a version.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="position">The offset of the version, which moves past it.</param>
    /// <returns>The version.</returns>
    private static CompoundFileVersionPair ReadPair(ReadOnlySpan<byte> bytes, ref int position)
    {
        var major = BinaryPrimitives.ReadInt16LittleEndian(bytes[position..]);
        var minor = BinaryPrimitives.ReadInt16LittleEndian(bytes[(position + NumberSize)..]);
        position += PairSize;
        return new(major, minor);
    }

    /// <summary>Writes a version.</summary>
    /// <param name="bytes">The destination.</param>
    /// <param name="position">The offset to write at, which moves past the version.</param>
    /// <param name="pair">The version.</param>
    private static void WritePair(byte[] bytes, ref int position, CompoundFileVersionPair pair)
    {
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(position), pair.Major);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(position + NumberSize), pair.Minor);
        position += PairSize;
    }
}
