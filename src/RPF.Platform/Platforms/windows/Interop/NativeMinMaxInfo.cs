// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the Win32 <c>MINMAXINFO</c> structure.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct NativeMinMaxInfo
{
    /// <summary>Gets or sets the reserved point.</summary>
    internal NativePoint Reserved { get; set; }

    /// <summary>Gets or sets the maximized window size.</summary>
    internal NativePoint MaxSize { get; set; }

    /// <summary>Gets or sets the maximized window position.</summary>
    internal NativePoint MaxPosition { get; set; }

    /// <summary>Gets or sets the minimum tracking size.</summary>
    internal NativePoint MinTrackSize { get; set; }

    /// <summary>Gets or sets the maximum tracking size.</summary>
    internal NativePoint MaxTrackSize { get; set; }
}
