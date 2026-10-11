// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>An optional window backend that can present Skia GPU buffers without CPU readback.</summary>
internal interface INativeGpuFrameBackend
{
    /// <summary>Renders into an available native frame target and presents it.</summary>
    /// <param name="handle">The window handle.</param>
    /// <param name="width">The frame width in pixels.</param>
    /// <param name="height">The frame height in pixels.</param>
    /// <param name="render">The owner-thread renderer.</param>
    /// <param name="allowSoftware">Whether software GPU drivers are permitted.</param>
    /// <returns>The result of attempting the handoff.</returns>
    NativeGpuFrameStatus PresentGpu(ulong handle, int width, int height, Action<SKCanvas> render, bool allowSoftware);
}
