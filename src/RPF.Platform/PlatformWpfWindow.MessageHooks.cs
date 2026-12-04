// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Interop;
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>The native handle and the window message hook of a window host.</summary>
public sealed partial class PlatformWpfWindow : IHwndMessageHookWindowHost
{
    /// <summary>The hook of the presentation source of the window that sees its messages, or null.</summary>
    private HwndSourceHook? _messageHook;

    /// <inheritdoc />
    void IHwndMessageHookWindowHost.SetMessageHook(HwndSourceHook? hook)
    {
        VerifyAccess();
        _messageHook = hook;
        ApplyMessageHook();
    }

    /// <summary>Reads the native handle of the window in the handle space of the platform.</summary>
    /// <returns>The HWND on Windows, the NSWindow pointer on macOS, the wl_surface object identity on Wayland, or zero.</returns>
    private nint NativeHandle() => _backend switch
    {
        IWin32WindowHandleProvider provider => provider.GetWindowHandle(_handle),
        INativeHwndSourceBackend source => source.GetNativeHandle(_handle),
        _ => 0,
    };

    /// <summary>Connects the stored hook to the native window, when the platform has window messages and the window exists.</summary>
    private void ApplyMessageHook()
    {
        if (_handle == 0 || _backend is not INativeHwndSourceBackend { SupportsWindowMessages: true } source)
        {
            return;
        }

        source.SetMessageHook(_handle, _messageHook is null ? null : new SourceHook(_messageHook));
    }

    /// <summary>Passes the messages of a native window to the hook of its presentation source.</summary>
    /// <param name="hook">The hook of the presentation source.</param>
    private sealed class SourceHook(HwndSourceHook hook) : INativeWindowMessageHook
    {
        /// <inheritdoc />
        public bool TryHandle(nint window, uint message, nuint wordParameter, nint longParameter, out nint result)
        {
            var handled = false;
            result = hook(window, unchecked((int)message), (nint)wordParameter, longParameter, ref handled);
            return handled;
        }
    }
}
