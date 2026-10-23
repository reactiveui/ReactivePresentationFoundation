// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Gpu;

/// <summary>A GPU device with a SkiaSharp context that renders on it. Use it from one thread.</summary>
public sealed class GpuContext : IDisposable
{
    /// <summary>The native device and queue handles, destroyed after the Skia context.</summary>
    private readonly IDisposable _device;

    /// <summary>Whether the context has been disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="GpuContext"/> class.</summary>
    /// <param name="context">The Skia context created over the device.</param>
    /// <param name="api">The graphics API of the device.</param>
    /// <param name="deviceName">The adapter name reported by the driver.</param>
    /// <param name="device">The native device handles to destroy with this context.</param>
    internal GpuContext(GRContext context, GpuApi api, string deviceName, IDisposable device)
    {
        Context = context;
        Api = api;
        DeviceName = deviceName;
        _device = device;
    }

    /// <summary>Gets the Skia context. Surfaces created from it render on the GPU.</summary>
    public GRContext Context { get; }

    /// <summary>Gets the graphics API of the device.</summary>
    public GpuApi Api { get; }

    /// <summary>Gets the adapter name reported by the driver.</summary>
    public string DeviceName { get; }

    /// <summary>Creates a GPU-backed surface.</summary>
    /// <param name="width">The surface width in pixels.</param>
    /// <param name="height">The surface height in pixels.</param>
    /// <returns>The surface, which the caller owns.</returns>
    /// <exception cref="ArgumentNullException">The GPU refused to allocate the surface.</exception>
    public SKSurface CreateSurface(int width, int height)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var info = new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
        var surface = SKSurface.Create(Context, true, info);

        // Skia reports an allocation failure with a null surface even though the binding is not annotated that way.
        ArgumentNullException.ThrowIfNull(surface, $"{Api} {width}x{height} surface");
        return surface;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Context.Dispose();
        _device.Dispose();
    }
}
