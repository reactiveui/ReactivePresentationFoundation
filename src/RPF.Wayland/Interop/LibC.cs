// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland.Interop;

/// <summary>Declares the libc calls the Wayland transport needs for descriptor passing and shared memory.</summary>
/// <remarks>Constant values come from the Linux uapi headers shared by x86-64 and arm64.</remarks>
internal static unsafe partial class LibC
{
    /// <summary>The socket level for ancillary data.</summary>
    internal const int SolSocket = 1;

    /// <summary>The ancillary type that carries file descriptors.</summary>
    internal const int ScmRights = 1;

    /// <summary>Suppresses SIGPIPE when the compositor has gone.</summary>
    internal const int MsgNoSignal = 0x4000;

    /// <summary>Marks received descriptors close-on-exec.</summary>
    internal const int MsgCmsgCloexec = 0x40000000;

    /// <summary>Makes a call return immediately instead of blocking.</summary>
    internal const int MsgDontWait = 0x40;

    /// <summary>Readable data is available.</summary>
    internal const short PollIn = 0x0001;

    /// <summary>Writing will not block.</summary>
    internal const short PollOut = 0x0004;

    /// <summary>Close the memfd on exec.</summary>
    internal const uint MemfdCloexec = 0x0001;

    /// <summary>Pages may be read.</summary>
    internal const int ProtRead = 0x1;

    /// <summary>Pages may be written.</summary>
    internal const int ProtWrite = 0x2;

    /// <summary>Updates are visible to other mappings of the same file.</summary>
    internal const int MapShared = 0x01;

    /// <summary>Updates stay private to this mapping.</summary>
    internal const int MapPrivate = 0x02;

    /// <summary>The value mmap returns on failure.</summary>
    internal const nint MapFailed = -1;

    /// <summary>The Linux error number for an interrupted call.</summary>
    internal const int Interrupted = 4;

    /// <summary>The Linux error number for a call that would block.</summary>
    internal const int WouldBlock = 11;

    /// <summary>Close the descriptors on exec (O_CLOEXEC).</summary>
    internal const int CloseOnExec = 1 << 19;

    /// <summary>Opens a descriptor in nonblocking mode (O_NONBLOCK).</summary>
    internal const int NonBlocking = 1 << 11;

    /// <summary>Creates a pipe.</summary>
    /// <param name="descriptors">Receives the read end then the write end.</param>
    /// <param name="flags">The creation flags.</param>
    /// <returns>Zero on success, otherwise minus one.</returns>
    [LibraryImport("libc.so.6", EntryPoint = "pipe2", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int CreatePipe(int* descriptors, int flags);

    /// <summary>Reads from a descriptor.</summary>
    /// <param name="descriptor">The file descriptor.</param>
    /// <param name="buffer">The destination.</param>
    /// <param name="count">The most bytes to read.</param>
    /// <returns>The bytes read, zero at end of stream, or minus one.</returns>
    [LibraryImport("libc.so.6", EntryPoint = "read", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint Read(int descriptor, byte* buffer, nuint count);

    /// <summary>Writes to a descriptor.</summary>
    /// <param name="descriptor">The file descriptor.</param>
    /// <param name="buffer">The source.</param>
    /// <param name="count">The bytes to write.</param>
    /// <returns>The bytes written, or minus one.</returns>
    [LibraryImport("libc.so.6", EntryPoint = "write", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint Write(int descriptor, byte* buffer, nuint count);

    /// <summary>Sends a message with optional ancillary data.</summary>
    /// <param name="socket">The socket descriptor.</param>
    /// <param name="message">The message header.</param>
    /// <param name="flags">The send flags.</param>
    /// <returns>The bytes sent, or minus one.</returns>
    [LibraryImport("libc.so.6", EntryPoint = "sendmsg", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint SendMessage(int socket, MessageHeader* message, int flags);

    /// <summary>Receives a message with optional ancillary data.</summary>
    /// <param name="socket">The socket descriptor.</param>
    /// <param name="message">The message header.</param>
    /// <param name="flags">The receive flags.</param>
    /// <returns>The bytes received, zero at end of stream, or minus one.</returns>
    [LibraryImport("libc.so.6", EntryPoint = "recvmsg", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint ReceiveMessage(int socket, MessageHeader* message, int flags);

    /// <summary>Waits for descriptor readiness.</summary>
    /// <param name="descriptors">The descriptors to watch.</param>
    /// <param name="count">The descriptor count.</param>
    /// <param name="timeoutMilliseconds">The timeout, or minus one to wait indefinitely.</param>
    /// <returns>The number of ready descriptors, or minus one.</returns>
    [LibraryImport("libc.so.6", EntryPoint = "poll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int Poll(PollDescriptor* descriptors, nuint count, int timeoutMilliseconds);

    /// <summary>Creates an anonymous memory file.</summary>
    /// <param name="name">The NUL-terminated debug name.</param>
    /// <param name="flags">The creation flags.</param>
    /// <returns>The descriptor, or minus one.</returns>
    [LibraryImport("libc.so.6", EntryPoint = "memfd_create", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int CreateMemoryFile(byte* name, uint flags);

    /// <summary>Sets the size of a file.</summary>
    /// <param name="descriptor">The file descriptor.</param>
    /// <param name="length">The new length.</param>
    /// <returns>Zero on success, otherwise minus one.</returns>
    [LibraryImport("libc.so.6", EntryPoint = "ftruncate", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int Truncate(int descriptor, long length);

    /// <summary>Maps a file into memory.</summary>
    /// <param name="address">The requested address, normally zero.</param>
    /// <param name="length">The mapping length.</param>
    /// <param name="protection">The page protection.</param>
    /// <param name="flags">The mapping flags.</param>
    /// <param name="descriptor">The file descriptor.</param>
    /// <param name="offset">The file offset.</param>
    /// <returns>The mapped address, or <see cref="MapFailed"/>.</returns>
    [LibraryImport("libc.so.6", EntryPoint = "mmap", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint MapMemory(nint address, nuint length, int protection, int flags, int descriptor, long offset);

    /// <summary>Unmaps memory.</summary>
    /// <param name="address">The mapped address.</param>
    /// <param name="length">The mapping length.</param>
    /// <returns>Zero on success, otherwise minus one.</returns>
    [LibraryImport("libc.so.6", EntryPoint = "munmap", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int UnmapMemory(nint address, nuint length);

    /// <summary>Closes a descriptor.</summary>
    /// <param name="descriptor">The file descriptor.</param>
    /// <returns>Zero on success, otherwise minus one.</returns>
    [LibraryImport("libc.so.6", EntryPoint = "close", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int Close(int descriptor);
}
