// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using RPF.Presentation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Implements the complete independent immutable-pixel lease contract for lifetime fixtures.</summary>
/// <param name="pixels">The pixels.</param>
internal sealed class ViewportTestLease(ViewportTestPixels pixels) : IViewportFrameLease
{
    /// <summary>Stores disposed for the retained viewport.</summary>
    private int _disposed;

    /// <summary>Finalizes an instance of the <see cref="ViewportTestLease"/> class.</summary>
    ~ViewportTestLease() => Dispose();

    /// <inheritdoc/>
    public object CacheIdentity => pixels;

    /// <inheritdoc/>
    public int PixelWidth => pixels.Width;

    /// <inheritdoc/>
    public int PixelHeight => pixels.Height;

    /// <inheritdoc/>
    public int RowBytes => pixels.RowBytes;

    /// <inheritdoc/>
    public long ByteLength => pixels.ByteLength;

    /// <inheritdoc/>
    [SuppressMessage(
        "Interop",
        "SST2328",
        Justification = "Implements the independent IViewportFrameLease borrowed-pixel contract using a real counted pin; the fixture never transfers pin ownership to callers.")]
    public nint PixelAddress
    {
        get
        {
            ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
            return pixels.Address;
        }
    }

    /// <inheritdoc/>
    public ulong Sequence => 1;

    /// <inheritdoc/>
    public IViewportFrameLease Retain()
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        pixels.AddReference();
        return new ViewportTestLease(pixels);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0)
        {
            pixels.Release();
        }

        GC.SuppressFinalize(this);
    }
}
