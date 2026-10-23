// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the Win32 <c>TRACKMOUSEEVENT</c>.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct TrackMouseEventInfo
{
    /// <summary>Gets or sets the structure size in bytes.</summary>
    internal uint Size { get; set; }

    /// <summary>Gets or sets the tracking flags.</summary>
    internal uint Flags { get; set; }

    /// <summary>Gets or sets the window to track.</summary>
    internal nint Window { get; set; }

    /// <summary>Gets or sets the hover time-out in milliseconds.</summary>
    internal uint HoverTime { get; set; }
}
