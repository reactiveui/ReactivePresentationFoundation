// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Rust.Tests;

/// <summary>Stores normalized deltas returned by the native test adapter.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct NativeWheelDelta
{
    /// <summary>Gets or sets the right-positive horizontal delta.</summary>
    internal double Horizontal { get; set; }

    /// <summary>Gets or sets the up-positive vertical delta.</summary>
    internal double Vertical { get; set; }
}
