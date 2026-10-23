// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Rust.Tests;

/// <summary>An inert backend that keeps a copy of the last frame the host presented.</summary>
internal sealed class FrameCapturingBackend : InertWindowBackend
{
    /// <summary>The bytes per BGRA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>Gets the last presented frame, or null before the first present.</summary>
    internal byte[]? Frame { get; private set; }

    /// <inheritdoc />
    public override int Present(ulong handle, nint pixels, ulong count, uint width, uint height)
    {
        var bytes = new byte[checked((int)(width * height * BytesPerPixel))];
        Marshal.Copy(pixels, bytes, 0, bytes.Length);
        Frame = bytes;
        return 0;
    }
}
