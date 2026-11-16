// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/HuffCodec.cs.
namespace System.Windows.Ink.Serialization;

#nullable disable annotations

/// <summary>Compresses numbers with one of the default Huffman style prefix codes of the Ink Serialized Format.</summary>
internal sealed class HuffCodec
{
    /// <summary>The number of default code tables.</summary>
    internal const byte DefaultCodecCount = 8;

    /// <summary>The largest number of entries of a code table.</summary>
    private const byte MaxCodeTableSize = 10;

    /// <summary>The value that is taken from a power of two to get the bits of a prefix that is all ones except the last bit.</summary>
    private const int PrefixTerminator = 2;

    /// <summary>The bit counts of the entries of each default code table.</summary>
    private static readonly byte[][] DefaultBitCounts =
    [
        [0, 1, 2, 4, 6, 8, 12, 16, 24, 32],
        [0, 1, 1, 2, 4, 8, 12, 16, 24, 32],
        [0, 1, 1, 1, 2, 4, 8, 14, 22, 32],
        [0, 2, 2, 3, 5, 8, 12, 16, 24, 32],
        [0, 3, 4, 5, 8, 12, 16, 24, 32, 0],
        [0, 4, 6, 8, 12, 16, 24, 32, 0, 0],
        [0, 6, 8, 12, 16, 24, 32, 0, 0, 0],
        [0, 7, 8, 12, 16, 24, 32, 0, 0, 0],
    ];

    /// <summary>The number of used entries of each default code table.</summary>
    private static readonly byte[] DefaultSizes = [10, 10, 10, 10, 9, 8, 7, 7];

    /// <summary>Stores the default codecs, which are created when they are first used.</summary>
    private static readonly HuffCodec[] DefaultCodecs = new HuffCodec[DefaultCodecCount];

    /// <summary>Stores the bit counts of the entries of this code table.</summary>
    private readonly byte[] _bits;

    /// <summary>Stores the number of used entries of this code table.</summary>
    private readonly uint _size;

    /// <summary>Stores the smallest value that each entry of the code table encodes.</summary>
    private readonly uint[] _mins = new uint[MaxCodeTableSize];

    /// <summary>Initializes a new instance of the <see cref="HuffCodec"/> class for a default code table.</summary>
    /// <param name="defaultIndex">The index of the default code table.</param>
    private HuffCodec(uint defaultIndex)
    {
        _bits = DefaultBitCounts[defaultIndex];
        _size = DefaultSizes[defaultIndex];
        var lowerBound = 1;
        _mins[0] = 0;
        for (uint entry = 1; entry < _size; entry++)
        {
            _mins[entry] = (uint)lowerBound;
            lowerBound += 1 << (_bits[entry] - 1);
        }
    }

