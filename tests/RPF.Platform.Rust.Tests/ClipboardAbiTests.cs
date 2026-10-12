// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Rust.Tests;

/// <summary>Checks clipboard wire validation through the real native library.</summary>
public sealed class ClipboardAbiTests
{
    /// <summary>Rejects an incomplete record before accessing the OS clipboard.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task TruncatedRecordIsRejected()
    {
        byte[] packet = [1, 0, 0, 0];
        await Assert.That(NativeMethods.SetClipboard(packet, checked((uint)packet.Length), 0)).IsEqualTo(-1);
    }

    /// <summary>Rejects a packet claiming an unbounded representation count.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task ExcessiveRecordCountIsRejected()
    {
        byte[] packet = [255, 255, 255, 255];
        await Assert.That(NativeMethods.SetClipboard(packet, checked((uint)packet.Length), 0)).IsEqualTo(-1);
    }

    /// <summary>Rejects trailing bytes rather than accepting a partial packet.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task TrailingBytesAreRejected()
    {
        byte[] packet = [0, 0, 0, 0, 1];
        await Assert.That(NativeMethods.SetClipboard(packet, checked((uint)packet.Length), 0)).IsEqualTo(-1);
    }
}
