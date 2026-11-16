// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Shared/MS/Internal/Ink/BitStream.cs.
namespace System.Windows.Ink.Serialization;

#nullable disable annotations

/// <summary>Writes packed bits, most significant bit first, to a list of bytes.</summary>
internal sealed class BitStreamWriter
{
    /// <summary>The bits that make up a whole byte.</summary>
    private const int ByteBits = IsfNative.BitsPerByte;

    /// <summary>The value of a byte with every bit set.</summary>
    private const int FullByte = 0xFF;

    /// <summary>Stores the bytes that the bits are written into.</summary>
    private readonly List<byte> _targetBuffer;

    /// <summary>Stores how many bits of the last byte are still free.</summary>
    private int _remaining;

    /// <summary>Initializes a new instance of the <see cref="BitStreamWriter"/> class that appends to a list.</summary>
    /// <param name="bufferToWriteTo">The list that receives the bytes.</param>
    internal BitStreamWriter(List<byte> bufferToWriteTo)
    {
        ArgumentNullException.ThrowIfNull(bufferToWriteTo);
        _targetBuffer = bufferToWriteTo;
    }

    /// <summary>Writes the low bits of a number, most significant byte first.</summary>
    /// <param name="bits">The number to take the bits from.</param>
    /// <param name="countOfBits">The number of low bits to write.</param>
    internal void Write(uint bits, int countOfBits)
    {
        RequireBitCount(countOfBits, IsfNative.BitsPerInt);
        var fullBytes = countOfBits / ByteBits;
        var bitsToWrite = countOfBits % ByteBits;
        for (; fullBytes >= 0; fullBytes--)
        {
            var byteOfData = (byte)(bits >> (fullBytes * ByteBits));
            if (bitsToWrite > 0)
            {
                Write(byteOfData, bitsToWrite);
            }

            if (fullBytes > 0)
            {
                bitsToWrite = ByteBits;
            }
        }
    }

    /// <summary>Writes the low bits of a byte.</summary>
    /// <param name="bits">The byte to take the bits from.</param>
    /// <param name="countOfBits">The number of low bits to write.</param>
    internal void Write(byte bits, int countOfBits)
    {
        RequireBitCount(countOfBits, ByteBits);
        byte buffer;
        if (_remaining > 0)
        {
            buffer = _targetBuffer[_targetBuffer.Count - 1];
            var significant = bits & (FullByte >> (ByteBits - countOfBits));
            buffer |= countOfBits > _remaining
                ? (byte)(significant >> (countOfBits - _remaining))
                : (byte)(significant << (_remaining - countOfBits));
            _targetBuffer[_targetBuffer.Count - 1] = buffer;
        }

        if (countOfBits > _remaining)
        {
            _remaining = ByteBits - (countOfBits - _remaining);
            buffer = (byte)(bits << _remaining);
            _targetBuffer.Add(buffer);
        }
        else
        {
            _remaining -= countOfBits;
        }
    }

    /// <summary>Writes the low bits of a number, least significant byte first.</summary>
    /// <param name="bits">The number to take the bits from.</param>
    /// <param name="countOfBits">The number of low bits to write.</param>
    internal void WriteReverse(uint bits, int countOfBits)
    {
        RequireBitCount(countOfBits, IsfNative.BitsPerInt);
        var fullBytes = countOfBits / ByteBits;
        if (countOfBits % ByteBits > 0)
        {
            fullBytes++;
        }

        for (var index = 0; index < fullBytes; index++)
        {
            Write((byte)(bits >> (index * ByteBits)), ByteBits);
        }
    }

    /// <summary>Checks that a bit count is between one and a maximum.</summary>
    /// <param name="countOfBits">The bit count to check.</param>
    /// <param name="maximum">The largest allowed count.</param>
    private static void RequireBitCount(int countOfBits, int maximum)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(countOfBits, maximum);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(countOfBits, 0);
    }
}

#nullable restore annotations
