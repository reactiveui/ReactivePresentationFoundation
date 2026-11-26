// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Optional native support for explicit mouse capture, independent of pressed buttons.</summary>
internal interface INativeMouseCaptureBackend
{
    /// <summary>Directs mouse input to the window until release or native cancellation.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <returns>Whether the window acquired native capture.</returns>
    bool TryCaptureMouse(ulong handle);

    /// <summary>Releases explicit capture only if this window still owns it.</summary>
    /// <param name="handle">The native window identity.</param>
    void ReleaseMouseCapture(ulong handle);

    /// <summary>Reads ownership metadata immediately after dequeuing an event, before dispatching callbacks.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <returns>The managed sideband metadata; the fixed native input ABI is unchanged.</returns>
    NativeMouseInputProvenance GetMouseInputProvenance(ulong handle);

    /// <summary>Checks whether a queued loss belongs to the most recent capture request.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="generation">The queued event's capture generation.</param>
    /// <returns>Whether no later capture request replaced this generation.</returns>
    bool IsCurrentMouseCapture(ulong handle, ulong generation);
}
