// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Rust.Tests;

/// <summary>Verifies native input queue ordering, compatibility drains, wheel coalescing, and overflow.</summary>
public sealed class NativeEventQueueTests
{
    /// <summary>The version-one packet version.</summary>
    private const uint PacketVersion = 1;

    /// <summary>The category for keyboard events.</summary>
    private const uint KeyboardCategory = 1;

    /// <summary>The category for pointer events.</summary>
    private const uint PointerCategory = 2;

    /// <summary>The category for wheel events.</summary>
    private const uint WheelCategory = 3;

    /// <summary>The category selector for a globally ordered poll.</summary>
    private const uint UnifiedCategory = 0;

    /// <summary>The keyboard press kind.</summary>
    private const uint KeyPressed = 1;

    /// <summary>The committed text kind.</summary>
    private const uint TextCommitted = 3;

    /// <summary>The pointer press kind.</summary>
    private const uint PointerPressed = 4;

    /// <summary>The pointer release kind.</summary>
    private const uint PointerReleased = 5;

    /// <summary>The stable native key code for A.</summary>
    private const uint AKey = 13;

    /// <summary>The stable native key code for B.</summary>
    private const uint BKey = 14;

    /// <summary>The test pointer button.</summary>
    private const uint LeftButton = 1;

    /// <summary>The number of noncoalescing event packets used to fill the native queue.</summary>
    private const int QueueCapacity = 4096;

    /// <summary>The number of packets that exceeds the native queue capacity.</summary>
    private const int OverflowPacketCount = QueueCapacity + 1;

    /// <summary>The version-one unified packet size in bytes.</summary>
    private const int PacketSizeBytes = 48;

    /// <summary>The invalid packet category used by validation coverage.</summary>
    private const uint InvalidCategory = 4;

    /// <summary>The native overflow status.</summary>
    private const int QueueOverflow = -3;

    /// <summary>The ABI version supported by the native event export.</summary>
    private const uint EventAbiVersion = 1;

    /// <summary>An ABI version that the native event export does not support.</summary>
    private const uint UnsupportedEventAbiVersion = 2;

    /// <summary>The native invalid-handle status.</summary>
    private const int InvalidWindowHandle = -1;

    /// <summary>The native incompatible-packet status.</summary>
    private const int IncompatiblePacket = -2;

    /// <summary>A window handle that cannot resolve to a native host.</summary>
    private const ulong MissingWindowHandle = ulong.MaxValue;

    /// <summary>The first pointer coordinate used by the queue scenarios.</summary>
    private const float PointerX = 12;

    /// <summary>The second pointer coordinate used by the queue scenarios.</summary>
    private const float PointerY = 18;

    /// <summary>The legacy pointer's horizontal coordinate.</summary>
    private const float LegacyPointerX = 10;

    /// <summary>The legacy pointer's vertical coordinate.</summary>
    private const float LegacyPointerY = 20;

    /// <summary>The mixed-event wheel delta.</summary>
    private const int MixedWheelDelta = 30;

    /// <summary>The legacy-event wheel delta.</summary>
    private const int LegacyWheelDelta = 40;

    /// <summary>The first adjacent wheel delta.</summary>
    private const int FirstAdjacentWheelDelta = 50;

    /// <summary>The second adjacent wheel delta.</summary>
    private const int SecondAdjacentWheelDelta = 60;

    /// <summary>The wheel delta following the keyboard barrier.</summary>
    private const int KeyboardBarrierWheelDelta = 70;

    /// <summary>The first wheel delta after the pointer barrier.</summary>
    private const int FirstPointerBarrierWheelDelta = 80;

    /// <summary>The second wheel delta after the pointer barrier.</summary>
    private const int SecondPointerBarrierWheelDelta = 90;

    /// <summary>The coalesced delta from the first adjacent pair.</summary>
    private const int FirstCoalescedWheelDelta = 110;

    /// <summary>The coalesced delta from the pair after the pointer barrier.</summary>
    private const int SecondCoalescedWheelDelta = 170;

