// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;

namespace RPF.Platform.MacOS;

/// <summary>Provides the size limits and the edge resizing of the Cocoa backend.</summary>
internal sealed partial class MacNativeWindowBackend : INativeWindowSizeConstraintsBackend, INativeWindowEdgeResizeBackend
{
    /// <inheritdoc />
    public void SetSizeConstraints(ulong handle, double minWidth, double minHeight, double maxWidth, double maxHeight)
    {
        if (!_windows.TryGetValue(handle, out var window))
        {
            return;
        }

        window.SetSizeConstraints(minWidth, minHeight, maxWidth, maxHeight);
    }

    /// <inheritdoc />
    public bool BeginResize(ulong handle, ResizeGripDirection direction) => _windows.TryGetValue(handle, out var window) && window.BeginResize(direction);
}
