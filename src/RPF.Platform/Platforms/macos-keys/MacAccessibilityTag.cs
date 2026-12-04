// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

namespace RPF.Platform.MacOS;

/// <summary>The data the macOS backend keeps on a mirrored node: its id, and the Cocoa element made for it the first time AppKit asked for it.</summary>
/// <param name="id">The node's id, which stops naming a node once the slot is reused.</param>
[DebuggerDisplay("MacAccessibilityTag: {Id}")]
internal sealed class MacAccessibilityTag(uint id)
{
    /// <summary>Gets the id of the node.</summary>
    internal uint Id { get; } = id;

    /// <summary>Gets or sets the Cocoa element of the node, or null before AppKit asked for it. The tag goes away with the node, and the element with it.</summary>
    internal object? Element { get; set; }
}
