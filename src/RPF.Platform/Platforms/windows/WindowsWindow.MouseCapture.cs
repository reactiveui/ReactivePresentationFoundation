// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Keeps explicit mouse capture independent of automatic button capture.</summary>
internal sealed partial class WindowsWindow
{
    /// <summary>Whether the managed input provider requested capture.</summary>
    private bool _explicitMouseCapture;

    /// <summary>Gets the latest successful explicit capture request generation.</summary>
    internal ulong MouseCaptureGeneration { get; private set; }

    /// <summary>Gets the latest native button gesture generation.</summary>
    internal ulong MouseGestureGeneration { get; private set; }

    /// <summary>Gets or sets ownership metadata of the last event dequeued by the backend.</summary>
    internal NativeMouseInputProvenance LastMouseInputProvenance { get; set; }

    /// <summary>Acquires native capture, including when no mouse button is pressed.</summary>
    /// <returns>Whether this window owns native capture after the request.</returns>
    internal bool TryCaptureMouse()
    {
        if (!IsOpen || Handle == 0)
        {
            return false;
        }

        _ = UnsafeNativeMethods.SetCapture(Handle);
        _explicitMouseCapture = IsOpen && Handle != 0 && UnsafeNativeMethods.GetCapture() == Handle;
        if (_explicitMouseCapture)
        {
            MouseCaptureGeneration++;
        }

        return _explicitMouseCapture;
    }

    /// <summary>Releases explicit capture; an ongoing button gesture keeps its implicit native capture until button-up.</summary>
    internal void ReleaseMouseCapture()
    {
        _explicitMouseCapture = false;
        if (_buttonsDown != 0 || Handle == 0 || UnsafeNativeMethods.GetCapture() != Handle)
        {
            return;
        }

        _ = UnsafeNativeMethods.ReleaseCapture();
    }
}
