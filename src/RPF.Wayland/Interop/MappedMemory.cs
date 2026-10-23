// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Win32.SafeHandles;

namespace RPF.Wayland.Interop;

/// <summary>Owns a shared memory mapping and unmaps it when released.</summary>
internal sealed unsafe class MappedMemory : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>The mapping length in bytes.</summary>
    private readonly nuint _length;

    /// <summary>Initializes a new instance of the <see cref="MappedMemory"/> class.</summary>
    /// <param name="address">The mapped address.</param>
    /// <param name="length">The mapping length in bytes.</param>
    private MappedMemory(nint address, nuint length)
        : base(true)
    {
        _length = length;
        SetHandle(address);
    }

    /// <summary>Maps a file read-write and shared.</summary>
    /// <param name="descriptor">The file descriptor.</param>
    /// <param name="length">The number of bytes to map.</param>
    /// <returns>The mapping.</returns>
    internal static MappedMemory Map(int descriptor, int length)
    {
        var address = LibC.MapMemory(0, (nuint)length, LibC.ProtRead | LibC.ProtWrite, LibC.MapShared, descriptor, 0);
        return address == LibC.MapFailed
            ? throw new WaylandProtocolException($"Mapping shared memory failed with errno {Marshal.GetLastPInvokeError()}.")
            : new MappedMemory(address, (nuint)length);
    }

    /// <summary>Maps a file read-only and private, as the compositor's keymap descriptor requires.</summary>
    /// <param name="descriptor">The file descriptor.</param>
    /// <param name="length">The number of bytes to map.</param>
    /// <returns>The mapping.</returns>
    internal static MappedMemory MapReadOnly(int descriptor, int length)
    {
        var address = LibC.MapMemory(0, (nuint)length, LibC.ProtRead, LibC.MapPrivate, descriptor, 0);
        return address == LibC.MapFailed
            ? throw new WaylandProtocolException($"Mapping the keymap failed with errno {Marshal.GetLastPInvokeError()}.")
            : new MappedMemory(address, (nuint)length);
    }

    /// <summary>Gets a span over the mapped bytes.</summary>
    /// <param name="offset">The first byte.</param>
    /// <param name="length">The byte count.</param>
    /// <returns>The span.</returns>
    internal Span<byte> Slice(int offset, int length) => new((byte*)handle + offset, length);

    /// <inheritdoc />
    protected override bool ReleaseHandle() => LibC.UnmapMemory(handle, _length) == 0;
}
