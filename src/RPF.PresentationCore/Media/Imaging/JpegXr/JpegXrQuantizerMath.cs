// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/sys/strPredQuant.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Maps JPEG XR quantizer indices to steps and to the reciprocal multipliers the encoder divides with.</summary>
internal static class JpegXrQuantizerMath
{
    /// <summary>The first index whose mantissa grows by half steps without scaled arithmetic.</summary>
    private const int CoarseStart = 32;

    /// <summary>The first index whose mantissa grows by whole steps without scaled arithmetic.</summary>
    private const int FineStart = 48;

    /// <summary>The first index with an exponent under scaled arithmetic.</summary>
    private const int ScaledStart = 16;

    /// <summary>The mask of the mantissa bits of an index.</summary>
    private const int MantissaMask = 0xf;

    /// <summary>The number of mantissa bits of an index.</summary>
    private const int MantissaBits = 4;

    /// <summary>The implicit leading mantissa of the larger indices.</summary>
    private const int Leading = 16;

    /// <summary>The rounding of the small mantissas without scaled arithmetic.</summary>
    private const int SmallRounding = 3;

    /// <summary>The shift of the small mantissas without scaled arithmetic.</summary>
    private const int SmallShift = 2;

    /// <summary>The exponent offset of the large indices without scaled arithmetic.</summary>
    private const int UnscaledExponentOffset = 3;

    /// <summary>The exponent offset of the middle indices without scaled arithmetic.</summary>
    private const int MiddleExponentOffset = 2;

    /// <summary>The reciprocal multipliers of the mantissas 0 to 31.</summary>
    private static readonly uint[] Multipliers =
    [
        0x0, 0x0, 0x0, 0xaaaaaaab, 0x0, 0xcccccccd, 0xaaaaaaab, 0x92492493,
        0x0, 0xe38e38e4, 0xcccccccd, 0xba2e8ba3, 0xaaaaaaab, 0x9d89d89e, 0x92492493, 0x88888889,
        0x0, 0xf0f0f0f1, 0xe38e38e4, 0xd79435e6, 0xcccccccd, 0xc30c30c4, 0xba2e8ba3, 0xb21642c9,
        0xaaaaaaab, 0xa3d70a3e, 0x9d89d89e, 0x97b425ee, 0x92492493, 0x8d3dcb09, 0x88888889, 0x84210843,
    ];

    /// <summary>The reciprocal shifts of the mantissas 0 to 31.</summary>
    private static readonly byte[] Shifts =
    [
        0, 0, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 3, 3, 3, 3,
        4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4,
    ];

    /// <summary>Splits a nonzero quantizer index into a mantissa and an exponent.</summary>
    /// <param name="index">The index, from 1 to 255.</param>
    /// <param name="shift">The scaling shift of the band and channel.</param>
    /// <param name="scaled">Whether the plane uses scaled arithmetic.</param>
    /// <param name="mantissa">The mantissa.</param>
    /// <param name="exponent">The exponent.</param>
    internal static void Split(int index, int shift, bool scaled, out int mantissa, out int exponent)
    {
        if (scaled)
        {
            if (index < ScaledStart)
            {
                mantissa = index;
                exponent = shift;
                return;
            }

            mantissa = Leading + (index & MantissaMask);
            exponent = (index >> MantissaBits) - 1 + shift;
            return;
        }

        if (index < CoarseStart)
        {
            mantissa = (index + SmallRounding) >> SmallShift;
            exponent = 0;
        }
        else if (index < FineStart)
        {
            mantissa = (Leading + (index & MantissaMask) + 1) >> 1;
            exponent = (index >> MantissaBits) - MiddleExponentOffset;
        }
        else
        {
            mantissa = Leading + (index & MantissaMask);
            exponent = (index >> MantissaBits) - UnscaledExponentOffset;
        }
    }

    /// <summary>Returns the reciprocal multiplier of a mantissa; zero when a shift divides exactly.</summary>
    /// <param name="mantissa">The mantissa.</param>
    /// <returns>The multiplier.</returns>
    internal static uint Reciprocal(int mantissa) => Multipliers[mantissa];

    /// <summary>Returns the shift that follows the reciprocal multiplication of a mantissa.</summary>
    /// <param name="mantissa">The mantissa.</param>
    /// <returns>The shift.</returns>
    internal static int ReciprocalShift(int mantissa) => Shifts[mantissa];
}
