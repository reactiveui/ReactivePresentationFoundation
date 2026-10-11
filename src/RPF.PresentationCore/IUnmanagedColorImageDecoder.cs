// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>An optional host capability for decoding image pixels without applying an embedded color profile.</summary>
/// <remarks>
/// This is an RPF host extension, not a WPF API. The returned first-frame pixels are tightly packed
/// BGRA bytes with straight alpha and belong to the caller. Hosts may implement this alongside
/// <see cref="IImageDecoder"/> without changing existing decoder implementations.
/// </remarks>
public interface IUnmanagedColorImageDecoder
{
    /// <summary>Decodes the first image frame without applying its embedded color profile.</summary>
    /// <param name="encodedBytes">The encoded image data.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>A newly allocated, tightly packed BGRA pixel buffer.</returns>
    byte[] DecodeBgra32(ReadOnlySpan<byte> encodedBytes, out int width, out int height);
}
