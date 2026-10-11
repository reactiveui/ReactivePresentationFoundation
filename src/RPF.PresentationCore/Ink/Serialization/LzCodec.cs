// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/LZCodec.cs.
namespace System.Windows.Ink.Serialization;

/// <summary>Expands data that was compressed with the Lempel-Ziv scheme of the Ink Serialized Format.</summary>
internal static class LzCodec
{
    /// <summary>The longest match, which sets where the ring buffer starts filling.</summary>
    private const int FirstMaxMatchLength = 0x10;

    /// <summary>The length of the ring buffer.</summary>
    private const int RingBufferLength = 4069;

    /// <summary>The number of literal bytes that every match length adds to its four bit count.</summary>
    private const int MaxLiteralLength = 2;

    /// <summary>The mask of the flag bits that tell literal bytes from matches, with the marker bit set.</summary>
    private const int FlagMarker = 0x100;

    /// <summary>The value that fills the high byte of the flags, so that a refill is noticed after eight items.</summary>
    private const int FlagFill = 0xFF00;

    /// <summary>The mask of the four high bits of a byte.</summary>
    private const int HighNibbleMask = 0xF0;

    /// <summary>The mask of the four low bits of a byte.</summary>
    private const int LowNibbleMask = 0x0F;

    /// <summary>The number of bits that the high nibble moves to form the top of a match offset.</summary>
    private const int NibbleShift = 4;

    /// <summary>Expands compressed bytes.</summary>
    /// <param name="input">The compressed bytes.</param>
    /// <param name="inputIndex">The index of the first compressed byte.</param>
    /// <returns>The expanded bytes.</returns>
    internal static byte[] Uncompress(byte[] input, int inputIndex)
    {
        var output = new List<byte>();
        var writer = new BitStreamWriter(output);
        var reader = new BitStreamReader(input, inputIndex);
        var ringBuffer = new byte[RingBufferLength];
        var flags = 0;
        var position = RingBufferLength - FirstMaxMatchLength;
        while (!reader.EndOfStream)
        {
            var byte1 = reader.ReadByte(IsfNative.BitsPerByte);
            if (((flags >>= 1) & FlagMarker) == 0)
            {
                flags = byte1 | FlagFill;
                byte1 = reader.ReadByte(IsfNative.BitsPerByte);
            }

            if ((flags & 1) != 0)
            {
                writer.Write(byte1, IsfNative.BitsPerByte);
                ringBuffer[position] = byte1;
                position++;
                position &= RingBufferLength - 1;
                continue;
            }

            var byte2 = reader.ReadByte(IsfNative.BitsPerByte);
            var start = ((byte2 & HighNibbleMask) << NibbleShift) | byte1;
            var count = (byte2 & LowNibbleMask) + MaxLiteralLength;
            for (var index = 0; index <= count; index++)
            {
                byte1 = ringBuffer[(start + index) & (RingBufferLength - 1)];
                writer.Write(byte1, IsfNative.BitsPerByte);
                ringBuffer[position] = byte1;
                position++;
                position &= RingBufferLength - 1;
            }
        }

        return output.ToArray();
    }
}
