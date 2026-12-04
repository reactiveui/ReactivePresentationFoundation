// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Interop;
using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>The shared-memory buffers of the images of a custom cursor at one scale, kept for as long as the compositor may show them.</summary>
internal sealed class WaylandCursorBuffers : IDisposable
{
    /// <summary>The buffers, one for each image of the cursor.</summary>
    private readonly WlBuffer[] _buffers;

    /// <summary>The memory that the buffers show.</summary>
    private readonly MappedMemory _memory;

    /// <summary>Whether the buffers were destroyed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="WaylandCursorBuffers"/> class.</summary>
    /// <param name="shm">The shared-memory global.</param>
    /// <param name="cursor">The cursor.</param>
    /// <param name="scale">The buffer scale, by which the images are enlarged.</param>
    internal WaylandCursorBuffers(WlShm shm, WaylandCustomCursor cursor, int scale)
    {
        ArgumentNullException.ThrowIfNull(shm);
        ArgumentNullException.ThrowIfNull(cursor);
        ArgumentOutOfRangeException.ThrowIfLessThan(scale, 1);
        Cursor = cursor;
        Scale = scale;
        var frames = cursor.Frames;
        var offsets = new int[frames.Length];
        var total = 0;
        for (var index = 0; index < frames.Length; index++)
        {
            offsets[index] = total;
            total = checked(total + (frames[index].Width * scale * frames[index].Height * scale * WaylandCustomCursor.BytesPerPixel));
        }

        var descriptor = ShmFramebuffer.CreateMemoryFile(total);
        WlShmPool pool;
        try
        {
            _memory = MappedMemory.Map(descriptor, total);
            for (var index = 0; index < frames.Length; index++)
            {
                var size = frames[index].Width * scale * frames[index].Height * scale * WaylandCustomCursor.BytesPerPixel;
                WaylandCustomCursor.Render(frames[index], scale, _memory.Slice(offsets[index], size));
            }

            pool = shm.CreatePool(descriptor, total);
        }
        finally
        {
            _ = LibC.Close(descriptor);
        }

        _buffers = new WlBuffer[frames.Length];
        for (var index = 0; index < frames.Length; index++)
        {
            var width = frames[index].Width * scale;
            _buffers[index] = pool.CreateBuffer(offsets[index], width, frames[index].Height * scale, width * WaylandCustomCursor.BytesPerPixel, WlShm.Argb8888);
        }

        pool.Destroy();
    }

    /// <summary>Gets the cursor that the buffers show.</summary>
    internal WaylandCustomCursor Cursor { get; }

    /// <summary>Gets the buffer scale of the buffers.</summary>
    internal int Scale { get; }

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

    /// <summary>Gets the buffer of an image.</summary>
    /// <param name="frame">The index of the image.</param>
    /// <returns>The buffer.</returns>
    internal WlBuffer BufferOf(int frame) => _buffers[frame];
}
