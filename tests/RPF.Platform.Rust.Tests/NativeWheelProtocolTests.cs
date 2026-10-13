// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Rust.Tests;

/// <summary>Checks the real Rust wheel algorithms using TUnit assertions.</summary>
public sealed class NativeWheelProtocolTests
{
    /// <summary>Identifies the X11 input convention.</summary>
    private const uint X11Backend = 1;

    /// <summary>Identifies the Cocoa input convention.</summary>
    private const uint CocoaBackend = 2;

    /// <summary>Identifies the Wayland input convention.</summary>
    private const uint WaylandBackend = 3;

    /// <summary>The finite wheel queue capacity.</summary>
    private const int QueueCapacity = 4096;

    /// <summary>The normalized units in one detent.</summary>
    private const int Detent = 120;

    /// <summary>The normalized units in half a detent.</summary>
    private const int HalfDetent = 60;

    /// <summary>The native undersized destination status.</summary>
    private const int InsufficientCapacity = -2;

    /// <summary>The native queue overflow status.</summary>
    private const int QueueOverflow = -3;

    /// <summary>Checks backend direction and fractional-unit retention.</summary>
    /// <param name="backend">The native backend convention.</param>
    /// <param name="horizontal">The horizontal input units.</param>
    /// <param name="vertical">The vertical input units.</param>
    /// <param name="expected">The expected normalized units.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(X11Backend, -1F, 1F, Detent)]
    [Arguments(CocoaBackend, -1F, 1F, Detent)]
    [Arguments(WaylandBackend, 1F, -1F, Detent)]
    [Arguments(X11Backend, -0.125F, 0.125F, 15)]
    public async Task BackendDeltasNormalize(uint backend, float horizontal, float vertical, int expected)
    {
        var result = SafeNativeMethods.Normalize(backend, horizontal, vertical, out var output);
        await Assert.That(result).IsEqualTo(1);
        await Assert.That(output.Horizontal).IsEqualTo(expected);
        await Assert.That(output.Vertical).IsEqualTo(expected);
    }

    /// <summary>Rejects unknown backend codes and nonfinite source deltas.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidDeltasAreRejected()
    {
        await Assert.That(SafeNativeMethods.Normalize(0, 0, 0, out _)).IsEqualTo(-1);
        await Assert.That(SafeNativeMethods.Normalize(X11Backend, float.NaN, 0, out _)).IsEqualTo(-1);
        await Assert.That(SafeNativeMethods.Normalize(X11Backend, 0, float.PositiveInfinity, out _)).IsEqualTo(-1);
    }

    /// <summary>Coalesces matching positions while saturating overflowing deltas.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MatchingSamplesCoalesceAndSaturate()
    {
        NativeWheelEvent[] input = [Packet(0, int.MaxValue, HalfDetent), Packet(0, Detent, HalfDetent)];
        var output = new NativeWheelEvent[QueueCapacity];
        var length = SafeNativeMethods.Replay(input, checked((uint)input.Length), output, QueueCapacity);
        await Assert.That(length).IsEqualTo(1);
        await Assert.That(output[0].Horizontal).IsEqualTo(int.MaxValue);
        await Assert.That(output[0].Vertical).IsEqualTo(Detent);
    }

    /// <summary>Reports overflow without writing partial output after reaching the queue bound.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QueueOverflowRemainsUnchanged()
    {
        var input = new NativeWheelEvent[QueueCapacity + 1];
        for (var index = 0; index < input.Length; index++)
        {
            input[index] = Packet(index, 0, Detent);
        }

        var output = new NativeWheelEvent[QueueCapacity];
        for (var index = 0; index < output.Length; index++)
        {
            output[index] = Packet(index, 0, HalfDetent);
        }

        var original = (NativeWheelEvent[])output.Clone();
        var length = SafeNativeMethods.Replay(input, checked((uint)input.Length), output, QueueCapacity);
        await Assert.That(length).IsEqualTo(QueueOverflow);
        await Assert.That(output.SequenceEqual(original)).IsTrue();
    }

    /// <summary>Rejects undersized output without partially writing packets.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UndersizedDestinationRemainsUnchanged()
    {
        NativeWheelEvent[] input = [Packet(0, 0, Detent), Packet(1, 0, Detent)];
        NativeWheelEvent[] output = [Packet(QueueCapacity, 0, HalfDetent)];
        var original = output[0];
        await Assert.That(SafeNativeMethods.Replay(input, checked((uint)input.Length), output, 1)).IsEqualTo(InsufficientCapacity);
        await Assert.That(output[0]).IsEqualTo(original);
    }

    /// <summary>Rejects invalid packets before writing any output.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MalformedReplayRemainsUnchanged()
    {
        var malformed = Packet(1, 0, Detent);
        malformed.Version = 0;
        NativeWheelEvent[] input = [Packet(0, 0, Detent), malformed];
        NativeWheelEvent[] output = [Packet(QueueCapacity, 0, HalfDetent)];
        var original = output[0];
        await Assert.That(SafeNativeMethods.Replay(input, checked((uint)input.Length), output, 1)).IsEqualTo(-1);
        await Assert.That(output[0]).IsEqualTo(original);
    }

    /// <summary>Accepts an empty replay with no destination storage.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyReplayIsAccepted()
        => await Assert.That(SafeNativeMethods.Replay([], 0, [], 0)).IsEqualTo(0);

    /// <summary>Creates a version-one packet with no modifier keys.</summary>
    /// <param name="x">The pointer position.</param>
    /// <param name="horizontal">The horizontal wheel units.</param>
    /// <param name="vertical">The vertical wheel units.</param>
    /// <returns>The native input packet.</returns>
    private static NativeWheelEvent Packet(int x, int horizontal, int vertical) => new() { Version = 1, X = x, Horizontal = horizontal, Vertical = vertical };
}
