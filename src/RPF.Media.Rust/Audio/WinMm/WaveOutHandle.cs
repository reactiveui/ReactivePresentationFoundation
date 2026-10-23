// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Win32.SafeHandles;

namespace RPF.Media.Rust.Audio.WinMm;

/// <summary>Owns a waveform output device and closes it when disposed or finalized.</summary>
internal sealed class WaveOutHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>Initializes a new instance of the <see cref="WaveOutHandle"/> class over an open device.</summary>
    /// <param name="device">The device, which this handle now owns.</param>
    internal WaveOutHandle(nint device)
        : base(true) => SetHandle(device);

    /// <summary>Gets the device pointer for calls made while this handle is alive.</summary>
    internal nint Pointer => handle;

    /// <inheritdoc />
    protected override bool ReleaseHandle()
    {
        _ = UnsafeNativeMethods.Reset(handle);
        return UnsafeNativeMethods.Close(handle) == 0;
    }
}
