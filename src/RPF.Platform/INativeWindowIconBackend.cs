// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Optional native support for showing an icon image on a window.</summary>
internal interface INativeWindowIconBackend
{
    /// <summary>Shows an icon for the window.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="width">The width of the image in pixels.</param>
    /// <param name="height">The height of the image in pixels.</param>
    /// <param name="bgra">The pixels as blue, green, red and alpha bytes with straight alpha, or null to restore the default icon.</param>
    /// <returns>Whether the platform shows the icon.</returns>
    bool SetIcon(ulong handle, int width, int height, byte[]? bgra);
}
