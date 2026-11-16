// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/CustomAttributeSerializer.cs.
using System.Text;

namespace System.Windows.Ink.Serialization;

#nullable disable annotations

/// <summary>Writes and reads the typed values of extended properties.</summary>
internal static partial class ExtendedPropertySerializer
{
    /// <summary>The number of bytes of the type code that precedes a value.</summary>
    private const int TypeCodeSize = 2;

    /// <summary>The byte that stands for true in a boolean value.</summary>
    private const byte TrueByte = 0xFF;

    /// <summary>The number of bytes of a stored boolean value.</summary>
    private const int BooleanSize = 2;

    /// <summary>The number of bytes of an 8 byte number.</summary>
    private const int LongSize = 8;

    /// <summary>The number of bytes of a 4 byte number.</summary>
    private const int IntegerSize = 4;

    /// <summary>The number of bytes of a 2 byte number.</summary>
    private const int ShortSize = 2;

    /// <summary>The encoding of text and characters, which rejects characters that cannot be written, as the writer of WPF does.</summary>
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <summary>The functions that write a value, by the type code of the value.</summary>
    private static readonly Dictionary<IsfType, Action<BinaryWriter, object>> Writers = new()
    {
        [IsfType.CharArray] = static (writer, value) => writer.Write((char[])value),
        [IsfType.ByteArray] = static (writer, value) => writer.Write((byte[])value),
        [IsfType.Int16Array] = static (writer, value) => WriteAll(writer, (short[])value, static (w, item) => w.Write(item)),
        [IsfType.UInt16Array] = static (writer, value) => WriteAll(writer, (ushort[])value, static (w, item) => w.Write(item)),
        [IsfType.Int32Array] = static (writer, value) => WriteAll(writer, (int[])value, static (w, item) => w.Write(item)),
        [IsfType.UInt32Array] = static (writer, value) => WriteAll(writer, (uint[])value, static (w, item) => w.Write(item)),
        [IsfType.Int64Array] = static (writer, value) => WriteAll(writer, (long[])value, static (w, item) => w.Write(item)),
        [IsfType.UInt64Array] = static (writer, value) => WriteAll(writer, (ulong[])value, static (w, item) => w.Write(item)),
        [IsfType.SingleArray] = static (writer, value) => WriteAll(writer, (float[])value, static (w, item) => w.Write(item)),
        [IsfType.DoubleArray] = static (writer, value) => WriteAll(writer, (double[])value, static (w, item) => w.Write(item)),
        [IsfType.DateTimeArray] = static (writer, value) => WriteAll(writer, (DateTime[])value, static (w, item) => w.Write(item.ToOADate())),
        [IsfType.BooleanArray] = static (writer, value) => WriteAll(writer, (bool[])value, WriteBoolean),
        [IsfType.DecimalArray] = static (writer, value) => WriteAll(writer, (decimal[])value, static (w, item) => w.Write(item)),
        [IsfType.Char] = static (writer, value) => writer.Write((char)value),
        [IsfType.Byte] = static (writer, value) => writer.Write((byte)value),
        [IsfType.Int16] = static (writer, value) => writer.Write((short)value),
        [IsfType.UInt16] = static (writer, value) => writer.Write((ushort)value),
        [IsfType.Int32] = static (writer, value) => writer.Write(Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture)),
        [IsfType.UInt32] = static (writer, value) => writer.Write((uint)value),
        [IsfType.Int64] = static (writer, value) => writer.Write((long)value),
        [IsfType.UInt64] = static (writer, value) => writer.Write((ulong)value),
        [IsfType.Single] = static (writer, value) => writer.Write((float)value),
        [IsfType.Double] = static (writer, value) => writer.Write((double)value),
        [IsfType.DateTime] = static (writer, value) => writer.Write(((DateTime)value).ToOADate()),
        [IsfType.Boolean] = static (writer, value) => WriteBoolean(writer, (bool)value),
        [IsfType.Decimal] = static (writer, value) => writer.Write((decimal)value),
        [IsfType.String] = static (writer, value) => writer.Write(Encoding.Unicode.GetBytes((string)value)),
    };

    /// <summary>The functions that read a value, by the type code of the value.</summary>
    private static readonly Dictionary<IsfType, Func<BinaryReader, long, object>> Readers = new()
    {
        [IsfType.CharArray] = static (reader, length) => reader.ReadChars((int)(length - TypeCodeSize)),
        [IsfType.Int16Array] = static (reader, length) => ReadAll(reader, length, ShortSize, static r => r.ReadInt16()),
        [IsfType.UInt16Array] = static (reader, length) => ReadAll(reader, length, ShortSize, static r => r.ReadUInt16()),
        [IsfType.Int32Array] = static (reader, length) => ReadAll(reader, length, IntegerSize, static r => r.ReadInt32()),
        [IsfType.UInt32Array] = static (reader, length) => ReadAll(reader, length, IntegerSize, static r => r.ReadUInt32()),
        [IsfType.Int64Array] = static (reader, length) => ReadAll(reader, length, LongSize, static r => r.ReadInt64()),
        [IsfType.UInt64Array] = static (reader, length) => ReadAll(reader, length, LongSize, static r => r.ReadUInt64()),
        [IsfType.SingleArray] = static (reader, length) => ReadAll(reader, length, IntegerSize, static r => r.ReadSingle()),
        [IsfType.DoubleArray] = static (reader, length) => ReadAll(reader, length, LongSize, static r => r.ReadDouble()),
        [IsfType.DateTimeArray] = static (reader, length) => ReadAll(reader, length, LongSize, static r => DateTime.FromOADate(r.ReadDouble())),
        [IsfType.BooleanArray] = static (reader, length) => ReadAll(reader, length, BooleanSize, ReadBoolean),
        [IsfType.DecimalArray] = static (reader, length) => ReadAll(reader, length, (int)IsfNative.SizeOfDecimal, static r => r.ReadDecimal()),
        [IsfType.Char] = static (reader, length) => reader.ReadChar(),
        [IsfType.Byte] = static (reader, length) => reader.ReadByte(),
        [IsfType.Int16] = static (reader, length) => reader.ReadInt16(),
        [IsfType.UInt16] = static (reader, length) => reader.ReadUInt16(),
        [IsfType.Int32] = static (reader, length) => reader.ReadInt32(),
        [IsfType.UInt32] = static (reader, length) => reader.ReadUInt32(),
        [IsfType.Int64] = static (reader, length) => reader.ReadInt64(),
        [IsfType.UInt64] = static (reader, length) => reader.ReadUInt64(),
        [IsfType.Single] = static (reader, length) => reader.ReadSingle(),
        [IsfType.Double] = static (reader, length) => reader.ReadDouble(),
        [IsfType.DateTime] = static (reader, length) => DateTime.FromOADate(reader.ReadDouble()),
        [IsfType.Boolean] = static (reader, length) => reader.ReadBoolean(),
        [IsfType.Decimal] = static (reader, length) => reader.ReadDecimal(),
        [IsfType.String] = static (reader, length) => Encoding.Unicode.GetString(reader.ReadBytes((int)length)),
    };

    /// <summary>Writes every item of an array.</summary>
    /// <typeparam name="T">The type of the items.</typeparam>
    /// <param name="writer">The writer to write to.</param>
    /// <param name="items">The items to write.</param>
    /// <param name="writeItem">The function that writes one item.</param>
    private static void WriteAll<T>(BinaryWriter writer, T[] items, Action<BinaryWriter, T> writeItem)
    {
        foreach (var item in items)
        {
            writeItem(writer, item);
        }
    }

    /// <summary>Writes a boolean value as two bytes that are both set or both clear.</summary>
    /// <param name="writer">The writer to write to.</param>
    /// <param name="value">The value.</param>
    private static void WriteBoolean(BinaryWriter writer, bool value)
    {
        var fill = value ? TrueByte : (byte)0;
        writer.Write(fill);
        writer.Write(fill);
    }

    /// <summary>Reads a boolean value that is stored as two bytes.</summary>
    /// <param name="reader">The reader to read from.</param>
    /// <returns>Whether the first byte is not zero.</returns>
    private static bool ReadBoolean(BinaryReader reader)
    {
        var value = reader.ReadBoolean();
        _ = reader.ReadByte();
        return value;
    }

    /// <summary>Reads the items of an array that fills the rest of the data.</summary>
    /// <typeparam name="T">The type of the items.</typeparam>
    /// <param name="reader">The reader to read from.</param>
    /// <param name="length">The length of all data, including the type code.</param>
    /// <param name="itemSize">The size of an item in bytes.</param>
    /// <param name="readItem">The function that reads one item.</param>
    /// <returns>The items.</returns>
    private static T[] ReadAll<T>(BinaryReader reader, long length, int itemSize, Func<BinaryReader, T> readItem)
    {
        var items = new T[(int)(length - TypeCodeSize) / itemSize];
        for (var index = 0; index < items.Length; index++)
        {
            items[index] = readItem(reader);
        }

        return items;
    }
}

#nullable restore annotations
