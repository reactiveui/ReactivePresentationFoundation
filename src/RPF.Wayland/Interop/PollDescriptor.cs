// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland.Interop;

/// <summary>Mirrors the C <c>struct pollfd</c>: an int descriptor and two shorts.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct PollDescriptor
{
    /// <summary>Gets or sets the file descriptor.</summary>
    internal int Descriptor { get; set; }

    /// <summary>Gets or sets the requested events.</summary>
    internal short Events { get; set; }

    /// <summary>Gets or sets the returned events.</summary>
    internal short ReturnedEvents { get; set; }
}
