// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Win32.SafeHandles;

namespace RPF.Media.Rust.Audio.CoreAudio;

/// <summary>Owns an audio queue and disposes it when disposed or finalized.</summary>
internal sealed class AudioQueueHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>Initializes a new instance of the <see cref="AudioQueueHandle"/> class over a queue.</summary>
    /// <param name="queue">The queue, which this handle now owns.</param>
    internal AudioQueueHandle(nint queue)
        : base(true) => SetHandle(queue);

    /// <summary>Gets the queue pointer for calls made while this handle is alive.</summary>
    internal nint Pointer => handle;

    /// <inheritdoc />
    protected override bool ReleaseHandle() => UnsafeNativeMethods.Dispose(handle, true) == 0;
}
