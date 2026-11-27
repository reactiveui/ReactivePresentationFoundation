// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Interop;
using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>The shared-memory buffers of a window icon, kept alive for as long as the compositor may read them.</summary>
internal sealed class WaylandToplevelIcon : IDisposable
{
    /// <summary>The buffer scale of an icon whose buffer side is the icon size.</summary>
    private const int UnitScale = 1;

    /// <summary>The buffers of the icon sizes.</summary>
    private readonly List<WlBuffer> _buffers;

    /// <summary>The memory that the buffers show.</summary>
    private readonly MappedMemory _memory;

    /// <summary>Whether the buffers were destroyed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="WaylandToplevelIcon"/> class and sends the icon object with one buffer per side.</summary>
    /// <param name="shm">The shared-memory global.</param>
    /// <param name="manager">The icon manager that creates the icon object.</param>
    /// <param name="width">The width of the image in pixels.</param>
    /// <param name="height">The height of the image in pixels.</param>
    /// <param name="bgra">The pixels of the image as blue, green, red and alpha bytes with straight alpha.</param>
    /// <param name="sides">The square sides of the buffers in pixels.</param>
    internal WaylandToplevelIcon(WlShm shm, XdgToplevelIconManagerV1 manager, int width, int height, ReadOnlySpan<byte> bgra, IReadOnlyList<int> sides)
    {
        ArgumentNullException.ThrowIfNull(shm);
        ArgumentNullException.ThrowIfNull(manager);
        ArgumentNullException.ThrowIfNull(sides);
        var total = 0;
        for (var index = 0; index < sides.Count; index++)
        {
            total = checked(total + (sides[index] * sides[index] * WaylandIconImage.BytesPerPixel));
        }

        var descriptor = ShmFramebuffer.CreateMemoryFile(total);
        WlShmPool pool;
        try
        {
            _memory = MappedMemory.Map(descriptor, total);
            for (var index = 0; index < sides.Count; index++)
            {
                var side = sides[index];
                var offset = SizeBefore(sides, index);
                WaylandIconImage.RenderSquare(width, height, bgra, side, _memory.Slice(offset, side * side * WaylandIconImage.BytesPerPixel));
            }

            pool = shm.CreatePool(descriptor, total);
        }
        finally
        {
            _ = LibC.Close(descriptor);
        }

        _buffers = [];
        Icon = manager.CreateIcon();
        for (var index = 0; index < sides.Count; index++)
        {
            var side = sides[index];
            var buffer = pool.CreateBuffer(SizeBefore(sides, index), side, side, side * WaylandIconImage.BytesPerPixel, WlShm.Argb8888);
            _buffers.Add(buffer);
            Icon.AddBuffer(buffer, UnitScale);
        }

        pool.Destroy();
    }

    /// <summary>Gets the icon object that holds the buffers.</summary>
    internal XdgToplevelIconV1 Icon { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        foreach (var buffer in _buffers)
        {
            buffer.Destroy();
        }

        _memory.Dispose();
    }

    /// <summary>Adds up the bytes of the buffers before one.</summary>
    /// <param name="sides">The square sides of the buffers.</param>
    /// <param name="index">The index of the buffer.</param>
    /// <returns>The byte offset of the buffer.</returns>
    private static int SizeBefore(IReadOnlyList<int> sides, int index)
    {
        var offset = 0;
        for (var earlier = 0; earlier < index; earlier++)
        {
            offset += sides[earlier] * sides[earlier] * WaylandIconImage.BytesPerPixel;
        }

        return offset;
    }
}
