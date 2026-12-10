// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Allows an RPF image host to report the size of the first frame of a container without decoding any pixels.</summary>
/// <remarks>
/// This is an additive RPF host extension, not a WPF API. <c>BitmapImage</c> reads the size of most containers from their headers
/// itself; for a container whose first frame depends on how the host orders its frames (an icon with several entries) it asks the host. Implementations must
/// support calls from any thread, and must report the size of the frame that <see cref="IImageFrameDecoder.DecodeFrames"/> returns first.
/// </remarks>
public interface IImageFrameHeaderDecoder : IImageFrameDecoder
{
    /// <summary>Reads the size of the first frame of a container.</summary>
    /// <param name="encodedBytes">The complete encoded image container.</param>
    /// <param name="pixelWidth">The width of the first frame in pixels.</param>
    /// <param name="pixelHeight">The height of the first frame in pixels.</param>
    /// <returns>Whether the host could read the size without decoding; false leaves the decision to a full decode.</returns>
    bool TryReadFirstFrameSize(ReadOnlySpan<byte> encodedBytes, out int pixelWidth, out int pixelHeight);
}
