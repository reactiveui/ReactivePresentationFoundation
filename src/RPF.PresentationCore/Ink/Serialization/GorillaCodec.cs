// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/GorillaCodec.cs.
namespace System.Windows.Ink.Serialization;

#nullable disable annotations

/// <summary>Packs numbers into the smallest bit width that holds all of them, which removes the bits that carry no information.</summary>
internal static class GorillaCodec
{
    /// <summary>The bit width that a bit count of zero stands for.</summary>
    private const int ZeroBitCountWidth = IsfNative.BitsPerInt;

    /// <summary>The largest bit count that a packet algorithm byte can hold.</summary>
    private const int MaxPacketBitCount = 31;

    /// <summary>The mask of the bit count in a packet algorithm byte.</summary>
    private const int BitCountMask = 0x1F;

    /// <summary>The flag in a packet algorithm byte that marks data that was transformed to second differences.</summary>
    private const byte DeltaDeltaFlag = 0x20;

    /// <summary>The number of numbers that a second difference transform needs before it can be tried.</summary>
    private const int DeltaDeltaItems = 3;

    /// <summary>The flag in a property algorithm byte that marks integers.</summary>
    private const int IntegerFlag = 0x40;

    /// <summary>The flag in a property algorithm byte that marks shorts.</summary>
    private const int ShortFlag = 0x20;

    /// <summary>The mask of the table index in the algorithm byte of integers.</summary>
    private const int IntegerIndexMask = 0x3F;

    /// <summary>The mask of the table index in the algorithm byte of shorts and bytes.</summary>
    private const int ShortIndexMask = 0x1F;

    /// <summary>The number of bytes of an integer.</summary>
    private const int BytesPerInteger = 4;

    /// <summary>The number of bytes of a short.</summary>
    private const int BytesPerShort = 2;

    /// <summary>The number that is added to a bit count to get the table index of a bit count above seven.</summary>
    private const int WideBitCountBias = 16;

    /// <summary>The largest bit count that the property algorithm table holds.</summary>
    private const int MaxTableBitCount = 7;

    /// <summary>The mask of the bits of a bit total that do not fill a whole byte.</summary>
    private const int PartialByteMask = 0x07;

    /// <summary>The shift that turns bits into bytes.</summary>
    private const int BitsToBytesShift = 3;

    /// <summary>Stores the bit counts of the entries of the property algorithm table.</summary>
    private static readonly byte[] PropertyBitCounts = [8, 1, 1, 1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7];

    /// <summary>Stores the padding counts of the entries of the property algorithm table.</summary>
    private static readonly byte[] PropertyPadCounts = [0, 0, 1, 2, 3, 4, 5, 6, 7, 0, 1, 2, 3, 0, 1, 2, 0, 1, 0, 1, 0, 1, 0, 1];

    /// <summary>Stores the index of the first entry of each bit count in the property algorithm table.</summary>
    private static readonly byte[] PropertyOffsets = [0, 1, 9, 13, 16, 18, 20, 22];

