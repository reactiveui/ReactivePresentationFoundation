// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies scroll notification data and its routed delivery.</summary>
public sealed class ScrollEventArgsTests
{
    /// <summary>The requested value used by the constructor check.</summary>
    private const double RequestedValue = 12.5;

    /// <summary>The requested value used by the routed delivery check.</summary>
    private const double RoutedValue = 3;

    /// <summary>The bubbling scroll probe event.</summary>
    private static readonly RoutedEvent ScrollProbe = EventManager.RegisterRoutedEvent(
        "ScrollEventArgsProbe",
        RoutingStrategy.Bubble,
        typeof(ScrollEventHandler),
        typeof(ScrollEventArgsTests));

    /// <summary>The constructor stores the scroll behavior and requested value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorStoresScrollRequest()
    {
        var args = new ScrollEventArgs(ScrollEventType.LargeIncrement, RequestedValue);
        await Assert.That(args.ScrollEventType).IsEqualTo(ScrollEventType.LargeIncrement);
        await Assert.That(args.NewValue).IsEqualTo(RequestedValue);
        await Assert.That(args.Handled).IsFalse();
    }

    /// <summary>A scroll notification reaches a typed handler with its payload intact.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypedHandlerReceivesScrollRequestThroughRoute()
    {
        var border = new Border();
        var received = new List<ScrollEventArgs>();
        ScrollEventHandler handler = (_, e) => received.Add(e);
        border.AddHandler(ScrollProbe, handler);
        border.RaiseEvent(new ScrollEventArgs(ScrollEventType.SmallIncrement, RoutedValue) { RoutedEvent = ScrollProbe });
        await Assert.That(received.Count).IsEqualTo(1);
        await Assert.That(received[0].ScrollEventType).IsEqualTo(ScrollEventType.SmallIncrement);
        await Assert.That(received[0].NewValue).IsEqualTo(RoutedValue);
        GC.KeepAlive(handler);
    }
}
