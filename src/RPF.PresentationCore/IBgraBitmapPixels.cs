// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Provides a host renderer with optional tightly packed BGRA image pixels.</summary>
/// <remarks>This is an RPF host extension, not a WPF API. Pixels use straight alpha and may be converted from the snapshot's native format.</remarks>
public interface IBgraBitmapPixels
{
    /// <summary>Gets whether the source contains a raw pixel snapshot.</summary>
    bool HasBgra32Pixels { get; }

    /// <summary>Copies the tightly packed raw snapshot to a destination buffer.</summary>
    /// <param name="destination">A destination with at least four bytes per pixel.</param>
    void CopyBgra32Pixels(Span<byte> destination);
}
