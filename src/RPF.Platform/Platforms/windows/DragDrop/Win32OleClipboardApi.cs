// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The Win32 implementation of <see cref="IOleClipboardApi"/>.</summary>
internal sealed class Win32OleClipboardApi : IOleClipboardApi
{
    /// <summary>Gets the shared instance.</summary>
    internal static Win32OleClipboardApi Instance { get; } = new();

    /// <inheritdoc/>
    public int SetClipboard(nint dataObject) => UnsafeNativeMethods.OleSetClipboard(dataObject);

    /// <inheritdoc/>
    public int GetClipboard(out nint dataObject) => UnsafeNativeMethods.OleGetClipboard(out dataObject);

    /// <inheritdoc/>
    public int FlushClipboard() => UnsafeNativeMethods.OleFlushClipboard();

    /// <inheritdoc/>
    public int IsCurrentClipboard(nint dataObject) => UnsafeNativeMethods.OleIsCurrentClipboard(dataObject);

    /// <inheritdoc/>
    public void Delay(int milliseconds) => Thread.Sleep(milliseconds);
}
