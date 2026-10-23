// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;

namespace RPF.Platform.Input;

/// <summary>Encodes and decodes the host's clipboard wire packet: a count, then per format a name length, data length, name and data.</summary>
internal static class ClipboardPacket
{
    /// <summary>The most formats one packet may hold.</summary>
    internal const int MaximumFormats = 1024;

    /// <summary>The most data one packet may hold, in bytes.</summary>
    internal const int MaximumBytes = 128 * 1024 * 1024;

    /// <summary>The size of a length field in bytes.</summary>
    private const int Word = sizeof(uint);

    /// <summary>Encodes records into a packet.</summary>
    /// <param name="records">The format names and data.</param>
    /// <returns>The packet bytes.</returns>
    internal static byte[] Encode(IReadOnlyList<(string Name, byte[] Data)> records)
    {
        ArgumentNullException.ThrowIfNull(records);
        using MemoryStream stream = new();
        WriteWord(stream, records.Count);
        foreach (var (name, data) in records)
        {
            var nameBytes = Encoding.UTF8.GetBytes(name);
            WriteWord(stream, nameBytes.Length);
            WriteWord(stream, data.Length);
            stream.Write(nameBytes);
            stream.Write(data);
        }

        return stream.ToArray();
    }

    /// <summary>Decodes a packet, rejecting truncated, oversized or trailing data.</summary>
    /// <param name="packet">The packet bytes.</param>
    /// <returns>The records, or null when the packet is invalid.</returns>
    internal static List<(string Name, byte[] Data)>? Decode(ReadOnlySpan<byte> packet)
    {
        var offset = 0;
        if (!TryReadWord(packet, ref offset, out var count) || count > MaximumFormats)
        {
            return null;
        }

        List<(string Name, byte[] Data)> records = [with(count)];
        for (var index = 0; index < count; index++)
        {
            if (!TryReadRecord(packet, ref offset, out var record))
            {
                return null;
            }

            records.Add(record);
        }

        return offset == packet.Length ? records : null;
    }

    /// <summary>Writes a little-endian length.</summary>
    /// <param name="stream">The destination.</param>
    /// <param name="value">The length.</param>
    private static void WriteWord(MemoryStream stream, int value)
    {
        Span<byte> bytes = stackalloc byte[Word];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, (uint)value);
        stream.Write(bytes);
    }

    /// <summary>Reads a little-endian length.</summary>
    /// <param name="packet">The packet.</param>
    /// <param name="offset">The read position, advanced on success.</param>
    /// <param name="value">The length read.</param>
    /// <returns>Whether four bytes were available and the value fits in an int.</returns>
    private static bool TryReadWord(ReadOnlySpan<byte> packet, ref int offset, out int value)
    {
        value = 0;
        if (packet.Length - offset < Word)
        {
            return false;
        }

        var raw = BinaryPrimitives.ReadUInt32LittleEndian(packet[offset..]);
        if (raw > int.MaxValue)
        {
            return false;
        }

        value = (int)raw;
        offset += Word;
        return true;
    }

    /// <summary>Reads one name and data record.</summary>
    /// <param name="packet">The packet.</param>
    /// <param name="offset">The read position, advanced on success.</param>
    /// <param name="record">The record read.</param>
    /// <returns>Whether the record was complete and the name valid UTF-8.</returns>
    private static bool TryReadRecord(ReadOnlySpan<byte> packet, ref int offset, out (string Name, byte[] Data) record)
    {
        record = default;
        if (!TryReadWord(packet, ref offset, out var nameLength) || !TryReadWord(packet, ref offset, out var dataLength))
        {
            return false;
        }

        if (nameLength > packet.Length - offset || dataLength > packet.Length - offset - nameLength)
        {
            return false;
        }

        string name;
        try
        {
            name = new UTF8Encoding(false, true).GetString(packet.Slice(offset, nameLength));
        }
        catch (ArgumentException)
        {
            return false;
        }

        offset += nameLength;
        record = (name, packet.Slice(offset, dataLength).ToArray());
        offset += dataLength;
        return true;
    }
}
