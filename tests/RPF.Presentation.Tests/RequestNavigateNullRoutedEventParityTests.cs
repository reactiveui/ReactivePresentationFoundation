// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Navigation;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF navigation dispatch guard and its ordering.</summary>
public class RequestNavigateNullRoutedEventParityTests
{
    /// <summary>The WPF exception message for a missing event identifier.</summary>
    private const string MissingEventMessage = "RequestNavigateEvent must have associated non-null RoutedEvent.";

    /// <summary>A missing event identifier takes precedence over handler invocation and casting.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MissingEventRejectsAllHandlersBeforeDispatch()
    {
        var args = new NavigationArgsProbe { RoutedEvent = null! };
        var called = false;
        RequestNavigateEventHandler handler = (_, _) => called = true;
        var validException = await Assert.That(() => args.Invoke(handler, new())).Throws<InvalidOperationException>();
        var nullException = await Assert.That(() => args.Invoke(null!, new())).Throws<InvalidOperationException>();
        var wrongException = await Assert.That(() => args.Invoke(new RoutedEventHandler(static (_, _) => { }), new())).Throws<InvalidOperationException>();
        await Assert.That(validException!.Message).IsEqualTo(MissingEventMessage);
        await Assert.That(nullException!.Message).IsEqualTo(MissingEventMessage);
        await Assert.That(wrongException!.Message).IsEqualTo(MissingEventMessage);
        await Assert.That(called).IsFalse();
    }

    /// <summary>An associated event retains typed dispatch and direct cast behavior.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AssociatedEventDispatchesTypedHandler()
    {
        var args = new NavigationArgsProbe();
        var expectedSender = new object();
        object? sender = null;
        RequestNavigateEventArgs? observed = null;
        RequestNavigateEventHandler handler = (source, data) =>
        {
            sender = source;
            observed = data;
        };
        args.Invoke(handler, expectedSender);
        await Assert.That(sender).IsSameReferenceAs(expectedSender);
        await Assert.That(observed).IsSameReferenceAs(args);
        await Assert.That(() => args.Invoke(null!, expectedSender)).Throws<NullReferenceException>();
        await Assert.That(() => args.Invoke(new RoutedEventHandler(static (_, _) => { }), expectedSender)).Throws<InvalidCastException>();
    }

    /// <summary>Exposes WPF's protected dispatch hook.</summary>
    private sealed class NavigationArgsProbe : RequestNavigateEventArgs
    {
        /// <summary>Invokes a handler through the protected hook.</summary>
        /// <param name="handler">The candidate handler.</param>
        /// <param name="target">The handler target.</param>
        public void Invoke(Delegate handler, object target) => InvokeEventHandler(handler, target);
    }
}
