// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Protocol;
using SkiaSharp;

namespace RPF.Platform.Linux.Egl;

/// <summary>Retains two compositor-visible targets for the current framebuffer size.</summary>
/// <param name="context">The shared rendering context.</param>
/// <param name="importer">The compositor's buffer importer.</param>
/// <param name="window">The Wayland window that receives the frames.</param>
internal sealed class WaylandGpuFrameChain(EglFrameContext context, ZwpLinuxDmabuf importer, WaylandWindow window) : IDisposable
{
    /// <summary>The first buffer to try acquiring.</summary>
    private WaylandGpuFrameSlot? _first;

    /// <summary>The second buffer, available while the compositor owns the first.</summary>
    private WaylandGpuFrameSlot? _second;

    /// <summary>The last size for which allocation was attempted.</summary>
    private (int Width, int Height, bool Alpha) _geometry;

    /// <inheritdoc />
    public void Dispose()
    {
        using var binding = context.Bind();
        if (!binding.IsCurrent)
        {
            context.Skia.AbandonContext();
        }

        ReleaseFrames(binding.IsCurrent);
    }

    /// <summary>Renders and commits an available slot without transferring pixel data through the CPU.</summary>
    /// <param name="width">The requested frame width.</param>
    /// <param name="height">The requested frame height.</param>
    /// <param name="render">The owner-thread renderer.</param>
    /// <returns>The outcome of attempting the handoff.</returns>
    internal NativeGpuFrameStatus Present(int width, int height, Action<SKCanvas> render)
    {
        using var binding = context.Bind();
        if (!binding.IsCurrent)
        {
            return NativeGpuFrameStatus.Unsupported;
        }

        EnsureFrames(width, height);
        if (_first is null)
        {
            return NativeGpuFrameStatus.Unsupported;
        }

        var slot = _first.Busy ? _second : _first;
        if (slot is not { Busy: false } || !window.IsOpen || window.Width * window.Scale != width || window.Height * window.Scale != height)
        {
            return NativeGpuFrameStatus.Busy;
        }

        render(slot.Canvas);

        // Wayland uses implicit synchronization for these buffers. Finish writing before giving ownership to the compositor.
        context.Skia.Flush(true, true);
        window.CommitFrame(slot.Submit(), width, height);
        return NativeGpuFrameStatus.Presented;
    }

    /// <summary>Replaces the frame buffers when the pixel size or alpha mode changes.</summary>
    /// <param name="width">The frame width.</param>
    /// <param name="height">The frame height.</param>
    private void EnsureFrames(int width, int height)
    {
        var geometry = (width, height, window.UsesAlpha);
        if (_geometry == geometry)
        {
            return;
        }

        ReleaseFrames();
        _geometry = geometry;
        _first = WaylandGpuFrameSlot.TryCreate(context, importer, width, height, geometry.UsesAlpha);
        _second = _first is null ? null : WaylandGpuFrameSlot.TryCreate(context, importer, width, height, geometry.UsesAlpha);
        if (_second is null)
        {
            ReleaseFrames();
        }
    }

    /// <summary>Destroys old targets after the EGL context has finished its synchronous submissions.</summary>
    /// <param name="deleteGlObjects">Whether the owning GL context is current.</param>
    private void ReleaseFrames(bool deleteGlObjects = true)
    {
        if (deleteGlObjects)
        {
            _first?.Dispose();
            _second?.Dispose();
        }
        else
        {
            _first?.Release(deleteGlObjects: false);
            _second?.Release(deleteGlObjects: false);
        }

        _first = null;
        _second = null;
    }
}
