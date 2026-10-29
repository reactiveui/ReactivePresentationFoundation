// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies the concrete RPF handler overloads and synthetic-event compatibility.</summary>
public sealed class UIElementIsVisibleParityRoutedCompatibilityTests
{
    /// <summary>The concrete two-argument overloads retain delivery and removal for registered events.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConcreteHandlerCanBeAddedAndRemovedForRegisteredEvent()
    {
        var element = new UIElement();
        var calls = 0;
        object? observedSender = null;
        RoutedEventArgs? observedArgs = null;
        EventHandler<RoutedEventArgs> handler = (sender, args) =>
        {
            calls++;
            observedSender = sender;
            observedArgs = args;
        };
        var raisedArgs = new RoutedEventArgs(UIElement.GotFocusEvent, element);

        element.AddHandler(UIElement.GotFocusEvent, handler);
        element.RaiseEvent(raisedArgs);
        element.RemoveHandler(UIElement.GotFocusEvent, handler);
        element.RaiseEvent(new(UIElement.GotFocusEvent, element));

        await Assert.That(UIElement.GotFocusEvent.HandlerType).IsEqualTo(typeof(RoutedEventHandler));
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(ReferenceEquals(observedSender, element)).IsTrue();
        await Assert.That(ReferenceEquals(observedArgs, raisedArgs)).IsTrue();
    }

    /// <summary>Delegate overloads reject a concrete compatibility delegate that differs from registered metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredEventRejectsCompatibilityHandlerThroughDelegateOverloads()
    {
        var element = new UIElement();
        EventHandler<RoutedEventArgs> handler = static (_, _) => { };

        await Assert.That(() => element.AddHandler(UIElement.GotFocusEvent, (Delegate)handler)).Throws<ArgumentException>();
        await Assert.That(() => element.AddHandler(UIElement.GotFocusEvent, handler, false)).Throws<ArgumentException>();
        await Assert.That(() => element.AddHandler(UIElement.GotFocusEvent, handler, true)).Throws<ArgumentException>();
        await Assert.That(() => element.RemoveHandler(UIElement.GotFocusEvent, (Delegate)handler)).Throws<ArgumentException>();
    }

    /// <summary>Synthetic events keep permissive three-argument registration and handled-event delivery.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SyntheticEventAcceptsCompatibilityHandlerThroughDelegateOverloads()
    {
        const int ExpectedHandledCalls = 2;
        var element = new UIElement();
        var routedEvent = new RoutedEvent(nameof(SyntheticEventAcceptsCompatibilityHandlerThroughDelegateOverloads));
        var normalCalls = 0;
        var handledCalls = 0;
        EventHandler<RoutedEventArgs> normal = (_, _) => normalCalls++;
        EventHandler<RoutedEventArgs> handled = (_, _) => handledCalls++;

        element.AddHandler(routedEvent, normal, false);
        element.AddHandler(routedEvent, handled, true);
        element.RaiseEvent(new(routedEvent, element) { Handled = true });
        element.RaiseEvent(new(routedEvent, element));
        element.RemoveHandler(routedEvent, (Delegate)normal);
        element.RemoveHandler(routedEvent, (Delegate)handled);
        element.RaiseEvent(new(routedEvent, element));

        await Assert.That(routedEvent.HandlerType).IsNull();
        await Assert.That(normalCalls).IsEqualTo(1);
        await Assert.That(handledCalls).IsEqualTo(ExpectedHandledCalls);
    }
}
