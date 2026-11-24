// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Owns a hidden top-level HWND without consuming other windows' messages.</summary>
internal sealed unsafe partial class WindowsParkingWindow
{
    /// <summary>Declares the native window subclass and message queue APIs.</summary>
    internal static partial class NativeMethods
    {
        /// <summary>Installs the window subclass.</summary>
        /// <param name="window">The window handle.</param>
        /// <param name="callback">The subclass callback.</param>
        /// <param name="id">The subclass identifier.</param>
        /// <param name="reference">The managed root.</param>
        /// <returns>Nonzero when successful.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("comctl32.dll", SetLastError = true)]
        internal static partial int SetWindowSubclass(nint window, delegate* unmanaged[Stdcall]<nint, uint, nuint, nint, nuint, nuint, nint> callback, nuint id, nuint reference);

        /// <summary>Passes a message to the next subclass handler.</summary>
        /// <param name="window">The window handle.</param>
        /// <param name="message">The message identifier.</param>
        /// <param name="wordParameter">The first message argument.</param>
        /// <param name="longParameter">The second message argument.</param>
        /// <returns>The message result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("comctl32.dll")]
        internal static partial nint DefSubclassProc(nint window, uint message, nuint wordParameter, nint longParameter);

        /// <summary>Retrieves a message from the window's queue.</summary>
        /// <param name="message">The retrieved message.</param>
        /// <param name="window">The window filter.</param>
        /// <param name="minimum">The minimum message identifier.</param>
        /// <param name="maximum">The maximum message identifier.</param>
        /// <param name="remove">The removal options.</param>
        /// <returns>Nonzero when a message is available.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll", EntryPoint = "PeekMessageW")]
        internal static partial int PeekMessage(out NativeMessage message, nint window, uint minimum, uint maximum, uint remove);

        /// <summary>Dispatches a message to its window procedure.</summary>
        /// <param name="message">The message to dispatch.</param>
        /// <returns>The message result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll", EntryPoint = "DispatchMessageW")]
        internal static partial nint DispatchMessage(in NativeMessage message);

        /// <summary>The native MSG layout.</summary>
        [StructLayout(LayoutKind.Sequential)]
        internal readonly record struct NativeMessage
        {
            /// <summary>Gets the target window.</summary>
            internal nint Window { get; init; }

            /// <summary>Gets the message identifier.</summary>
            internal uint Message { get; init; }

            /// <summary>Gets the first message argument.</summary>
            internal nuint WParam { get; init; }

            /// <summary>Gets the second message argument.</summary>
            internal nint LParam { get; init; }

            /// <summary>Gets the message timestamp.</summary>
            internal uint Time { get; init; }

            /// <summary>Gets the pointer's horizontal coordinate.</summary>
            internal int X { get; init; }

            /// <summary>Gets the pointer's vertical coordinate.</summary>
            internal int Y { get; init; }

            /// <summary>Gets the reserved native field.</summary>
            internal uint Private { get; init; }
        }
    }
}
