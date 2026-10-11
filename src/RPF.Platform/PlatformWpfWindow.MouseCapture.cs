// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Bridges optional native explicit mouse capture without changing unsupported hosts.</summary>
public sealed partial class PlatformWpfWindow : IMouseCaptureWindowHost
{
    /// <inheritdoc/>
    bool IMouseCaptureWindowHost.SupportsMouseCapture => _backend is INativeMouseCaptureBackend;

    /// <inheritdoc/>
    bool IMouseCaptureWindowHost.TryCaptureMouse()
    {
        VerifyAccess();
        return CanPump && _backend is INativeMouseCaptureBackend backend && backend.TryCaptureMouse(_handle);
    }

    /// <inheritdoc/>
    void IMouseCaptureWindowHost.ReleaseMouseCapture()
    {
        VerifyAccess();
        if (_handle == 0 || _backend is not INativeMouseCaptureBackend backend)
        {
            return;
        }

        backend.ReleaseMouseCapture(_handle);
    }

    /// <summary>Captures event provenance before application callbacks can dequeue another event.</summary>
    /// <param name="pointer">The just-dequeued native pointer packet.</param>
    /// <returns>Whether native capture provenance handled this packet.</returns>
    private bool TryDispatchNativeCapturePointer(NativePointerEvent pointer)
    {
        if (_backend is not INativeMouseCaptureBackend backend)
        {
            return false;
        }

        var provenance = backend.GetMouseInputProvenance(_handle);
        if (pointer.Kind == PointerCanceled)
        {
            _input.PointerCanceled(provenance.GestureGeneration, backend.IsCurrentMouseCapture(_handle, provenance.CaptureGeneration));
            return true;
        }

        if (pointer.Kind != PointerButtonPressed || !PointerButtonMapping.TryMap(pointer.Button, out var button))
        {
            return false;
        }

        DispatchPointerPress(new(pointer.X / _scale, pointer.Y / _scale), button, provenance.GestureGeneration);
        return true;
    }
}
