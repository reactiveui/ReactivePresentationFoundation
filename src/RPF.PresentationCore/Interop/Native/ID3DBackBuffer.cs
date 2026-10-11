// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.Presentation.Native;

/// <summary>Reads the pixels of a Direct3D surface that a <see cref="System.Windows.Interop.D3DImage"/> shows.</summary>
internal interface ID3DBackBuffer : IDisposable
{
    /// <summary>Gets the width of the surface in pixels.</summary>
    int Width { get; }

    /// <summary>Gets the height of the surface in pixels.</summary>
    int Height { get; }

    /// <summary>Gets whether the pixels carry alpha, which they hold premultiplied, rather than an unused fourth byte.</summary>
    bool HasAlpha { get; }

    /// <summary>Gets whether the device of the surface can still be used, which it cannot after the device was lost.</summary>
    bool IsDeviceAvailable { get; }

    /// <summary>Copies a rectangle of the surface into a buffer that holds the whole image.</summary>
    /// <param name="rect">The rectangle in pixels.</param>
    /// <param name="bgra">The buffer of width times height times four bytes; the rectangle is written at its place in the image.</param>
    /// <returns>Whether the rectangle could be read.</returns>
    bool TryRead(Int32Rect rect, byte[] bgra);
}
