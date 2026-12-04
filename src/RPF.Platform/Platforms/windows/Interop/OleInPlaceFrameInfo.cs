// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the OLE <c>OLEINPLACEFRAMEINFO</c> that a control fills in to learn about the frame of its container.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct OleInPlaceFrameInfo
{
    /// <summary>Gets or sets the size of the structure in bytes.</summary>
    internal uint Size { get; set; }

    /// <summary>Gets or sets whether the container is a multiple document interface application.</summary>
    internal int IsMdiApplication { get; set; }

    /// <summary>Gets or sets the window of the frame.</summary>
    internal nint FrameWindow { get; set; }

    /// <summary>Gets or sets the accelerator table of the container.</summary>
    internal nint Accelerators { get; set; }

    /// <summary>Gets or sets the number of entries in the accelerator table.</summary>
    internal uint AcceleratorCount { get; set; }
}
