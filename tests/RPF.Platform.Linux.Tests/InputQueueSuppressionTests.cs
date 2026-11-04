// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Input;

namespace RPF.Platform.Linux.Tests;

/// <summary>Checks input admission across disabled native window intervals.</summary>
public sealed class InputQueueSuppressionTests
{
    /// <summary>Pending and newly arriving input is discarded until admission resumes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SuppressionDiscardsInputAndAllowsFreshPackets()
    {
        var queue = new InputQueue();
        queue.Push(new() { Category = InputPacket.KeyboardCategory, Kind = InputPacket.KeyPressed });
        queue.SetSuppressed(true);
        queue.Push(new() { Category = InputPacket.PointerCategory, Kind = InputPacket.PointerPressed });
        queue.Push(new() { Category = InputPacket.WheelCategory, Vertical = 1 });
        var during = queue.TryDequeue(out _);
        queue.SetSuppressed(false);
        var after = queue.TryDequeue(out _);
        queue.Push(new() { Category = InputPacket.KeyboardCategory, Kind = InputPacket.KeyReleased });
        var fresh = queue.TryDequeue(out var packet);
        await Assert.That(during).IsEqualTo(0);
        await Assert.That(after).IsEqualTo(0);
        await Assert.That(fresh).IsEqualTo(1);
        await Assert.That(packet.Kind).IsEqualTo(InputPacket.KeyReleased);
    }

    /// <summary>Suppressing does not hide an overflow that occurred before the disabled interval.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SuppressionPreservesPriorOverflowReport()
    {
        var queue = new InputQueue();
        for (var index = 0; index <= InputQueue.Capacity; index++)
        {
            queue.Push(new() { Category = InputPacket.KeyboardCategory });
        }

        queue.SetSuppressed(true);
        queue.SetSuppressed(false);
        var overflow = queue.TryDequeue(out _);
        var empty = queue.TryDequeue(out _);
        await Assert.That(overflow).IsEqualTo(InputQueue.OverflowStatus);
        await Assert.That(empty).IsEqualTo(0);
    }
}
