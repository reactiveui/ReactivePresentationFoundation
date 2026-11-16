// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/MultiByteCodec.cs.
namespace System.Windows.Ink.Serialization;

/// <summary>Encodes numbers in seven-bit groups, least significant group first.</summary>
internal static class MultiByteCodec
{
    /// <summary>The mask of the seven data bits of a byte.</summary>
    private const uint DataMask = 0x7F;

    /// <summary>The flag that marks a byte that another byte follows.</summary>
    private const byte ContinuationFlag = 0x80;

    /// <summary>The number of data bits in a byte.</summary>
    private const int DataBits = 7;

    /// <summary>The largest number of bytes of an encoded 32-bit number.</summary>
    private const int MaxEncodedBytes = 5;

    /// <summary>Appends an unsigned number.</summary>
    /// <param name="data">The number to encode.</param>
    /// <param name="output">The list that receives the bytes.</param>
    internal static void Encode(uint data, List<byte> output)
    {
        ArgumentNullException.ThrowIfNull(output);
        while (data > DataMask)
        {
            output.Add((byte)(ContinuationFlag | (byte)(data & DataMask)));
            data >>= DataBits;
        }

        output.Add((byte)(data & DataMask));
    }

    /// <summary>Appends a signed number, which is stored as its magnitude and a sign bit.</summary>
    /// <param name="data">The number to encode.</param>
    /// <param name="output">The list that receives the bytes.</param>
    internal static void SignEncode(int data, List<byte> output)
    {
        var transformed = data < 0 ? (uint)((-data << 1) | 0x01) : (uint)data << 1;
        Encode(transformed, output);
    }

    /// <summary>Reads an unsigned number.</summary>
    /// <param name="input">The bytes to read.</param>
    /// <param name="inputIndex">The index of the first byte of the number.</param>
    /// <param name="data">Receives the number.</param>
    /// <returns>The number of bytes that were read.</returns>
    internal static uint Decode(byte[] input, int inputIndex, out uint data)
    {
        var available = input.Length - inputIndex;
        var limit = available > MaxEncodedBytes ? MaxEncodedBytes : available;
        var index = 0;
        data = 0;
        while (index < limit && input[inputIndex + index] > DataMask)
        {
            data |= (input[inputIndex + index] & DataMask) << (index * DataBits);
            index++;
        }

        if (index >= limit)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        data |= (input[inputIndex + index] & DataMask) << (index * DataBits);
        return (uint)index + 1;
    }

    /// <summary>Reads a signed number.</summary>
    /// <param name="input">The bytes to read.</param>
    /// <param name="inputIndex">The index of the first byte of the number.</param>
    /// <param name="data">Receives the number.</param>
    /// <returns>The number of bytes that were read.</returns>
    internal static uint SignDecode(byte[] input, int inputIndex, out int data)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(inputIndex, input.Length);
        var count = Decode(input, inputIndex, out var transformed);
        data = (transformed & 0x01) != 0 ? -(int)(transformed >> 1) : (int)(transformed >> 1);
        return count;
    }
}
