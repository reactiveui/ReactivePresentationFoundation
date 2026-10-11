// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Identifies the overlap filtering of a JPEG XR codestream.</summary>
internal enum JpegXrOverlap
{
    /// <summary>No overlap filter.</summary>
    None = 0,

    /// <summary>The overlap filter on the 4x4 block edges only.</summary>
    One = 1,

    /// <summary>The overlap filter on the 4x4 block edges and the macroblock edges.</summary>
    Two = 2,
}
