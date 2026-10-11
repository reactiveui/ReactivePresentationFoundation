// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland.Interop;

/// <summary>Mirrors the C <c>struct iovec</c>: a base pointer followed by a size_t length.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct IoVector
{
    /// <summary>Gets or sets the address of the first byte of the buffer.</summary>
    internal nint Base { get; set; }

    /// <summary>Gets or sets the buffer length in bytes.</summary>
    internal nuint Length { get; set; }
}
