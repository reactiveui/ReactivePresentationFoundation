// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Optional native support for showing a window that was created hidden, with or without taking activation.</summary>
internal interface INativeWindowShowBackend
{
    /// <summary>Shows a window that <see cref="IHiddenNativeWindowBackend.CreateHidden"/> created.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="activate">Whether the window becomes the active window.</param>
    /// <returns>Zero on success or a negative error.</returns>
    int ShowPrepared(ulong handle, bool activate);
}
