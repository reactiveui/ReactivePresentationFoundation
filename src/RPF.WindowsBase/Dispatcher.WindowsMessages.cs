// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Windows.Interop;

namespace System.Windows.Threading;

/// <summary>Processes native Windows messages while an explicit dispatcher frame is active.</summary>
public sealed partial class Dispatcher
{
    /// <summary>Describes one check of the native Windows message queue.</summary>
    private enum WindowsMessageResult
    {
        /// <summary>No posted message was available.</summary>
        None,

        /// <summary>A message was processed or filtered.</summary>
        Dispatched,

        /// <summary>A quit message ended this frame.</summary>
        Quit,
    }

    /// <summary>Removes and dispatches at most one native message.</summary>
    /// <returns>The outcome of the native queue check.</returns>
    [SupportedOSPlatform("windows")]
    private static WindowsMessageResult PumpWindowsMessage()
    {
        const uint removeMessage = 1;
        const uint quitMessage = 0x0012;
        if (WindowsMessageMethods.PeekMessage(out var native, 0, 0, 0, removeMessage) == 0)
        {
            return WindowsMessageResult.None;
        }

        if (native.Message == quitMessage)
        {
            return WindowsMessageResult.Quit;
        }

        var managed = new MSG
        {
            hwnd = native.Window,
            message = unchecked((int)native.Message),
            wParam = unchecked((nint)native.WordParameter),
            lParam = native.LongParameter,
            time = unchecked((int)native.Time),
            pt_x = native.X,
            pt_y = native.Y,
        };
        if (!ComponentDispatcher.RaiseThreadMessage(ref managed))
        {
            native.Window = managed.hwnd;
            native.Message = unchecked((uint)managed.message);
            native.WordParameter = unchecked((nuint)managed.wParam);
            native.LongParameter = managed.lParam;
            native.Time = unchecked((uint)managed.time);
            native.X = managed.pt_x;
            native.Y = managed.pt_y;
            _ = WindowsMessageMethods.TranslateMessage(in native);
            _ = WindowsMessageMethods.DispatchMessage(in native);
        }

        return WindowsMessageResult.Dispatched;
    }

    /// <summary>Matches the native Windows MSG layout.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct WindowsMessage
    {
        /// <summary>Gets or sets the receiving window.</summary>
        internal nint Window { get; set; }

        /// <summary>Gets or sets the native message identifier.</summary>
        internal uint Message { get; set; }

        /// <summary>Gets or sets the first message argument.</summary>
        internal nuint WordParameter { get; set; }

        /// <summary>Gets or sets the second message argument.</summary>
        internal nint LongParameter { get; set; }

        /// <summary>Gets or sets the posting timestamp.</summary>
        internal uint Time { get; set; }

        /// <summary>Gets or sets the cursor x coordinate.</summary>
        internal int X { get; set; }

        /// <summary>Gets or sets the cursor y coordinate.</summary>
        internal int Y { get; set; }

        /// <summary>Gets or sets the native private field.</summary>
        internal uint Private { get; set; }
    }

    /// <summary>Windows message queue entry points.</summary>
    [SupportedOSPlatform("windows")]
    private static partial class WindowsMessageMethods
    {
        /// <summary>Retrieves a message from the current thread's queue.</summary>
        /// <param name="message">The native message.</param>
        /// <param name="window">The window filter.</param>
        /// <param name="minimum">The minimum message filter.</param>
        /// <param name="maximum">The maximum message filter.</param>
        /// <param name="remove">The removal flags.</param>
        /// <returns>Nonzero if a message was retrieved.</returns>
        [LibraryImport("user32.dll", EntryPoint = "PeekMessageW")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int PeekMessage(out WindowsMessage message, nint window, uint minimum, uint maximum, uint remove);

        /// <summary>Translates keyboard messages.</summary>
        /// <param name="message">The native message.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int TranslateMessage(in WindowsMessage message);

        /// <summary>Dispatches a native message to its window.</summary>
        /// <param name="message">The native message.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("user32.dll", EntryPoint = "DispatchMessageW")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint DispatchMessage(in WindowsMessage message);
    }
}
