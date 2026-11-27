// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32.SafeHandles;

namespace RPF.Media.FFmpeg;

/// <summary>Owns the custom I/O context of a network source together with the buffer the context holds.</summary>
internal sealed unsafe class NetworkIoHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>The offset of the buffer pointer inside FFmpeg's I/O context.</summary>
    private const int BufferOffset = 8;

    /// <summary>Initializes a new instance of the <see cref="NetworkIoHandle"/> class.</summary>
    internal NetworkIoHandle()
        : base(true)
    {
    }

    /// <summary>Gets the I/O context address.</summary>
    internal nint Context { get; private set; }

    /// <summary>Takes ownership of an I/O context.</summary>
    /// <param name="context">The context from avio_alloc_context.</param>
    internal void Attach(nint context)
    {
        Context = context;
        SetHandle(context);
    }

    /// <inheritdoc />
    protected override bool ReleaseHandle()
    {
        // FFmpeg may have replaced the buffer it was given, so the current one is read from the context.
        UnsafeNativeMethods.Free(AvMemory.ReadPointer(handle, BufferOffset));
        var context = handle;
        UnsafeNativeMethods.FreeIo(&context);
        return true;
    }
}
