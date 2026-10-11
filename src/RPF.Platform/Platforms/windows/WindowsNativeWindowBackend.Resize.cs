// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;

namespace RPF.Platform.Windows;

/// <summary>Provides the edge resize service of the Win32 backend.</summary>
internal sealed partial class WindowsNativeWindowBackend : INativeWindowEdgeResizeBackend
{
    /// <inheritdoc />
    public bool BeginResize(ulong handle, ResizeGripDirection direction) =>
        _windows.TryGetValue(handle, out var window) && window.IsOpen && window.BeginResize(direction);
}
