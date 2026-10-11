// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>The TIFF tag numbers that are written.</summary>
internal enum TiffTag
{
    /// <summary>The ImageWidth tag.</summary>
    ImageWidth = 256,

    /// <summary>The ImageLength tag.</summary>
    ImageLength = 257,

    /// <summary>The BitsPerSampleTag tag.</summary>
    BitsPerSampleTag = 258,

    /// <summary>The Compression tag.</summary>
    Compression = 259,

    /// <summary>The Photometric tag.</summary>
    Photometric = 262,

    /// <summary>The StripOffsets tag.</summary>
    StripOffsets = 273,

    /// <summary>The SamplesPerPixel tag.</summary>
    SamplesPerPixel = 277,

    /// <summary>The RowsPerStrip tag.</summary>
    RowsPerStrip = 278,

    /// <summary>The StripByteCounts tag.</summary>
    StripByteCounts = 279,

    /// <summary>The XResolution tag.</summary>
    XResolution = 282,

    /// <summary>The YResolution tag.</summary>
    YResolution = 283,

    /// <summary>The ResolutionUnit tag.</summary>
    ResolutionUnit = 296,

    /// <summary>The ExtraSamples tag.</summary>
    ExtraSamples = 338,
}
