// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Interop;

/// <summary>Provides the native window interop of a window. This platform has no native window handle, so the handle is always zero.</summary>
public sealed class WindowInteropHelper
{
    /// <summary>Initializes a new instance of the <see cref="WindowInteropHelper"/> class for a window.</summary>
    /// <param name="window">The window to help.</param>
    public WindowInteropHelper(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
    }

    /// <summary>Gets the native handle of the window, which is zero on this platform.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Security", "SST2328", Justification = "Preserves the WPF native handle contract, which exposes the window handle as an IntPtr.")]
    public IntPtr Handle => IntPtr.Zero;

    /// <summary>Gets or sets the native handle of the window that owns this window.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Security", "SST2328", Justification = "Preserves the WPF native handle contract, which exposes the owner handle as an IntPtr.")]
    public IntPtr Owner { get; set; }

    /// <summary>Creates the native handle of the window. This platform has none, so the handle is zero.</summary>
    /// <returns>The native handle, which is zero.</returns>
    public IntPtr EnsureHandle() => Handle;
}
