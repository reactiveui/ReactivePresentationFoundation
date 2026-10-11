// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Tests;

/// <summary>Verifies managed notification delivery independently of an engine.</summary>
public sealed class ServoNotificationQueueTests
{
    /// <summary>The load notification kind.</summary>
    private const uint LoadKind = 1;

    /// <summary>The frame notification kind.</summary>
    private const uint FrameKind = 2;

    /// <summary>The screenshot error notification kind.</summary>
    private const uint ErrorKind = 3;

    /// <summary>The capture failure status.</summary>
    private const int CaptureFailure = -8;

    /// <summary>The first delivered load status.</summary>
    private const int FirstStatus = 7;

    /// <summary>The second delivered load status.</summary>
    private const int SecondStatus = 9;

    /// <summary>The bytes in a single RGBA pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The full red channel and opaque alpha value.</summary>
    private const byte FullChannel = byte.MaxValue;

    /// <summary>Delivers later state and frame changes before reporting a capture error.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ScreenshotFailureStillDeliversLaterNotifications()
    {
        var queue = new ServoNotificationQueue();
        var state = new DeliveryState();
        var frame = CreateFrame();
        queue.Enqueue(CreatePacket(ErrorKind, CaptureFailure), null);
        queue.Enqueue(CreatePacket(LoadKind, FirstStatus), null);
        queue.Enqueue(CreatePacket(FrameKind), frame);

        await Assert.That(() => Dispatch(queue, state)).Throws<InvalidOperationException>();

        await Assert.That(state.Loads).IsEquivalentTo([FirstStatus]);
        await Assert.That(state.Frame).IsSameReferenceAs(frame);
        await Assert.That(queue.HasPending).IsFalse();
        Dispatch(queue, state);
        await Assert.That(state.Loads.Count).IsEqualTo(1);
    }

    /// <summary>Retains undispatched notifications when a subscriber throws.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ObserverFailureRetainsLaterNotificationsWithoutReplayingCurrent()
    {
        var queue = new ServoNotificationQueue();
        var state = new DeliveryState { ThrowNextLoad = true };
        var frame = CreateFrame();
        queue.Enqueue(CreatePacket(LoadKind, FirstStatus), null);
        queue.Enqueue(CreatePacket(LoadKind, SecondStatus), null);
        queue.Enqueue(CreatePacket(FrameKind), frame);

        await Assert.That(() => Dispatch(queue, state)).Throws<ArgumentException>();
        await Assert.That(queue.HasPending).IsTrue();

        Dispatch(queue, state);

        await Assert.That(state.Loads).IsEquivalentTo([FirstStatus, SecondStatus], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(state.Frame).IsSameReferenceAs(frame);
        await Assert.That(queue.HasPending).IsFalse();
    }

    /// <summary>Retains a capture error until notifications survive an intervening observer failure.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task CaptureErrorSurvivesObserverFailureAndIsReportedOnce()
    {
        var queue = new ServoNotificationQueue();
        var state = new DeliveryState { ThrowNextLoad = true };
        var frame = CreateFrame();
        queue.Enqueue(CreatePacket(ErrorKind, CaptureFailure), null);
        queue.Enqueue(CreatePacket(LoadKind, FirstStatus), null);
        queue.Enqueue(CreatePacket(FrameKind), frame);

        await Assert.That(() => Dispatch(queue, state)).Throws<ArgumentException>();
        await Assert.That(queue.HasPending).IsTrue();
        await Assert.That(() => Dispatch(queue, state)).Throws<InvalidOperationException>();

        await Assert.That(state.Frame).IsSameReferenceAs(frame);
        await Assert.That(queue.HasPending).IsFalse();
        Dispatch(queue, state);
    }

    /// <summary>Clears queued frames and errors before any further callbacks.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ClearDropsPendingNotifications()
    {
        var queue = new ServoNotificationQueue();
        var state = new DeliveryState();
        queue.Enqueue(CreatePacket(ErrorKind, CaptureFailure), null);
        queue.Enqueue(CreatePacket(FrameKind), CreateFrame());

        queue.Clear();
        Dispatch(queue, state);

        await Assert.That(queue.HasPending).IsFalse();
        await Assert.That(state.Frame).IsNull();
        await Assert.That(state.Loads).IsEmpty();
    }

    /// <summary>Protects owned pixels from mutation of public copy buffers.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task FrameCopiesDoNotExposeItsOwnedBuffer()
    {
        var frame = CreateFrame();
        var first = new byte[PixelBytes];
        var second = new byte[PixelBytes];
        frame.CopyPixels(first);
        first[0] = 0;
        frame.CopyPixels(second);

        await Assert.That(second[0]).IsEqualTo(FullChannel);
        await Assert.That(frame.ByteLength).IsEqualTo(PixelBytes);
        await Assert.That(frame.Width).IsEqualTo(1);
        await Assert.That(frame.Height).IsEqualTo(1);
        await Assert.That(frame.Sequence).IsEqualTo(1U);
        await Assert.That(() => frame.CopyPixels([])).Throws<ArgumentException>();
    }

    /// <summary>Creates a single-pixel owned frame.</summary>
    /// <returns>The frame.</returns>
    private static ServoFrame CreateFrame() => new(1, 1, 1, [FullChannel, 0, 0, FullChannel]);

    /// <summary>Creates a notification packet.</summary>
    /// <param name="kind">The notification kind.</param>
    /// <param name="status">The native status.</param>
    /// <returns>The packet.</returns>
    private static NativeEvent CreatePacket(uint kind, int status = 0) => new(1, kind, status, 1, 1, 1, PixelBytes);

    /// <summary>Dispatches using callbacks that commit state before notifying failure.</summary>
    /// <param name="queue">The queued notifications.</param>
    /// <param name="state">The receiving state.</param>
    private static void Dispatch(ServoNotificationQueue queue, DeliveryState state) =>
        queue.Dispatch(state, static (target, status) => target.Load(status), static (target, frame) => target.Frame = frame);

    /// <summary>Records publication and can throw after a committed update.</summary>
    private sealed class DeliveryState
    {
        /// <summary>Stores delivered load statuses.</summary>
        private readonly List<int> _loads = [];

        /// <summary>Gets the delivered load statuses.</summary>
        public List<int> Loads => _loads;

        /// <summary>Gets or sets whether the next committed load update throws.</summary>
        public bool ThrowNextLoad { get; set; }

        /// <summary>Gets or sets the delivered frame.</summary>
        public ServoFrame? Frame { get; set; }

        /// <summary>Commits a load status before invoking failure behavior.</summary>
        /// <param name="status">The new load status.</param>
        public void Load(int status)
        {
            _loads.Add(status);
            if (!ThrowNextLoad)
            {
                return;
            }

            ThrowNextLoad = false;
            throw new ArgumentException("The subscriber rejected the committed update.");
        }
    }
}
