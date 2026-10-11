// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Interop;
using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>A set of shared-memory buffers the compositor reads, sized for one frame each.</summary>
internal sealed unsafe class ShmFramebuffer : IDisposable
{
    /// <summary>The bytes in one 32-bit pixel.</summary>
    internal const int BytesPerPixel = 4;

    /// <summary>Holds the wl_buffer for each slot.</summary>
    private readonly WlBuffer[] _buffers;

    /// <summary>Records whether the compositor still reads each slot.</summary>
    private readonly bool[] _busy;

    /// <summary>The mapped memory shared with the compositor.</summary>
    private readonly MappedMemory _memory;

    /// <summary>Initializes a new instance of the <see cref="ShmFramebuffer"/> class.</summary>
    /// <param name="connection">The connection.</param>
    /// <param name="shm">The shared-memory global.</param>
    /// <param name="width">The frame width in pixels.</param>
    /// <param name="height">The frame height in pixels.</param>
    /// <param name="count">The number of buffers.</param>
    /// <param name="format">The wl_shm pixel format of the buffers.</param>
    internal ShmFramebuffer(WaylandConnection connection, WlShm shm, int width, int height, int count, uint format = WlShm.Xrgb8888)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(shm);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        Width = width;
        Height = height;
        Stride = checked(width * BytesPerPixel);
        FrameSize = checked(Stride * height);
        var total = checked(FrameSize * count);
        var descriptor = CreateMemoryFile(total);
        WlShmPool pool;
        try
        {
            _memory = MappedMemory.Map(descriptor, total);
            pool = shm.CreatePool(descriptor, total);
        }
        finally
        {
            _ = LibC.Close(descriptor);
        }

        _buffers = new WlBuffer[count];
        _busy = new bool[count];
        for (var slot = 0; slot < count; slot++)
        {
            var buffer = pool.CreateBuffer(slot * FrameSize, width, height, Stride, format);
            _buffers[slot] = buffer;
            buffer.Released = ReleaseHandler(slot);
        }

        pool.Destroy();
    }

    /// <summary>Gets the frame width in pixels.</summary>
    internal int Width { get; }

    /// <summary>Gets the frame height in pixels.</summary>
    internal int Height { get; }

    /// <summary>Gets the row length in bytes.</summary>
    internal int Stride { get; }

    /// <summary>Gets the size of one frame in bytes.</summary>
    internal int FrameSize { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var buffer in _buffers)
        {
            buffer.Destroy();
        }

        _memory.Dispose();
    }

    /// <summary>Creates a sized anonymous memory file.</summary>
    /// <param name="size">The size in bytes.</param>
    /// <returns>The descriptor.</returns>
    internal static int CreateMemoryFile(int size)
    {
        int descriptor;
        fixed (byte* name = "rpf-wayland\0"u8)
        {
            descriptor = LibC.CreateMemoryFile(name, LibC.MemfdCloexec);
        }

        if (descriptor < 0)
        {
            throw new WaylandProtocolException($"Creating a memory file failed with errno {Marshal.GetLastPInvokeError()}.");
        }

        if (LibC.Truncate(descriptor, size) == 0)
        {
            return descriptor;
        }

        var error = Marshal.GetLastPInvokeError();
        _ = LibC.Close(descriptor);
        throw new WaylandProtocolException($"Sizing the memory file failed with errno {error}.");
    }

    /// <summary>Finds a buffer the compositor has released.</summary>
    /// <returns>The slot, or minus one when all are in use.</returns>
    internal int AcquireFree()
    {
        for (var slot = 0; slot < _busy.Length; slot++)
        {
            if (!_busy[slot])
            {
                return slot;
            }
        }

        return -1;
    }

    /// <summary>Gets the writable pixels of a slot.</summary>
    /// <param name="slot">The slot.</param>
    /// <returns>The frame memory.</returns>
    internal Span<byte> Pixels(int slot) => _memory.Slice(slot * FrameSize, FrameSize);

    /// <summary>Marks a slot as handed to the compositor and returns its buffer.</summary>
    /// <param name="slot">The slot.</param>
    /// <returns>The buffer to attach.</returns>
    internal WlBuffer Submit(int slot)
    {
        _busy[slot] = true;
        return _buffers[slot];
    }

    /// <summary>Creates the callback that frees a slot when the compositor releases it.</summary>
    /// <param name="slot">The slot.</param>
    /// <returns>The callback.</returns>
    private Action ReleaseHandler(int slot) => () => _busy[slot] = false;
}
