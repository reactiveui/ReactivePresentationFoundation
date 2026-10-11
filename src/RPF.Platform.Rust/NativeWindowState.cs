// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Rust;

/// <summary>Provides native window state behavior.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct NativeWindowState
{
    /// <summary>Gets or sets the width.</summary>
    internal uint Width { get; set; }

    /// <summary>Gets or sets the height.</summary>
    internal uint Height { get; set; }

    /// <summary>Gets or sets the mouse x.</summary>
    internal float MouseX { get; set; }

    /// <summary>Gets or sets the mouse y.</summary>
    internal float MouseY { get; set; }

    /// <summary>Gets or sets the left button.</summary>
    internal uint LeftButton { get; set; }

    /// <summary>Gets or sets the open.</summary>
    internal uint Open { get; set; }
}
