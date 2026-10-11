// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/SerializationHelper.cs.

namespace System.Windows.Ink.Serialization;

#nullable disable annotations

/// <summary>Reads and writes the variable length numbers of the Ink Serialized Format, and maps data types to their stream type codes.</summary>
internal static class SerializationHelper
{
    /// <summary>The mask of the seven data bits of a byte.</summary>
    private const uint DataMask = 0x7F;

    /// <summary>The flag of a byte that another byte follows.</summary>
    private const int ContinuationFlag = 0x80;

    /// <summary>The number of data bits of a byte.</summary>
    private const int DataBits = 7;

    /// <summary>The shift at which a 32-bit number stops.</summary>
    private const int MaxShift = 29;

    /// <summary>The shift at which a 64-bit number stops.</summary>
    private const int MaxLargeShift = 57;

    /// <summary>The most bytes of a 32-bit number.</summary>
    private const uint MaxSize = 5;

    /// <summary>The code that the format writes for the smallest 32-bit integer, which has no positive counterpart.</summary>
    private const ulong MinimumIntegerCode = 0x0000_0001_0000_0001;

    /// <summary>The type codes of the data types that extended properties may hold.</summary>
    private static readonly Dictionary<Type, IsfType> VarEnums = new()
    {
        [typeof(char)] = IsfType.Char,
        [typeof(char[])] = IsfType.CharArray,
        [typeof(byte)] = IsfType.Byte,
        [typeof(byte[])] = IsfType.ByteArray,
        [typeof(short)] = IsfType.Int16,
        [typeof(short[])] = IsfType.Int16Array,
        [typeof(ushort)] = IsfType.UInt16,
        [typeof(ushort[])] = IsfType.UInt16Array,
        [typeof(int)] = IsfType.Int32,
        [typeof(int[])] = IsfType.Int32Array,
        [typeof(uint)] = IsfType.UInt32,
        [typeof(uint[])] = IsfType.UInt32Array,
        [typeof(long)] = IsfType.Int64,
        [typeof(long[])] = IsfType.Int64Array,
        [typeof(ulong)] = IsfType.UInt64,
        [typeof(ulong[])] = IsfType.UInt64Array,
        [typeof(float)] = IsfType.Single,
        [typeof(float[])] = IsfType.SingleArray,
        [typeof(double)] = IsfType.Double,
        [typeof(double[])] = IsfType.DoubleArray,
        [typeof(DateTime)] = IsfType.DateTime,
        [typeof(DateTime[])] = IsfType.DateTimeArray,
        [typeof(bool)] = IsfType.Boolean,
        [typeof(bool[])] = IsfType.BooleanArray,
        [typeof(string)] = IsfType.String,
        [typeof(decimal)] = IsfType.Decimal,
        [typeof(decimal[])] = IsfType.DecimalArray,
    };

    /// <summary>Gets the number of bytes that a number takes when it is written.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The size in bytes, from one to five.</returns>
    internal static uint VarSize(uint value)
    {
        uint size = 1;
        var limit = 1U << DataBits;
        while (size < MaxSize && value >= limit)
        {
            size++;
            limit <<= DataBits;
        }

        return size;
    }

    /// <summary>Writes an unsigned number.</summary>
    /// <param name="strm">The stream to write to.</param>
    /// <param name="value">The number.</param>
    /// <returns>The number of bytes that were written.</returns>
    internal static uint Encode(Stream strm, uint value) => EncodeLarge(strm, value);

    /// <summary>Writes an unsigned 64-bit number.</summary>
    /// <param name="strm">The stream to write to.</param>
    /// <param name="value">The number.</param>
    /// <returns>The number of bytes that were written.</returns>
    internal static uint EncodeLarge(Stream strm, ulong value)
    {
        uint count = 0;
        while (value >= ContinuationFlag)
        {
            strm.WriteByte((byte)(ContinuationFlag | (value & DataMask)));
            value >>= DataBits;
            count++;
        }

        strm.WriteByte((byte)value);
        return count + 1;
    }

    /// <summary>Writes a signed number as its magnitude and a sign bit.</summary>
    /// <param name="strm">The stream to write to.</param>
    /// <param name="value">The number.</param>
    /// <returns>The number of bytes that were written.</returns>
    internal static uint SignEncode(Stream strm, int value)
    {
        ulong code;
        if (value == int.MinValue)
        {
            code = MinimumIntegerCode;
        }
        else
        {
            code = (ulong)Math.Abs(value) << 1;
            if (value < 0)
            {
                code |= 1;
            }
        }

        return EncodeLarge(strm, code);
    }

    /// <summary>Reads an unsigned number.</summary>
    /// <param name="strm">The stream to read from.</param>
    /// <param name="dw">Receives the number.</param>
    /// <returns>The number of bytes that were read.</returns>
    internal static uint Decode(Stream strm, out uint dw)
    {
        var shift = 0;
        uint count = 0;
        int next;
        dw = 0;
        do
        {
            next = (byte)strm.ReadByte();
            count++;
            dw += (uint)((next & (int)DataMask) << shift);
            shift += DataBits;
        }
        while ((next & ContinuationFlag) > 0 && shift < MaxShift);

        return count;
    }

    /// <summary>Reads an unsigned 64-bit number.</summary>
    /// <param name="strm">The stream to read from.</param>
    /// <param name="ull">Receives the number.</param>
    /// <returns>The number of bytes that were read.</returns>
    internal static uint DecodeLarge(Stream strm, out ulong ull)
    {
        var shift = 0;
        uint count = 0;
        int next;
        ull = 0;
        do
        {
            next = (byte)strm.ReadByte();
            count++;
            ull |= (ulong)(next & (int)DataMask) << shift;
            shift += DataBits;
        }
        while ((next & ContinuationFlag) > 0 && shift < MaxLargeShift);

        return count;
    }

    /// <summary>Reads a signed number.</summary>
    /// <param name="strm">The stream to read from.</param>
    /// <param name="i">Receives the number.</param>
    /// <returns>The number of bytes that were read.</returns>
    internal static uint SignDecode(Stream strm, out int i)
    {
        i = 0;
        var count = DecodeLarge(strm, out var code);
        if (count != 0)
        {
            var negative = (code & 0x01) != 0;
            code >>= 1;
            var magnitude = (long)code;
            i = (int)(negative ? -magnitude : magnitude);
        }

        return count;
    }

    /// <summary>Gets the type code that a data type is stored with.</summary>
    /// <param name="type">The data type.</param>
    /// <param name="throwOnError">Whether an unsupported type throws instead of returning the unknown code.</param>
    /// <returns>The type code.</returns>
    internal static IsfType ConvertToIsfType(Type type, bool throwOnError)
    {
        if (VarEnums.TryGetValue(type, out var varEnum))
        {
            return varEnum;
        }

        return throwOnError ? throw new ArgumentException(IsfMessages.InvalidDataType) : IsfType.Unknown;
    }
}

#nullable restore annotations