    /// <summary>Checks the unified packet layout and preserves interleaved input order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnifiedPollReturnsMixedEventsInArrivalOrder()
    {
        NativeWindowEvent[] input =
        [
            Keyboard(TextCommitted, scalar: 'a'),
            Pointer(PointerPressed, PointerX, PointerY),
            Wheel(MixedWheelDelta),
            Keyboard(KeyPressed, BKey),
            Pointer(PointerReleased, PointerX, PointerY),
        ];
        var output = new NativeWindowEvent[input.Length];
        var pollCategories = PollCategories(UnifiedCategory, input.Length);

        var count = SafeNativeMethods.ReplayEvents(input, (uint)input.Length, pollCategories, (uint)pollCategories.Length, output, (uint)output.Length);

        await Assert.That(Unsafe.SizeOf<NativeWindowEvent>()).IsEqualTo(PacketSizeBytes);
        await Assert.That(count).IsEqualTo(input.Length);
        await Assert.That(output.AsSpan(0, count).SequenceEqual(input)).IsTrue();
    }

    /// <summary>The production event export validates version and packet size before resolving a handle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeEventAbiRejectsIncompatiblePackets()
    {
        const uint UndersizedPacketSize = PacketSizeBytes - 1;

        await Assert.That(Unsafe.SizeOf<NativeWindowEvent>()).IsEqualTo(PacketSizeBytes);
        await Assert.That(NativeMethods.NextEvent(MissingWindowHandle, EventAbiVersion, PacketSizeBytes, out _)).IsEqualTo(InvalidWindowHandle);
        await Assert.That(NativeMethods.NextEvent(MissingWindowHandle, UnsupportedEventAbiVersion, PacketSizeBytes, out _)).IsEqualTo(IncompatiblePacket);
        await Assert.That(NativeMethods.NextEvent(MissingWindowHandle, EventAbiVersion, UndersizedPacketSize, out _)).IsEqualTo(IncompatiblePacket);
    }

