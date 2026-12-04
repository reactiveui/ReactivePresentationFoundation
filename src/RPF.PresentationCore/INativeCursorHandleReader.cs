// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Presentation;

/// <summary>Reads the image of a native cursor handle on a platform where the framework itself cannot, such as an NSCursor pointer on macOS. This is an RPF extension.</summary>
public interface INativeCursorHandleReader
{
    /// <summary>Reads the image and hot spot of a native cursor.</summary>
    /// <param name="cursor">The native cursor handle; a reader that needs the raw value holds a counted reference while it reads.</param>
    /// <param name="width">Receives the width of the image in pixels.</param>
    /// <param name="height">Receives the height of the image in pixels.</param>
    /// <param name="hotspotX">Receives the horizontal hot spot in pixels.</param>
    /// <param name="hotspotY">Receives the vertical hot spot in pixels.</param>
    /// <param name="bgra">Receives the pixels with straight alpha, four bytes each in the order blue, green, red, alpha, top row first.</param>
    /// <returns>Whether the cursor could be read.</returns>
    bool TryRead(SafeHandle cursor, out int width, out int height, out int hotspotX, out int hotspotY, out byte[] bgra);
}
