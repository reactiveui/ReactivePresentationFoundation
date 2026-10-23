// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Media.Rust.Engine;

namespace RPF.Media.Rust;

/// <summary>The media provider contract, served in-process by the managed engine over a locally installed FFmpeg.</summary>
internal static class NativeMethods
{
    /// <summary>The supported protocol version.</summary>
    internal const uint AbiVersion = 1;

    /// <summary>A successful operation.</summary>
    internal const uint Ok = 0;

    /// <summary>An empty event or presentation slot.</summary>
    internal const uint Empty = 1;

    /// <summary>A bounded queue or lease registry with no available capacity.</summary>
    internal const uint Busy = 2;

    /// <summary>A malformed request.</summary>
    internal const uint Invalid = 3;

    /// <summary>A source identity rejected by ownership.</summary>
    internal const uint Stale = 4;

    /// <summary>A call from a thread that does not own the session.</summary>
    internal const uint Thread = 5;

    /// <summary>An unsupported operation.</summary>
    internal const uint Unsupported = 6;

    /// <summary>A failed operation.</summary>
    internal const uint Failure = 7;

    /// <summary>An unexpected crash of the worker.</summary>
    internal const uint Panic = 8;

    /// <summary>Queries the installed FFmpeg and the supported features.</summary>
    /// <param name="capabilities">The capabilities packet.</param>
    /// <returns>The status.</returns>
    internal static uint Capabilities(ref NativeCapabilities capabilities) => MediaEngine.Capabilities(ref capabilities);

    /// <summary>Creates bounded session ownership on the calling actor thread.</summary>
    /// <param name="create">The create packet.</param>
    /// <param name="handle">The session handle.</param>
    /// <returns>The status.</returns>
    internal static uint Create(ref NativeCreate create, out ulong handle) => MediaEngine.Create(ref create, out handle);

    /// <summary>Submits a source for asynchronous opening.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="open">The open packet.</param>
    /// <returns>The status.</returns>
    internal static uint Open(ulong handle, ref NativeOpen open) => MediaEngine.Open(handle, ref open);

    /// <summary>Submits one stamped control without waiting for decoding.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="command">The command packet.</param>
    /// <returns>The status.</returns>
    internal static uint Command(ulong handle, ref NativeCommand command) => MediaEngine.Command(handle, ref command);

    /// <summary>Reads one consistent state snapshot.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="state">The state packet.</param>
    /// <returns>The status.</returns>
    internal static uint State(ulong handle, ref NativeState state) => MediaEngine.State(handle, ref state);

    /// <summary>Removes one lifecycle record.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="record">The event packet.</param>
    /// <returns>The status.</returns>
    internal static uint PollEvent(ulong handle, ref NativeEvent record) => MediaEngine.PollEvent(handle, ref record);

    /// <summary>Retains the current due picture.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="frame">The frame packet.</param>
    /// <returns>The status.</returns>
    internal static uint AcquireFrame(ulong handle, ref NativeFrame frame) => MediaEngine.AcquireFrame(handle, ref frame);

    /// <summary>Releases a frame lease even after its session closes.</summary>
    /// <param name="session">The session handle.</param>
    /// <param name="lease">The lease identifier.</param>
    /// <returns>The status.</returns>
    internal static uint ReleaseFrame(ulong session, ulong lease) => MediaEngine.ReleaseFrame(session, lease);

    /// <summary>Interrupts source work without waiting for retirement.</summary>
    /// <param name="handle">The session handle.</param>
    /// <returns>The status.</returns>
    internal static uint Cancel(ulong handle) => MediaEngine.Cancel(handle);

    /// <summary>Invalidates the session without joining its worker.</summary>
    /// <param name="handle">The session handle.</param>
    /// <returns>The status.</returns>
    internal static uint Release(ulong handle) => MediaEngine.Release(handle);

    /// <summary>Rejects failure statuses without exposing source paths.</summary>
    /// <param name="status">The result.</param>
    /// <param name="operation">The diagnostic operation name.</param>
    internal static void RequireSuccess(uint status, string operation)
    {
        if (status == Ok)
        {
            return;
        }

        throw new InvalidOperationException($"The media provider rejected {operation} (status {status}).");
    }

    /// <summary>Rejects packet layouts that do not match the fixed desktop contract.</summary>
    internal static void ValidateLayouts()
    {
        const int PointerBytes = 8;
        var valid = BitConverter.IsLittleEndian && IntPtr.Size == PointerBytes &&
            Marshal.SizeOf<NativeCapabilities>() == NativeCapabilities.PacketBytes &&
            Marshal.SizeOf<NativeCreate>() == NativeCreate.PacketBytes &&
            Marshal.SizeOf<NativeOpen>() == NativeOpen.PacketBytes &&
            Marshal.SizeOf<NativeCommand>() == NativeCommand.PacketBytes &&
            Marshal.SizeOf<NativeState>() == NativeState.PacketBytes &&
            Marshal.SizeOf<NativeEvent>() == NativeEvent.PacketBytes &&
            Marshal.SizeOf<NativeFrame>() == NativeFrame.PacketBytes;
        if (valid)
        {
            return;
        }

        throw new PlatformNotSupportedException("The media contract requires matching version-one little-endian 64-bit packet layouts.");
    }
}
