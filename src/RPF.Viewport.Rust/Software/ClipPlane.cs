// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Rust.Software;

/// <summary>The planes a triangle is clipped against, in the order they are applied.</summary>
internal enum ClipPlane
{
    /// <summary>The near depth plane: z is zero.</summary>
    Near,

    /// <summary>The far depth plane: z equals w.</summary>
    Far,

    /// <summary>The left edge of the view volume.</summary>
    Left,

    /// <summary>The right edge of the view volume.</summary>
    Right,

    /// <summary>The bottom edge of the view volume.</summary>
    Bottom,

    /// <summary>The top edge of the view volume.</summary>
    Top,

    /// <summary>A guard that keeps w positive so perspective division is safe.</summary>
    Guard,
}
