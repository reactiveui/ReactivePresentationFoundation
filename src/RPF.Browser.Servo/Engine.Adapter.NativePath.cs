// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace RPF.Browser.Servo.Engine;

/// <summary>Implements native canonical path resolution for the Servo engine cache.</summary>
internal static unsafe partial class Adapter
{
    /// <summary>Indicates an engine path or module loading failure.</summary>
    private const int EnginePathFailure = -2;

    /// <summary>Allows other processes to read, write and delete the resolved path.</summary>
    private const uint ShareReadWriteDelete = 7;

    /// <summary>Opens an existing path without creating it.</summary>
    private const uint OpenExisting = 3;

    /// <summary>Permits directory handles for canonicalization.</summary>
    private const uint BackupSemantics = 0x02000000;

    /// <summary>Resolves a canonical absolute path before caching the engine module.</summary>
    /// <param name="path">The absolute path supplied by the caller.</param>
    /// <returns>The resolved engine path.</returns>
    private static string CanonicalEnginePath(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            var handle = NativeMethods.OpenPath(path, 0, ShareReadWriteDelete, 0, OpenExisting, BackupSemantics, 0);
            if (handle == -1)
            {
                throw PathError(Marshal.GetLastPInvokeError());
            }

            try
            {
                var required = NativeMethods.FinalPath(handle, null, 0, 0);
                if (required == 0)
                {
                    throw PathError(Marshal.GetLastPInvokeError());
                }

                var buffer = new char[checked((int)required)];
                fixed (char* output = buffer)
                {
                    var length = NativeMethods.FinalPath(handle, output, required, 0);
                    if (length == 0)
                    {
                        throw PathError(Marshal.GetLastPInvokeError());
                    }

                    if (length >= required)
                    {
                        throw Fail(EnginePathFailure, "Cannot resolve Servo engine path: filename changed during resolution");
                    }

                    return new(output, 0, (int)length);
                }
            }
            finally
            {
                _ = NativeMethods.ClosePath(handle);
            }
        }

        var resolved = NativeMethods.RealPath(path, null);
        if (resolved is null)
        {
            throw PathError(Marshal.GetLastPInvokeError());
        }

        try
        {
            return Marshal.PtrToStringUTF8((nint)resolved) ?? throw Fail(EnginePathFailure, "Cannot resolve Servo engine path");
        }
        finally
        {
            NativeMethods.FreePath(resolved);
        }
    }

    /// <summary>Formats an operating-system path failure with stable diagnostic text.</summary>
    /// <param name="code">The native operating-system error.</param>
    /// <returns>The adapter exception to translate at the ABI boundary.</returns>
    private static InvalidOperationException PathError(int code)
    {
        var message = OperatingSystem.IsWindows() ? new Win32Exception(code).Message : Marshal.PtrToStringUTF8(NativeMethods.ErrorText(code));
        return Fail(EnginePathFailure, $"Cannot resolve Servo engine path: {message} (os error {code})");
    }

    /// <summary>Declares the source-generated operating-system interop entry points.</summary>
    internal static partial class NativeMethods
    {
        /// <summary>Invokes the corresponding operating-system path service.</summary>
        /// <param name="path">The native path argument.</param>
        /// <param name="access">The native access argument.</param>
        /// <param name="share">The native share argument.</param>
        /// <param name="security">The native security argument.</param>
        /// <param name="disposition">The native disposition argument.</param>
        /// <param name="flags">The native flags argument.</param>
        /// <param name="template">The native template argument.</param>
        /// <returns>The native service result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("kernel32.dll", EntryPoint = "CreateFileW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
        internal static partial nint OpenPath(string path, uint access, uint share, nint security, uint disposition, uint flags, nint template);

        /// <summary>Invokes the corresponding operating-system path service.</summary>
        /// <param name="handle">The native handle argument.</param>
        /// <param name="buffer">The native buffer argument.</param>
        /// <param name="capacity">The native capacity argument.</param>
        /// <param name="flags">The native flags argument.</param>
        /// <returns>The native service result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("kernel32.dll", EntryPoint = "GetFinalPathNameByHandleW", SetLastError = true)]
        internal static partial uint FinalPath(nint handle, char* buffer, uint capacity, uint flags);

        /// <summary>Invokes the corresponding operating-system path service.</summary>
        /// <param name="handle">The native handle argument.</param>
        /// <returns>The native service result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("kernel32.dll", EntryPoint = "CloseHandle")]
        internal static partial int ClosePath(nint handle);

        /// <summary>Invokes the corresponding operating-system path service.</summary>
        /// <param name="path">The native path argument.</param>
        /// <param name="resolved">The native resolved argument.</param>
        /// <returns>The native service result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "realpath", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        internal static partial byte* RealPath(string path, byte* resolved);

        /// <summary>Invokes the corresponding operating-system path service.</summary>
        /// <param name="resolved">The native resolved argument.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "free")]
        internal static partial void FreePath(byte* resolved);

        /// <summary>Invokes the corresponding operating-system path service.</summary>
        /// <param name="error">The native error argument.</param>
        /// <returns>The native service result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "strerror")]
        internal static partial nint ErrorText(int error);
    }
}
