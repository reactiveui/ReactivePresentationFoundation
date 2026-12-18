// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Identifies the sample formats of a JPEG XR codestream, with the values the codestream uses.</summary>
internal enum JpegXrBitDepth
{
    /// <summary>One bit per sample.</summary>
    Bits1 = 0,

    /// <summary>Unsigned 8-bit samples.</summary>
    Bits8 = 1,

    /// <summary>Unsigned 16-bit samples.</summary>
    Bits16 = 2,

    /// <summary>Signed 16-bit fixed-point samples.</summary>
    Bits16Signed = 3,

    /// <summary>Half-precision floating-point samples.</summary>
    Bits16Float = 4,

    /// <summary>Unsigned 32-bit samples.</summary>
    Bits32 = 5,

    /// <summary>Signed 32-bit fixed-point samples.</summary>
    Bits32Signed = 6,

    /// <summary>Single-precision floating-point samples.</summary>
    Bits32Float = 7,

    /// <summary>Five bits per channel packed in 16 bits.</summary>
    Bits5 = 8,

    /// <summary>Ten bits per channel packed in 32 bits.</summary>
    Bits10 = 9,

    /// <summary>Five, six and five bits packed in 16 bits.</summary>
    Bits565 = 10,
}
