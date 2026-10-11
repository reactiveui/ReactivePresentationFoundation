// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Rust;

/// <summary>Describes the version-one native keyboard packet.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct NativeInputEvent
{
    /// <summary>Gets or sets the ABI version.</summary>
    internal uint Version { get; set; }

    /// <summary>Gets or sets the press, release or committed-text event kind.</summary>
    internal uint Kind { get; set; }

    /// <summary>Gets or sets the stable physical-key code.</summary>
    internal uint Key { get; set; }

    /// <summary>Gets or sets the committed Unicode scalar.</summary>
    internal uint Scalar { get; set; }

    /// <summary>Gets or sets the held modifier flags.</summary>
    internal uint Modifiers { get; set; }

    /// <summary>Gets or sets whether a press repeats.</summary>
    internal uint Repeat { get; set; }
}
