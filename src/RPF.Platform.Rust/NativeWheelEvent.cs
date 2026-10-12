// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Rust;

/// <summary>Describes an independent version-one wheel packet.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct NativeWheelEvent
{
    /// <summary>Gets or sets the packet version.</summary>
    internal uint Version { get; set; }

    /// <summary>Gets or sets the root-local horizontal position.</summary>
    internal float X { get; set; }

    /// <summary>Gets or sets the root-local vertical position.</summary>
    internal float Y { get; set; }

    /// <summary>Gets or sets the horizontal wheel delta.</summary>
    internal int Horizontal { get; set; }

    /// <summary>Gets or sets the vertical wheel delta.</summary>
    internal int Vertical { get; set; }

    /// <summary>Gets or sets the held modifier flags.</summary>
    internal uint Modifiers { get; set; }
}
