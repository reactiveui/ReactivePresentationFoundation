// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Linux.Egl;
using SkiaSharp;

namespace RPF.Platform.Linux;

/// <content>Manages GPU frame ownership for the Wayland backend.</content>
internal sealed partial class WaylandNativeWindowBackend
{
    /// <summary>The GPU frame chains belonging to open windows.</summary>
    private readonly Dictionary<ulong, WaylandGpuFrameChain> _gpuFrames = [];

    /// <summary>The private EGL context shared by the frame chains on this connection.</summary>
    private EglFrameContext? _egl;

    /// <summary>The thread that attempted to initialize EGL, or zero before first use.</summary>
    private int _eglThread;

    /// <inheritdoc />
    NativeGpuFrameStatus INativeGpuFrameBackend.PresentGpu(ulong handle, int width, int height, Action<SKCanvas> render, bool allowSoftware)
    {
        if (_gpuFrames.TryGetValue(handle, out var frames))
        {
            return frames.Present(width, height, render);
        }

        if (!_windows.TryGetValue(handle, out var window) || Client().GetDmaBufferManager() is not { } importer)
        {
            return NativeGpuFrameStatus.Unsupported;
        }

        var thread = Environment.CurrentManagedThreadId;
        if (_eglThread == 0)
        {
            _eglThread = thread;
            _egl = EglFrameContext.TryCreate(allowSoftware);
        }

        if (_egl is null || _eglThread != thread)
        {
            return NativeGpuFrameStatus.Unsupported;
        }

        frames = new(_egl, importer, window);
        _gpuFrames.Add(handle, frames);
        return frames.Present(width, height, render);
    }

    /// <summary>Reclaims GPU frame chains before the compositor connection is closed.</summary>
    private void DisposeGpuFrames()
    {
        foreach (var frames in _gpuFrames.Values)
        {
            frames.Dispose();
        }

        _gpuFrames.Clear();
        _egl?.Dispose();
        _egl = null;
        _eglThread = 0;
    }
}
