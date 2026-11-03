// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Aot.Smoke;

/// <summary>Exercises custom routed delegates through the Native AOT expression interpreter.</summary>
public sealed class RoutedEventSmokeTests
{
    /// <summary>Identifies the first multicast entry.</summary>
    private const string FirstHandler = "first";

    /// <summary>Identifies the second multicast entry.</summary>
    private const string SecondHandler = "second";

    /// <summary>Represents a custom event with derived routed arguments.</summary>
    /// <param name="sender">The current route element.</param>
    /// <param name="args">The original derived arguments.</param>
    private delegate void CustomHandler(object sender, CustomEventArgs args);

    /// <summary>Checks custom instance multicast invocation and removal with derived arguments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomInstanceMulticastPreservesArgumentsAndRemoval()
    {
        var routedEvent = RegisterEvent(nameof(CustomInstanceMulticastPreservesArgumentsAndRemoval));
        var element = new UIElement();
        var args = new CustomEventArgs(routedEvent);
        var calls = new List<string>();
        object? actualSender = null;
        CustomEventArgs? actualArgs = null;
        CustomHandler first = (sender, e) =>
        {
            actualSender = sender;
            actualArgs = e;
            calls.Add(FirstHandler);
        };
        CustomHandler second = (_, _) => calls.Add(SecondHandler);
        var handler = first + second;
        element.AddHandler(routedEvent, handler);

        element.RaiseEvent(args);

        await Assert.That(actualSender).IsSameReferenceAs(element);
        await Assert.That(actualArgs).IsSameReferenceAs(args);
        await Assert.That(calls.SequenceEqual([FirstHandler, SecondHandler])).IsTrue();
        element.RemoveHandler(routedEvent, handler);
        calls.Clear();
        element.RaiseEvent(new CustomEventArgs(routedEvent));
        await Assert.That(calls).IsEmpty();
    }

    /// <summary>Checks custom class multicast handlers run before the instance handler.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomClassMulticastRunsBeforeInstanceHandler()
    {
        var routedEvent = RegisterEvent(nameof(CustomClassMulticastRunsBeforeInstanceHandler));
        var element = new UIElement();
        var args = new CustomEventArgs(routedEvent);
        var calls = new List<string>();
        object? actualSender = null;
        CustomEventArgs? actualArgs = null;
        CustomHandler first = (sender, e) =>
        {
            actualSender = sender;
            actualArgs = e;
            calls.Add(FirstHandler);
        };
        CustomHandler second = (_, _) => calls.Add(SecondHandler);
        EventManager.RegisterClassHandler(typeof(UIElement), routedEvent, first + second);
        element.AddHandler(routedEvent, new CustomHandler((_, _) => calls.Add("instance")));

        element.RaiseEvent(args);

        await Assert.That(actualSender).IsSameReferenceAs(element);
        await Assert.That(actualArgs).IsSameReferenceAs(args);
        await Assert.That(calls.SequenceEqual([FirstHandler, SecondHandler, "instance"])).IsTrue();
    }

    /// <summary>Checks that interpreted custom handlers propagate the original exception directly.</summary>
    /// <param name="classHandler">Whether to use the class registration path.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CustomHandlerPreservesExceptionIdentity(bool classHandler)
    {
        var routedEvent = RegisterEvent($"{nameof(CustomHandlerPreservesExceptionIdentity)}{classHandler}");
        var element = new UIElement();
        var expected = new InvalidOperationException("Custom routed handler failure.");
        CustomHandler handler = (_, _) => throw expected;
        if (classHandler)
        {
            EventManager.RegisterClassHandler(typeof(UIElement), routedEvent, handler);
        }
        else
        {
            element.AddHandler(routedEvent, handler);
        }

        var actual = await Assert.That(() => element.RaiseEvent(new CustomEventArgs(routedEvent))).ThrowsExactly<InvalidOperationException>();
        await Assert.That(actual).IsSameReferenceAs(expected);
    }

    /// <summary>Registers a distinct custom event for each smoke test.</summary>
    /// <param name="name">The test-specific event name.</param>
    /// <returns>The registered identifier.</returns>
    private static RoutedEvent RegisterEvent(string name)
        => EventManager.RegisterRoutedEvent(name, RoutingStrategy.Direct, typeof(CustomHandler), typeof(RoutedEventSmokeTests));

    /// <summary>Supplies a derived argument type to exercise the custom delegate's cast.</summary>
    /// <param name="routedEvent">The event being raised.</param>
    private sealed class CustomEventArgs(RoutedEvent routedEvent) : RoutedEventArgs(routedEvent);
}