    /// <summary>Compatibility keyboard polls remove matching events without losing or duplicating queued events.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LegacyKeyboardPollRemovesOnlyMatchingEvents()
    {
        NativeWindowEvent[] input =
        [
            Pointer(PointerPressed, LegacyPointerX, LegacyPointerY),
            Keyboard(KeyPressed, AKey),
            Wheel(LegacyWheelDelta),
            Keyboard(KeyPressed, BKey),
            Pointer(PointerReleased, LegacyPointerX, LegacyPointerY),
        ];
        const int KeyboardPollCount = 2;
        var keyboardPolls = PollCategories(KeyboardCategory, KeyboardPollCount);
        var unifiedPolls = PollCategories(UnifiedCategory, input.Length);
        var pollCategories = new uint[keyboardPolls.Length + unifiedPolls.Length];
        Array.Copy(keyboardPolls, pollCategories, keyboardPolls.Length);
        Array.Copy(unifiedPolls, 0, pollCategories, keyboardPolls.Length, unifiedPolls.Length);
        var output = new NativeWindowEvent[input.Length];
        NativeWindowEvent[] expected = [input[1], input[3], input[0], input[2], input[4]];

        var count = SafeNativeMethods.ReplayEvents(input, (uint)input.Length, pollCategories, (uint)pollCategories.Length, output, (uint)output.Length);

        await Assert.That(count).IsEqualTo(expected.Length);
        await Assert.That(output.AsSpan(0, count).SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Only adjacent compatible wheel packets coalesce; keyboard and pointer packets preserve barriers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WheelCoalescingStopsAtKeyboardAndPointerEvents()
    {
        NativeWindowEvent[] input =
        [
            Wheel(FirstAdjacentWheelDelta),
            Wheel(SecondAdjacentWheelDelta),
            Keyboard(KeyPressed, AKey),
            Wheel(KeyboardBarrierWheelDelta),
            Pointer(PointerPressed, PointerX, PointerY),
            Wheel(FirstPointerBarrierWheelDelta),
            Wheel(SecondPointerBarrierWheelDelta),
        ];
        var output = new NativeWindowEvent[input.Length];
        var pollCategories = PollCategories(UnifiedCategory, input.Length);
        NativeWindowEvent[] expected =
        [
            Wheel(FirstCoalescedWheelDelta),
            input[2],
            input[3],
            input[4],
            Wheel(SecondCoalescedWheelDelta),
        ];

        var count = SafeNativeMethods.ReplayEvents(input, (uint)input.Length, pollCategories, (uint)pollCategories.Length, output, (uint)output.Length);

        await Assert.That(count).IsEqualTo(expected.Length);
        await Assert.That(output.AsSpan(0, count).SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Rejects a queue over capacity with the native overflow result.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task QueueOverflowReturnsOverflowStatus()
    {
        var input = new NativeWindowEvent[OverflowPacketCount];
        for (var index = 0; index < input.Length; index++)
        {
            input[index] = Keyboard(KeyPressed, (index & 1) == 0 ? AKey : BKey);
        }

        var output = new NativeWindowEvent[QueueCapacity];
        uint[] pollCategories = [UnifiedCategory];

        var result = SafeNativeMethods.ReplayEvents(input, (uint)input.Length, pollCategories, (uint)pollCategories.Length, output, (uint)output.Length);

        await Assert.That(result).IsEqualTo(QueueOverflow);
    }

    /// <summary>Empty replay returns no events and malformed event categories are rejected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EmptyAndMalformedEventReplaysReturnExpectedStatuses()
    {
        uint[] pollCategories = [UnifiedCategory];
        NativeWindowEvent[] emptyInput = [];
        NativeWindowEvent[] emptyOutput = [];
        NativeWindowEvent[] malformedInput = [new() { Version = PacketVersion, Category = InvalidCategory }];
        NativeWindowEvent[] output = [default];

        var emptyResult = SafeNativeMethods.ReplayEvents(emptyInput, 0, pollCategories, (uint)pollCategories.Length, emptyOutput, 0);
        var malformedResult = SafeNativeMethods.ReplayEvents(malformedInput, 1, pollCategories, (uint)pollCategories.Length, output, (uint)output.Length);

        await Assert.That(emptyResult).IsEqualTo(0);
        await Assert.That(malformedResult).IsEqualTo(-1);
    }

    /// <summary>Creates repeated category selectors for deterministic dequeue sequences.</summary>
    /// <param name="category">The requested event category.</param>
    /// <param name="count">The number of queue polls.</param>
    /// <returns>The category sequence.</returns>
    private static uint[] PollCategories(uint category, int count)
    {
        var categories = new uint[count];
        for (var index = 0; index < categories.Length; index++)
        {
            categories[index] = category;
        }

        return categories;
    }

    /// <summary>Creates a version-one keyboard packet.</summary>
    /// <param name="kind">The physical-key or committed-text kind.</param>
    /// <param name="key">The physical key code.</param>
    /// <param name="scalar">The committed Unicode scalar.</param>
    /// <returns>The keyboard event.</returns>
    private static NativeWindowEvent Keyboard(uint kind, uint key = 0, uint scalar = 0) => new()
    {
        Version = PacketVersion,
        Category = KeyboardCategory,
        Kind = kind,
        Key = key,
        Scalar = scalar,
    };

    /// <summary>Creates a version-one pointer packet.</summary>
    /// <param name="kind">The pointer transition kind.</param>
    /// <param name="x">The horizontal client coordinate.</param>
    /// <param name="y">The vertical client coordinate.</param>
    /// <returns>The pointer event.</returns>
    private static NativeWindowEvent Pointer(uint kind, float x, float y) => new()
    {
        Version = PacketVersion,
        Category = PointerCategory,
        Kind = kind,
        X = x,
        Y = y,
        Button = LeftButton,
    };

    /// <summary>Creates a version-one vertical wheel packet at a shared test location.</summary>
    /// <param name="delta">The vertical wheel delta.</param>
    /// <returns>The wheel event.</returns>
    private static NativeWindowEvent Wheel(int delta) => new()
    {
        Version = PacketVersion,
        Category = WheelCategory,
        X = PointerX,
        Y = PointerY,
        Vertical = delta,
    };
}
