// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Rust;

/// <summary>Tracks one published native resource generation and active viewport users.</summary>
internal sealed class NativeResourceState
{
    /// <summary>Gets or sets the opaque native handle.</summary>
    internal ulong Handle { get; set; }

    /// <summary>Gets or sets the independently published resource revision.</summary>
    internal ulong Revision { get; set; }

    /// <summary>Gets or sets the number of active viewport resource sets.</summary>
    internal int Users { get; set; }
}
