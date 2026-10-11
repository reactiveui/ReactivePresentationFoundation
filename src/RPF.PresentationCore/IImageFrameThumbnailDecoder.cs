// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace System.Windows.Media;

/// <summary>Allows an RPF image host to decode a container frame's native thumbnail.</summary>
/// <remarks>
/// This is an additive RPF host extension, not a WPF API. Implementations must support calls from
/// any thread and return an independently owned, frozen thumbnail, or null when none is available.
/// </remarks>
public interface IImageFrameThumbnailDecoder : IImageFrameDecoder
{
    /// <summary>Decodes the thumbnail associated with a previously decoded frame.</summary>
    /// <param name="encodedBytes">The complete encoded image container.</param>
    /// <param name="frameIndex">The frame index in the host's decoded order.</param>
    /// <param name="frame">An independently owned, frozen snapshot of the frame pixels.</param>
    /// <param name="options">The bitmap creation options.</param>
    /// <returns>A frozen thumbnail, or null if the frame has no thumbnail.</returns>
    BitmapSource? DecodeFrameThumbnail(ReadOnlySpan<byte> encodedBytes, int frameIndex, BitmapSource frame, BitmapCreateOptions options);
}
