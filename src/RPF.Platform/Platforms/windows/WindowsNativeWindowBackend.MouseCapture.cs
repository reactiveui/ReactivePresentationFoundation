// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Windows;

/// <summary>Provides explicit Win32 mouse capture.</summary>
internal sealed partial class WindowsNativeWindowBackend : INativeMouseCaptureBackend
{
    /// <inheritdoc />
    public bool TryCaptureMouse(ulong handle) =>
        _windows.TryGetValue(handle, out var window) && window.IsOpen && window.TryCaptureMouse();

    /// <inheritdoc />
    public void ReleaseMouseCapture(ulong handle)
    {
        if (!_windows.TryGetValue(handle, out var window))
        {
            return;
        }

        window.ReleaseMouseCapture();
    }

    /// <inheritdoc />
    public NativeMouseInputProvenance GetMouseInputProvenance(ulong handle) =>
        _windows.TryGetValue(handle, out var window) ? window.LastMouseInputProvenance : default;

    /// <inheritdoc />
    public bool IsCurrentMouseCapture(ulong handle, ulong generation) =>
        _windows.TryGetValue(handle, out var window) && window.MouseCaptureGeneration == generation;
}
