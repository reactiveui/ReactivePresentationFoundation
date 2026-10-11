// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Optional native support for serving the automation peer tree of a window to the screen readers of the platform.</summary>
internal interface INativeAccessibilityBackend
{
    /// <summary>Starts serving the peer tree of a window through its native window.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="window">The window whose peer tree is served.</param>
    /// <returns>An object that stops serving the window when disposed, or null when the platform serves nothing for this window.</returns>
    IDisposable? AttachAccessibility(ulong handle, Window window);
}
