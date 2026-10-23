// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Win32.SafeHandles;

namespace RPF.Media.Rust.Audio.Pulse;

/// <summary>Owns a PulseAudio playback stream and closes it when disposed or finalized.</summary>
internal sealed class PulseStreamHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>Initializes a new instance of the <see cref="PulseStreamHandle"/> class over a stream.</summary>
    /// <param name="stream">The stream, which this handle now owns.</param>
    internal PulseStreamHandle(nint stream)
        : base(true) => SetHandle(stream);

    /// <summary>Gets the stream pointer for calls made while this handle is alive.</summary>
    internal nint Pointer => handle;

    /// <inheritdoc />
    protected override bool ReleaseHandle()
    {
        UnsafeNativeMethods.Free(handle);
        return true;
    }
}
