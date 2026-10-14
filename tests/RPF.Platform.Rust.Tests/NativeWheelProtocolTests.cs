// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Rust.Tests;

/// <summary>Checks the real Rust wheel algorithms using TUnit assertions.</summary>
public sealed class NativeWheelProtocolTests
{
    /// <summary>Identifies line input measured in detents.</summary>
    private const uint LineUnits = 1;

    /// <summary>Identifies pixel input measured in native units.</summary>
    private const uint PixelUnits = 2;

    /// <summary>Represents one quarter of an input unit.</summary>
    private const double QuarterUnit = 0.25;

    /// <summary>Represents one half of an input unit.</summary>
    private const double HalfUnit = 0.5;

    /// <summary>Represents three quarters of an input unit.</summary>
    private const double ThreeQuarterUnit = 0.75;

    /// <summary>The normalized units in one quarter detent.</summary>
    private const int QuarterDetent = 30;

    /// <summary>The native invalid input status.</summary>
    private const int InvalidInput = -1;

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

    /// <summary>Retains signed pixel fractions until a whole unit is available.</summary>
    /// <param name="delta">The signed half-pixel input.</param>
    /// <param name="expected">The whole units after two samples.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(HalfUnit, 1)]
    [Arguments(-HalfUnit, -1)]
    public async Task PixelFractionsAccumulate(double delta, int expected)
    {
        var horizontalRemainder = 0D;
        var verticalRemainder = 0D;
        var output = default(NativeWheelDelta);
        await Assert.That(SafeNativeMethods.Normalize(PixelUnits, delta, -delta, ref horizontalRemainder, ref verticalRemainder, ref output)).IsEqualTo(1);
        await Assert.That(output.Horizontal).IsEqualTo(0);
        await Assert.That(output.Vertical).IsEqualTo(0);
        await Assert.That(horizontalRemainder).IsEqualTo(delta);
        await Assert.That(verticalRemainder).IsEqualTo(-delta);

        await Assert.That(SafeNativeMethods.Normalize(PixelUnits, delta, -delta, ref horizontalRemainder, ref verticalRemainder, ref output)).IsEqualTo(1);
        await Assert.That(output.Horizontal).IsEqualTo(expected);
        await Assert.That(output.Vertical).IsEqualTo(-expected);
        await Assert.That(horizontalRemainder).IsEqualTo(0);
        await Assert.That(verticalRemainder).IsEqualTo(0);
    }

    /// <summary>Converts signed line fractions to whole detent units.</summary>
    /// <param name="delta">The signed quarter-line input.</param>
    /// <param name="expected">The normalized whole units.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(QuarterUnit, QuarterDetent)]
    [Arguments(-QuarterUnit, -QuarterDetent)]
    public async Task LineFractionsNormalize(double delta, int expected)
    {
        var horizontalRemainder = 0D;
        var verticalRemainder = 0D;
        var output = default(NativeWheelDelta);
        await Assert.That(SafeNativeMethods.Normalize(LineUnits, delta, -delta, ref horizontalRemainder, ref verticalRemainder, ref output)).IsEqualTo(1);
        await Assert.That(output.Horizontal).IsEqualTo(expected);
        await Assert.That(output.Vertical).IsEqualTo(-expected);
        await Assert.That(horizontalRemainder).IsEqualTo(0);
        await Assert.That(verticalRemainder).IsEqualTo(0);
    }

    /// <summary>Rejects invalid units and arithmetic before changing either axis or output.</summary>
    /// <param name="unit">The requested input unit.</param>
    /// <param name="horizontal">The horizontal input delta.</param>
    /// <param name="vertical">The vertical input delta.</param>
    /// <param name="initialHorizontal">The starting horizontal remainder.</param>
    /// <param name="initialVertical">The starting vertical remainder.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0U, HalfUnit, -HalfUnit, QuarterUnit, -QuarterUnit)]
    [Arguments(PixelUnits, double.NaN, HalfUnit, QuarterUnit, -QuarterUnit)]
    [Arguments(PixelUnits, HalfUnit, double.NaN, QuarterUnit, -QuarterUnit)]
    [Arguments(PixelUnits, double.PositiveInfinity, HalfUnit, QuarterUnit, -QuarterUnit)]
    [Arguments(PixelUnits, HalfUnit, double.NegativeInfinity, QuarterUnit, -QuarterUnit)]
    [Arguments(LineUnits, double.MaxValue, HalfUnit, QuarterUnit, -QuarterUnit)]
    [Arguments(LineUnits, HalfUnit, -double.MaxValue, QuarterUnit, -QuarterUnit)]
    [Arguments(PixelUnits, double.MaxValue, HalfUnit, double.MaxValue, -QuarterUnit)]
    [Arguments(PixelUnits, HalfUnit, -double.MaxValue, QuarterUnit, -double.MaxValue)]
    public async Task InvalidNormalizationRemainsUnchanged(uint unit, double horizontal, double vertical, double initialHorizontal, double initialVertical)
    {
        var horizontalRemainder = initialHorizontal;
        var verticalRemainder = initialVertical;
        var output = new NativeWheelDelta { Horizontal = Detent, Vertical = -HalfDetent };
        var original = output;
        await Assert.That(SafeNativeMethods.Normalize(unit, horizontal, vertical, ref horizontalRemainder, ref verticalRemainder, ref output)).IsEqualTo(InvalidInput);
        await Assert.That(output).IsEqualTo(original);
        await Assert.That(horizontalRemainder).IsEqualTo(initialHorizontal);
        await Assert.That(verticalRemainder).IsEqualTo(initialVertical);
    }

    /// <summary>Retains only the signed fractional part when whole units saturate.</summary>
    /// <param name="whole">The input whole units.</param>
    /// <param name="fraction">The signed fraction beyond the whole units.</param>
    /// <param name="expected">The saturated whole units.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments((double)int.MaxValue, ThreeQuarterUnit, int.MaxValue)]
    [Arguments((double)int.MinValue, -ThreeQuarterUnit, int.MinValue)]
    [Arguments((double)int.MaxValue + Detent, ThreeQuarterUnit, int.MaxValue)]
    [Arguments((double)int.MinValue - Detent, -ThreeQuarterUnit, int.MinValue)]
    public async Task SaturatedNormalizationRetainsFraction(double whole, double fraction, int expected)
    {
        var horizontalRemainder = 0D;
        var verticalRemainder = 0D;
        var output = default(NativeWheelDelta);
        var delta = whole + fraction;
        await Assert.That(SafeNativeMethods.Normalize(PixelUnits, delta, delta, ref horizontalRemainder, ref verticalRemainder, ref output)).IsEqualTo(1);
        await Assert.That(output.Horizontal).IsEqualTo(expected);
        await Assert.That(output.Vertical).IsEqualTo(expected);
        await Assert.That(horizontalRemainder).IsEqualTo(fraction);
        await Assert.That(verticalRemainder).IsEqualTo(fraction);

        var direction = Math.Sign(fraction);
        delta = direction * HalfUnit;
        await Assert.That(SafeNativeMethods.Normalize(PixelUnits, delta, delta, ref horizontalRemainder, ref verticalRemainder, ref output)).IsEqualTo(1);
        await Assert.That(output.Horizontal).IsEqualTo(direction);
        await Assert.That(output.Vertical).IsEqualTo(direction);
        await Assert.That(horizontalRemainder).IsEqualTo(direction * QuarterUnit);
        await Assert.That(verticalRemainder).IsEqualTo(direction * QuarterUnit);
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
