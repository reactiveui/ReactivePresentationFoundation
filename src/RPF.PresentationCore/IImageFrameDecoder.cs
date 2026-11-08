// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace System.Windows.Media;

/// <summary>Allows an RPF rendering host to decode all images in a bitmap container.</summary>
/// <remarks>This is an additive RPF host extension, not a WPF API. Implementations report unsupported containers instead of silently omitting frames.</remarks>
public interface IImageFrameDecoder : IImageDecoderWithOptions
{
    /// <summary>Decodes the images in a complete encoded bitmap container.</summary>
    /// <param name="encodedBytes">The encoded image data.</param>
    /// <param name="options">The bitmap creation options.</param>
    /// <returns>Independently owned, frozen image snapshots in container order.</returns>
    IReadOnlyList<BitmapSource> DecodeFrames(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options);
}
