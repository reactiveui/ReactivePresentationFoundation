// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The Wayland keyboard key event opcode.</summary>
    private const uint WaylandKeyOpcode = 3;

    /// <summary>The Linux input key code for Escape.</summary>
    private const uint WaylandEscapeKey = 1;

    /// <summary>The byte length of a Wayland keyboard key event.</summary>
    private const int WaylandKeyEventSize = 24;

    /// <summary>The byte offset of the key code in a keyboard key event.</summary>
    private const int WaylandKeyOffset = 16;

    /// <summary>The byte offset of the state in a keyboard key event.</summary>
    private const int WaylandKeyStateOffset = 20;

    /// <summary>The maximum bytes inspected without consuming the connection.</summary>
    private const int WaylandPeekSize = 65_536;

    /// <summary>Captures the native keyboard and connection for the active private Wayland chooser.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <returns>The borrowed connection descriptor and keyboard object identifier.</returns>
    private static (int Descriptor, uint Keyboard) CreateQueuedWaylandKeyboardWitness(nint window)
    {
        CheckNestedInputEnvironment(window);
        var gdkWindow = NativeMethods.EscapeGdkWindow(window);
        var display = NativeMethods.EscapeGdkDisplay(gdkWindow);
        var seat = NativeMethods.NestedPointerSeat(display);
        var device = seat == 0 ? 0 : NativeMethods.QueuedSeatKeyboard(seat);
        var keyboard = device == 0 ? 0 : NativeMethods.QueuedWaylandKeyboard(device);
        var wayland = NativeMethods.QueuedWaylandDisplay(display);
        if (keyboard == 0 || wayland == 0 || !BitConverter.IsLittleEndian)
        {
            throw new InvalidOperationException("The private chooser has no supported Wayland keyboard witness.");
        }

        var witness = (NativeMethods.QueuedDisplayDescriptor(wayland), NativeMethods.QueuedProxyId(keyboard));
        if (witness.Item1 < 0 || witness.Item2 == 0 || HasQueuedWaylandEscape(witness))
        {
            throw new InvalidOperationException("The private chooser keyboard witness is unavailable or already contains Escape.");
        }

        return witness;
    }

    /// <summary>Waits until Escape is present on the socket without dispatching GTK events.</summary>
    /// <param name="witness">The borrowed connection and keyboard object identifier.</param>
    private static void WaitForQueuedWaylandEscape((int Descriptor, uint Keyboard) witness)
    {
        if (SpinWait.SpinUntil(() => HasQueuedWaylandEscape(witness), TimeSpan.FromSeconds(BlockedTimeoutSeconds)))
        {
            return;
        }

        throw new InvalidOperationException("Escape did not reach the private Wayland connection before validation was released.");
    }

    /// <summary>Peeks for an Escape press on the chosen keyboard without consuming protocol messages.</summary>
    /// <param name="witness">The borrowed connection and keyboard object identifier.</param>
    /// <returns>Whether the queued bytes contain the key press.</returns>
    private static unsafe bool HasQueuedWaylandEscape((int Descriptor, uint Keyboard) witness)
    {
        const int peekAndDontWait = 0x42;
        Span<byte> bytes = stackalloc byte[WaylandPeekSize];
        nint count;
        fixed (byte* buffer = bytes)
        {
            count = NativeMethods.QueuedReceive(witness.Descriptor, buffer, (nuint)bytes.Length, peekAndDontWait);
        }

        if (count <= 0)
        {
            return false;
        }

        var data = bytes[..checked((int)count)];
        for (var offset = 0; offset + sizeof(ulong) <= data.Length;)
        {
            var objectId = BinaryPrimitives.ReadUInt32LittleEndian(data[offset..]);
            var header = BinaryPrimitives.ReadUInt32LittleEndian(data[(offset + sizeof(uint))..]);
            var size = (int)(header >> 16);
            if (size < sizeof(ulong) || offset + size > data.Length)
            {
                return false;
            }

            if (objectId == witness.Keyboard && (header & ushort.MaxValue) == WaylandKeyOpcode && size == WaylandKeyEventSize &&
                BinaryPrimitives.ReadUInt32LittleEndian(data[(offset + WaylandKeyOffset)..]) == WaylandEscapeKey &&
                BinaryPrimitives.ReadUInt32LittleEndian(data[(offset + WaylandKeyStateOffset)..]) == 1)
            {
                return true;
            }

            offset += size;
        }

        return false;
    }

    /// <summary>Declares the native methods used by the queued-keyboard witness.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets the default seat's keyboard device.</summary>
        /// <param name="seat">The borrowed GDK seat.</param>
        /// <returns>The borrowed GDK keyboard.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_seat_get_keyboard")]
        internal static partial nint QueuedSeatKeyboard(nint seat);

        /// <summary>Gets the Wayland keyboard behind a GDK device.</summary>
        /// <param name="device">The borrowed GDK keyboard.</param>
        /// <returns>The borrowed Wayland keyboard proxy.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_wayland_device_get_wl_keyboard")]
        internal static partial nint QueuedWaylandKeyboard(nint device);

        /// <summary>Gets the Wayland display behind GDK.</summary>
        /// <param name="display">The borrowed GDK display.</param>
        /// <returns>The borrowed Wayland display.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_wayland_display_get_wl_display")]
        internal static partial nint QueuedWaylandDisplay(nint display);

        /// <summary>Gets a Wayland display's connection descriptor.</summary>
        /// <param name="display">The borrowed Wayland display.</param>
        /// <returns>The borrowed descriptor.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libwayland-client.so.0", EntryPoint = "wl_display_get_fd")]
        internal static partial int QueuedDisplayDescriptor(nint display);

        /// <summary>Gets the protocol identifier of a proxy.</summary>
        /// <param name="proxy">The borrowed Wayland proxy.</param>
        /// <returns>The object identifier.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libwayland-client.so.0", EntryPoint = "wl_proxy_get_id")]
        internal static partial uint QueuedProxyId(nint proxy);

        /// <summary>Peeks at bytes from a native socket.</summary>
        /// <param name="descriptor">The borrowed socket descriptor.</param>
        /// <param name="buffer">The destination buffer.</param>
        /// <param name="length">The maximum number of bytes.</param>
        /// <param name="flags">The receive flags.</param>
        /// <returns>The number of bytes read, or a negative error.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc.so.6", EntryPoint = "recv", SetLastError = true)]
        internal static unsafe partial nint QueuedReceive(int descriptor, byte* buffer, nuint length, int flags);
    }
}