    /// <summary>Gets a default codec.</summary>
    /// <param name="index">The index of the default code table.</param>
    /// <returns>The codec.</returns>
    internal static HuffCodec GetDefault(uint index)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, DefaultCodecCount);
        return DefaultCodecs[index] ??= new HuffCodec(index);
    }

    /// <summary>Finds the codec that an algorithm byte selects.</summary>
    /// <param name="algoData">The algorithm byte of the compressed data.</param>
    /// <returns>The codec.</returns>
    internal static HuffCodec FindCodec(byte algoData)
    {
        var codec = (byte)(algoData & 0x1F);
        if (codec >= DefaultCodecCount)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        return GetDefault(codec);
    }

    /// <summary>Compresses numbers.</summary>
    /// <param name="dataXf">The transform to apply to the numbers, or null to compress them as they are.</param>
    /// <param name="input">The numbers to compress.</param>
    /// <param name="compressedData">The list that receives the compressed bytes.</param>
    internal void Compress(DeltaDelta dataXf, int[] input, List<byte> compressedData)
    {
        var writer = new BitStreamWriter(compressedData);
        if (dataXf is null)
        {
            foreach (var value in input)
            {
                _ = Encode(value, 0, writer);
            }

            return;
        }

        dataXf.ResetState();
        foreach (var value in input)
        {
            dataXf.Transform(value, out var xfData, out var xfExtra);
            _ = Encode(xfData, xfExtra, writer);
        }
    }

    /// <summary>Expands compressed numbers.</summary>
    /// <param name="dtxf">The transform to undo, or null when the numbers were not transformed.</param>
    /// <param name="input">The bytes that hold the algorithm byte and the compressed numbers.</param>
    /// <param name="startIndex">The index of the first compressed byte.</param>
    /// <param name="outputBuffer">Receives the numbers, as many as it can hold.</param>
    /// <returns>The number of bytes that were used, from the start index.</returns>
    internal uint Uncompress(DeltaDelta dtxf, byte[] input, int startIndex, int[] outputBuffer)
    {
        var reader = new BitStreamReader(input, startIndex);
        var outputBufferIndex = 0;
        dtxf?.ResetState();
        while (!reader.EndOfStream)
        {
            Decode(out var xfData, out var xfExtra, reader);
            outputBuffer[outputBufferIndex] = dtxf is null ? xfData : dtxf.InverseTransform(xfData, xfExtra);
            outputBufferIndex++;
            if (outputBufferIndex == outputBuffer.Length)
            {
                break;
            }
        }

        return (uint)(reader.CurrentIndex + 1 - startIndex);
    }

    /// <summary>Writes one number.</summary>
    /// <param name="data">The low 32 bits of the number.</param>
    /// <param name="extra">The bits above 32 and the sign, or zero.</param>
    /// <param name="writer">The writer that receives the bits.</param>
    /// <returns>The number of bits that were written.</returns>
    internal byte Encode(int data, int extra, BitStreamWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        if (data == 0)
        {
            writer.Write((byte)0, 1);
            return 1;
        }

        if (extra != 0)
        {
            var extraPrefixLength = (byte)(_size + 1);
            var extraPrefix = (1 << extraPrefixLength) - PrefixTerminator;
            writer.Write((uint)extraPrefix, extraPrefixLength);
            var extraCodeLength = Encode(extra, 0, writer);
            var dataCodeLength = Encode(data, 0, writer);
            return (byte)(extraPrefixLength + extraCodeLength + dataCodeLength);
        }

        var magnitude = (uint)IsfMath.AbsNoThrow(data);
        byte prefixLength = 1;
        while (prefixLength < _size && magnitude >= _mins[prefixLength])
        {
            prefixLength++;
        }

        var dataLength = _bits[prefixLength - 1];
        var prefix = (1 << prefixLength) - PrefixTerminator;
        writer.Write((uint)prefix, prefixLength);
        var offset = ((magnitude - _mins[prefixLength - 1]) & (uint)((1 << (dataLength - 1)) - 1)) << 1;
        writer.Write(offset | (data < 0 ? 1U : 0U), dataLength);
        return (byte)(prefixLength + dataLength);
    }

    /// <summary>Reads one number.</summary>
    /// <param name="data">Receives the low 32 bits of the number.</param>
    /// <param name="extra">Receives the bits above 32 and the sign, or zero.</param>
    /// <param name="reader">The reader that supplies the bits.</param>
    internal void Decode(out int data, out int extra, BitStreamReader reader)
    {
        byte prefixIndex = 0;
        while (reader.ReadBit())
        {
            prefixIndex++;
        }

        extra = 0;
        if (prefixIndex == 0)
        {
            data = 0;
            return;
        }

        if (prefixIndex < _size)
        {
            var raw = reader.ReadUInt64(_bits[prefixIndex]);
            var negative = (raw & 0x01) != 0;
            var magnitude = (int)((raw >> 1) + _mins[prefixIndex]);
            data = negative ? -magnitude : magnitude;
            return;
        }

        if (prefixIndex != _size)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        Decode(out var extraValue, out _, reader);
        extra = extraValue;
        Decode(out data, out _, reader);
    }
}

#nullable restore annotations
