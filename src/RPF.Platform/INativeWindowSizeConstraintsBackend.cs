// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform;

/// <summary>Applies logical size constraints to a native top-level window.</summary>
internal interface INativeWindowSizeConstraintsBackend
{
    /// <summary>Updates the minimum and maximum dimensions used during native resizing.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="minWidth">The minimum width in device-independent units.</param>
    /// <param name="minHeight">The minimum height in device-independent units.</param>
    /// <param name="maxWidth">The maximum width, or positive infinity for no limit.</param>
    /// <param name="maxHeight">The maximum height, or positive infinity for no limit.</param>
    void SetSizeConstraints(ulong handle, double minWidth, double minHeight, double maxWidth, double maxHeight);
}
