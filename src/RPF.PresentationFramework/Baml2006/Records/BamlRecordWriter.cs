// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;

namespace RPF.Baml;

/// <summary>Writes the version header and the records of a BAML stream, recomputing the stream offsets that deferred content stores.</summary>
internal static class BamlRecordWriter
{
    /// <summary>The number of bits of an integer that one byte of a 7-bit encoded integer holds.</summary>
    private const int SevenBits = 7;

    /// <summary>The size of a 16-bit field.</summary>
    private const int ShortSize = sizeof(short);

    /// <summary>The size of a 32-bit field.</summary>
    private const int IntSize = sizeof(int);

    /// <summary>The size of a byte field.</summary>
    private const int ByteSize = sizeof(byte);

    /// <summary>Writes a document.</summary>
    /// <param name="document">The document.</param>
    /// <param name="output">The stream that receives the bytes.</param>
    internal static void Write(BamlDocument document, Stream output)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(output);
        PatchOffsets(document.Records);
        using BinaryWriter writer = new(output, Encoding.UTF8, true);
        WriteHeader(writer, document.Version);
        foreach (var record in document.Records)
        {
            WriteRecord(writer, record);
        }

        writer.Flush();
    }

    /// <summary>Gets the number of bytes that the 7-bit encoding of a value takes.</summary>
    /// <param name="value">The non-negative value.</param>
    /// <returns>The number of bytes.</returns>
    internal static int SizeOf7BitEncoded(int value)
    {
        var size = 1;
        var rest = (uint)value >> SevenBits;
        while (rest != 0)
        {
            size++;
            rest >>= SevenBits;
        }

        return size;
    }

    /// <summary>Computes the value of the size field of a variable-sized record, which counts the size field itself.</summary>
    /// <param name="bodyLength">The number of bytes after the size field.</param>
    /// <returns>The value of the size field.</returns>
    internal static int RecordSize(int bodyLength)
    {
        var sizeLength = SizeOf7BitEncoded(bodyLength);
        sizeLength = SizeOf7BitEncoded(sizeLength + bodyLength);
        return sizeLength + bodyLength;
    }

    /// <summary>Computes the number of bytes that a record takes in the stream.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The number of bytes including the type byte and the size field.</returns>
    internal static int MeasureRecord(BamlRecord record)
    {
        var body = BodyLength(record);
        return ByteSize + (BamlRecordLayout.IsVariable(record.Type) ? RecordSize(body) : body);
    }

    /// <summary>Recomputes the offsets that records store relative to other records.</summary>
    /// <param name="records">The records in stream order.</param>
    private static void PatchOffsets(List<BamlRecord> records)
    {
        Dictionary<BamlRecord, long> offsets = [with(capacity: records.Count, comparer: ReferenceEqualityComparer.Instance)];
        long position = 0;
        foreach (var record in records)
        {
            offsets[record] = position;
            position += MeasureRecord(record);
        }

        foreach (var record in records)
        {
            if (record.Anchor is not null && record.AnchorBase is not null
                && offsets.TryGetValue(record.Anchor, out var target) && offsets.TryGetValue(record.AnchorBase, out var origin))
            {
                // The size of a deferrable content block is measured from the end of its own record.
                var start = record.Type == BamlRecordType.DeferableContentStart ? origin + MeasureRecord(record.AnchorBase) : origin;
                record.Numbers[BamlRecordLayout.PositionIndex(record.Type)] = target - start;
            }
        }
    }

    /// <summary>Writes the signature and the version fields.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="version">The version fields.</param>
    private static void WriteHeader(BinaryWriter writer, ushort[] version)
    {
        writer.Write(BamlRecordParser.SignatureLength);
        writer.Write(Encoding.Unicode.GetBytes(BamlRecordParser.Signature));
        foreach (var field in version)
        {
            writer.Write(field);
        }
    }

    /// <summary>Writes one record.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="record">The record.</param>
    private static void WriteRecord(BinaryWriter writer, BamlRecord record)
    {
        writer.Write((byte)record.Type);
        if (BamlRecordLayout.IsVariable(record.Type))
        {
            writer.Write7BitEncodedInt(RecordSize(BodyLength(record)));
        }

        var number = 0;
        var text = 0;
        foreach (var field in BamlRecordLayout.Fields(record.Type))
        {
            if (field == BamlFieldKind.String)
            {
                writer.Write(record.Strings[text]);
                text++;
            }
            else if (field == BamlFieldKind.ShortList)
            {
                WriteShortList(writer, record.Ids);
            }
            else
            {
                WriteNumber(writer, field, record.Numbers[number]);
                number++;
            }
        }

        writer.Write(record.Data);
    }

    /// <summary>Writes a count followed by the integers.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="list">The integers.</param>
    private static void WriteShortList(BinaryWriter writer, short[] list)
    {
        writer.Write((short)list.Length);
        foreach (var item in list)
        {
            writer.Write(item);
        }
    }

    /// <summary>Writes a numeric field.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="field">The kind of the field.</param>
    /// <param name="value">The value.</param>
    private static void WriteNumber(BinaryWriter writer, BamlFieldKind field, long value)
    {
        if (field == BamlFieldKind.Short)
        {
            writer.Write((short)value);
        }
        else if (field == BamlFieldKind.Int)
        {
            writer.Write((int)value);
        }
        else
        {
            writer.Write((byte)value);
        }
    }

    /// <summary>Computes the number of bytes of the fields and the trailing data of a record.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The number of bytes after the type byte and the size field.</returns>
    private static int BodyLength(BamlRecord record)
    {
        var length = record.Data.Length;
        var text = 0;
        foreach (var field in BamlRecordLayout.Fields(record.Type))
        {
            if (field == BamlFieldKind.String)
            {
                length += StringLength(record.Strings[text]);
                text++;
            }
            else
            {
                length += FixedLength(record, field);
            }
        }

        return length;
    }

    /// <summary>Computes the number of bytes of a field that is not a string.</summary>
    /// <param name="record">The record.</param>
    /// <param name="field">The kind of the field.</param>
    /// <returns>The number of bytes.</returns>
    private static int FixedLength(BamlRecord record, BamlFieldKind field) => field switch
    {
        BamlFieldKind.Short => ShortSize,
        BamlFieldKind.Int => IntSize,
        BamlFieldKind.ShortList => ShortSize + (record.Ids.Length * ShortSize),
        _ => ByteSize,
    };

    /// <summary>Computes the number of bytes that a string takes, including its length prefix.</summary>
    /// <param name="value">The string.</param>
    /// <returns>The number of bytes.</returns>
    private static int StringLength(string value)
    {
        var bytes = Encoding.UTF8.GetByteCount(value);
        return SizeOf7BitEncoded(bytes) + bytes;
    }
}
