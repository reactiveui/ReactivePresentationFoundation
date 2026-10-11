// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Dashboard.Tests;

/// <summary>Verifies shared telemetry delivery and subscription lifetime.</summary>
public sealed class LiveTelemetryServiceTests
{
    /// <summary>The explicit replay sequence outside the initial timer range.</summary>
    private const long ReplaySequence = 1000;

    /// <summary>Subscribers receive the same frame instance.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ReplaySharesOneFrameAcrossSubscribers()
    {
        using var service = new LiveTelemetryService();
        var first = new ReplayObserver();
        var second = new ReplayObserver();
        using var firstSubscription = service.Frames.Subscribe(first);
        using var secondSubscription = service.Frames.Subscribe(second);
        service.OnNext(ReplaySequence);
        await Assert.That(first.Count).IsEqualTo(1);
        await Assert.That(second.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(first.Frame, second.Frame)).IsTrue();
    }

    /// <summary>Disposal prevents additional replay delivery.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task DisposalStopsSubscriberDelivery()
    {
        using var service = new LiveTelemetryService();
        var observer = new ReplayObserver();
        using var subscription = service.Frames.Subscribe(observer);
        subscription.Dispose();
        subscription.Dispose();
        service.OnNext(ReplaySequence);
        await Assert.That(observer.Count).IsEqualTo(0);
        using var nextSubscription = service.Frames.Subscribe(observer);
        service.OnNext(ReplaySequence);
        service.Dispose();
        service.Dispose();
        service.OnNext(ReplaySequence + 1);
        await Assert.That(observer.Count).IsEqualTo(1);
    }

    /// <summary>Captures explicit replay frames while ignoring startup timer frames.</summary>
    private sealed class ReplayObserver : IObserver<TelemetryFrame>
    {
        /// <summary>Gets the explicit replay delivery count.</summary>
        public int Count { get; private set; }

        /// <summary>Gets the latest explicit replay frame.</summary>
        public TelemetryFrame? Frame { get; private set; }

        /// <summary>Captures explicit replay frames.</summary>
        /// <param name="value">The delivered frame.</param>
        public void OnNext(TelemetryFrame value)
        {
            if (value.Sequence < ReplaySequence)
            {
                return;
            }

            Frame = value;
            Count++;
        }

        /// <summary>Accepts stream completion.</summary>
        public void OnCompleted()
        {
        }

        /// <summary>Propagates unexpected producer failures to the test.</summary>
        /// <param name="error">The producer failure.</param>
        public void OnError(Exception error) => System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw();
    }
}
