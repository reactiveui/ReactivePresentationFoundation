// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/AlgoModule.cs.
namespace System.Windows.Ink.Serialization;

#nullable disable annotations

/// <summary>Picks and applies the compression algorithms for packet data and property data.</summary>
internal static class AlgoModule
{
    /// <summary>The algorithm byte of data that is not compressed.</summary>
    internal const byte NoCompression = 0x00;

    /// <summary>The algorithm byte that asks for the best default compression.</summary>
    internal const byte DefaultCompression = 0xC0;

    /// <summary>The algorithm byte flag of data that is compressed with a Huffman table.</summary>
    internal const byte IndexedHuffman = 0x80;

    /// <summary>The algorithm byte flag of data that is compressed with the Lempel-Ziv scheme.</summary>
    internal const byte LempelZiv = 0x80;

    /// <summary>The mask of the compression kind in an algorithm byte.</summary>
    private const int KindMask = 0xC0;

    /// <summary>The flag in an algorithm byte of second difference transformed data.</summary>
    private const int DeltaDeltaFlag = 0x20;

    /// <summary>The mask of the bit count in an algorithm byte.</summary>
    private const int BitCountMask = 0x1F;

    /// <summary>The scale that turns the second difference variance into the table selection value.</summary>
    private const double VarianceScale = 0.205625;

    /// <summary>The smallest number of items that a compression can pick a table for.</summary>
    private const int MinimumPickableLength = 3;

    /// <summary>The number of items that start the variance computation.</summary>
    private const int PrimingItems = 2;

    /// <summary>The distance of the last table that can be picked from the end of the thresholds.</summary>
    private const int TableSelectionOffset = 2;

    /// <summary>The ratio of compressed bytes to items, as a shift, above which Huffman coding is not worth it.</summary>
    private const int HuffmanWorthShift = 2;

    /// <summary>The smallest length of compressed data, which holds an algorithm byte and at least one byte of data.</summary>
    private const int MinimumCompressedLength = 2;

    /// <summary>The width of a bit count that stands for no bit count.</summary>
    private const int FullBitCountWidth = IsfNative.BitsPerInt;

    /// <summary>Stores the variances below which each Huffman table is not picked.</summary>
    private static readonly double[] DefaultFirstSquareRoot = [1, 1, 1, 4, 9, 16, 36, 49];

    /// <summary>Finds the Huffman table that suits numbers best.</summary>
    /// <param name="input">The numbers, which are the values of one packet property of a stroke.</param>
    /// <returns>The algorithm byte.</returns>
    internal static byte GetBestDefHuff(int[] input)
    {
        if (input.Length < MinimumPickableLength)
        {
            return NoCompression;
        }

        var transform = new DeltaDelta();
        transform.Transform(input[0], out _, out _);
        transform.Transform(input[1], out _, out _);
        var sumSq = 0.0;
        var count = (uint)PrimingItems;
        for (; count < input.Length; count++)
        {
            transform.Transform(input[count], out var xfData, out var exData);
            if (exData == 0)
            {
                sumSq += (double)xfData * xfData;
            }
        }

        sumSq *= VarianceScale / (count - 1.0);
        var index = DefaultFirstSquareRoot.Length - TableSelectionOffset;
        for (; index > 1; index--)
        {
            if (sumSq > DefaultFirstSquareRoot[index])
            {
                break;
            }
        }

        return (byte)(IndexedHuffman | (byte)(index + 1));
    }

    /// <summary>Compresses numbers.</summary>
    /// <param name="input">The numbers, which are the values of one packet property of a stroke.</param>
    /// <param name="compression">The algorithm byte to use, which may ask for the best default compression.</param>
    /// <returns>The algorithm byte followed by the compressed bytes.</returns>
    internal static byte[] CompressPacketData(int[] input, byte compression)
    {
        ArgumentNullException.ThrowIfNull(input);
        List<byte> compressedData = [0];
        if (DefaultCompression == (DefaultCompression & compression))
        {
            compression = GetBestDefHuff(input);
        }

        if (IndexedHuffman == (DefaultCompression & compression))
        {
            HuffCodec.FindCodec(compression).Compress(new(), input, compressedData);
            if (((compressedData.Count - 1) >> HuffmanWorthShift) > input.Length)
            {
                compression = NoCompression;
                compressedData.Clear();
                compressedData.Add(0);
            }
        }

        if (NoCompression == (DefaultCompression & compression))
        {
            compression = CompressUnpredicted(input, compression, compressedData);
        }

        compressedData[0] = compression;
        return compressedData.ToArray();
    }

