// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Identifies the frequency bands a JPEG XR codestream keeps.</summary>
internal enum JpegXrSubband
{
    /// <summary>Every band.</summary>
    All = 0,

    /// <summary>Every band except the highpass flexible bits.</summary>
    NoFlexbits = 1,

    /// <summary>The DC and lowpass bands.</summary>
    NoHighpass = 2,

    /// <summary>The DC band.</summary>
    DcOnly = 3,
}
