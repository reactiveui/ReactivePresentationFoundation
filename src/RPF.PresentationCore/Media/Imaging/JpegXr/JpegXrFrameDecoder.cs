// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Decodes JPEG XR containers with the managed decoder when the rendering host registers no frame decoder.</summary>
internal sealed class JpegXrFrameDecoder : IImageFrameDecoder
{
    /// <summary>Gets the shared instance; it holds no state.</summary>
    internal static JpegXrFrameDecoder Instance { get; } = new();

    /// <inheritdoc/>
    public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes) => JpegXrDecoder.Decode(encodedBytes.ToArray());

    /// <inheritdoc/>
    public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => Decode(encodedBytes);

    /// <inheritdoc/>
    public IReadOnlyList<BitmapSource> DecodeFrames(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => JpegXrDecoder.DecodeFrames(encodedBytes.ToArray());
}
