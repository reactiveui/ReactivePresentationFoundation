// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32.SafeHandles;
using RPF.Wayland.Protocol;
using SkiaSharp;

namespace RPF.Platform.Linux.Egl;

/// <summary>A GPU render target backed by a frame that Wayland can import.</summary>
internal sealed class WaylandGpuFrameSlot : IDisposable
{
    /// <summary>The OpenGL 2D texture binding point.</summary>
    private const uint Texture2D = 0x0DE1;

    /// <summary>The RGBA8 texture format.</summary>
    private const uint Rgba8 = 0x8058;

    /// <summary>The framebuffer binding point.</summary>
    private const uint Framebuffer = 0x8D40;

    /// <summary>The DRM FourCC for RGBA bytes in memory.</summary>
    private const uint Abgr8888 = 0x34324241;

    /// <summary>The DRM FourCC for BGRA bytes in memory.</summary>
    private const uint Argb8888 = 0x34325241;

    /// <summary>The DRM FourCC for RGBA storage with the alpha byte ignored.</summary>
    private const uint Xbgr8888 = 0x34324258;

    /// <summary>The DRM FourCC for BGRA storage with the alpha byte ignored.</summary>
    private const uint Xrgb8888 = 0x34325258;

    /// <summary>The owned OpenGL texture.</summary>
    private uint _texture;

    /// <summary>The owned OpenGL framebuffer.</summary>
    private uint _framebuffer;

    /// <summary>The imported protocol buffer.</summary>
    private WlBuffer? _buffer;

    /// <summary>The Skia wrapper of the framebuffer.</summary>
    private SKSurface? _surface;

    /// <summary>Gets whether the compositor can still be reading this target.</summary>
    internal bool Busy { get; private set; }

    /// <summary>Gets the cached Skia canvas for the frame.</summary>
    internal SKCanvas Canvas => _surface!.Canvas;

    /// <inheritdoc />
    public void Dispose() => Release(deleteGlObjects: true);

    /// <summary>Allocates one frame and imports it in the compositor while its EGL context is current.</summary>
    /// <param name="context">The rendering context.</param>
    /// <param name="importer">The compositor's DMA-BUF importer.</param>
    /// <param name="width">The frame width.</param>
    /// <param name="height">The frame height.</param>
    /// <param name="alpha">Whether to preserve window transparency.</param>
    /// <returns>The slot, or null if this layout cannot be shared.</returns>
    internal static WaylandGpuFrameSlot? TryCreate(EglFrameContext context, ZwpLinuxDmabuf importer, int width, int height, bool alpha)
    {
        var slot = new WaylandGpuFrameSlot();
        var created = false;
        try
        {
            created = slot.Initialize(context, importer, width, height, alpha);
            return created ? slot : null;
        }
        finally
        {
            if (!created)
            {
                slot.Dispose();
            }
        }
    }

    /// <summary>Hands the rendered buffer to the compositor until its release event arrives.</summary>
    /// <returns>The ready protocol buffer.</returns>
    internal WlBuffer Submit()
    {
        Busy = true;
        return _buffer!;
    }

    /// <summary>Releases all views of the slot on the owner thread.</summary>
    /// <param name="deleteGlObjects">Whether the owning GL context is current.</param>
    internal void Release(bool deleteGlObjects)
    {
        if (_buffer is { } buffer)
        {
            buffer.Released = null;
            buffer.Destroy();
            _buffer = null;
        }

        _surface?.Dispose();
        _surface = null;
        if (!deleteGlObjects)
        {
            return;
        }

        if (_framebuffer != 0)
        {
            NativeMethods.DeleteFramebuffer(1, in _framebuffer);
            _framebuffer = 0;
        }

        if (_texture != 0)
        {
            NativeMethods.DeleteTexture(1, in _texture);
            _texture = 0;
        }
    }

    /// <summary>Wraps the target if Skia supports the framebuffer format.</summary>
    /// <param name="context">The Skia GL context.</param>
    /// <param name="target">The native framebuffer.</param>
    /// <returns>The owned drawing surface, or null if wrapping failed.</returns>
    private static SKSurface? WrapSurface(GRContext context, GRBackendRenderTarget target) =>
        SKSurface.Create(context, target, GRSurfaceOrigin.TopLeft, SKColorType.Rgba8888);

    /// <summary>Allocates the GL target, then creates the compositor-owned view of it.</summary>
    /// <param name="context">The current rendering context.</param>
    /// <param name="importer">The compositor importer.</param>
    /// <param name="width">The frame width.</param>
    /// <param name="height">The frame height.</param>
    /// <param name="alpha">Whether the compositor should blend the alpha plane.</param>
    /// <returns>Whether both views of the buffer are ready.</returns>
    private bool Initialize(EglFrameContext context, ZwpLinuxDmabuf importer, int width, int height, bool alpha)
    {
        const uint ColorAttachment = 0x8CE0;
        const uint FramebufferComplete = 0x8CD5;
        NativeMethods.GenTexture(1, out _texture);
        NativeMethods.BindTexture(Texture2D, _texture);
        NativeMethods.TextureStorage(Texture2D, 1, Rgba8, width, height);
        NativeMethods.GenFramebuffer(1, out _framebuffer);
        NativeMethods.BindFramebuffer(Framebuffer, _framebuffer);
        NativeMethods.AttachTexture(Framebuffer, ColorAttachment, Texture2D, _texture, 0);
        var complete = NativeMethods.CheckFramebuffer(Framebuffer) == FramebufferComplete;
        context.Skia.ResetContext();
        if (!complete || !context.TryExport(_texture, out var plane))
        {
            return false;
        }

        using var descriptor = new SafeFileHandle(plane.Descriptor, ownsHandle: true);
        if (plane.Format is not (Abgr8888 or Argb8888))
        {
            return false;
        }

        if (!alpha)
        {
            plane = plane with { Format = plane.Format == Abgr8888 ? Xbgr8888 : Xrgb8888 };
        }

        if (importer.TryImport(plane, width, height) is not { } buffer)
        {
            return false;
        }

        _buffer = buffer;
        buffer.Released = OnReleased;
        using var target = new GRBackendRenderTarget(width, height, 0, 0, new GRGlFramebufferInfo(_framebuffer, Rgba8));
        _surface = WrapSurface(context.Skia, target);
        return _surface is not null;
    }

    /// <summary>Returns ownership of a frame to the renderer.</summary>
    private void OnReleased() => Busy = false;
}
