// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Shared/MS/Internal/Ink/BitStream.cs.
namespace System.Windows.Ink.Serialization;

#nullable disable annotations

/// <summary>Reads packed bits, most significant bit first, from a byte array.</summary>
internal sealed class BitStreamReader
{
    /// <summary>The bits that make up a whole byte.</summary>
    private const int ByteBits = IsfNative.BitsPerByte;

    /// <summary>Stores the bytes that are read.</summary>
    private readonly byte[] _byteArray;

    /// <summary>Stores how many bits can still be read.</summary>
    private uint _bufferLengthInBits;

    /// <summary>Stores the index of the next byte to take from the array.</summary>
    private int _byteArrayIndex;

    /// <summary>Stores the bits of the current byte that were not consumed, aligned to the most significant bit.</summary>
    private byte _partialByte;

    /// <summary>Stores how many bits of the current byte were not consumed.</summary>
    private int _cbitsInPartialByte;

    /// <summary>Initializes a new instance of the <see cref="BitStreamReader"/> class that reads a whole buffer.</summary>
    /// <param name="buffer">The bytes to read.</param>
    internal BitStreamReader(byte[] buffer)
    {
        _byteArray = buffer;
        _bufferLengthInBits = (uint)buffer.Length * ByteBits;
    }

    /// <summary>Initializes a new instance of the <see cref="BitStreamReader"/> class that reads from an index to the end of a buffer.</summary>
    /// <param name="buffer">The bytes to read.</param>
    /// <param name="startIndex">The index of the first byte to read.</param>
    internal BitStreamReader(byte[] buffer, int startIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(startIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(startIndex, buffer.Length);
        _byteArray = buffer;
        _byteArrayIndex = startIndex;
        _bufferLengthInBits = (uint)(buffer.Length - startIndex) * ByteBits;
    }

    /// <summary>Initializes a new instance of the <see cref="BitStreamReader"/> class that reads a limited number of bits from the start of a buffer.</summary>
    /// <param name="buffer">The bytes to read.</param>
    /// <param name="bufferLengthInBits">The number of bits that may be read.</param>
    internal BitStreamReader(byte[] buffer, uint bufferLengthInBits)
        : this(buffer)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(bufferLengthInBits, (uint)buffer.Length * ByteBits);
        _bufferLengthInBits = bufferLengthInBits;
    }

    /// <summary>Gets a value indicating whether every bit was read.</summary>
    internal bool EndOfStream => _bufferLengthInBits == 0;

    /// <summary>Gets the index of the byte that the last read touched.</summary>
    internal int CurrentIndex => _byteArrayIndex - 1;

    /// <summary>Reads up to 64 bits as a big-endian number.</summary>
    /// <param name="countOfBits">The number of bits to read.</param>
    /// <returns>The bits as a number.</returns>
    internal long ReadUInt64(int countOfBits)
    {
        RequireBitCount(countOfBits, IsfNative.BitsPerLong);
        long result = 0;
        while (countOfBits > 0)
        {
            var countToRead = Math.Min(countOfBits, ByteBits);
            result <<= countToRead;
            result |= ReadByte(countToRead);
            countOfBits -= countToRead;
        }

        return result;
    }

    /// <summary>Reads up to 16 bits, whole bytes in reverse order.</summary>
    /// <param name="countOfBits">The number of bits to read.</param>
    /// <returns>The bits as a number.</returns>
    internal uint ReadUInt16Reverse(int countOfBits) => ReadReverse(countOfBits, IsfNative.BitsPerShort);

    /// <summary>Reads up to 32 bits as a big-endian number.</summary>
    /// <param name="countOfBits">The number of bits to read.</param>
    /// <returns>The bits as a number.</returns>
    internal uint ReadUInt32(int countOfBits)
    {
        RequireBitCount(countOfBits, IsfNative.BitsPerInt);
        uint result = 0;
        while (countOfBits > 0)
        {
            var countToRead = Math.Min(countOfBits, ByteBits);
            result <<= countToRead;
            result |= ReadByte(countToRead);
            countOfBits -= countToRead;
        }

        return result;
    }

    /// <summary>Reads up to 32 bits, whole bytes in reverse order.</summary>
    /// <param name="countOfBits">The number of bits to read.</param>
    /// <returns>The bits as a number.</returns>
    internal uint ReadUInt32Reverse(int countOfBits) => ReadReverse(countOfBits, IsfNative.BitsPerInt);

    /// <summary>Reads a single bit.</summary>
    /// <returns>Whether the bit is set.</returns>
    internal bool ReadBit() => (ReadByte(1) & 1) == 1;

    /// <summary>Reads up to eight bits into the low bits of a byte.</summary>
    /// <param name="countOfBits">The number of bits to read.</param>
    /// <returns>The bits.</returns>
    internal byte ReadByte(int countOfBits)
    {
        if (EndOfStream)
        {
            throw new EndOfStreamException(IsfMessages.EndOfStream);
        }

        RequireBitCount(countOfBits, ByteBits);
        if (countOfBits > _bufferLengthInBits)
        {
            throw new ArgumentOutOfRangeException(nameof(countOfBits), countOfBits, IsfMessages.BitCountExceedsRemaining);
        }

        _bufferLengthInBits -= (uint)countOfBits;
        var rightShiftPartialByteBy = ByteBits - countOfBits;
        if (_cbitsInPartialByte >= countOfBits)
        {
            var cached = (byte)(_partialByte >> rightShiftPartialByteBy);
            _partialByte <<= countOfBits;
            _cbitsInPartialByte -= countOfBits;
            return cached;
        }

        var nextByte = _byteArray[_byteArrayIndex];
        _byteArrayIndex++;
        var returnByte = (byte)(_partialByte >> rightShiftPartialByteBy);
        var missingBits = countOfBits - _cbitsInPartialByte;
        returnByte |= (byte)(nextByte >> (ByteBits - missingBits));
        _partialByte = (byte)(nextByte << missingBits);
        _cbitsInPartialByte = ByteBits - missingBits;
        return returnByte;
    }

    /// <summary>Checks that a bit count is between one and a maximum.</summary>
    /// <param name="countOfBits">The bit count to check.</param>
    /// <param name="maximum">The largest allowed count.</param>
    private static void RequireBitCount(int countOfBits, int maximum)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(countOfBits, maximum);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(countOfBits, 0);
    }

    /// <summary>Reads bits whose whole bytes are stored least significant byte first.</summary>
    /// <param name="countOfBits">The number of bits to read.</param>
    /// <param name="maximum">The largest allowed count.</param>
    /// <returns>The bits as a number.</returns>
    private uint ReadReverse(int countOfBits, int maximum)
    {
        RequireBitCount(countOfBits, maximum);
        uint result = 0;
        var fullBytesRead = 0;
        while (countOfBits > 0)
        {
            var countToRead = Math.Min(countOfBits, ByteBits);
            var part = (uint)ReadByte(countToRead);
            result |= part << (fullBytesRead * ByteBits);
            fullBytesRead++;
            countOfBits -= countToRead;
        }

        return result;
    }
}

#nullable restore annotations
