// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/Compress.cs.
namespace System.Windows.Ink.Serialization;

#nullable disable annotations

/// <summary>Compresses and expands the packet data and property data of the Ink Serialized Format.</summary>
internal static class Compressor
{
    /// <summary>Expands packet data into a buffer.</summary>
    /// <param name="compressedInput">The bytes to expand.</param>
    /// <param name="size">The most bytes of the input to use, which receives the number that were used.</param>
    /// <param name="decompressedPackets">Receives the numbers, as many as it can hold.</param>
    internal static void DecompressPacketData(byte[] compressedInput, ref uint size, int[] decompressedPackets)
    {
        if (compressedInput is null || size > compressedInput.Length || decompressedPackets is null)
        {
            throw new InvalidOperationException(IsfMessages.OperationFailed);
        }

        size = AlgoModule.DecompressPacketData(compressedInput, decompressedPackets);
    }

    /// <summary>Expands property data.</summary>
    /// <param name="input">The algorithm byte followed by the compressed bytes.</param>
    /// <returns>The bytes of the property data.</returns>
    internal static byte[] DecompressPropertyData(byte[] input)
    {
        if (input is null)
        {
            throw new InvalidOperationException(IsfMessages.OperationFailed);
        }

        return AlgoModule.DecompressPropertyData(input);
    }

    /// <summary>Compresses property data.</summary>
    /// <param name="data">The bytes of the property data.</param>
    /// <param name="algorithm">The algorithm byte to use.</param>
    /// <returns>The algorithm byte followed by the compressed bytes.</returns>
    internal static byte[] CompressPropertyData(byte[] data, byte algorithm)
    {
        ArgumentNullException.ThrowIfNull(data);
        return AlgoModule.CompressPropertyData(data, algorithm);
    }

    /// <summary>Compresses packet data.</summary>
    /// <param name="input">The numbers, which are the values of one packet property of a stroke.</param>
    /// <param name="algorithm">The algorithm byte to use.</param>
    /// <returns>The algorithm byte followed by the compressed bytes.</returns>
    internal static byte[] CompressPacketData(int[] input, byte algorithm)
    {
        if (input is null)
        {
            throw new InvalidOperationException(IsfMessages.OperationFailed);
        }

        return AlgoModule.CompressPacketData(input, algorithm);
    }
}

#nullable restore annotations
