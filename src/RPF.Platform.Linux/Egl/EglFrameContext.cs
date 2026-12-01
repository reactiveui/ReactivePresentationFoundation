// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using SkiaSharp;

namespace RPF.Platform.Linux.Egl;

/// <summary>Owns a thread-affine surfaceless GLES context for compositor-visible Skia frame targets.</summary>
internal sealed unsafe class EglFrameContext : IDisposable
{
    /// <summary>The EGL_MESA_platform_surfaceless display platform.</summary>
    private const uint Surfaceless = 0x31DD;

    /// <summary>The OpenGL ES client API.</summary>
    private const uint OpenGles = 0x30A0;

    /// <summary>The extension string selector.</summary>
    private const int Extensions = 0x3055;

    /// <summary>The texture image source.</summary>
    private const uint Texture2D = 0x30B1;

    /// <summary>The surfaceless EGL context.</summary>
    private readonly EglContextHandle _context;

    /// <summary>Reads the format and plane layout.</summary>
    private readonly delegate* unmanaged<nint, nint, uint*, int*, ulong*, uint> _queryExport;

    /// <summary>Exports the plane file descriptors and layout.</summary>
    private readonly delegate* unmanaged<nint, nint, int*, int*, int*, uint> _export;

    /// <summary>Initializes a new instance of the <see cref="EglFrameContext"/> class.</summary>
    /// <param name="context">The GLES context.</param>
    /// <param name="skia">The Skia context over GLES.</param>
    /// <param name="queryExport">The format query address.</param>
    /// <param name="export">The plane export address.</param>
    private EglFrameContext(EglContextHandle context, GRContext skia, nint queryExport, nint export)
    {
        _context = context;
        Skia = skia;
        _queryExport = (delegate* unmanaged<nint, nint, uint*, int*, ulong*, uint>)queryExport;
        _export = (delegate* unmanaged<nint, nint, int*, int*, int*, uint>)export;
    }

    /// <summary>Gets the Skia context, usable while the EGL context is current.</summary>
    internal GRContext Skia { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        using (var binding = Bind())
        {
            if (!binding.IsCurrent)
            {
                Skia.AbandonContext();
            }

            Skia.Dispose();
        }

        _context.Dispose();
    }

