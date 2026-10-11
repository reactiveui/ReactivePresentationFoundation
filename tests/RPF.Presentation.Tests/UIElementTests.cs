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
        _ = parent.Children.Add(button);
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

    /// <summary>Verifies named WPF event delegates are preserved in compiled metadata.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EventsExposeExactWpfDelegateTypes()
    {
        var click = typeof(ButtonBase).GetEvent(nameof(ButtonBase.Click)) ?? throw new InvalidOperationException();
        var text = typeof(TextBoxBase).GetEvent(nameof(TextBoxBase.TextChanged)) ?? throw new InvalidOperationException();
        var key = typeof(UIElement).GetEvent(nameof(UIElement.KeyDown)) ?? throw new InvalidOperationException();
        var input = typeof(UIElement).GetEvent(nameof(UIElement.TextInput)) ?? throw new InvalidOperationException();
        await Assert.That(click.AddMethod?.GetParameters()[0].ParameterType.FullName).IsEqualTo("System.Windows.RoutedEventHandler");
        await Assert.That(text.EventHandlerType).IsEqualTo(typeof(TextChangedEventHandler));
        await Assert.That(key.EventHandlerType).IsEqualTo(typeof(System.Windows.Input.KeyEventHandler));
        await Assert.That(input.EventHandlerType).IsEqualTo(typeof(System.Windows.Input.TextCompositionEventHandler));
    }

    /// <summary>Verifies removal uses the last matching multicast invocation sequence.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TypedHandlersRemoveLastMatchingMulticastSequence()
    {
        var button = new Button();
        var calls = new List<string>();
        RoutedEventHandler first = (_, _) => calls.Add("first");
        RoutedEventHandler second = (_, _) => calls.Add("second");
        RoutedEventHandler pair = first + second;
        button.Click += pair;
        button.Click += first;
        button.Click += pair;
        button.RemoveHandler(ButtonBase.ClickEvent, pair);
        button.Click -= first;
        button.RaiseEvent(new(ButtonBase.ClickEvent));
        await Assert.That(string.Join(',', calls)).IsEqualTo("first,second");
    }

    /// <summary>Verifies delegate registration supports framework-specific event arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DelegateRegistrationCachesCustomTypedInvocationAndDetaches()
    {
        var box = new TextBox();
        var calls = 0;
        TextChangedEventHandler handler = (_, _) => calls++;
        box.AddHandler(TextBoxBase.TextChangedEvent, handler);
        box.Text = "first";
        box.RemoveHandler(TextBoxBase.TextChangedEvent, handler);
        box.Text = "second";
        await Assert.That(calls).IsEqualTo(1);
    }
}
