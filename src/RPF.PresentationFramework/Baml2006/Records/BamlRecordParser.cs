// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;

namespace RPF.Baml;

/// <summary>Reads the version header and the records of a BAML stream without interpreting the identifiers they carry.</summary>
internal static class BamlRecordParser
{
    /// <summary>The length in bytes of the signature string "MSBAML" in UTF-16.</summary>
    internal const int SignatureLength = 12;

    /// <summary>The signature string of a BAML stream.</summary>
    internal const string Signature = "MSBAML";

    /// <summary>Reads a BAML stream from its current position to its end.</summary>
    /// <param name="stream">The stream.</param>
    /// <returns>The document.</returns>
    /// <exception cref="InvalidDataException">The stream is not a supported BAML stream.</exception>
    internal static BamlDocument Parse(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using MemoryStream buffer = new();
        stream.CopyTo(buffer);
        return Parse(buffer.ToArray());
    }

    /// <summary>Reads a BAML stream held in memory.</summary>
    /// <param name="data">The bytes of the stream.</param>
    /// <returns>The document.</returns>
    /// <exception cref="InvalidDataException">The data is not a supported BAML stream.</exception>
    internal static BamlDocument Parse(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        try
        {
            return ParseCore(data);
        }
        catch (EndOfStreamException ex)
        {
            throw new InvalidDataException("The BAML stream ends in the middle of a record.", ex);
        }
    }

    /// <summary>Reads the header and every record.</summary>
    /// <param name="data">The bytes of the stream.</param>
    /// <returns>The document.</returns>
    private static BamlDocument ParseCore(byte[] data)
    {
        using MemoryStream memory = new(data, false);
        using BinaryReader reader = new(memory, Encoding.UTF8);
        var version = ReadHeader(reader);
        List<BamlRecord> records = [];
        List<long> offsets = [];
        while (memory.Position < memory.Length)
        {
            offsets.Add(memory.Position);
            records.Add(ReadRecord(reader, memory.Position));
        }

        offsets.Add(memory.Length);
        BamlAnchorResolver.Resolve(records, offsets);
        return new(version, records);
    }

    /// <summary>Reads and validates the signature and the version fields.</summary>
    /// <param name="reader">The reader.</param>
    /// <returns>The version fields.</returns>
    private static ushort[] ReadHeader(BinaryReader reader)
    {
        if (reader.ReadInt32() != SignatureLength || Encoding.Unicode.GetString(reader.ReadBytes(SignatureLength)) != Signature)
        {
            throw new InvalidDataException("The stream does not start with the BAML signature.");
        }

        var version = new ushort[BamlDocument.VersionFieldCount];
        for (var index = 0; index < version.Length; index += BamlDocument.PairSize)
        {
            version[index] = reader.ReadUInt16();
            version[index + 1] = reader.ReadUInt16();
            if (version[index] != BamlDocument.MajorVersion || version[index + 1] != BamlDocument.MinorVersion)
            {
                throw new InvalidDataException("The BAML version is not supported.");
            }
        }

        return version;
    }

    /// <summary>Reads one record.</summary>
    /// <param name="reader">The reader, positioned on the record type byte.</param>
    /// <param name="offset">The offset of the record in the stream.</param>
    /// <returns>The record.</returns>
    private static BamlRecord ReadRecord(BinaryReader reader, long offset)
    {
        var type = (BamlRecordType)reader.ReadByte();
        if (!BamlRecordLayout.IsSupported(type))
        {
            throw new InvalidDataException($"BAML record type {(int)type} at offset {offset} is not supported.");
        }

        var stream = reader.BaseStream;
        var end = -1L;
        if (BamlRecordLayout.IsVariable(type))
        {
            var start = stream.Position;
            var size = reader.Read7BitEncodedInt();
            end = start + size;
            if (size < 1 || end > stream.Length)
            {
                throw new InvalidDataException($"BAML record {type} at offset {offset} has an invalid size.");
            }
        }

        BamlRecord record = new(type);
        ReadFields(reader, record);
        if (end >= 0)
        {
            var remaining = end - stream.Position;
            if (remaining < 0)
            {
                throw new InvalidDataException($"BAML record {type} at offset {offset} is longer than its size.");
            }

            record.SetData(reader.ReadBytes((int)remaining));
        }

        return record;
    }

    /// <summary>Reads the declared fields of a record.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="record">The record that receives the fields.</param>
    private static void ReadFields(BinaryReader reader, BamlRecord record)
    {
        var number = 0;
        var text = 0;
        foreach (var field in BamlRecordLayout.Fields(record.Type))
        {
            if (field == BamlFieldKind.String)
            {
                record.Strings[text] = reader.ReadString();
                text++;
            }
            else if (field == BamlFieldKind.ShortList)
            {
                record.SetIds(ReadShortList(reader));
            }
            else
            {
                record.Numbers[number] = ReadNumber(reader, field);
                number++;
            }
        }
    }

    /// <summary>Reads a count and the 16-bit integers it announces.</summary>
    /// <param name="reader">The reader.</param>
    /// <returns>The integers.</returns>
    private static short[] ReadShortList(BinaryReader reader)
    {
        var count = reader.ReadInt16();
        var list = new short[Math.Max((int)count, 0)];
        for (var index = 0; index < list.Length; index++)
        {
            list[index] = reader.ReadInt16();
        }

        return list;
    }

    /// <summary>Reads a numeric field.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="field">The kind of the field.</param>
    /// <returns>The value.</returns>
    private static long ReadNumber(BinaryReader reader, BamlFieldKind field) => field switch
    {
        BamlFieldKind.Short => reader.ReadInt16(),
        BamlFieldKind.Int => reader.ReadInt32(),
        _ => reader.ReadByte(),
    };
}
