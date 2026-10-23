// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Gpu;

namespace RPF.Platform.Rust;

/// <summary>Chooses between GPU and CPU rendering for windows, and owns the one GPU context that windows on the creating thread share.</summary>
internal sealed class GpuRendering
{
    /// <summary>The environment variable that selects the renderer: <c>cpu</c>, <c>gpu</c> or <c>auto</c>.</summary>
    internal const string RendererVariable = "RPF_RENDERER";

    /// <summary>The value that forces CPU rendering.</summary>
    private const string Cpu = "cpu";

    /// <summary>The value that requests the GPU even when it is a software implementation.</summary>
    private const string Gpu = "gpu";

    /// <summary>Whether a context has been attempted.</summary>
    private bool _attempted;

    /// <summary>The managed thread that owns the context; Skia contexts are single-threaded.</summary>
    private int _ownerThread;

    /// <summary>The shared context, or null when none could be created.</summary>
    private GpuContext? _context;

    /// <summary>Returns the context for a window created on the current thread.</summary>
    /// <returns>The shared context, or <see langword="null"/> to render on the CPU.</returns>
    internal GpuContext? ForCurrentThread()
    {
        if (!_attempted)
        {
            _attempted = true;
            _ownerThread = Environment.CurrentManagedThreadId;
            _context = TryCreateContext();
        }

        return _ownerThread == Environment.CurrentManagedThreadId ? _context : null;
    }

    /// <summary>Creates the context the environment allows.</summary>
    /// <returns>The context, or null for CPU rendering.</returns>
    private static GpuContext? TryCreateContext()
    {
        var mode = Environment.GetEnvironmentVariable(RendererVariable);
        return string.Equals(mode, Cpu, StringComparison.OrdinalIgnoreCase)
            ? null
            : GpuContextFactory.TryCreate(string.Equals(mode, Gpu, StringComparison.OrdinalIgnoreCase));
    }
}
