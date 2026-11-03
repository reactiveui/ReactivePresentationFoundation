// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Interop;

/// <summary>Provides native window interop for a window.</summary>
public sealed class WindowInteropHelper
{
    /// <summary>The window whose native host is queried.</summary>
    private readonly Window _window;

    /// <summary>Initializes a new instance of the <see cref="WindowInteropHelper"/> class for a window.</summary>
    /// <param name="window">The window to help.</param>
    public WindowInteropHelper(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        _window = window;
    }

    /// <summary>Gets the current Windows handle, or zero when the host does not expose a live HWND.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Security", "SST2328", Justification = "Preserves the WPF native handle contract, which exposes the window handle as an IntPtr.")]
    public IntPtr Handle
    {
        get
        {
            _window.VerifyAccess();
            return _window.NativeHost is RPF.Presentation.IWin32WindowHost { IsOpen: true } host
                ? host.WindowHandle
                : IntPtr.Zero;
        }
    }

    /// <summary>Gets or sets the native handle of the window that owns this window.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Security", "SST2328", Justification = "Preserves the WPF native handle contract, which exposes the owner handle as an IntPtr.")]
    public IntPtr Owner
    {
        get => _window.GetOwnerHandle();
        set => _window.SetInteropOwnerHandle(value);
    }

    /// <summary>Creates the native window if needed and returns its handle.</summary>
    /// <returns>The live Windows handle, or zero when unavailable.</returns>
    public IntPtr EnsureHandle()
    {
        var handle = Handle;
        if (handle == IntPtr.Zero)
        {
            _window.EnsureNativeHost();
            handle = Handle;
        }

        return handle;
    }
}