    /// <summary>Tries to create a compositor-exportable hardware context.</summary>
    /// <param name="allowSoftware">Whether software rendering was requested.</param>
    /// <returns>The context, or null if EGL cannot export textures.</returns>
    internal static EglFrameContext? TryCreate(bool allowSoftware)
    {
        try
        {
            var display = NativeMethods.GetPlatformDisplay(Surfaceless, 0, 0);
            return display == 0 || NativeMethods.Initialize(display, null, null) == 0 ? null : TryCreate(display, allowSoftware);
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }

    /// <summary>Makes the context current without overwriting another client's binding after the call returns.</summary>
    /// <returns>The scoped binding.</returns>
    internal CurrentBinding Bind() => new(_context);

    /// <summary>Exports one color texture with a single DMA-BUF plane.</summary>
    /// <param name="texture">The GLES texture name.</param>
    /// <param name="plane">Receives the exported plane. The caller closes its descriptor.</param>
    /// <returns>Whether export succeeded.</returns>
    internal bool TryExport(uint texture, out DmaBufferPlane plane)
    {
        plane = default;
        var display = _context.Display;
        var image = NativeMethods.CreateImage(display, _context, Texture2D, (nint)texture, 0);
        if (image == 0)
        {
            return false;
        }

        try
        {
            uint format;
            int count;
            const int MaximumPlanes = 4;
            var modifiers = stackalloc ulong[MaximumPlanes];
            if (_queryExport(display, image, &format, &count, modifiers) == 0 || count != 1)
            {
                return false;
            }

            int fd = -1;
            int stride = 0;
            int offset = 0;
            var exported = _export(display, image, &fd, &stride, &offset) != 0;
            if (fd < 0)
            {
                return false;
            }

            if (!exported || stride <= 0 || offset < 0)
            {
                using var failed = new SafeFileHandle(fd, ownsHandle: true);
                return false;
            }

            plane = new(fd, format, modifiers[0], (uint)offset, (uint)stride);
            return true;
        }
        finally
        {
            _ = NativeMethods.DestroyImage(display, image);
        }
    }

    /// <summary>Creates a GLES context on a surfaceless display that supports the export extension.</summary>
    /// <param name="display">The initialized display.</param>
    /// <param name="allowSoftware">Whether to accept software GL.</param>
    /// <returns>The context if both GL and export are available.</returns>
    private static EglFrameContext? TryCreate(nint display, bool allowSoftware)
    {
        var extensions = Marshal.PtrToStringUTF8(NativeMethods.QueryString(display, Extensions));
        if (extensions is null || !extensions.Contains("EGL_MESA_image_dma_buf_export", StringComparison.Ordinal))
        {
            return null;
        }

        const int ClientVersion = 0x3098;
        const int GlesVersion = 3;
        const int End = 0x3038;
        var contextAttributes = stackalloc int[] { ClientVersion, GlesVersion, End };
        var api = NativeMethods.QueryApi();
        nint handle;
        try
        {
            handle = NativeMethods.BindApi(OpenGles) == 0 ? 0 : NativeMethods.CreateContext(display, 0, 0, contextAttributes);
        }
        finally
        {
            _ = NativeMethods.BindApi(api);
        }

        if (handle == 0)
        {
            return null;
        }

        EglFrameContext? result = null;
        var context = new EglContextHandle(display, handle);
        try
        {
            using var binding = new CurrentBinding(context);
            var queryExport = NativeMethods.GetProcAddress("eglExportDMABUFImageQueryMESA");
            var export = NativeMethods.GetProcAddress("eglExportDMABUFImageMESA");
            if (binding.IsCurrent && queryExport != 0 && export != 0 && CreateSkia(allowSoftware) is { } skia)
            {
                result = new(context, skia, queryExport, export);
            }

            return result;
        }
        finally
        {
            if (result is null)
            {
                context.Dispose();
            }
        }
    }

    /// <summary>Creates a Skia context for the current GLES driver.</summary>
    /// <param name="allowSoftware">Whether to accept software GL.</param>
    /// <returns>The context, or null for an unsuitable driver.</returns>
    private static GRContext? CreateSkia(bool allowSoftware)
    {
        const uint Renderer = 0x1F01;
        var renderer = Marshal.PtrToStringUTF8(NativeMethods.GetString(Renderer));
        if (renderer is null || (!allowSoftware && (renderer.Contains("llvmpipe", StringComparison.OrdinalIgnoreCase) ||
            renderer.Contains("softpipe", StringComparison.OrdinalIgnoreCase) || renderer.Contains("swrast", StringComparison.OrdinalIgnoreCase))))
        {
            return null;
        }

        using var gl = CreateGlInterface();
        return gl is null ? null : GRContext.CreateGl(gl);
    }

    /// <summary>Loads the Skia GL interface, which may be unavailable on the current driver.</summary>
    /// <returns>The interface, or null if required entry points are missing.</returns>
    private static GRGlInterface? CreateGlInterface() => GRGlInterface.CreateGles(NativeMethods.GetProcAddress);

    /// <summary>Restores a calling thread's previous EGL binding.</summary>
    internal readonly ref struct CurrentBinding
    {
        /// <summary>The current draw surface selector.</summary>
        private const int Draw = 0x3059;

        /// <summary>The current read surface selector.</summary>
        private const int Read = 0x305A;

        /// <summary>The borrowed context bound for the scoped work.</summary>
        private readonly EglContextHandle _bound;

        /// <summary>The prior EGL context, if any.</summary>
        private readonly nint _previous;

        /// <summary>The prior EGL display, if any.</summary>
        private readonly nint _previousDisplay;

        /// <summary>The prior draw surface.</summary>
        private readonly nint _previousDraw;

        /// <summary>The prior read surface.</summary>
        private readonly nint _previousRead;

        /// <summary>The EGL API the caller bound before this scope.</summary>
        private readonly uint _previousApi;

        /// <summary>Initializes a new instance of the <see cref="CurrentBinding"/> struct.</summary>
        /// <param name="context">The context to bind.</param>
        internal CurrentBinding(EglContextHandle context)
        {
            _bound = context;
            _previousApi = NativeMethods.QueryApi();
            _previous = NativeMethods.GetCurrentContext();
            if (_previous != 0)
            {
                _previousDisplay = NativeMethods.GetCurrentDisplay();
                _previousDraw = NativeMethods.GetCurrentSurface(Draw);
                _previousRead = NativeMethods.GetCurrentSurface(Read);
            }

            IsCurrent = NativeMethods.BindApi(OpenGles) != 0 && NativeMethods.MakeContextCurrent(context.Display, 0, 0, context) != 0;
            if (!IsCurrent)
            {
                _ = NativeMethods.BindApi(_previousApi);
            }
        }

        /// <summary>Gets whether the context was bound.</summary>
        internal bool IsCurrent { get; }

        /// <summary>Restores the saved calling-thread binding.</summary>
        internal void Dispose()
        {
            if (!IsCurrent)
            {
                return;
            }

            if (_previous == 0 || _previousApi != OpenGles)
            {
                _ = NativeMethods.MakeCurrent(_bound.Display, 0, 0, 0);
            }

            _ = NativeMethods.BindApi(_previousApi);
            if (_previous != 0)
            {
                _ = NativeMethods.MakeCurrent(_previousDisplay, _previousDraw, _previousRead, _previous);
            }
        }
    }
}
