// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Rust;

/// <summary>Provides native pointer event behavior.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct NativePointerEvent
{
    /// <summary>Gets or sets the kind.</summary>
    internal int Kind { get; set; }

    /// <summary>Gets or sets the x.</summary>
    internal float X { get; set; }

    /// <summary>Gets or sets the y.</summary>
    internal float Y { get; set; }

    /// <summary>Gets or sets the button.</summary>
    internal uint Button { get; set; }
}