    /// <summary>Expands numbers.</summary>
    /// <param name="input">The algorithm byte followed by the compressed bytes.</param>
    /// <param name="outputBuffer">Receives the numbers, as many as it can hold.</param>
    /// <returns>The number of bytes that were used.</returns>
    internal static uint DecompressPacketData(byte[] input, int[] outputBuffer)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.Length < MinimumCompressedLength)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        ArgumentNullException.ThrowIfNull(outputBuffer);
        if (outputBuffer.Length == 0)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        var compression = input[0];
        return (compression & KindMask) switch
        {
            IndexedHuffman => 1 + HuffCodec.FindCodec(compression).Uncompress(new(), input, 1, outputBuffer),
            NoCompression => DecompressGorilla(input, outputBuffer, compression),
            _ => throw new ArgumentException(IsfMessages.OperationFailed),
        };
    }

    /// <summary>Compresses property data.</summary>
    /// <param name="input">The bytes of the property data.</param>
    /// <param name="compression">The algorithm byte to use, which may ask for the best default compression.</param>
    /// <returns>The algorithm byte followed by the compressed bytes.</returns>
    internal static byte[] CompressPropertyData(byte[] input, byte compression)
    {
        List<byte> compressedData = [with(input.Length + 1), 0];
        if (DefaultCompression == (DefaultCompression & compression))
        {
            compression = GorillaCodec.FindPropAlgoByte(input);
        }

        if (LempelZiv == (compression & LempelZiv))
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        GorillaCodec.GetPropertyBitCount(compression, out var countPerItem, out var bitCount, out _);
        var type = GorillaCodec.EncodingTypeOf(countPerItem);
        GorillaCodec.Compress(bitCount, new(input), type, input.Length / countPerItem, compressedData);
        compressedData[0] = compression;
        return compressedData.ToArray();
    }

    /// <summary>Expands property data.</summary>
    /// <param name="input">The algorithm byte followed by the compressed bytes.</param>
    /// <returns>The bytes of the property data.</returns>
    internal static byte[] DecompressPropertyData(byte[] input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.Length < MinimumCompressedLength)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        var compression = input[0];
        if (LempelZiv == (compression & LempelZiv))
        {
            if ((compression & ~LempelZiv) != 0)
            {
                throw new ArgumentException(IsfMessages.OperationFailed);
            }

            return LzCodec.Uncompress(input, 1);
        }

        GorillaCodec.GetPropertyBitCount(compression, out var countPerItem, out var bitCount, out var padCount);
        var type = GorillaCodec.EncodingTypeOf(countPerItem);
        var unitsToDecode = (((input.Length - 1) << 3) / bitCount) - padCount;
        return GorillaCodec.Uncompress(bitCount, new(input, 1), type, unitsToDecode);
    }

    /// <summary>Compresses numbers with bit packing.</summary>
    /// <param name="input">The numbers.</param>
    /// <param name="compression">The requested algorithm byte, whose second difference flag asks for a transform.</param>
    /// <param name="compressedData">The list that receives the bytes after the algorithm byte.</param>
    /// <returns>The algorithm byte that was used.</returns>
    private static byte CompressUnpredicted(int[] input, byte compression, List<byte> compressedData)
    {
        var testDelDel = (compression & DeltaDeltaFlag) != 0;
        compression = GorillaCodec.FindPacketAlgoByte(input, testDelDel);
        var inputIndex = 0;
        DeltaDelta dtxf = null;
        if ((compression & DeltaDeltaFlag) != 0)
        {
            dtxf = new();
            dtxf.ResetState();
            dtxf.Transform(input[0], out var xfData, out _);
            MultiByteCodec.SignEncode(xfData, compressedData);
            dtxf.Transform(input[1], out xfData, out _);
            MultiByteCodec.SignEncode(xfData, compressedData);
            inputIndex = PrimingItems;
        }

        GorillaCodec.Compress(compression & BitCountMask, input, inputIndex, dtxf, compressedData);
        return compression;
    }

    /// <summary>Expands bit packed numbers.</summary>
    /// <param name="input">The algorithm byte followed by the compressed bytes.</param>
    /// <param name="outputBuffer">Receives the numbers, as many as it can hold.</param>
    /// <param name="compression">The algorithm byte.</param>
    /// <returns>The number of bytes that were used.</returns>
    private static uint DecompressGorilla(byte[] input, int[] outputBuffer, byte compression)
    {
        var inputIndex = 1;
        uint totalBytesRead = 1;
        var outputBufferIndex = 0;
        var bitCount = (compression & BitCountMask) == 0 ? FullBitCountWidth : compression & BitCountMask;
        DeltaDelta dtxf = null;
        if ((compression & DeltaDeltaFlag) != 0)
        {
            if (input.Length < MinimumPickableLength)
            {
                throw new ArgumentException(IsfMessages.OperationFailed);
            }

            dtxf = new();
            dtxf.ResetState();
            for (var primed = 0; primed < PrimingItems; primed++)
            {
                var bytesRead = MultiByteCodec.SignDecode(input, inputIndex, out var xfData);
                inputIndex += (int)bytesRead;
                totalBytesRead += bytesRead;
                outputBuffer[outputBufferIndex] = dtxf.InverseTransform(xfData, 0);
                outputBufferIndex++;
            }
        }

        return totalBytesRead + GorillaCodec.Uncompress(bitCount, input, inputIndex, dtxf, outputBuffer, outputBufferIndex);
    }
}

#nullable restore annotations
