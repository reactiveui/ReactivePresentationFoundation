// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace System.Windows.Media;

/// <summary>Allows an RPF image decoder to honor bitmap creation options.</summary>
/// <remarks>This is an additive RPF host extension, not a WPF API.</remarks>
public interface IImageDecoderWithOptions : IImageDecoder
{
    /// <summary>Decodes the first image frame with the requested bitmap creation options.</summary>
    /// <param name="encodedBytes">The encoded image data.</param>
    /// <param name="options">The bitmap creation options.</param>
    /// <returns>The decoded snapshot.</returns>
    BitmapSource Decode(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options);
}
