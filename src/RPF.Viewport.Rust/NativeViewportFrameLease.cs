// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Viewport.Rust;

/// <summary>Exposes validated BGRA premultiplied sRGB pixels with independent safe retirement.</summary>
internal sealed class NativeViewportFrameLease : IViewportFrameLease
{
    /// <summary>Stores allocation for the retained viewport.</summary>
    private readonly NativeFrameAllocation _allocation;

    /// <summary>Stores disposed for the retained viewport.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="NativeViewportFrameLease"/> class.</summary>
    /// <param name="allocation">The allocation.</param>
    private NativeViewportFrameLease(NativeFrameAllocation allocation) => _allocation = allocation;

    /// <summary>Finalizes an instance of the <see cref="NativeViewportFrameLease"/> class.</summary>
    ~NativeViewportFrameLease() => Dispose();

    /// <inheritdoc/>
    public object CacheIdentity => _allocation;

    /// <inheritdoc/>
    public int PixelWidth => checked((int)GetImage().Width);

    /// <inheritdoc/>
    public int PixelHeight => checked((int)GetImage().Height);

    /// <inheritdoc/>
    public int RowBytes => checked((int)GetImage().RowBytes);

    /// <inheritdoc/>
    public long ByteLength => checked((long)GetImage().ByteLength);

    /// <inheritdoc/>
    [SuppressMessage(
        "StyleSharp",
        "SST2328",
        Justification = "IViewportFrameLease requires a borrowed pixel address. Validated native memory remains owned by the private SafeHandle " +
            "while this independently retained lease is undisposed; callers do not receive ownership of the native handle.")]
    public nint PixelAddress => unchecked((nint)GetImage().Pixels);

    /// <inheritdoc/>
    public ulong Sequence => GetImage().Frame;

    /// <inheritdoc/>
    public IViewportFrameLease Retain()
    {
        lock (_allocation.Gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _allocation.References = checked(_allocation.References + 1);
            return new NativeViewportFrameLease(_allocation);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        var release = false;
        lock (_allocation.Gate)
        {
            if (!_disposed)
            {
                _disposed = true;
                _allocation.References--;
                release = _allocation.References == 0;
            }
        }

        if (release)
        {
            _allocation.Dispose();
        }

        GC.SuppressFinalize(this);
    }

    /// <summary>Validates and takes ownership of one completed native image.</summary>
    /// <param name="actor">The actor.</param>
    /// <param name="context">The context.</param>
    /// <param name="image">The image.</param>
    /// <returns>The actor's first current-frame reference.</returns>
    internal static NativeViewportFrameLease Create(RustViewportActor actor, ulong context, NativeImage image)
    {
        NativeAbi.ValidateHeader<NativeImage>(image.Header);
        if (!HasValidImageExtent(in image) || image.RowBytes != checked(image.Width * NativeAbi.PixelBytes)
            || image.ByteLength != checked((ulong)image.RowBytes * image.Height) || image.ByteLength > long.MaxValue)
        {
            throw new InvalidOperationException("The native viewport frame violates the bounded packed BGRA premultiplied image contract.");
        }

        var allocation = new NativeFrameAllocation(new(actor, context, image.Frame), image);
        return new(allocation);
    }

    /// <summary>Checks identity and dimensions before computing packed image sizes.</summary>
    /// <param name="image">The immutable native image metadata.</param>
    /// <returns>Whether identity and dimensions satisfy the image contract.</returns>
    [SuppressMessage(
        "PerformanceSharp",
        "PSH1003",
        Justification = "Every accessed NativeImage property has a readonly getter, so this in-reference validation reads the packet without " +
            "defensive copies. The mutable ABI struct is retained for native output writes.")]
    private static bool HasValidImageExtent(in NativeImage image) => image.Frame != 0 && image.Pixels != 0
        && image.Width != 0 && image.Height != 0 && image.Reserved == 0
        && image.Width <= int.MaxValue / NativeAbi.PixelBytes && image.Height <= int.MaxValue;

    /// <summary>Checks independent wrapper ownership before exposing the immutable image.</summary>
    /// <returns>The operation result.</returns>
    private NativeImage GetImage()
    {
        lock (_allocation.Gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _allocation.Image;
        }
    }
}
