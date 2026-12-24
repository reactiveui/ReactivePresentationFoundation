// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Reads and writes rows of each pixel format.</summary>
internal static partial class PixelRowCodec
{
    /// <summary>Converts BGRA bytes to native WIC packed color by retaining channel high bits.</summary>
    /// <param name="source">Tightly packed source bytes.</param>
    /// <param name="from">The source format.</param>
    /// <param name="to">The destination format.</param>
    /// <param name="size">The source dimensions.</param>
    /// <param name="result">The converted bytes when supported.</param>
    /// <returns>Whether the format pair was handled.</returns>
    private static bool TryConvertBgra32Packed16(byte[] source, PixelFormat from, PixelFormat to, (int Width, int Height) size, out byte[] result)
    {
        if (from.Id != PixelFormatId.Bgra32 || to.Id is not (PixelFormatId.Bgr555 or PixelFormatId.Bgr565))
        {
            result = [];
            return false;
        }

        const int FiveBitDiscard = 3;
        const int SixBitDiscard = 2;
        bool sixBitGreen = to.Id == PixelFormatId.Bgr565;
        int greenDiscard = sixBitGreen ? SixBitDiscard : FiveBitDiscard;
        int redShift = sixBitGreen ? Red565Shift : Red555Shift;
        int count = checked(size.Width * size.Height);
        result = new byte[checked(count * WordSize)];
        for (int pixel = 0; pixel < count; pixel++)
        {
            int offset = pixel * FourByteSize;
            int packed = (source[offset] >> FiveBitDiscard) |
                ((source[offset + SecondOffset] >> greenDiscard) << PackedGreenShift) |
                ((source[offset + ThirdOffset] >> FiveBitDiscard) << redShift);
            BinaryPrimitives.WriteUInt16LittleEndian(result.AsSpan(pixel * WordSize), (ushort)packed);
        }

        return true;
    }
}
