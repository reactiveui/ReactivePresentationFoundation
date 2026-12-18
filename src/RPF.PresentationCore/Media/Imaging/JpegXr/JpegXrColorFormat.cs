// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Identifies the color formats of a JPEG XR codestream, with the values the codestream uses.</summary>
internal enum JpegXrColorFormat
{
    /// <summary>One luma channel.</summary>
    YOnly = 0,

    /// <summary>Luma with chroma subsampled in both directions.</summary>
    Yuv420 = 1,

    /// <summary>Luma with chroma subsampled horizontally.</summary>
    Yuv422 = 2,

    /// <summary>Luma with full-resolution chroma.</summary>
    Yuv444 = 3,

    /// <summary>Cyan, magenta, yellow and black.</summary>
    Cmyk = 4,

    /// <summary>Any number of independent channels.</summary>
    NComponent = 6,

    /// <summary>Red, green and blue, an external format only.</summary>
    Rgb = 7,

    /// <summary>Red, green and blue with a shared exponent, an external format only.</summary>
    Rgbe = 8,
}
