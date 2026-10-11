// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies u i element tests.</summary>
public sealed class UIElementTests
{
    /// <summary>Verifies observe click bubbles and detaches without removing ordinary events.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveClickBubblesAndDetachesWithoutRemovingOrdinaryEvents()
    {
        const int raisedClickCount = 2;
        var parent = new Grid();
        var button = new Button();
        parent.Children.Add(button);
        var ordinary = 0;
        button.Click += (_, _) => ordinary++;
        var clicks = new List<RoutedEventArgs>();
        var bubbled = new List<RoutedEventArgs>();
        var subscription = button.ObserveClick().Subscribe(new Observer<RoutedEventArgs>(clicks.Add));
        var parentSubscription = parent.ObserveEvent(Button.ClickEvent).Subscribe(new Observer<RoutedEventArgs>(bubbled.Add));
        var args = new RoutedEventArgs(Button.ClickEvent);
        button.RaiseEvent(args);
        subscription.Dispose();
        button.RaiseEvent(new(Button.ClickEvent));
        parentSubscription.Dispose();
        await Assert.That(ordinary).IsEqualTo(raisedClickCount);
        await Assert.That(clicks.Count).IsEqualTo(1);
        await Assert.That(bubbled.Count).IsEqualTo(raisedClickCount);
        await Assert.That(args.Source).IsEqualTo(button);
    }

    /// <summary>Verifies observe event dispose on another thread stops before dispatcher detach.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveEventDisposeOnAnotherThreadStopsBeforeDispatcherDetach()
    {
        var button = new Button();
        var count = 0;
        var subscription = button.ObserveClick().Subscribe(new Observer<RoutedEventArgs>(_ => count++));
        var thread = new Thread(subscription.Dispose);
        thread.Start();
        thread.Join();
        button.RaiseEvent(new(Button.ClickEvent));
        button.Dispatcher.Pump();
        button.RaiseEvent(new(Button.ClickEvent));
        await Assert.That(count).IsEqualTo(0);
    }
}