    /// <summary>Finds the algorithm byte for packing numbers.</summary>
    /// <param name="input">The numbers to pack.</param>
    /// <param name="testDelDel">Whether the second differences of the numbers should be tried.</param>
    /// <returns>The algorithm byte, which holds the bit count and the flag of the second differences.</returns>
    internal static byte FindPacketAlgoByte(int[] input, bool testDelDel)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.Length == 0)
        {
            return 0;
        }

        testDelDel = testDelDel && input.Length < DeltaDeltaItems;
        var raw = new NumberRange(input[0]);
        var deltas = new NumberRange(input[0]);
        var startIndex = 1;
        var delDel = new DeltaDelta();
        if (testDelDel)
        {
            testDelDel = PrimeDeltaDelta(input, delDel, raw, deltas, ref startIndex);
        }

        testDelDel = ScanPackets(input, delDel, testDelDel, startIndex, raw, deltas);
        var absMax = raw.AbsoluteMaximum;
        testDelDel = testDelDel && (deltas.AbsoluteMaximum >> 1) < absMax;
        if (testDelDel)
        {
            absMax = deltas.AbsoluteMaximum;
        }

        var bitCount = CountBits(absMax, 0, MaxPacketBitCount) + 1;
        return (byte)((bitCount & BitCountMask) | (testDelDel ? DeltaDeltaFlag : 0));
    }

    /// <summary>Finds the algorithm byte for packing a byte array that holds bytes, shorts or integers.</summary>
    /// <param name="input">The bytes to pack.</param>
    /// <returns>The algorithm byte, which holds the unit size, the bit count and the padding.</returns>
    internal static byte FindPropAlgoByte(byte[] input)
    {
        if (input.Length == 0)
        {
            return 0;
        }

        var countOfInts = (input.Length & (BytesPerInteger - 1)) == 0 ? input.Length / BytesPerInteger : 0;
        var countOfShorts = (input.Length & (BytesPerShort - 1)) == 0 ? input.Length / BytesPerShort : 0;
        ScanPropertyData(input, countOfInts, countOfShorts, out var maxByte, out var maxShort, out var minInt, out var maxInt);
        var bitCount = CountBits(maxByte, 1, IsfNative.BitsPerByte);
        var padCount = PadCount(bitCount, input.Length);
        if (countOfShorts > 0)
        {
            var shortBitCount = CountBits(maxShort, 1, IsfNative.BitsPerShort);
            if (shortBitCount < (bitCount * BytesPerShort))
            {
                bitCount = shortBitCount;
                padCount = PadCount(bitCount, countOfShorts);
            }
            else
            {
                countOfShorts = 0;
            }
        }

        if (countOfInts > 0)
        {
            var absMax = (uint)Math.Max(IsfMath.AbsNoThrow(minInt), IsfMath.AbsNoThrow(maxInt));
            var intBitCount = CountBits(absMax, 0, MaxPacketBitCount) + 1;
            if (intBitCount < (countOfShorts > 0 ? bitCount * BytesPerShort : bitCount * BytesPerInteger))
            {
                bitCount = intBitCount;
                padCount = PadCount(bitCount, countOfInts);
                countOfShorts = 0;
            }
            else
            {
                countOfInts = 0;
            }
        }

        return BuildPropertyAlgoByte(bitCount, padCount, countOfInts, countOfShorts);
    }

    /// <summary>Gets how a unit of a given size is read from a byte array.</summary>
    /// <param name="countPerItem">The number of bytes of a unit.</param>
    /// <returns>The encoding type of the unit.</returns>
    internal static GorillaEncodingType EncodingTypeOf(int countPerItem) => countPerItem switch
    {
        BytesPerInteger => GorillaEncodingType.Int,
        BytesPerShort => GorillaEncodingType.Short,
        _ => GorillaEncodingType.Byte,
    };

    /// <summary>Gets how a property algorithm byte splits a byte array into units.</summary>
    /// <param name="algorithmByte">The algorithm byte.</param>
    /// <param name="countPerItem">Receives the number of bytes of a unit.</param>
    /// <param name="bitCount">Receives the number of bits that a unit takes.</param>
    /// <param name="padCount">Receives the number of padding units at the end.</param>
    internal static void GetPropertyBitCount(byte algorithmByte, out int countPerItem, out int bitCount, out int padCount)
    {
        int index;
        if ((algorithmByte & IntegerFlag) != 0)
        {
            countPerItem = BytesPerInteger;
            index = algorithmByte & IntegerIndexMask;
        }
        else
        {
            countPerItem = (algorithmByte & ShortFlag) != 0 ? BytesPerShort : 1;
            index = algorithmByte & ShortIndexMask;
        }

        bitCount = index - WideBitCountBias;
        padCount = 0;
        if (index >= PropertyBitCounts.Length)
        {
            return;
        }

        bitCount = PropertyBitCounts[index];
        padCount = PropertyPadCounts[index];
    }

    /// <summary>Packs numbers.</summary>
    /// <param name="bitCount">The number of bits for every number, or zero for 32.</param>
    /// <param name="input">The numbers to pack.</param>
    /// <param name="startInputIndex">The index of the first number to pack.</param>
    /// <param name="dtxf">The second difference transform to apply, or null.</param>
    /// <param name="compressedData">The list that receives the bytes.</param>
    internal static void Compress(int bitCount, int[] input, int startInputIndex, DeltaDelta dtxf, List<byte> compressedData)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(compressedData);
        ArgumentOutOfRangeException.ThrowIfNegative(bitCount);
        if (bitCount == 0)
        {
            bitCount = ZeroBitCountWidth;
        }

        var writer = new BitStreamWriter(compressedData);
        for (var index = startInputIndex; index < input.Length; index++)
        {
            if (dtxf is null)
            {
                writer.Write((uint)input[index], bitCount);
                continue;
            }

            dtxf.Transform(input[index], out var xfData, out var xfExtra);
            if (xfExtra != 0)
            {
                throw new InvalidOperationException(IsfMessages.OperationFailed);
            }

            writer.Write((uint)xfData, bitCount);
        }
    }

    /// <summary>Packs the units of a byte array.</summary>
    /// <param name="bitCount">The number of bits for every unit, or zero for the full width of the unit.</param>
    /// <param name="reader">The reader over the byte array.</param>
    /// <param name="encodingType">How the reader splits the array into units.</param>
    /// <param name="unitsToEncode">The number of units to pack.</param>
    /// <param name="compressedData">The list that receives the bytes.</param>
    internal static void Compress(int bitCount, BitStreamReader reader, GorillaEncodingType encodingType, int unitsToEncode, List<byte> compressedData)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(compressedData);
        ArgumentOutOfRangeException.ThrowIfNegative(bitCount);
        ArgumentOutOfRangeException.ThrowIfNegative(unitsToEncode);
        if (bitCount == 0)
        {
            bitCount = UnitWidth(encodingType);
        }

        var writer = new BitStreamWriter(compressedData);
        while (!reader.EndOfStream && unitsToEncode > 0)
        {
            writer.Write((uint)ReadUnit(reader, encodingType), bitCount);
            unitsToEncode--;
        }
    }

    /// <summary>Unpacks numbers.</summary>
    /// <param name="bitCount">The number of bits of every number, or zero for 32.</param>
    /// <param name="input">The packed bytes.</param>
    /// <param name="inputIndex">The index of the first packed byte.</param>
    /// <param name="dtxf">The second difference transform to undo, or null.</param>
    /// <param name="outputBuffer">Receives the numbers, as many as it can hold.</param>
    /// <param name="outputBufferIndex">The index of the first number to write.</param>
    /// <returns>The number of bytes that the packed numbers take.</returns>
    internal static uint Uncompress(int bitCount, byte[] input, int inputIndex, DeltaDelta dtxf, int[] outputBuffer, int outputBufferIndex)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(inputIndex, input.Length);
        ArgumentNullException.ThrowIfNull(outputBuffer);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(outputBufferIndex, outputBuffer.Length);
        ArgumentOutOfRangeException.ThrowIfNegative(bitCount);
        if (bitCount == 0)
        {
            bitCount = ZeroBitCountWidth;
        }

        var bitMask = uint.MaxValue << (bitCount - 1);
        var reader = new BitStreamReader(input, inputIndex);
        while (!reader.EndOfStream)
        {
            var bitData = reader.ReadUInt32(bitCount);
            bitData = (bitData & bitMask) != 0 ? bitMask | bitData : bitData;
            outputBuffer[outputBufferIndex] = dtxf is null ? (int)bitData : dtxf.InverseTransform((int)bitData, 0);
            outputBufferIndex++;
            if (outputBufferIndex == outputBuffer.Length)
            {
                break;
            }
        }

        return (uint)(((outputBuffer.Length * bitCount) + PartialByteMask) >> BitsToBytesShift);
    }

    /// <summary>Unpacks the units of a byte array.</summary>
    /// <param name="bitCount">The number of bits of every unit, or zero for the full width of the unit.</param>
    /// <param name="reader">The reader over the packed bytes.</param>
    /// <param name="encodingType">How the units are written back.</param>
    /// <param name="unitsToDecode">The number of units to unpack.</param>
    /// <returns>The unpacked bytes.</returns>
    internal static byte[] Uncompress(int bitCount, BitStreamReader reader, GorillaEncodingType encodingType, int unitsToDecode)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentOutOfRangeException.ThrowIfNegative(bitCount);
        ArgumentOutOfRangeException.ThrowIfNegative(unitsToDecode);
        var bitsToWrite = UnitWidth(encodingType);
        if (bitCount == 0)
        {
            bitCount = bitsToWrite;
        }

        var bitMask = encodingType == GorillaEncodingType.Int ? uint.MaxValue << (bitCount - 1) : 0;
        var output = new List<byte>((bitsToWrite / IsfNative.BitsPerByte) * unitsToDecode);
        var writer = new BitStreamWriter(output);
        while (!reader.EndOfStream && unitsToDecode > 0)
        {
            var bitData = reader.ReadUInt32(bitCount);
            bitData = (bitData & bitMask) != 0 ? bitMask | bitData : bitData;
            writer.WriteReverse(bitData, bitsToWrite);
            unitsToDecode--;
        }

        return output.ToArray();
    }

    /// <summary>Starts the second difference transform on the first three numbers.</summary>
    /// <param name="input">The numbers to pack.</param>
    /// <param name="delDel">The transform to prime.</param>
    /// <param name="raw">The range of the raw numbers so far.</param>
    /// <param name="deltas">The range of the transformed numbers so far.</param>
    /// <param name="startIndex">The index to continue from.</param>
    /// <returns>Whether the numbers can be transformed to second differences.</returns>
    private static bool PrimeDeltaDelta(int[] input, DeltaDelta delDel, NumberRange raw, NumberRange deltas, ref int startIndex)
    {
        delDel.Transform(input[0], out _, out _);
        delDel.Transform(input[1], out _, out var firstExtra);
        if (firstExtra != 0)
        {
            return false;
        }

        delDel.Transform(input[2], out var xfData, out var xfExtra);
        if (xfExtra != 0)
        {
            return false;
        }

        deltas.Reset(xfData);
        raw.Update(input[1]);
        raw.Update(input[2]);
        startIndex = DeltaDeltaItems;
        return true;
    }

    /// <summary>Finds the smallest and largest numbers, and the smallest and largest second differences.</summary>
    /// <param name="input">The numbers to pack.</param>
    /// <param name="delDel">The transform that was primed.</param>
    /// <param name="testDelDel">Whether the second differences are still tried.</param>
    /// <param name="startIndex">The index of the first number to look at.</param>
    /// <param name="raw">The range of the raw numbers so far.</param>
    /// <param name="deltas">The range of the transformed numbers so far.</param>
    /// <returns>Whether the numbers can be transformed to second differences.</returns>
    private static bool ScanPackets(int[] input, DeltaDelta delDel, bool testDelDel, int startIndex, NumberRange raw, NumberRange deltas)
    {
        for (var dataIndex = startIndex; dataIndex < input.Length; dataIndex++)
        {
            raw.Update(input[dataIndex]);
            if (!testDelDel)
            {
                continue;
            }

            delDel.Transform(input[dataIndex], out var xfData, out var xfExtra);
            testDelDel = xfExtra == 0;
            if (testDelDel)
            {
                deltas.Update(xfData);
            }
        }

        return testDelDel;
    }

    /// <summary>Finds the largest values of the units of a byte array.</summary>
    /// <param name="input">The bytes to scan.</param>
    /// <param name="countOfInts">The number of integers, or zero when the length is not a multiple of four.</param>
    /// <param name="countOfShorts">The number of shorts, or zero when the length is not a multiple of two.</param>
    /// <param name="maxByte">Receives the largest byte.</param>
    /// <param name="maxShort">Receives the largest short.</param>
    /// <param name="minInt">Receives the smallest integer.</param>
    /// <param name="maxInt">Receives the largest integer.</param>
    private static void ScanPropertyData(byte[] input, int countOfInts, int countOfShorts, out byte maxByte, out ushort maxShort, out int minInt, out int maxInt)
    {
        var intReader = new BitStreamReader(input);
        var shortReader = new BitStreamReader(input);
        var ints = new NumberRange(0);
        maxShort = 0;
        maxByte = input[0];
        var unit = 0;
        for (; unit < countOfInts; ++unit)
        {
            maxByte = Math.Max(input[unit], maxByte);
            maxShort = Math.Max((ushort)shortReader.ReadUInt16Reverse(IsfNative.BitsPerShort), maxShort);
            ints.Update((int)intReader.ReadUInt32Reverse(IsfNative.BitsPerInt));
        }

        for (; unit < countOfShorts; ++unit)
        {
            maxByte = Math.Max(input[unit], maxByte);
            maxShort = Math.Max((ushort)shortReader.ReadUInt16Reverse(IsfNative.BitsPerShort), maxShort);
        }

        for (; unit < input.Length; ++unit)
        {
            maxByte = Math.Max(input[unit], maxByte);
        }

        minInt = ints.Minimum;
        maxInt = ints.Maximum;
    }

    /// <summary>Counts the bits that hold a largest value.</summary>
    /// <param name="maximum">The largest value.</param>
    /// <param name="start">The bit count to start from.</param>
    /// <param name="limit">The largest bit count.</param>
    /// <returns>The smallest bit count from the start that holds the value, or the limit.</returns>
    private static int CountBits(uint maximum, int start, int limit)
    {
        var bitCount = start;
        while ((maximum >> bitCount) != 0 && bitCount < limit)
        {
            bitCount++;
        }

        return bitCount;
    }

    /// <summary>Counts the padding units at the end of a packed array.</summary>
    /// <param name="bitCount">The number of bits of a unit.</param>
    /// <param name="unitCount">The number of units.</param>
    /// <returns>The number of padding units.</returns>
    private static int PadCount(int bitCount, int unitCount) => ((((~(bitCount * unitCount)) & PartialByteMask) + 1) & PartialByteMask) / bitCount;

    /// <summary>Builds the algorithm byte of a byte array.</summary>
    /// <param name="bitCount">The number of bits of a unit.</param>
    /// <param name="padCount">The number of padding units.</param>
    /// <param name="countOfInts">The number of integers, or zero when the integers lose.</param>
    /// <param name="countOfShorts">The number of shorts, or zero when the shorts lose.</param>
    /// <returns>The algorithm byte.</returns>
    private static byte BuildPropertyAlgoByte(int bitCount, int padCount, int countOfInts, int countOfShorts)
    {
        if (bitCount == IsfNative.BitsPerByte && countOfInts + countOfShorts == 0)
        {
            return 0;
        }

        var algorithmByte = 0;
        if (countOfInts > 0)
        {
            algorithmByte = IntegerFlag;
        }
        else if (countOfShorts > 0)
        {
            algorithmByte = ShortFlag;
        }

        return (byte)(algorithmByte | (bitCount > MaxTableBitCount ? WideBitCountBias + bitCount : PropertyOffsets[bitCount] + padCount));
    }

    /// <summary>Gets the width of a unit.</summary>
    /// <param name="encodingType">The type of the unit.</param>
    /// <returns>The width in bits.</returns>
    private static int UnitWidth(GorillaEncodingType encodingType) => encodingType switch
    {
        GorillaEncodingType.Int => IsfNative.BitsPerInt,
        GorillaEncodingType.Short => IsfNative.BitsPerShort,
        GorillaEncodingType.Byte => IsfNative.BitsPerByte,
        _ => throw new ArgumentException(IsfMessages.OperationFailed),
    };

    /// <summary>Reads one unit of a byte array.</summary>
    /// <param name="reader">The reader over the byte array.</param>
    /// <param name="type">The type of the unit.</param>
    /// <returns>The unit.</returns>
    private static int ReadUnit(BitStreamReader reader, GorillaEncodingType type) => type switch
    {
        GorillaEncodingType.Int => (int)reader.ReadUInt32Reverse(IsfNative.BitsPerInt),
        GorillaEncodingType.Short => (int)reader.ReadUInt16Reverse(IsfNative.BitsPerShort),
        GorillaEncodingType.Byte => reader.ReadByte(IsfNative.BitsPerByte),
        _ => throw new ArgumentException(IsfMessages.OperationFailed),
    };

    /// <summary>Tracks the smallest and largest of a series of numbers.</summary>
    private sealed class NumberRange
    {
        /// <summary>Initializes a new instance of the <see cref="NumberRange"/> class that holds one number.</summary>
        /// <param name="first">The first number.</param>
        internal NumberRange(int first)
        {
            Reset(first);
        }

        /// <summary>Gets the smallest number.</summary>
        internal int Minimum { get; private set; }

        /// <summary>Gets the largest number.</summary>
        internal int Maximum { get; private set; }

        /// <summary>Gets the largest absolute value of the smallest and largest number.</summary>
        internal uint AbsoluteMaximum => (uint)Math.Max(IsfMath.AbsNoThrow(Minimum), IsfMath.AbsNoThrow(Maximum));

        /// <summary>Starts the range again with one number.</summary>
        /// <param name="number">The number.</param>
        internal void Reset(int number)
        {
            Minimum = number;
            Maximum = number;
        }

        /// <summary>Widens the range when a number lies outside of it.</summary>
        /// <param name="number">The number.</param>
        internal void Update(int number)
        {
            if (number > Maximum)
            {
                Maximum = number;
            }
            else if (number < Minimum)
            {
                Minimum = number;
            }
        }
    }
}

#nullable restore annotations
